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
    var hashData = new byte[2 * 1024 * 1024 + 17];
    new Random(42).NextBytes(hashData);
    var hashProgress = new ProgressRecorder();
    using (var input = new SlowMemoryStream(hashData))
    {
        var hash = IsoSourceAnalyzer.Hash(input, "Testlauf", hashProgress);
        Assert(hash == Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(hashData)),
            "Fortschrittsmessung verändert den SHA-256-Wert nicht");
    }
    Assert(hashProgress.Updates.First().CompletedBytes == 0
        && hashProgress.Updates.Last().CompletedBytes == hashData.Length
        && hashProgress.Updates.All(update => update.TotalBytes == hashData.Length)
        && hashProgress.Updates.Any(update => update.CompletedBytes > 0 && update.CompletedBytes < hashData.Length)
        && hashProgress.Updates.Zip(hashProgress.Updates.Skip(1))
            .All(pair => pair.First.CompletedBytes <= pair.Second.CompletedBytes),
        "SHA-256-Fortschritt beginnt bei null, steigt und endet bei der Dateigröße");
    var emptyProgress = new ProgressRecorder();
    using (var empty = new MemoryStream())
        IsoSourceAnalyzer.Hash(empty, "Leer", emptyProgress);
    Assert(emptyProgress.Updates.Last().CompletedBytes == 0 && emptyProgress.Updates.Last().TotalBytes == 0,
        "Leerer Stream meldet null Bytes ohne Division durch null");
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
    var streamProgress = new ProgressRecorder();
    var streamReport = new IsoAnalysisReport("synthetic.iso", "");
    streamReport.PlaylistAnalyses.Add(valid);
    streamReport.PlaylistAnalyses.Add(valid);
    IsoSourceAnalyzer.AnalyzeReferencedStreams(
        Directory.EnumerateFiles(Path.Combine(bdmv, "STREAM")),
        path => new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read),
        streamReport, streamReport.FilesRead, streamProgress);
    Assert(streamProgress.Updates.Count == 3
        && streamProgress.Updates.Select(update => update.Description).Distinct().Count() == 3
        && streamReport.M2tsFileAnalyses.Count == 3,
        "M2TS-Fortschritt meldet jede eindeutige Datei nur einmal");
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
    var fakeMuxer = Path.Combine(root, "mkvmerge.exe");
    File.WriteAllText(fakeMuxer, "not executed");
    var remuxer = new MkvMergeRemuxer();
    var alreadyExists = Path.Combine(root, "existing.mkv");
    File.WriteAllText(alreadyExists, "preserve");
    Throws<IOException>(() => remuxer.RemuxAsync(complete, valid, [], [], alreadyExists, fakeMuxer).GetAwaiter().GetResult());
    Assert(File.ReadAllText(alreadyExists) == "preserve", "Remux überschreibt keine vorhandene Zieldatei");
    Throws<IOException>(() => remuxer.RemuxAsync(complete, valid, [], [], Path.Combine(bdmv, "output.mkv"), fakeMuxer).GetAwaiter().GetResult());
    Assert(!File.Exists(Path.Combine(bdmv, "output.mkv")), "Remux schreibt nicht in die Verzeichnisquelle");
    var missingTrack = valid.Clips[0].AudioStreams[0];
    Throws<NotSupportedException>(() => remuxer.RemuxAsync(complete, valid, [missingTrack], [],
        Path.Combine(Path.GetTempPath(), $"er-mkv-output-{Guid.NewGuid():N}.mkv"), fakeMuxer).GetAwaiter().GetResult());
    Assert(MkvMergeRemuxer.RequiredStagingBytes(complete, valid) == 2L * M2tsStreamParserTests.BuildM2ts().Length,
        "Speicherbedarf umfasst jede primäre Clipdatei genau einmal");

    var settingsPath = Path.Combine(root, "settings", "settings.json");
    new UserSettings { MkvMergePath = @"D:\Tools\mkvmerge.exe" }.Save(settingsPath);
    Assert(UserSettings.Load(settingsPath).MkvMergePath == @"D:\Tools\mkvmerge.exe" && !File.Exists(settingsPath + ".tmp"),
        "mkvmerge-Pfad wird gespeichert und wieder geladen");
    File.WriteAllText(settingsPath, "{ kaputt");
    Assert(UserSettings.Load(settingsPath).MkvMergePath is null, "Beschädigte Einstellungen blockieren den Start nicht");
    Assert(MkvMergeLocator.CandidatePaths(fakeMuxer)[0] == Path.GetFullPath(fakeMuxer),
        "Konfigurierter mkvmerge-Pfad hat Vorrang");
    Throws<FileNotFoundException>(() => MkvMergeLocator.VerifyAsync(Path.Combine(root, "missing.exe")).GetAwaiter().GetResult());
    if (OperatingSystem.IsWindows())
        Throws<InvalidDataException>(() => MkvMergeLocator.VerifyAsync(
            Path.Combine(Environment.SystemDirectory, "where.exe")).GetAwaiter().GetResult());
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
    var invalidProgress = new ProgressRecorder();
    var invalid = isoAnalyzer.Analyze(iso, invalidProgress);
    Assert(!invalid.Success && invalid.Error is not null && invalid.Error.Contains("UDF"),
        "Ungültige ISO mit nachvollziehbarem Fehler ablehnen");
    Assert(invalidProgress.Updates.Any(update => update.Description == "ISO-Dateisystem prüfen")
        && invalidProgress.Updates.Last().Description == "Analysebericht schreiben",
        "Auch bei ungültiger ISO werden Prüfung und Fehlerbericht angezeigt");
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

sealed class ProgressRecorder : IProgress<IsoAnalysisProgress>
{
    public List<IsoAnalysisProgress> Updates { get; } = [];
    public void Report(IsoAnalysisProgress value) => Updates.Add(value);
}

sealed class SlowMemoryStream(byte[] data) : MemoryStream(data)
{
    public override int Read(byte[] buffer, int offset, int count)
    {
        Thread.Sleep(260);
        return base.Read(buffer, offset, count);
    }
}
