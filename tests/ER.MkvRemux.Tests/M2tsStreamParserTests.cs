using ER.MkvRemux.Infrastructure;

internal static class M2tsStreamParserTests
{
    public static void Run()
    {
        var fixture = BuildM2ts();
        var analysis = new M2tsStreamParser().Parse(new MemoryStream(fixture, writable: false), "00001.m2ts");
        Check(analysis.ScanComplete && analysis.BytesScanned == fixture.Length, "M2TS vollständig einlesen");
        Check(analysis.Streams.Count == 3, "PAT/PMT-Streams ermitteln");

        var video = analysis.Streams.Single(stream => stream.Kind == "Video");
        Check(video.Pid == 0x1011 && video.Codec == "MPEG-2 Video"
            && video.Width == 1920 && video.Height == 1080
            && video.FrameRateNumerator == 30000 && video.FrameRateDenominator == 1001,
            "Video-PID, Codec, Auflösung und Framerate aus dem Sequenzheader lesen");
        var audio = analysis.Streams.Single(stream => stream.Kind == "Audio");
        Check(audio.Pid == 0x1100 && audio.Codec == "Dolby Digital"
            && audio.Languages.SequenceEqual(new[] { "eng" }),
            "Audio-PID, Codec und Sprache aus der PMT lesen");
        var subtitle = analysis.Streams.Single(stream => stream.Kind == "Subtitle");
        Check(subtitle.Pid == 0x1200 && subtitle.Codec == "Presentation Graphics"
            && subtitle.Languages.SequenceEqual(new[] { "deu" }),
            "Untertitel-PID, Codec und Sprache aus der PMT lesen");

        var avc = new M2tsStreamParser().Parse(
            new MemoryStream(BuildM2ts(0x1b, BuildAvcSps()), writable: false), "avc.m2ts");
        var avcVideo = avc.Streams.Single(stream => stream.Kind == "Video");
        Check(avcVideo.Width == 1920 && avcVideo.Height == 1080
            && avcVideo.FrameRateNumerator == 24000 && avcVideo.FrameRateDenominator == 1001,
            $"H.264-SPS-Auflösung und VUI-Framerate lesen (tatsächlich {avcVideo.Width}x{avcVideo.Height}, "
                + $"{avcVideo.FrameRateNumerator}/{avcVideo.FrameRateDenominator})");

        var hevc = new M2tsStreamParser().Parse(
            new MemoryStream(BuildM2ts(0x24, BuildHevcSps()), writable: false), "hevc.m2ts");
        var hevcVideo = hevc.Streams.Single(stream => stream.Kind == "Video");
        Check(hevcVideo.Width == 1920 && hevcVideo.Height == 1080
            && hevcVideo.FrameRateNumerator is null,
            "H.265-SPS-Auflösung lesen und fehlende Framerate ausdrücklich leer lassen");

        var complete = WithVideoFiller(BuildM2ts(0x1b, BuildAvcSps()));
        var fast = new M2tsStreamParser().Parse(new MemoryStream(complete, writable: false), "fast.m2ts");
        Check(!fast.ScanComplete && fast.BytesScanned < complete.Length - 1024 * 1024
            && fast.Warnings.Any(warning => warning.StartsWith("Standardprüfung", StringComparison.Ordinal))
            && fast.Streams.Single(stream => stream.Kind == "Video").FrameRateNumerator == 24000
            && fast.Streams.Count == 3,
            "Standardpfad beendet den Scan nach vollständiger Videoprobe mit vollständigen Metadaten");
        var unresolved = WithVideoFiller(BuildM2ts(0x24, BuildHevcSps()));
        var deep = new M2tsStreamParser().Parse(new MemoryStream(unresolved, writable: false), "deep.m2ts");
        Check(deep.ScanComplete && deep.BytesScanned == unresolved.Length
            && !deep.Warnings.Any(warning => warning.StartsWith("Standardprüfung", StringComparison.Ordinal)),
            "Unvollständige Videometadaten erzwingen weiterhin den tiefen Scan");

        var badSync = fixture.ToArray();
        badSync[4] = 0;
        Throws<InvalidDataException>(() =>
            new M2tsStreamParser().Parse(new MemoryStream(badSync), "bad-sync.m2ts"));
        Throws<InvalidDataException>(() =>
            new M2tsStreamParser().Parse(new MemoryStream(fixture[..^1]), "truncated.m2ts"));
    }

    internal static byte[] BuildM2ts() => BuildM2ts(0x02, new byte[]
    {
        0x00, 0x00, 0x01, 0xb3, 0x78, 0x04, 0x38, 0x34
    });

    private static byte[] BuildM2ts(byte videoType, byte[] videoSequence)
    {
        var pat = new byte[]
        {
            0x00, 0xb0, 0x0d, 0x00, 0x01, 0xc1, 0x00, 0x00,
            0x00, 0x01, 0xe1, 0x00, 0x00, 0x00, 0x00, 0x00
        };
        var pmt = new List<byte>
        {
            0x02, 0xb0, 0x00, 0x00, 0x01, 0xc1, 0x00, 0x00,
            0xe1, 0x11, 0xf0, 0x00
        };
        AddStream(pmt, videoType, 0x1011, []);
        AddStream(pmt, 0x81, 0x1100, new byte[] { 0x0a, 0x04, (byte)'e', (byte)'n', (byte)'g', 0x00 });
        AddStream(pmt, 0x90, 0x1200, new byte[] { 0x59, 0x08, (byte)'d', (byte)'e', (byte)'u', 0x10, 0, 1, 0, 2 });
        pmt.AddRange(new byte[4]);
        var pmtLength = pmt.Count - 3;
        pmt[1] = (byte)(0xb0 | (pmtLength >> 8));
        pmt[2] = (byte)pmtLength;

        var videoPes = new byte[] { 0x00, 0x00, 0x01, 0xe0, 0, 0, 0x80, 0, 0 }
            .Concat(videoSequence).ToArray();
        return Packet(0x0000, true, pat)
            .Concat(Packet(0x0100, true, pmt.ToArray()))
            .Concat(Packet(0x1011, true, videoPes))
            .Concat(Packet(0x0100, true, pmt.ToArray()))
            .Concat(Packet(0x1100, true, new byte[] { 0, 0, 1, 0xbd }))
            .Concat(Packet(0x1200, true, new byte[] { 0, 0, 1, 0xbd }))
            .ToArray();
    }

    private static byte[] BuildAvcSps()
    {
        var bits = new TestBitWriter();
        bits.WriteBits(66, 8);
        bits.WriteBits(0, 8);
        bits.WriteBits(30, 8);
        bits.WriteUnsignedExpGolomb(0);
        bits.WriteUnsignedExpGolomb(0);
        bits.WriteUnsignedExpGolomb(0);
        bits.WriteUnsignedExpGolomb(0);
        bits.WriteUnsignedExpGolomb(1);
        bits.WriteBit(false);
        bits.WriteUnsignedExpGolomb(119);
        bits.WriteUnsignedExpGolomb(67);
        bits.WriteBit(true);
        bits.WriteBit(true);
        bits.WriteBit(true);
        bits.WriteUnsignedExpGolomb(0);
        bits.WriteUnsignedExpGolomb(0);
        bits.WriteUnsignedExpGolomb(0);
        bits.WriteUnsignedExpGolomb(4);
        bits.WriteBit(true);
        bits.WriteBit(false);
        bits.WriteBit(false);
        bits.WriteBit(false);
        bits.WriteBit(false);
        bits.WriteBit(true);
        bits.WriteBits(1001, 32);
        bits.WriteBits(48000, 32);
        bits.WriteBit(true);
        bits.WriteBit(true);
        var nal = EscapeEmulationPrevention(bits.ToArray());
        return new byte[] { 0, 0, 0, 1, 0x67 }.Concat(nal).ToArray();
    }

    private static byte[] BuildHevcSps()
    {
        var bits = new TestBitWriter();
        bits.WriteBits(0, 4);
        bits.WriteBits(0, 3);
        bits.WriteBit(true);
        bits.WriteBits(0, 96);
        bits.WriteUnsignedExpGolomb(0);
        bits.WriteUnsignedExpGolomb(1);
        bits.WriteUnsignedExpGolomb(1920);
        bits.WriteUnsignedExpGolomb(1080);
        bits.WriteBit(false);
        var nal = EscapeEmulationPrevention(bits.ToArray());
        return new byte[] { 0, 0, 0, 1, 0x42, 0x01 }.Concat(nal).ToArray();
    }

    private static byte[] EscapeEmulationPrevention(byte[] bytes)
    {
        var escaped = new List<byte>();
        var zeros = 0;
        foreach (var value in bytes)
        {
            if (zeros >= 2 && value <= 3)
            {
                escaped.Add(3);
                zeros = 0;
            }
            escaped.Add(value);
            zeros = value == 0 ? zeros + 1 : 0;
        }
        return escaped.ToArray();
    }

    private static byte[] WithVideoFiller(byte[] prefix)
    {
        var filler = Packet(0x1011, false, Enumerable.Repeat((byte)0xaa, 184).ToArray());
        var packets = 3 * 1024 * 1024 / 184;
        var result = new byte[prefix.Length + packets * filler.Length];
        prefix.CopyTo(result, 0);
        for (var index = 0; index < packets; index++)
            filler.CopyTo(result, prefix.Length + index * filler.Length);
        return result;
    }

    private static void AddStream(List<byte> pmt, byte streamType, ushort pid, byte[] descriptors)
    {
        pmt.Add(streamType);
        pmt.Add((byte)(0xe0 | (pid >> 8)));
        pmt.Add((byte)pid);
        pmt.Add((byte)(0xf0 | (descriptors.Length >> 8)));
        pmt.Add((byte)descriptors.Length);
        pmt.AddRange(descriptors);
    }

    private static byte[] Packet(ushort pid, bool payloadUnitStart, byte[] payload)
    {
        if (payload.Length > 184)
            throw new InvalidOperationException("Test payload exceeds one TS packet.");
        var packet = new byte[192];
        packet[4] = 0x47;
        packet[5] = (byte)(((pid >> 8) & 0x1f) | (payloadUnitStart ? 0x40 : 0));
        packet[6] = (byte)pid;
        packet[7] = 0x10;
        if (pid == 0 || pid == 0x0100)
        {
            packet[8] = 0;
            payload.CopyTo(packet, 9);
            Array.Fill(packet, (byte)0xff, 9 + payload.Length, 192 - 9 - payload.Length);
        }
        else
        {
            payload.CopyTo(packet, 8);
            Array.Fill(packet, (byte)0xff, 8 + payload.Length, 192 - 8 - payload.Length);
        }
        return packet;
    }

    private static void Check(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException($"Fehlgeschlagen: {description}");
    }

    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"Erwartete Ausnahme: {typeof(T).Name}");
    }

    private sealed class TestBitWriter
    {
        private readonly List<bool> bits = [];

        public void WriteBit(bool value) => bits.Add(value);

        public void WriteBits(uint value, int count)
        {
            for (var index = count - 1; index >= 0; index--)
                WriteBit(((value >> index) & 1) != 0);
        }

        public void WriteUnsignedExpGolomb(uint value)
        {
            var code = value + 1;
            var width = 0;
            for (var shifted = code; shifted > 0; shifted >>= 1)
                width++;
            for (var i = 1; i < width; i++)
                WriteBit(false);
            WriteBits(code, width);
        }

        public byte[] ToArray()
        {
            bits.Add(true);
            while (bits.Count % 8 != 0)
                bits.Add(false);
            var bytes = new byte[bits.Count / 8];
            for (var i = 0; i < bits.Count; i++)
                if (bits[i])
                    bytes[i / 8] |= (byte)(1 << (7 - i % 8));
            return bytes;
        }
    }
}
