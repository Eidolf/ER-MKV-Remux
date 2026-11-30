using System.Buffers.Binary;
using System.Text;

namespace ER.MkvRemux.Infrastructure;

public sealed class MplsParser
{
    private const int MaxPlaylistBytes = 16 * 1024 * 1024;

    public MplsPlaylistAnalysis Parse(Stream input, string fileName)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        if (!input.CanRead || !input.CanSeek)
            throw new NotSupportedException("MPLS benötigt einen lesbaren, positionierbaren Stream.");
        if (input.Length > MaxPlaylistBytes)
            throw new InvalidDataException("MPLS ist größer als 16 MiB.");

        input.Position = 0;
        var bytes = new byte[checked((int)input.Length)];
        input.ReadExactly(bytes);
        var header = new Cursor(bytes);
        if (header.Text(4) != "MPLS")
            throw new InvalidDataException("Ungültige MPLS-Signatur.");
        var version = header.Text(4);
        if (version is not ("0100" or "0200" or "0240" or "0300"))
            throw new NotSupportedException($"Nicht unterstützte MPLS-Version: {version}.");
        var playlistOffset = header.UInt32();
        var markOffset = header.UInt32();
        var extensionOffset = header.UInt32();
        if (extensionOffset != 0)
            throw new NotSupportedException("MPLS-Erweiterungen werden noch nicht ausgewertet.");
        header.Skip(20);
        var appInfo = header.Section32();
        appInfo.Skip(1);
        var playbackType = appInfo.Byte();
        var count = appInfo.UInt16();
        ushort? playbackCount = playbackType is 2 or 3 ? count : null;
        if (playlistOffset < header.Position || markOffset <= playlistOffset)
            throw new InvalidDataException("Ungültige MPLS-Abschnittspositionen.");

        var playlistHeader = new Cursor(bytes, playlistOffset);
        var playlist = playlistHeader.Section32();
        if (playlistHeader.Position > markOffset)
            throw new InvalidDataException("MPLS-Abschnitte überschneiden sich.");
        playlist.Skip(2);
        var itemCount = playlist.UInt16();
        var subPathCount = playlist.UInt16();
        if (subPathCount != 0)
            throw new NotSupportedException("MPLS-SubPaths werden noch nicht ausgewertet.");
        var items = new List<MplsPlayItem>(itemCount);
        long duration = 0;
        for (var index = 0; index < itemCount; index++)
        {
            var item = ParsePlayItem(playlist.Section16(), index, duration);
            items.Add(item);
            duration += item.Duration45kHz;
        }

        var marks = new Cursor(bytes, markOffset).Section32();
        var markCount = marks.Remaining == 0 ? 0 : marks.UInt16();
        var chapters = new List<MplsChapter>();
        for (var index = 0; index < markCount; index++)
        {
            marks.Skip(1);
            var kind = marks.Byte();
            var itemIndex = marks.UInt16();
            var timestamp = marks.UInt32();
            var pid = marks.UInt16();
            var markDuration = marks.UInt32();
            if (kind != 1)
                continue;
            if (itemIndex >= items.Count)
                throw new InvalidDataException("Kapitel verweist auf ein nicht vorhandenes PlayItem.");
            var item = items[itemIndex];
            if (timestamp < item.InTime45kHz || timestamp > item.OutTime45kHz)
                throw new InvalidDataException("Kapitel liegt außerhalb seines PlayItems.");
            var position = item.Start45kHz + timestamp - item.InTime45kHz;
            chapters.Add(new MplsChapter(itemIndex, timestamp, position, pid, markDuration));
        }

        return new MplsPlaylistAnalysis(fileName, version, playbackType, playbackCount, duration, items, chapters);
    }

    private static MplsPlayItem ParsePlayItem(Cursor item, int index, long start)
    {
        var clipId = ClipId(item);
        var codec = ClipCodec(item);
        var flags = item.UInt16();
        var stcId = item.Byte();
        var inTime = item.UInt32();
        var outTime = item.UInt32();
        if (outTime < inTime)
            throw new InvalidDataException("MPLS-OUT-Zeit liegt vor der IN-Zeit.");
        item.Skip(8);
        item.Skip(1);
        var stillMode = item.Byte();
        var stillValue = item.UInt16();
        ushort? stillSeconds = stillMode == 1 ? stillValue : null;
        var angles = new List<MplsClipReference>();
        if ((flags & 0x10) != 0)
        {
            var angleCount = item.Byte();
            item.Skip(1);
            if (angleCount == 0)
                throw new InvalidDataException("MPLS enthält eine ungültige Winkelanzahl.");
            for (var i = 1; i < angleCount; i++)
                angles.Add(new MplsClipReference(ClipId(item), ClipCodec(item), item.Byte()));
        }

        var table = item.Section16();
        table.Skip(2);
        var videoCount = table.Byte();
        var audioCount = table.Byte();
        var subtitleCount = table.Byte();
        var interactiveCount = table.Byte();
        var secondaryAudioCount = table.Byte();
        var secondaryVideoCount = table.Byte();
        var pipSubtitleCount = table.Byte();
        var dvCount = table.Byte();
        table.Skip(4);
        for (var i = 0; i < videoCount; i++)
            SkipStream(table);
        var audio = new List<MplsStream>();
        for (var i = 0; i < audioCount; i++)
            audio.Add(ReadStream(table, "PrimaryAudio", audio: true));
        var subtitles = new List<MplsStream>();
        for (var i = 0; i < subtitleCount; i++)
            subtitles.Add(ReadStream(table, "PrimarySubtitle", audio: false));
        for (var i = 0; i < pipSubtitleCount; i++)
            subtitles.Add(ReadStream(table, "PictureInPictureSubtitle", audio: false));
        for (var i = 0; i < interactiveCount; i++)
            SkipStream(table);
        for (var i = 0; i < secondaryAudioCount; i++)
        {
            audio.Add(ReadStream(table, "SecondaryAudio", audio: true));
            SkipReferences(table);
        }
        for (var i = 0; i < secondaryVideoCount; i++)
        {
            SkipStream(table);
            SkipReferences(table);
            SkipReferences(table);
        }
        for (var i = 0; i < dvCount; i++)
            SkipStream(table);

        return new MplsPlayItem(index, clipId, codec, stcId, (byte)(flags & 0x0f), inTime, outTime,
            start, stillMode, stillSeconds, angles, audio, subtitles);
    }

    private static MplsStream ReadStream(Cursor table, string role, bool audio)
    {
        var entry = table.Section8();
        var referenceType = entry.Byte();
        if (referenceType != 1)
            throw new NotSupportedException($"MPLS-Streamreferenztyp {referenceType} wird noch nicht ausgewertet.");
        var pid = entry.UInt16();
        var attributes = table.Section8();
        var coding = attributes.Byte();
        byte? format = null;
        byte? rate = null;
        byte? characterCode = null;
        string codec;
        if (audio)
        {
            codec = coding switch
            {
                0x03 => "MPEG-1 Audio",
                0x04 => "MPEG-2 Audio",
                0x80 => "LPCM",
                0x81 => "Dolby Digital",
                0x82 => "DTS",
                0x83 => "Dolby TrueHD",
                0x84 => "Dolby Digital Plus",
                0x85 => "DTS-HD High Resolution Audio",
                0x86 => "DTS-HD Master Audio",
                0xa1 => "Dolby Digital Plus",
                0xa2 => "DTS-HD",
                _ => throw new NotSupportedException($"Nicht unterstützter MPLS-Audiocodec: 0x{coding:X2}.")
            };
            var audioFormat = attributes.Byte();
            format = (byte)(audioFormat >> 4);
            rate = (byte)(audioFormat & 0x0f);
        }
        else
        {
            codec = coding switch
            {
                0x90 => "Presentation Graphics",
                0x92 => "Text Subtitle",
                _ => throw new NotSupportedException($"Nicht unterstützter MPLS-Untertitelcodec: 0x{coding:X2}.")
            };
            if (coding == 0x92)
                characterCode = attributes.Byte();
        }
        var language = attributes.Text(3);
        return new MplsStream(role, referenceType, pid, coding, codec, language, format, rate, characterCode);
    }

    private static void SkipStream(Cursor table)
    {
        table.Section8().Byte();
        table.Section8().Byte();
    }

    private static void SkipReferences(Cursor table)
    {
        var count = table.Byte();
        table.Skip(1);
        table.Skip(count + count % 2);
    }

    private static string ClipId(Cursor item)
    {
        var id = item.Text(5);
        if (id.Any(c => c is < '0' or > '9'))
            throw new InvalidDataException("Ungültige MPLS-Clip-ID.");
        return id;
    }

    private static string ClipCodec(Cursor item)
    {
        var codec = item.Text(4);
        if (codec is not ("M2TS" or "FMTS"))
            throw new NotSupportedException($"Nicht unterstützter MPLS-Cliptyp: {codec}.");
        return codec;
    }

    private sealed class Cursor
    {
        private readonly byte[] data;
        private readonly int end;
        public int Position { get; private set; }
        public int Remaining => end - Position;

        public Cursor(byte[] data) : this(data, 0, data.Length) { }
        public Cursor(byte[] data, uint start) : this(data, CheckedOffset(data, start), data.Length) { }
        private Cursor(byte[] data, int start, int end)
        {
            this.data = data;
            Position = start;
            this.end = end;
        }

        private static int CheckedOffset(byte[] data, uint offset)
        {
            if (offset > data.Length)
                throw new InvalidDataException("MPLS-Abschnitt liegt außerhalb der Datei.");
            return (int)offset;
        }

        private ReadOnlySpan<byte> Take(int length)
        {
            if (length < 0 || length > end - Position)
                throw new InvalidDataException("MPLS-Abschnitt ist unvollständig.");
            var span = data.AsSpan(Position, length);
            Position += length;
            return span;
        }

        public byte Byte() => Take(1)[0];
        public ushort UInt16() => BinaryPrimitives.ReadUInt16BigEndian(Take(2));
        public uint UInt32() => BinaryPrimitives.ReadUInt32BigEndian(Take(4));
        public void Skip(int length) => Take(length);
        public string Text(int length)
        {
            var span = Take(length);
            foreach (var b in span)
                if (b is < 0x20 or > 0x7e)
                    throw new InvalidDataException("Ungültiger ASCII-Wert in MPLS.");
            return Encoding.ASCII.GetString(span);
        }
        public Cursor Section8() => Section(Byte());
        public Cursor Section16() => Section(UInt16());
        public Cursor Section32()
        {
            var length = UInt32();
            if (length > int.MaxValue)
                throw new InvalidDataException("MPLS-Abschnitt ist zu groß.");
            return Section((int)length);
        }
        private Cursor Section(int length)
        {
            var start = Position;
            Take(length);
            return new Cursor(data, start, Position);
        }
    }
}

public sealed record MplsPlaylistAnalysis(
    string FileName, string Version, byte PlaybackType, ushort? PlaybackCount, long Duration45kHz,
    IReadOnlyList<MplsPlayItem> Clips, IReadOnlyList<MplsChapter> Chapters)
{
    public double DurationSeconds => Duration45kHz / 45000d;
    public string DurationBasis => "Summe der PlayItem-OUT- minus IN-Zeiten; Stillstände und wiederholte oder zufällige Wiedergabe sind nicht eingerechnet.";
    public IReadOnlyList<M2tsClipReferenceAnalysis> M2tsReferences { get; init; } = [];
}

public sealed record MplsPlayItem(
    int Index, string ClipId, string ClipCodec, byte StcId, byte ConnectionCondition,
    uint InTime45kHz, uint OutTime45kHz, long Start45kHz, byte StillMode, ushort? StillSeconds,
    IReadOnlyList<MplsClipReference> AlternateAngles, IReadOnlyList<MplsStream> AudioStreams,
    IReadOnlyList<MplsStream> SubtitleStreams)
{
    public long Duration45kHz => (long)OutTime45kHz - InTime45kHz;
    public double DurationSeconds => Duration45kHz / 45000d;
}

public sealed record MplsClipReference(string ClipId, string ClipCodec, byte StcId);

public sealed record MplsStream(
    string Role, byte ReferenceType, ushort Pid, byte CodingType, string Codec, string Language,
    byte? AudioFormatCode, byte? SampleRateCode, byte? CharacterCode)
{
    public string? AudioFormat => AudioFormatCode switch
    {
        null => null,
        1 => "Mono",
        3 => "Stereo",
        6 => "Mehrkanal",
        12 => "Stereo und Mehrkanal",
        _ => $"Unbekannt (0x{AudioFormatCode:X})"
    };

    public string? SampleRate => SampleRateCode switch
    {
        null => null,
        1 => "48 kHz",
        4 => "96 kHz",
        5 => "192 kHz",
        12 => "48 und 192 kHz",
        14 => "48 und 96 kHz",
        _ => $"Unbekannt (0x{SampleRateCode:X})"
    };
}

public sealed record MplsChapter(
    int PlayItemIndex, uint Timestamp45kHz, long Position45kHz, ushort EntryPid, uint Duration45kHz)
{
    public double PositionSeconds => Position45kHz / 45000d;
}
