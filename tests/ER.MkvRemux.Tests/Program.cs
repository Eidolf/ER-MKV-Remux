using ER.MkvRemux.Domain;
using ER.MkvRemux.Infrastructure;

var root = Path.Combine(Path.GetTempPath(), $"er-mkv-remux-test-{Guid.NewGuid():N}");
Directory.CreateDirectory(root);
try
{
    var bdmv = Path.Combine(root, "bdmv");
    Directory.CreateDirectory(bdmv);
    File.WriteAllText(Path.Combine(bdmv, "INDEX.BDMV"), "");
    File.WriteAllText(Path.Combine(bdmv, "MovieObject.bdmv"), "");
    foreach (var name in new[] { "PLAYLIST", "STREAM", "CLIPINF" })
        Directory.CreateDirectory(Path.Combine(bdmv, name));

    File.WriteAllText(Path.Combine(bdmv, "PLAYLIST", "00002.mpls"), "");
    File.WriteAllText(Path.Combine(bdmv, "PLAYLIST", "00001.MPLS"), "");
    File.WriteAllText(Path.Combine(bdmv, "PLAYLIST", "ignored.txt"), "");
    File.WriteAllText(Path.Combine(bdmv, "STREAM", "00001.m2ts"), "");
    File.WriteAllText(Path.Combine(bdmv, "CLIPINF", "00001.clpi"), "");
    var analyzer = new DirectorySourceAnalyzer();

    var direct = analyzer.Analyze(new DiscSource(SourceKind.BdmvDirectory, bdmv));
    Assert(direct.BdmvPath == bdmv && direct.PlaylistCount == 2 && direct.StreamCount == 1 && direct.ClipInfoCount == 1,
        "BDMV-Verzeichnis und Dateiendungen erkennen");
    Assert(direct.PlaylistFiles.SequenceEqual(new[] { "00001.MPLS", "00002.mpls" }),
        "Playlist-Kandidaten gefiltert und sortiert ausgeben");
    var mounted = analyzer.Analyze(new DiscSource(SourceKind.MountedDrive, root));
    Assert(mounted.BdmvPath == direct.BdmvPath && mounted.PlaylistFiles.SequenceEqual(direct.PlaylistFiles)
        && mounted.StreamCount == direct.StreamCount && mounted.ClipInfoCount == direct.ClipInfoCount,
        "Gemountetes Laufwerk erkennen");
    var discRoot = analyzer.Analyze(new DiscSource(SourceKind.BdmvDirectory, root));
    Assert(discRoot.BdmvPath == direct.BdmvPath && discRoot.PlaylistFiles.SequenceEqual(direct.PlaylistFiles),
        "Disc-Wurzel erkennen");
    Throws<DirectoryNotFoundException>(() => analyzer.Analyze(new DiscSource(SourceKind.MountedDrive, Path.Combine(root, "missing"))));
    Throws<FileNotFoundException>(() => analyzer.Analyze(new DiscSource(SourceKind.Iso, Path.Combine(root, "missing.iso"))));
    var iso = Path.Combine(root, "disc.iso");
    File.WriteAllText(iso, "");
    Throws<NotSupportedException>(() => analyzer.Analyze(new DiscSource(SourceKind.Iso, iso)));
    Throws<ArgumentOutOfRangeException>(() => analyzer.Analyze(new DiscSource((SourceKind)99, root)));

    File.Delete(Path.Combine(bdmv, "PLAYLIST", "00001.MPLS"));
    File.Delete(Path.Combine(bdmv, "PLAYLIST", "00002.mpls"));
    Assert(analyzer.Analyze(new DiscSource(SourceKind.BdmvDirectory, root)).PlaylistCount == 0,
        "Leeres Playlist-Verzeichnis erkennen");

    File.Delete(Path.Combine(bdmv, "INDEX.BDMV"));
    Throws<InvalidDataException>(() => analyzer.Analyze(new DiscSource(SourceKind.BdmvDirectory, root)));
    if (!OperatingSystem.IsWindows())
    {
        File.WriteAllText(Path.Combine(bdmv, "INDEX.BDMV"), "");
        File.WriteAllText(Path.Combine(bdmv, "index.bdmv"), "");
        Throws<InvalidDataException>(() => analyzer.Analyze(new DiscSource(SourceKind.BdmvDirectory, root)));
    }

    Console.WriteLine("Alle Strukturanalyse-Tests bestanden.");
}
finally
{
    Directory.Delete(root, recursive: true);
}

static void Assert(bool condition, string description)
{
    if (!condition)
        throw new InvalidOperationException($"Fehlgeschlagen: {description}");
}

static void Throws<T>(Action action) where T : Exception
{
    try
    {
        action();
    }
    catch (T)
    {
        return;
    }

    throw new InvalidOperationException($"Erwartete Ausnahme: {typeof(T).Name}");
}
