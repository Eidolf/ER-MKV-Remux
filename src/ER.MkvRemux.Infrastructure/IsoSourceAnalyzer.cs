using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using DiscUtils.Udf;

namespace ER.MkvRemux.Infrastructure;

public sealed class IsoSourceAnalyzer
{
    public IsoAnalysisReport Analyze(
        string sourcePath, IProgress<IsoAnalysisProgress>? progress = null, bool verifyFullHash = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        var source = Path.GetFullPath(sourcePath);
        var parent = Path.GetDirectoryName(source)
            ?? throw new ArgumentException("Das ISO-Verzeichnis konnte nicht bestimmt werden.");
        if (!Directory.Exists(parent))
            throw new DirectoryNotFoundException("Das ISO-Verzeichnis existiert nicht oder ist nicht zugänglich.");
        var work = Path.Combine(parent, "ER-MKV-Remux-Work");
        if (string.Equals(source, work, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Quelle und Arbeitsverzeichnis dürfen nicht identisch sein.");

        Directory.CreateDirectory(work);
        if ((File.GetAttributes(work) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Das Arbeitsverzeichnis darf kein Verweis sein.");

        var reportPath = Path.Combine(work, $"analyse-{Guid.NewGuid():N}.json");
        using var output = new FileStream(reportPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        var report = new IsoAnalysisReport(source, reportPath)
        {
            IntegrityCheck = verifyFullHash ? IsoAnalysisReport.FullHashIntegrityCheck : IsoAnalysisReport.MetadataIntegrityCheck
        };
        try
        {
            if (!string.Equals(Path.GetExtension(source), ".iso", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Die Quelldatei muss die Endung .iso haben.");

            using var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read);
            report.FilesRead.Add(source);
            var before = new FileInfo(source);
            before.Refresh();
            report.SizeBytes = before.Length;
            report.LastWriteTimeBeforeUtc = before.LastWriteTimeUtc;
            report.AttributesBefore = before.Attributes.ToString();

            progress?.Report(new IsoAnalysisProgress("ISO-Dateisystem prüfen"));
            if (!UdfReader.Detect(input))
                throw new InvalidDataException("Kein unterstütztes UDF-Dateisystem in der ISO erkannt.");
            input.Position = 0;
            if (verifyFullHash)
                report.Sha256Before = Hash(input, "SHA-256 vor der Analyse (1/2)", progress);
            input.Position = 0;
            progress?.Report(new IsoAnalysisProgress("Blu-ray-Struktur prüfen"));
            using (var udf = new UdfReader(input))
            {
                report.FileSystem = "UDF";
                var bdmv = FindEntry(udf, report, "", "BDMV", true);
                report.BdmvPath = bdmv;
                FindEntry(udf, report, bdmv, "index.bdmv", false);
                FindEntry(udf, report, bdmv, "MovieObject.bdmv", false);
                var playlist = FindEntry(udf, report, bdmv, "PLAYLIST", true);
                var stream = FindEntry(udf, report, bdmv, "STREAM", true);
                var clipInfo = FindEntry(udf, report, bdmv, "CLIPINF", true);
                report.DirectoriesInspected.Add(playlist);
                var playlistPaths = udf.GetFiles(playlist)
                    .Where(path => Name(path).EndsWith(".mpls", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(Name, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(Name, StringComparer.Ordinal)
                    .ToArray();
                report.PlaylistCandidates = playlistPaths.Select(Name).ToArray();
                var parser = new MplsParser();
                for (var index = 0; index < playlistPaths.Length; index++)
                {
                    var path = playlistPaths[index];
                    progress?.Report(new IsoAnalysisProgress($"Playlist {index + 1}/{playlistPaths.Length}: {Name(path)}"));
                    try
                    {
                        using var mpls = udf.OpenFile(path, FileMode.Open, FileAccess.Read);
                        report.FilesReadInsideIso.Add(path);
                        report.PlaylistAnalyses.Add(parser.Parse(mpls, Name(path)));
                    }
                    catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
                    {
                        report.PlaylistErrors.Add(new MplsAnalysisError(Name(path), ex.ToString()));
                    }
                }
                report.DirectoriesInspected.Add(stream);
                report.StreamCount = CountFiles(udf, stream, ".m2ts");
                AnalyzeReferencedStreams(
                    udf.GetFiles(stream),
                    path => udf.OpenFile(path, FileMode.Open, FileAccess.Read),
                    report, report.FilesReadInsideIso, progress);
                progress?.Report(new IsoAnalysisProgress("Playlist-Empfehlungen bewerten"));
                report.PlaylistCandidateAssessments.AddRange(
                    new PlaylistCandidateAnalyzer().Analyze(report));
                report.DirectoriesInspected.Add(clipInfo);
                report.ClipInfoCount = CountFiles(udf, clipInfo, ".clpi");
                report.BluRayStructureRecognized = true;
            }

            if (verifyFullHash)
            {
                input.Position = 0;
                report.Sha256After = Hash(input, "SHA-256 nach der Analyse (2/2)", progress);
            }
            var after = new FileInfo(source);
            after.Refresh();
            report.LastWriteTimeAfterUtc = after.LastWriteTimeUtc;
            report.AttributesAfter = after.Attributes.ToString();
            report.SourceUnchanged = before.Length == after.Length
                && report.LastWriteTimeBeforeUtc == report.LastWriteTimeAfterUtc
                && report.AttributesBefore == report.AttributesAfter
                && report.Sha256Before == report.Sha256After;
            if (report.SourceUnchanged != true)
                throw new IOException("Die ISO oder ihre Metadaten haben sich während der Analyse verändert.");
            if (report.PlaylistErrors.Count > 0 || report.M2tsErrors.Count > 0)
                report.Error = $"{report.PlaylistErrors.Count} MPLS- und {report.M2tsErrors.Count} M2TS-Analysefehler.";
            else
                report.Success = true;
        }
        catch (Exception ex)
        {
            report.Error = ex.ToString();
        }

        progress?.Report(new IsoAnalysisProgress("Analysebericht schreiben"));
        JsonSerializer.Serialize(output, report, new JsonSerializerOptions { WriteIndented = true });
        output.Flush();
        return report;
    }

    private static string FindEntry(UdfReader udf, IsoAnalysisReport report, string parent, string name, bool directory)
    {
        var inspected = parent.Length == 0 ? "\\" : parent;
        if (!report.DirectoriesInspected.Contains(inspected))
            report.DirectoriesInspected.Add(inspected);
        var entries = directory ? udf.GetDirectories(parent) : udf.GetFiles(parent);
        var matches = entries.Where(path => string.Equals(Name(path), name, StringComparison.OrdinalIgnoreCase))
            .Take(2).ToArray();
        return matches.Length switch
        {
            1 => matches[0],
            0 => throw new InvalidDataException($"Blu-ray-Struktur unvollständig: {name} fehlt."),
            _ => throw new InvalidDataException($"Blu-ray-Struktur mehrdeutig: {name} kommt mehrfach vor.")
        };
    }

    private static string Name(string path) => path[(path.LastIndexOfAny(new[] { '\\', '/' }) + 1)..];

    private static int CountFiles(UdfReader udf, string directory, string extension) =>
        udf.GetFiles(directory).Count(path => Name(path).EndsWith(extension, StringComparison.OrdinalIgnoreCase));

    internal static void AnalyzeReferencedStreams(
        IEnumerable<string> streamFiles, Func<string, Stream> openRead,
        IsoAnalysisReport report, List<string> filesRead, IProgress<IsoAnalysisProgress>? progress = null)
    {
        var files = streamFiles.ToArray();
        var parser = new M2tsStreamParser();
        var analyses = new Dictionary<string, M2tsFileAnalysis>(StringComparer.OrdinalIgnoreCase);
        var attempted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var playlistCount = report.PlaylistAnalyses.Count;
        for (var playlistIndex = 0; playlistIndex < playlistCount; playlistIndex++)
        {
            var playlist = report.PlaylistAnalyses[playlistIndex];
            var references = new List<M2tsClipReferenceAnalysis>();
            foreach (var item in playlist.Clips)
            {
                AddReference(item.Index, item.ClipId, item.ClipCodec, false, item.StcId);
                foreach (var angle in item.AlternateAngles)
                    AddReference(item.Index, angle.ClipId, angle.ClipCodec, true, angle.StcId);
            }
            report.PlaylistAnalyses[playlistIndex] = playlist with { M2tsReferences = references };

            void AddReference(int itemIndex, string clipId, string codec, bool alternate, byte stcId)
            {
                var fileName = $"{clipId}.{codec}";
                if (!string.Equals(codec, "M2TS", StringComparison.OrdinalIgnoreCase))
                {
                    references.Add(new M2tsClipReferenceAnalysis(
                        itemIndex, clipId, codec, alternate, stcId, null));
                    report.M2tsErrors.Add(new M2tsAnalysisError(
                        playlist.FileName, itemIndex, fileName, "Nur M2TS-Clipreferenzen werden ausgewertet."));
                    return;
                }

                var matches = files
                    .Where(path => string.Equals(Name(path), fileName, StringComparison.OrdinalIgnoreCase))
                    .Take(2)
                    .ToArray();
                if (matches.Length != 1)
                {
                    references.Add(new M2tsClipReferenceAnalysis(
                        itemIndex, clipId, codec, alternate, stcId, null));
                    var reason = matches.Length == 0 ? "M2TS-Datei fehlt im STREAM-Verzeichnis."
                        : "M2TS-Dateireferenz ist im STREAM-Verzeichnis mehrdeutig.";
                    report.M2tsErrors.Add(new M2tsAnalysisError(playlist.FileName, itemIndex, fileName, reason));
                    return;
                }

                var streamPath = matches[0];
                references.Add(new M2tsClipReferenceAnalysis(
                    itemIndex, clipId, codec, alternate, stcId, streamPath));
                if (!attempted.Add(streamPath))
                    return;

                progress?.Report(new IsoAnalysisProgress($"M2TS-Datei untersuchen: {Name(streamPath)} ({attempted.Count} eindeutig)"));
                try
                {
                    using var m2ts = openRead(streamPath);
                    filesRead.Add(streamPath);
                    var analysis = parser.Parse(m2ts, streamPath);
                    analyses.Add(streamPath, analysis);
                }
                catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
                {
                    report.M2tsErrors.Add(new M2tsAnalysisError(
                        playlist.FileName, itemIndex, fileName, ex.ToString()));
                }
            }
        }

        report.M2tsFileAnalyses.AddRange(analyses.Values.OrderBy(analysis => analysis.FileName, StringComparer.OrdinalIgnoreCase));
    }

    internal static string Hash(Stream input, string description, IProgress<IsoAnalysisProgress>? progress)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[1024 * 1024];
        var total = input.Length - input.Position;
        long processed = 0;
        var timer = Stopwatch.StartNew();
        progress?.Report(new IsoAnalysisProgress(description, 0, total));
        int read;
        while ((read = input.Read(buffer, 0, buffer.Length)) != 0)
        {
            hash.AppendData(buffer, 0, read);
            processed += read;
            if (progress is not null && timer.ElapsedMilliseconds >= 250)
            {
                progress.Report(new IsoAnalysisProgress(description, processed, total));
                timer.Restart();
            }
        }
        progress?.Report(new IsoAnalysisProgress(description, processed, total));
        return Convert.ToHexString(hash.GetHashAndReset());
    }
}

public sealed record IsoAnalysisProgress(string Description, long? CompletedBytes = null, long? TotalBytes = null);

public sealed class IsoAnalysisReport(string sourcePath, string reportPath)
{
    public string SourcePath { get; } = sourcePath;
    public string ReportPath { get; } = reportPath;
    public string[] FilesCreated { get; } = string.IsNullOrEmpty(reportPath) ? [] : [reportPath];
    public List<string> FilesRead { get; } = [];
    public List<string> FilesReadInsideIso { get; } = [];
    public List<string> DirectoriesInspected { get; } = [];
    public string SourceAccess { get; } = "Die Quelle wird nur mit FileMode.Open und FileAccess.Read geöffnet; keine Schreib-, Lösch-, Verschiebe-, Umbenennungs- oder Attributänderungsoperation.";
    public const string MetadataIntegrityCheck = "Standard: Die ISO bleibt während der gesamten Analyse mit FileShare.Read geöffnet; Windows und SMB-Server verweigern dadurch anderen Clients das Öffnen zum Schreiben (Prozesse direkt auf einem NAS können davon ausgenommen sein). Größe, Änderungsdatum und Attribute werden vorher und nachher verglichen. Kein vollständiger SHA-256-Lauf.";
    public const string FullHashIntegrityCheck = "Vollständig: zusätzlich je ein SHA-256-Lauf über die gesamte ISO vor und nach der Analyse.";
    public string? IntegrityCheck { get; init; }
    public string Scope { get; } = string.IsNullOrEmpty(reportPath)
        ? "MPLS-Dateien und referenzierte M2TS-Dateien werden im Verzeichnis lesend geöffnet; je M2TS-Datei wird gelesen, bis PAT/PMT und vollständige Videoproben vorliegen, höchstens die ersten 64 MiB. Kein vollständiger Prüfsummenvergleich, keine Entschlüsselung, Medienextraktion oder Remuxing."
        : "Ein SHA-256-Wert ist nur bei vollständiger Integritätsprüfung vorhanden und umfasst dann die gesamte ISO. Aufgeführte MPLS-Dateien und referenzierte M2TS-Dateien werden innerhalb der ISO lesend geöffnet; je M2TS-Datei wird gelesen, bis PAT/PMT und vollständige Videoproben vorliegen, höchstens die ersten 64 MiB. Keine Entschlüsselung, Medienextraktion oder Remuxing.";
    public long? SizeBytes { get; set; }
    public DateTime? LastWriteTimeBeforeUtc { get; set; }
    public DateTime? LastWriteTimeAfterUtc { get; set; }
    public string? AttributesBefore { get; set; }
    public string? AttributesAfter { get; set; }
    public string? Sha256Before { get; set; }
    public string? Sha256After { get; set; }
    public bool? SourceUnchanged { get; set; }
    public string? FileSystem { get; set; }
    public string? BdmvPath { get; set; }
    public bool BluRayStructureRecognized { get; set; }
    public string[] PlaylistCandidates { get; set; } = [];
    public List<MplsPlaylistAnalysis> PlaylistAnalyses { get; } = [];
    public int FeatureCandidateMinimumDurationMinutes { get; } =
        PlaylistCandidateAnalyzer.MinimumDurationMinutes;
    public string FeatureCandidateMethod { get; } = PlaylistCandidateAnalyzer.Method;
    public int FeatureRecommendationMinimumDurationMinutes { get; } =
        PlaylistCandidateAnalyzer.MinimumRecommendationDurationMinutes;
    public string FeatureRecommendationMethod { get; } = PlaylistCandidateAnalyzer.RecommendationMethod;
    public List<PlaylistCandidateAssessment> PlaylistCandidateAssessments { get; } = [];
    public List<MplsAnalysisError> PlaylistErrors { get; } = [];
    public List<M2tsFileAnalysis> M2tsFileAnalyses { get; } = [];
    public List<M2tsAnalysisError> M2tsErrors { get; } = [];
    public int? StreamCount { get; set; }
    public int? ClipInfoCount { get; set; }
    public bool Success { get; set; }
    public string? Error { get; set; }
}

public sealed record MplsAnalysisError(string FileName, string Error);

public sealed record M2tsClipReferenceAnalysis(
    int PlayItemIndex,
    string ClipId,
    string ClipCodec,
    bool AlternateAngle,
    byte StcId,
    string? StreamPath);

public sealed record M2tsAnalysisError(string PlaylistFile, int PlayItemIndex, string FileName, string Error);
