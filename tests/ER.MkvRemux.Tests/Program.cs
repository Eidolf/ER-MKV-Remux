using ER.MkvRemux.Domain;
using ER.MkvRemux.Infrastructure;
using System.Text.Json;

var root = Path.Combine(Path.GetTempPath(), $"er-mkv-remux-test-{Guid.NewGuid():N}");
Directory.CreateDirectory(root);
try
{
    MplsParserTests.Run();
    M2tsStreamParserTests.Run();
    PlaylistCandidateAnalyzerTests.Run();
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

    var playlistPath = Path.Combine(bdmv, "PLAYLIST", "00001.MPLS");
    File.WriteAllBytes(playlistPath, MplsParserTests.BuildPlaylist());
    foreach (var clip in new[] { "00001", "00002", "00003" })
        File.WriteAllBytes(Path.Combine(bdmv, "STREAM", clip + ".m2ts"), M2tsStreamParserTests.BuildM2ts());
    var beforeFiles = Directory.GetFiles(bdmv, "*", SearchOption.AllDirectories)
        .ToDictionary(path => path, path => (
            Hash: Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path))),
            LastWrite: File.GetLastWriteTimeUtc(path), Attributes: File.GetAttributes(path)));
    var content = new DirectoryContentAnalyzer().Analyze(bdmv);
    Assert(!content.Success && content.PlaylistErrors.Count == 1 && content.PlaylistCandidateAssessments.Count == 2,
        "Verzeichnisanalyse zeigt gültige und fehlerhafte Playlists");
    var valid = content.PlaylistAnalyses.Single();
    Assert(valid.Clips.Count == 2 && valid.Chapters.Count == 2 && valid.M2tsReferences.Count == 3
        && content.M2tsFileAnalyses.Count == 3 && content.M2tsErrors.Count == 0,
        "Verzeichnisanalyse verknüpft MPLS und primäre sowie alternative M2TS-Clips");
    Assert(content.PlaylistCandidateAssessments.Single(x => x.PlaylistFileName == "00001.MPLS").AudioVariantCount == 2
        && content.PlaylistCandidateAssessments.Single(x => x.PlaylistFileName == "00001.MPLS").SubtitleVariantCount == 2
        && content.M2tsFileAnalyses.All(x => x.Streams.Any(s => s.Width == 1920 && s.Height == 1080)),
        "Verzeichnisanalyse bewertet Video und MPLS-Spuren");
    Assert(content.FilesCreated.Length == 0
        && Directory.GetFiles(bdmv, "*", SearchOption.AllDirectories).Length == beforeFiles.Count
        && beforeFiles.All(entry =>
            Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(entry.Key))) == entry.Value.Hash
            && File.GetLastWriteTimeUtc(entry.Key) == entry.Value.LastWrite
            && File.GetAttributes(entry.Key) == entry.Value.Attributes),
        "Verzeichnisanalyse verändert keine Quelldateien und erzeugt keine Dateien");
    File.Delete(Path.Combine(bdmv, "PLAYLIST", "00002.mpls"));
    var complete = new DirectoryContentAnalyzer().Analyze(root);
    Assert(complete.Success && complete.PlaylistCandidateAssessments.Count == 1,
        "Vollständige Verzeichnisanalyse über Disc-Wurzel");
    File.Delete(Path.Combine(bdmv, "STREAM", "00003.m2ts"));
    var incomplete = new DirectoryContentAnalyzer().Analyze(root);
    Assert(!incomplete.Success && incomplete.M2tsErrors.Count == 1
        && incomplete.PlaylistCandidateAssessments.Single().Recommendation == "Possible",
        "Fehlender Alternativwinkel wird als Fehler und unvollständige Bewertung sichtbar");

    Throws<DirectoryNotFoundException>(() => analyzer.Analyze(new DiscSource(SourceKind.MountedDrive, Path.Combine(root, "missing"))));
    Throws<FileNotFoundException>(() => analyzer.Analyze(new DiscSource(SourceKind.Iso, Path.Combine(root, "missing.iso"))));
    var iso = Path.Combine(root, "disc.iso");
    File.WriteAllText(iso, "");
    Throws<NotSupportedException>(() => analyzer.Analyze(new DiscSource(SourceKind.Iso, iso)));
    var before = File.GetLastWriteTimeUtc(iso);
    var attributes = File.GetAttributes(iso);
    var isoAnalyzer = new IsoSourceAnalyzer();
    var invalid = isoAnalyzer.Analyze(iso);
    Assert(!invalid.Success && invalid.Error is not null && invalid.Error.Contains("UDF"),
        "Ungültige ISO mit nachvollziehbarem Fehler ablehnen");
    Assert(invalid.SourceUnchanged is null && invalid.FilesRead.SequenceEqual(new[] { iso })
        && File.GetLastWriteTimeUtc(iso) == before && File.GetAttributes(iso) == attributes,
        "Ungültige Quelle nur lesend öffnen und unverifizierte Änderung nicht behaupten");
    Assert(File.Exists(invalid.ReportPath) && invalid.FilesCreated.SequenceEqual(new[] { invalid.ReportPath }),
        "Fehlerbericht im Arbeitsverzeichnis erzeugen");
    using (var json = JsonDocument.Parse(File.ReadAllText(invalid.ReportPath)))
        Assert(!json.RootElement.GetProperty("Success").GetBoolean()
            && json.RootElement.GetProperty("Error").GetString()!.Contains("UDF"),
            "Fehlerbericht enthält den Analysefehler");
    var again = isoAnalyzer.Analyze(iso);
    Assert(again.ReportPath != invalid.ReportPath && File.Exists(invalid.ReportPath),
        "Vorhandene Berichte nicht überschreiben");
    var missing = isoAnalyzer.Analyze(Path.Combine(root, "missing.iso"));
    Assert(!missing.Success && missing.Error is not null && missing.FilesRead.Count == 0,
        "Fehlende ISO im Bericht protokollieren");
    var missingParent = Path.Combine(root, "missing-parent");
    Throws<DirectoryNotFoundException>(() => isoAnalyzer.Analyze(Path.Combine(missingParent, "missing.iso")));
    Assert(!Directory.Exists(missingParent), "Fehlendes Quellverzeichnis nicht anlegen");
    Throws<ArgumentOutOfRangeException>(() => analyzer.Analyze(new DiscSource((SourceKind)99, root)));

    File.Delete(Path.Combine(bdmv, "PLAYLIST", "00001.MPLS"));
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
