using System.Buffers.Binary;
using System.Text;
using ER.MkvRemux.Infrastructure;

internal static class MplsParserTests
{
    public static void Run()
    {
        var fixture = BuildPlaylist();
        var original = fixture.ToArray();
        var parser = new MplsParser();
        var result = parser.Parse(new MemoryStream(fixture, writable: false), "sample.mpls");
        Check(fixture.SequenceEqual(original), "MPLS bleibt unverändert");
        Check(result.Duration45kHz == 225000 && result.Clips.Count == 2, "Laufzeit und Clipkette");
        Check(result.Clips[0].ClipId == "00001" && result.Clips[1].ClipId == "00002"
            && result.Clips[1].Start45kHz == 90000, "Clipreihenfolge und PlayItem-Position");
        Check(result.Clips[0].AlternateAngles.Single().ClipId == "00003", "Alternativen Winkel erkennen");
        var audio = result.Clips[0].AudioStreams;
        Check(audio.Count == 2 && audio[0].Pid == 0x1100 && audio[0].Codec == "Dolby Digital"
            && audio[0].Language == "eng" && audio[0].AudioFormat == "Stereo"
            && audio[1].Role == "SecondaryAudio" && audio[1].Language == "fra", "Audiospuren je PlayItem");
        var subtitles = result.Clips[0].SubtitleStreams;
        Check(subtitles.Count == 2 && subtitles[0].Pid == 0x1200
            && subtitles[1].Role == "PictureInPictureSubtitle" && subtitles[1].CharacterCode == 1
            && subtitles[1].Language == "deu", "Untertitelspuren je PlayItem");
        Check(result.Chapters.Count == 2 && result.Chapters[0].Position45kHz == 0
            && result.Chapters[1].Position45kHz == 135000 && result.Chapters[1].PlayItemIndex == 1,
            "Kapitelpositionen über PlayItem-Grenzen; Link-Marken auslassen");

        var invalidSignature = fixture.ToArray();
        invalidSignature[0] = 0;
        Throws<InvalidDataException>(() => parser.Parse(new MemoryStream(invalidSignature), "invalid.mpls"));
        Throws<InvalidDataException>(() => parser.Parse(new MemoryStream(fixture[..^1]), "truncated.mpls"));
        var badChapter = fixture.ToArray();
        var markOffset = (int)BinaryPrimitives.ReadUInt32BigEndian(badChapter.AsSpan(12, 4));
        BinaryPrimitives.WriteUInt16BigEndian(badChapter.AsSpan(markOffset + 8, 2), 99);
        Throws<InvalidDataException>(() => parser.Parse(new MemoryStream(badChapter), "bad-chapter.mpls"));
        var emptyMarks = fixture[..(markOffset + 4)];
        BinaryPrimitives.WriteUInt32BigEndian(emptyMarks.AsSpan(markOffset, 4), 0);
        Check(parser.Parse(new MemoryStream(emptyMarks), "no-marks.mpls").Chapters.Count == 0,
            "Leerer Kapitelabschnitt");
        var streamOffset = fixture.AsSpan().IndexOf(new byte[] { 3, 1, 0x11, 0, 5, 0x81 });
        Check(streamOffset >= 0, "Audio-Testdaten gefunden");
        var unknownReference = fixture.ToArray();
        unknownReference[streamOffset + 1] = 2;
        Throws<NotSupportedException>(() => parser.Parse(new MemoryStream(unknownReference), "reference.mpls"));
        var unknownCodec = fixture.ToArray();
        unknownCodec[streamOffset + 5] = 0xff;
        Throws<NotSupportedException>(() => parser.Parse(new MemoryStream(unknownCodec), "codec.mpls"));
        var badVideo = fixture.ToArray();
        var videoOffset = fixture.AsSpan().IndexOf(new byte[] { 3, 1, 0x10, 0x11, 2, 0x1b });
        Check(videoOffset >= 0, "Video-Testdaten gefunden");
        badVideo[videoOffset] = 0;
        Throws<InvalidDataException>(() => parser.Parse(new MemoryStream(badVideo), "video.mpls"));
        var subPath = fixture.ToArray();
        var listOffset = (int)BinaryPrimitives.ReadUInt32BigEndian(subPath.AsSpan(8, 4));
        BinaryPrimitives.WriteUInt16BigEndian(subPath.AsSpan(listOffset + 8, 2), 1);
        Throws<NotSupportedException>(() => parser.Parse(new MemoryStream(subPath), "subpath.mpls"));
        var extension = fixture.ToArray();
        BinaryPrimitives.WriteUInt32BigEndian(extension.AsSpan(16, 4), 1);
        Throws<NotSupportedException>(() => parser.Parse(new MemoryStream(extension), "extension.mpls"));
    }

    internal static byte[] BuildPlaylist()
    {
        var app = new List<byte> { 0, 1, 0, 0 };
        app.AddRange(new byte[10]);
        var playlist = new List<byte>();
        U16(playlist, 0);
        U16(playlist, 2);
        U16(playlist, 0);
        Section16(playlist, Item("00001", 90000, 180000, withStreams: true));
        Section16(playlist, Item("00002", 45000, 180000, withStreams: false));

        var marks = new List<byte>();
        U16(marks, 3);
        Mark(marks, 1, 0, 90000);
        Mark(marks, 2, 0, 135000);
        Mark(marks, 1, 1, 90000);

        var bytes = new List<byte>();
        Ascii(bytes, "MPLS0200");
        U32(bytes, (uint)(40 + 4 + app.Count));
        U32(bytes, (uint)(40 + 4 + app.Count + 4 + playlist.Count));
        U32(bytes, 0);
        bytes.AddRange(new byte[20]);
        Section32(bytes, app);
        Section32(bytes, playlist);
        Section32(bytes, marks);
        return bytes.ToArray();
    }

    private static List<byte> Item(string id, uint start, uint end, bool withStreams)
    {
        var item = new List<byte>();
        Ascii(item, id);
        Ascii(item, "M2TS");
        U16(item, withStreams ? (ushort)0x11 : (ushort)1);
        item.Add(0);
        U32(item, start);
        U32(item, end);
        item.AddRange(new byte[12]);
        if (withStreams)
        {
            item.Add(2);
            item.Add(0);
            Ascii(item, "00003M2TS");
            item.Add(1);
        }

        var table = new List<byte> { 0, 0 };
        table.AddRange(withStreams ? new byte[] { 1, 1, 1, 0, 1, 0, 1, 0 } : new byte[8]);
        table.AddRange(new byte[4]);
        if (withStreams)
        {
            Stream(table, 0x1011, new byte[] { 0x1b, 0x61 });
            Stream(table, 0x1100, new byte[] { 0x81, 0x31, (byte)'e', (byte)'n', (byte)'g' });
            Stream(table, 0x1200, new byte[] { 0x90, (byte)'e', (byte)'n', (byte)'g' });
            Stream(table, 0x1201, new byte[] { 0x92, 1, (byte)'d', (byte)'e', (byte)'u' });
            Stream(table, 0x1a00, new byte[] { 0xa1, 0x31, (byte)'f', (byte)'r', (byte)'a' });
            table.AddRange(new byte[] { 1, 0, 0, 0 });
        }
        Section16(item, table);
        return item;
    }

    private static void Stream(List<byte> destination, ushort pid, byte[] attributes)
    {
        destination.Add(3);
        destination.Add(1);
        U16(destination, pid);
        destination.Add((byte)attributes.Length);
        destination.AddRange(attributes);
    }

    private static void Mark(List<byte> destination, byte type, ushort item, uint timestamp)
    {
        destination.Add(0);
        destination.Add(type);
        U16(destination, item);
        U32(destination, timestamp);
        U16(destination, 0xffff);
        U32(destination, 0);
    }

    private static void Ascii(List<byte> destination, string value) => destination.AddRange(Encoding.ASCII.GetBytes(value));
    private static void U16(List<byte> destination, ushort value)
    {
        destination.Add((byte)(value >> 8));
        destination.Add((byte)value);
    }
    private static void U32(List<byte> destination, uint value)
    {
        destination.Add((byte)(value >> 24));
        destination.Add((byte)(value >> 16));
        destination.Add((byte)(value >> 8));
        destination.Add((byte)value);
    }
    private static void Section16(List<byte> destination, List<byte> value)
    {
        U16(destination, checked((ushort)value.Count));
        destination.AddRange(value);
    }
    private static void Section32(List<byte> destination, List<byte> value)
    {
        U32(destination, checked((uint)value.Count));
        destination.AddRange(value);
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
}
