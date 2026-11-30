using System.Buffers.Binary;
using System.Text;

namespace ER.MkvRemux.Infrastructure;

public sealed class M2tsStreamParser
{
    private const int PacketSize = 192;
    private const int TransportPacketOffset = 4;
    private const int MaxScanBytes = 64 * 1024 * 1024;
    private const int MaxVideoSampleBytes = 2 * 1024 * 1024;
    private const int ChunkPackets = 5461;

    private static bool CanStopEarly(
        HashSet<ushort> pmtPids, HashSet<ushort> parsedPmtPids, IEnumerable<ElementaryStream> streams)
    {
        var video = streams.Where(stream => stream.Kind == "Video").ToArray();
        return pmtPids.Count > 0 && pmtPids.IsSubsetOf(parsedPmtPids)
            && video.Length > 0 && video.All(stream => stream.Sample.Count >= MaxVideoSampleBytes);
    }

    public M2tsFileAnalysis Parse(Stream input, string fileName)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        if (!input.CanRead || !input.CanSeek)
            throw new NotSupportedException("M2TS benötigt einen lesbaren, positionierbaren Stream.");
        if (input.Length == 0 || input.Length % PacketSize != 0)
            throw new InvalidDataException("M2TS-Datei ist leer oder nicht in 192-Byte-Pakete unterteilt.");

        input.Position = 0;
        var scanLength = Math.Min(input.Length, MaxScanBytes);
        scanLength -= scanLength % PacketSize;
        var chunk = new byte[PacketSize * ChunkPackets];
        var chunkLength = 0;
        var chunkOffset = 0;
        var patAssembler = new PsiSectionAssembler();
        var pmtAssemblers = new Dictionary<ushort, PsiSectionAssembler>();
        var pmtPids = new HashSet<ushort>();
        var parsedPmtPids = new HashSet<ushort>();
        var programs = new Dictionary<int, ushort>();
        var streams = new Dictionary<(int Program, ushort Pid), ElementaryStream>();
        var scrambledVideoPids = new HashSet<ushort>();
        long bytesScanned = 0;
        var stoppedEarly = false;
        var earlyStopEvaluated = false;

        while (bytesScanned < scanLength)
        {
            if (chunkOffset == chunkLength)
            {
                chunkLength = (int)Math.Min(chunk.Length, scanLength - bytesScanned);
                input.ReadExactly(chunk, 0, chunkLength);
                chunkOffset = 0;
            }
            var packet = chunk.AsSpan(chunkOffset, PacketSize);
            chunkOffset += PacketSize;
            bytesScanned += PacketSize;
            if (packet[TransportPacketOffset] != 0x47)
                throw new InvalidDataException($"Ungültige M2TS-Paketsynchronisierung bei Byte {bytesScanned - PacketSize}.");

            var header = TransportPacketOffset + 1;
            if ((packet[header] & 0x80) != 0)
                continue;

            var payloadStart = TransportPacketOffset + 4;
            var pid = (ushort)(((packet[header] & 0x1f) << 8) | packet[header + 1]);
            var payloadUnitStart = (packet[header] & 0x40) != 0;
            var adaptationControl = (packet[header + 2] >> 4) & 0x03;
            if (adaptationControl == 0)
                throw new InvalidDataException("Ungültiges M2TS-Paket mit adaptation_field_control 0.");
            if ((adaptationControl & 0x02) != 0)
            {
                if (payloadStart >= PacketSize)
                    throw new InvalidDataException("Unvollständiges Adaptation-Feld in M2TS.");
                var adaptationLength = packet[payloadStart];
                if (payloadStart + adaptationLength + 1 > PacketSize)
                    throw new InvalidDataException("Ungültige Adaptation-Feldlänge in M2TS.");
                payloadStart += adaptationLength + 1;
            }
            if ((adaptationControl & 0x01) == 0 || payloadStart >= PacketSize)
                continue;

            var payload = packet[payloadStart..];
            if (pid == 0)
            {
                patAssembler.Push(payload, payloadUnitStart, section => ParsePat(section, pmtPids));
                foreach (var pmtPid in pmtPids)
                    if (!pmtAssemblers.ContainsKey(pmtPid))
                        pmtAssemblers.Add(pmtPid, new PsiSectionAssembler());
                continue;
            }

            if (pmtAssemblers.TryGetValue(pid, out var pmtAssembler))
            {
                pmtAssembler.Push(payload, payloadUnitStart, section =>
                {
                    if (ParsePmt(section, programs, streams))
                        parsedPmtPids.Add(pid);
                });
                continue;
            }

            var sampleCompleted = false;
            foreach (var streamInfo in streams.Values)
            {
                if (streamInfo.Pid != pid || streamInfo.Kind != "Video")
                    continue;
                if ((packet[header + 2] & 0xc0) != 0)
                {
                    scrambledVideoPids.Add(pid);
                    continue;
                }
                if (streamInfo.Sample.Count < MaxVideoSampleBytes)
                {
                    var remaining = MaxVideoSampleBytes - streamInfo.Sample.Count;
                    streamInfo.Sample.AddRange(payload[..Math.Min(payload.Length, remaining)].ToArray());
                    sampleCompleted |= streamInfo.Sample.Count >= MaxVideoSampleBytes;
                }
            }

            // Fast path: once PAT/PMT are known and every video sample is complete, later packets cannot
            // change the sampled metadata. Incomplete metadata keeps the deep scan up to MaxScanBytes.
            if (sampleCompleted && !earlyStopEvaluated && CanStopEarly(pmtPids, parsedPmtPids, streams.Values))
            {
                earlyStopEvaluated = true;
                if (streams.Values.Where(stream => stream.Kind == "Video").All(stream =>
                        ParseVideoMetadata(stream.StreamType, stream.Sample) is { FrameRateNumerator: not null }))
                {
                    stoppedEarly = true;
                    break;
                }
            }
        }

        var analyses = streams.Values
            .OrderBy(stream => stream.ProgramNumber)
            .ThenBy(stream => stream.Pid)
            .Select(stream => MakeAnalysis(stream))
            .ToArray();
        var warnings = analyses
            .Where(stream => stream.Kind == "Video"
                && (stream.Width is null || stream.FrameRateNumerator is null))
            .Select(stream => $"Videoeigenschaften für PID 0x{stream.Pid:X4} konnten in der Anfangsprobe nicht vollständig ermittelt werden.")
            .ToList();
        if (stoppedEarly)
            warnings.Add($"Standardprüfung nach {bytesScanned} Bytes beendet: PAT/PMT und vollständige Videoproben lagen vor; spätere Streambereiche wurden nicht gelesen.");
        else if (bytesScanned < input.Length)
            warnings.Add($"M2TS-Suche nach Videosequenzdaten auf {MaxScanBytes} Bytes begrenzt; spätere Metadaten können fehlen.");
        if (programs.Count == 0)
            warnings.Add("In der gelesenen Anfangsprobe wurde kein Programm aus einer PAT/PMT erkannt.");
        foreach (var pid in scrambledVideoPids.OrderBy(pid => pid))
            warnings.Add($"Video-PID 0x{pid:X4} enthält verschlüsselte Pakete; es wurde keine Entschlüsselung versucht.");

        return new M2tsFileAnalysis(
            fileName,
            input.Length,
            bytesScanned,
            bytesScanned == input.Length,
            analyses,
            warnings);
    }

    private static void ParsePat(byte[] section, HashSet<ushort> pmtPids)
    {
        if (section.Length < 12 || section[0] != 0x00 || (section[5] & 0x01) == 0)
            return;

        var end = section.Length - 4;
        for (var offset = 8; offset + 4 <= end; offset += 4)
        {
            var program = BinaryPrimitives.ReadUInt16BigEndian(section.AsSpan(offset, 2));
            if (program == 0)
                continue;
            pmtPids.Add((ushort)(((section[offset + 2] & 0x1f) << 8) | section[offset + 3]));
        }
    }

    private static bool ParsePmt(
        byte[] section,
        Dictionary<int, ushort> programs,
        Dictionary<(int Program, ushort Pid), ElementaryStream> streams)
    {
        if (section.Length < 16 || section[0] != 0x02 || (section[5] & 0x01) == 0)
            return false;

        var programNumber = BinaryPrimitives.ReadUInt16BigEndian(section.AsSpan(3, 2));
        var programInfoLength = ((section[10] & 0x0f) << 8) | section[11];
        var offset = 12 + programInfoLength;
        var end = section.Length - 4;
        if (offset > end)
            throw new InvalidDataException("Ungültiger Program-Deskriptorbereich in der M2TS-PMT.");

        programs[programNumber] = (ushort)(((section[8] & 0x1f) << 8) | section[9]);
        while (offset + 5 <= end)
        {
            var streamType = section[offset++];
            var pid = (ushort)(((section[offset] & 0x1f) << 8) | section[offset + 1]);
            offset += 2;
            var descriptorLength = ((section[offset] & 0x0f) << 8) | section[offset + 1];
            offset += 2;
            if (offset + descriptorLength > end)
                throw new InvalidDataException("Ungültiger Elementary-Stream-Deskriptorbereich in der M2TS-PMT.");

            var descriptors = section.AsSpan(offset, descriptorLength);
            var metadata = Describe(streamType, descriptors);
            var key = (programNumber, pid);
            if (streams.TryGetValue(key, out var existing))
                existing.Update(streamType, metadata.Kind, metadata.Codec, metadata.Languages);
            else
                streams.Add(key, new ElementaryStream(
                    programNumber, pid, streamType, metadata.Kind, metadata.Codec, metadata.Languages));
            offset += descriptorLength;
        }
        return true;
    }

    private static (string Kind, string Codec, IReadOnlyList<string> Languages) Describe(
        byte streamType, ReadOnlySpan<byte> descriptors)
    {
        var languages = new List<string>();
        string? descriptorCodec = null;
        var subtitleDescriptor = false;
        for (var offset = 0; offset + 2 <= descriptors.Length;)
        {
            var tag = descriptors[offset++];
            var length = descriptors[offset++];
            if (offset + length > descriptors.Length)
                throw new InvalidDataException("Ungültiger Deskriptor in der M2TS-PMT.");
            var value = descriptors.Slice(offset, length);
            if (tag == 0x0a)
            {
                for (var i = 0; i + 4 <= value.Length; i += 4)
                    AddLanguage(languages, value.Slice(i, 3));
            }
            else if (tag == 0x59)
            {
                subtitleDescriptor = true;
                descriptorCodec ??= "DVB Subtitles";
                for (var i = 0; i + 8 <= value.Length; i += 8)
                    AddLanguage(languages, value.Slice(i, 3));
            }
            else if (tag == 0x56)
            {
                descriptorCodec ??= "Teletext";
                for (var i = 0; i + 5 <= value.Length; i += 5)
                    AddLanguage(languages, value.Slice(i, 3));
            }
            else if (tag == 0x6a)
                descriptorCodec = "Dolby Digital";
            else if (tag == 0x7a)
                descriptorCodec = "Dolby Digital Plus";
            else if (tag == 0x7b)
                descriptorCodec = "DTS";
            else if (tag == 0x7c)
                descriptorCodec = "AAC";
            else if (tag == 0x05 && value.Length >= 4)
            {
                var registration = Encoding.ASCII.GetString(value[..4]);
                descriptorCodec = registration switch
                {
                    "AC-3" => "Dolby Digital",
                    "EAC3" => "Dolby Digital Plus",
                    "DTS1" or "DTS2" or "DTS3" => "DTS",
                    _ => descriptorCodec
                };
            }
            offset += length;
        }

        (string Kind, string Codec) known = streamType switch
        {
            0x02 => (Kind: "Video", Codec: "MPEG-2 Video"),
            0x1b => (Kind: "Video", Codec: "H.264/AVC"),
            0x24 => (Kind: "Video", Codec: "H.265/HEVC"),
            0xea => (Kind: "Video", Codec: "VC-1"),
            0x03 or 0x04 => (Kind: "Audio", Codec: "MPEG Audio"),
            0x0f or 0x11 => (Kind: "Audio", Codec: "AAC"),
            0x80 => (Kind: "Audio", Codec: "LPCM"),
            0x81 => (Kind: "Audio", Codec: "Dolby Digital"),
            0x82 => (Kind: "Audio", Codec: "DTS"),
            0x83 => (Kind: "Audio", Codec: "Dolby TrueHD"),
            0x84 => (Kind: "Audio", Codec: "Dolby Digital Plus"),
            0x85 => (Kind: "Audio", Codec: "DTS-HD High Resolution Audio"),
            0x86 => (Kind: "Audio", Codec: "DTS-HD Master Audio"),
            0xa1 => (Kind: "Audio", Codec: "Dolby Digital Plus"),
            0xa2 => (Kind: "Audio", Codec: "DTS-HD"),
            0x90 => (Kind: "Subtitle", Codec: "Presentation Graphics"),
            0x91 => (Kind: "Subtitle", Codec: "Interactive Graphics"),
            0x92 => (Kind: "Subtitle", Codec: "Text Subtitle"),
            _ => (Kind: "Unknown", Codec: $"Unknown (0x{streamType:X2})")
        };
        var kind = subtitleDescriptor ? "Subtitle" : known.Kind;
        var codec = known.Kind == "Unknown" ? descriptorCodec ?? known.Codec : known.Codec;
        if (descriptorCodec is not null && known.Kind == "Unknown")
            kind = subtitleDescriptor ? "Subtitle" : "Audio";
        return (kind, codec, languages);
    }

    private static void AddLanguage(List<string> languages, ReadOnlySpan<byte> value)
    {
        if (value.Length != 3)
            return;
        foreach (var character in value)
            if (character is < 0x20 or > 0x7e)
                return;
        var language = Encoding.ASCII.GetString(value);
        if (!languages.Contains(language, StringComparer.Ordinal))
            languages.Add(language);
    }

    private static M2tsStreamAnalysis MakeAnalysis(ElementaryStream stream)
    {
        var video = stream.Kind == "Video" ? ParseVideoMetadata(stream.StreamType, stream.Sample) : null;
        return new M2tsStreamAnalysis(
            stream.ProgramNumber,
            stream.Pid,
            stream.StreamType,
            stream.Kind,
            stream.Codec,
            stream.Languages,
            video?.Width,
            video?.Height,
            video?.FrameRateNumerator,
            video?.FrameRateDenominator,
            video?.Source);
    }

    private static VideoMetadata? ParseVideoMetadata(byte streamType, List<byte> sample)
    {
        var data = sample.ToArray();
        return streamType switch
        {
            0x02 => ParseMpeg2Video(data),
            0x1b => ParseAvcVideo(data),
            0x24 => ParseHevcVideo(data),
            _ => null
        };
    }

    private static VideoMetadata? ParseMpeg2Video(byte[] data)
    {
        for (var i = 0; i + 8 <= data.Length; i++)
        {
            if (data[i] != 0 || data[i + 1] != 0 || data[i + 2] != 1 || data[i + 3] != 0xb3)
                continue;
            var width = (data[i + 4] << 4) | (data[i + 5] >> 4);
            var height = ((data[i + 5] & 0x0f) << 8) | data[i + 6];
            var frameRate = data[i + 7] & 0x0f;
            var rate = frameRate switch
            {
                1 => (24000u, 1001u),
                2 => (24u, 1u),
                3 => (25u, 1u),
                4 => (30000u, 1001u),
                5 => (30u, 1u),
                6 => (50u, 1u),
                7 => (60000u, 1001u),
                8 => (60u, 1u),
                _ => (0u, 0u)
            };
            return new VideoMetadata(width, height,
                rate.Item1 == 0 ? null : rate.Item1,
                rate.Item2 == 0 ? null : rate.Item2,
                "MPEG-2 sequence header");
        }
        return null;
    }

    private static VideoMetadata? ParseAvcVideo(byte[] data)
    {
        try
        {
            for (var start = FindStartCode(data, 0); start >= 0; start = FindStartCode(data, start + 3))
            {
                var prefixLength = data[start + 2] == 1 ? 3 : 4;
                var nalStart = start + prefixLength;
                if (nalStart >= data.Length || (data[nalStart] & 0x1f) != 7)
                    continue;
                var next = FindStartCode(data, nalStart + 1);
                var nalEnd = next < 0 ? data.Length : next;
                return ParseAvcSps(data.AsSpan(nalStart + 1, nalEnd - nalStart - 1));
            }
        }
        catch (InvalidDataException)
        {
            return null;
        }
        return null;
    }

    private static VideoMetadata ParseAvcSps(ReadOnlySpan<byte> nal)
    {
        var bits = new BitReader(RemoveEmulationPrevention(nal));
        var profile = bits.ReadBits(8);
        bits.SkipBits(8);
        bits.SkipBits(8);
        bits.ReadUnsignedExpGolomb();
        var chromaFormat = 1u;
        var separateColourPlane = false;
        if (profile is 100 or 110 or 122 or 244 or 44 or 83 or 86 or 118 or 128 or 138 or 139 or 134 or 135)
        {
            chromaFormat = bits.ReadUnsignedExpGolomb();
            if (chromaFormat > 3)
                throw new InvalidDataException("Ungültiges H.264-Chromaformat.");
            if (chromaFormat == 3)
                separateColourPlane = bits.ReadBit();
            bits.ReadUnsignedExpGolomb();
            bits.ReadUnsignedExpGolomb();
            bits.SkipBits(1);
            if (bits.ReadBit())
            {
                var count = chromaFormat == 3 ? 12 : 8;
                for (var i = 0; i < count; i++)
                    if (bits.ReadBit())
                        SkipScalingList(bits, i < 6 ? 16 : 64);
            }
        }

        bits.ReadUnsignedExpGolomb();
        var pictureOrderCountType = bits.ReadUnsignedExpGolomb();
        if (pictureOrderCountType == 0)
            bits.ReadUnsignedExpGolomb();
        else if (pictureOrderCountType == 1)
        {
            bits.SkipBits(1);
            bits.ReadSignedExpGolomb();
            bits.ReadSignedExpGolomb();
            var cycle = bits.ReadUnsignedExpGolomb();
            if (cycle > 256)
                throw new InvalidDataException("Ungültiger H.264-POC-Zyklus.");
            for (var i = 0; i < cycle; i++)
                bits.ReadSignedExpGolomb();
        }
        bits.ReadUnsignedExpGolomb();
        bits.SkipBits(1);
        var widthInMbs = bits.ReadUnsignedExpGolomb() + 1;
        var heightInMapUnits = bits.ReadUnsignedExpGolomb() + 1;
        var frameMbsOnly = bits.ReadBit();
        if (!frameMbsOnly)
            bits.SkipBits(1);
        bits.SkipBits(1);
        var cropLeft = 0u;
        var cropRight = 0u;
        var cropTop = 0u;
        var cropBottom = 0u;
        if (bits.ReadBit())
        {
            cropLeft = bits.ReadUnsignedExpGolomb();
            cropRight = bits.ReadUnsignedExpGolomb();
            cropTop = bits.ReadUnsignedExpGolomb();
            cropBottom = bits.ReadUnsignedExpGolomb();
        }

        var subWidth = separateColourPlane || chromaFormat == 0 ? 1u : chromaFormat == 3 ? 1u : 2u;
        var subHeight = separateColourPlane || chromaFormat != 1 ? 1u : 2u;
        var cropUnitY = subHeight * (frameMbsOnly ? 1u : 2u);
        var width = checked((int)(widthInMbs * 16 - subWidth * (cropLeft + cropRight)));
        var height = checked((int)(heightInMapUnits * 16 * (frameMbsOnly ? 1u : 2u)
            - cropUnitY * (cropTop + cropBottom)));
        ulong? rateNumerator = null;
        ulong? rateDenominator = null;
        if (bits.ReadBit())
        {
            var aspect = bits.ReadBit();
            if (aspect)
            {
                var aspectIdc = bits.ReadBits(8);
                if (aspectIdc == 255)
                    bits.SkipBits(32);
            }
            if (bits.ReadBit())
                bits.SkipBits(1);
            if (bits.ReadBit())
            {
                bits.SkipBits(3);
                bits.SkipBits(1);
                if (bits.ReadBit())
                    bits.SkipBits(24);
            }
            if (bits.ReadBit())
            {
                bits.ReadUnsignedExpGolomb();
                bits.ReadUnsignedExpGolomb();
            }
            if (bits.ReadBit())
            {
                var units = bits.ReadBits(32);
                var scale = bits.ReadBits(32);
                var fixedFrameRate = bits.ReadBit();
                if (fixedFrameRate && units > 0 && scale > 0)
                {
                    var divisor = GreatestCommonDivisor(scale, 2UL * units);
                    rateNumerator = scale / divisor;
                    rateDenominator = 2UL * units / divisor;
                }
            }
        }

        return new VideoMetadata(width, height, rateNumerator, rateDenominator, "H.264 SPS");
    }

    private static VideoMetadata? ParseHevcVideo(byte[] data)
    {
        try
        {
            for (var start = FindStartCode(data, 0); start >= 0; start = FindStartCode(data, start + 3))
            {
                var prefixLength = data[start + 2] == 1 ? 3 : 4;
                var nalStart = start + prefixLength;
                if (nalStart + 2 >= data.Length || ((data[nalStart] >> 1) & 0x3f) != 33)
                    continue;
                var next = FindStartCode(data, nalStart + 2);
                var nalEnd = next < 0 ? data.Length : next;
                return ParseHevcSps(data.AsSpan(nalStart + 2, nalEnd - nalStart - 2));
            }
        }
        catch (InvalidDataException)
        {
            return null;
        }
        return null;
    }

    private static VideoMetadata ParseHevcSps(ReadOnlySpan<byte> nal)
    {
        var bits = new BitReader(RemoveEmulationPrevention(nal));
        bits.SkipBits(4);
        var subLayers = bits.ReadBits(3);
        bits.SkipBits(1);
        SkipHevcProfileTierLevel(bits, subLayers);
        bits.ReadUnsignedExpGolomb();
        var chromaFormat = bits.ReadUnsignedExpGolomb();
        var separateColourPlane = chromaFormat == 3 && bits.ReadBit();
        var width = bits.ReadUnsignedExpGolomb();
        var height = bits.ReadUnsignedExpGolomb();
        if (bits.ReadBit())
        {
            var left = bits.ReadUnsignedExpGolomb();
            var right = bits.ReadUnsignedExpGolomb();
            var top = bits.ReadUnsignedExpGolomb();
            var bottom = bits.ReadUnsignedExpGolomb();
            var subWidth = !separateColourPlane && chromaFormat is 1 or 2 ? 2u : 1u;
            var subHeight = !separateColourPlane && chromaFormat == 1 ? 2u : 1u;
            width -= subWidth * (left + right);
            height -= subHeight * (top + bottom);
        }
        return new VideoMetadata(checked((int)width), checked((int)height), null, null, "H.265 SPS");
    }

    private static void SkipHevcProfileTierLevel(BitReader bits, uint subLayers)
    {
        bits.SkipBits(96);
        var profilePresent = new bool[checked((int)subLayers)];
        var levelPresent = new bool[checked((int)subLayers)];
        for (var i = 0; i < (int)subLayers; i++)
        {
            profilePresent[i] = bits.ReadBit();
            levelPresent[i] = bits.ReadBit();
        }
        if (subLayers > 0)
            for (var i = (int)subLayers; i < 8; i++)
                bits.SkipBits(2);
        for (var i = 0; i < (int)subLayers; i++)
        {
            if (profilePresent[i])
                bits.SkipBits(88);
            if (levelPresent[i])
                bits.SkipBits(8);
        }
    }

    private static byte[] RemoveEmulationPrevention(ReadOnlySpan<byte> data)
    {
        var result = new List<byte>(data.Length);
        var zeros = 0;
        foreach (var value in data)
        {
            if (zeros >= 2 && value == 0x03)
            {
                zeros = 0;
                continue;
            }
            result.Add(value);
            zeros = value == 0 ? zeros + 1 : 0;
        }
        return result.ToArray();
    }

    private static void SkipScalingList(BitReader bits, int size)
    {
        var lastScale = 8;
        var nextScale = 8;
        for (var i = 0; i < size; i++)
        {
            if (nextScale != 0)
                nextScale = (lastScale + bits.ReadSignedExpGolomb() + 256) % 256;
            lastScale = nextScale == 0 ? lastScale : nextScale;
        }
    }

    private static int FindStartCode(byte[] data, int start)
    {
        for (var i = start; i + 3 <= data.Length; i++)
            if (data[i] == 0 && data[i + 1] == 0
                && (data[i + 2] == 1 || i + 4 <= data.Length && data[i + 2] == 0 && data[i + 3] == 1))
                return i;
        return -1;
    }

    private static ulong GreatestCommonDivisor(ulong left, ulong right)
    {
        while (right != 0)
        {
            var remainder = left % right;
            left = right;
            right = remainder;
        }
        return left;
    }

    private sealed class PsiSectionAssembler
    {
        private readonly List<byte> buffer = [];

        public void Push(ReadOnlySpan<byte> payload, bool unitStart, Action<byte[]> onSection)
        {
            if (unitStart)
            {
                if (payload.IsEmpty)
                    throw new InvalidDataException("M2TS-Paket mit fehlendem PSI-pointer_field.");
                var pointer = payload[0];
                payload = payload[1..];
                if (pointer > payload.Length)
                    throw new InvalidDataException("Ungültiger PSI-pointer_field in M2TS.");
                if (buffer.Count > 0 && pointer > 0)
                    Consume(payload[..pointer], onSection);
                buffer.Clear();
                Consume(payload[pointer..], onSection);
            }
            else if (buffer.Count > 0)
                Consume(payload, onSection);
        }

        private void Consume(ReadOnlySpan<byte> bytes, Action<byte[]> onSection)
        {
            buffer.AddRange(bytes.ToArray());
            while (buffer.Count >= 3)
            {
                if (buffer[0] == 0xff)
                {
                    buffer.Clear();
                    return;
                }
                var sectionLength = ((buffer[1] & 0x0f) << 8) | buffer[2];
                var totalLength = sectionLength + 3;
                if (totalLength < 7)
                    throw new InvalidDataException("Ungültige PSI-Abschnittslänge in M2TS.");
                if (buffer.Count < totalLength)
                    return;
                onSection(buffer.Take(totalLength).ToArray());
                buffer.RemoveRange(0, totalLength);
            }
        }
    }

    private sealed class ElementaryStream(
        int programNumber, ushort pid, byte streamType, string kind, string codec, IReadOnlyList<string> languages)
    {
        public int ProgramNumber { get; } = programNumber;
        public ushort Pid { get; } = pid;
        public byte StreamType { get; private set; } = streamType;
        public string Kind { get; private set; } = kind;
        public string Codec { get; private set; } = codec;
        public IReadOnlyList<string> Languages { get; private set; } = languages;
        public List<byte> Sample { get; } = [];

        public void Update(byte updatedStreamType, string updatedKind, string updatedCodec, IReadOnlyList<string> updatedLanguages)
        {
            if (StreamType != updatedStreamType || Kind != updatedKind || Codec != updatedCodec)
                Sample.Clear();
            StreamType = updatedStreamType;
            Kind = updatedKind;
            Codec = updatedCodec;
            Languages = updatedLanguages;
        }
    }

    private sealed record VideoMetadata(
        int Width, int Height, ulong? FrameRateNumerator, ulong? FrameRateDenominator, string Source);

    private sealed class BitReader(byte[] data)
    {
        private int bitPosition;

        public bool ReadBit() => ReadBits(1) != 0;

        public uint ReadBits(int count)
        {
            if (count < 0 || count > 32 || bitPosition + count > data.Length * 8)
                throw new InvalidDataException("Unvollständige Videosequenzdaten.");
            uint result = 0;
            for (var i = 0; i < count; i++)
            {
                result = (result << 1) | (uint)((data[bitPosition / 8] >> (7 - bitPosition % 8)) & 1);
                bitPosition++;
            }
            return result;
        }

        public void SkipBits(int count)
        {
            while (count > 0)
            {
                var next = Math.Min(count, 32);
                ReadBits(next);
                count -= next;
            }
        }

        public uint ReadUnsignedExpGolomb()
        {
            var leadingZeros = 0;
            while (!ReadBit())
            {
                if (++leadingZeros > 31)
                    throw new InvalidDataException("Ungültiger Exp-Golomb-Wert in Videosequenzdaten.");
            }
            return leadingZeros == 0 ? 0 : ((1u << leadingZeros) - 1) + ReadBits(leadingZeros);
        }

        public int ReadSignedExpGolomb()
        {
            var code = ReadUnsignedExpGolomb();
            if (code > int.MaxValue)
                throw new InvalidDataException("Ungültiger vorzeichenbehafteter Exp-Golomb-Wert.");
            return code % 2 == 0 ? -(int)(code / 2) : (int)((code + 1) / 2);
        }
    }
}

public sealed record M2tsFileAnalysis(
    string FileName,
    long FileLengthBytes,
    long BytesScanned,
    bool ScanComplete,
    IReadOnlyList<M2tsStreamAnalysis> Streams,
    IReadOnlyList<string> Warnings);

public sealed record M2tsStreamAnalysis(
    int ProgramNumber,
    ushort Pid,
    byte StreamType,
    string Kind,
    string Codec,
    IReadOnlyList<string> Languages,
    int? Width,
    int? Height,
    ulong? FrameRateNumerator,
    ulong? FrameRateDenominator,
    string? VideoMetadataSource)
{
    public double? FrameRateFramesPerSecond =>
        FrameRateNumerator is ulong numerator && FrameRateDenominator is ulong denominator && denominator != 0
            ? (double)numerator / denominator
            : null;
}
