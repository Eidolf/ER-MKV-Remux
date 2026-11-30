using ER.MkvRemux.Domain;
using ER.MkvRemux.Infrastructure;
using Microsoft.Extensions.Logging;

using var loggerFactory = LoggerFactory.Create(builder =>
    builder.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace));
var logger = loggerFactory.CreateLogger("ER.MkvRemux");

var verifyHash = args.Length == 4 && args[1] == "iso" && args[3] == "--verify-hash";
if ((args.Length != 3 && !verifyHash) || args[0] != "analyze")
{
    Console.Error.WriteLine("Verwendung: ER.MkvRemux.Cli analyze <bdmv|drive|iso> <Pfad> [--verify-hash (nur iso)]");
    return 2;
}

var kind = args[1] switch
{
    "bdmv" => SourceKind.BdmvDirectory,
    "drive" => SourceKind.MountedDrive,
    "iso" => SourceKind.Iso,
    _ => (SourceKind?)null
};
if (kind is null)
{
    Console.Error.WriteLine("Unbekannter Quelltyp. Erlaubt: bdmv, drive, iso.");
    return 2;
}

try
{
    if (kind == SourceKind.Iso)
    {
        Console.WriteLine(verifyHash
            ? "ISO wird ausschließlich lesend untersucht; zwei vollständige SHA-256-Läufe können länger dauern."
            : "ISO wird ausschließlich lesend untersucht (Standardprüfung ohne vollständigen SHA-256; mit --verify-hash zusätzlich).");
        var report = new IsoSourceAnalyzer().Analyze(args[2], verifyFullHash: verifyHash);
        Console.WriteLine($"Analysebericht: {report.ReportPath}");
        foreach (var candidate in report.PlaylistCandidates)
            Console.WriteLine($"Playlist-Kandidat: {candidate}");
        foreach (var playlist in report.PlaylistAnalyses)
        {
            Console.WriteLine($"Playlist {playlist.FileName}: nominal {FormatTime(playlist.Duration45kHz)}; {playlist.Clips.Count} PlayItems; {playlist.Chapters.Count} Kapitelmarken; PlaybackType {playlist.PlaybackType}");
            foreach (var clip in playlist.Clips)
            {
                Console.WriteLine($"  PlayItem {clip.Index}: {clip.ClipId}.{clip.ClipCodec}, IN {FormatTime(clip.InTime45kHz)}, OUT {FormatTime(clip.OutTime45kHz)}, Dauer {FormatTime(clip.Duration45kHz)}");
                foreach (var reference in playlist.M2tsReferences.Where(reference => reference.PlayItemIndex == clip.Index))
                    Console.WriteLine($"    M2TS-Referenz{(reference.AlternateAngle ? " (Alternativwinkel)" : "")}: {reference.StreamPath ?? reference.ClipId + "." + reference.ClipCodec}");
                foreach (var angle in clip.AlternateAngles)
                    Console.WriteLine($"    Alternativer Winkel: {angle.ClipId}.{angle.ClipCodec}, STC {angle.StcId}");
                foreach (var audio in clip.AudioStreams)
                    Console.WriteLine($"    Audio {audio.Role}: PID 0x{audio.Pid:X4}, {audio.Codec}, {audio.Language}, {audio.AudioFormat}, {audio.SampleRate}");
                foreach (var subtitle in clip.SubtitleStreams)
                    Console.WriteLine($"    Untertitel {subtitle.Role}: PID 0x{subtitle.Pid:X4}, {subtitle.Codec}, {subtitle.Language}");
                if (clip.StillMode != 0)
                    Console.WriteLine($"    StillMode {clip.StillMode}; Stillzeit {clip.StillSeconds?.ToString() ?? "nicht bestimmt"} s");
            }
            foreach (var chapter in playlist.Chapters)
                Console.WriteLine($"  Kapitelmarke: {FormatTime(chapter.Position45kHz)}, PlayItem {chapter.PlayItemIndex}, PID 0x{chapter.EntryPid:X4}");
        }
        Console.WriteLine("Playlist-Empfehlungen (heuristische Bewertung; keine automatische Titelauswahl):");
        Console.WriteLine($"  Regeln: {report.FeatureRecommendationMethod}");
        foreach (var assessment in report.PlaylistCandidateAssessments)
        {
            var rank = assessment.CandidateRank is int candidateRank
                ? $" [Langform-Sichtungsrang {candidateRank}; nach Laufzeit, keine Empfehlung]"
                : "";
            var duration = assessment.DurationSeconds is double seconds
                ? TimeSpan.FromSeconds(seconds).ToString("c")
                : "Laufzeit unbekannt";
            var repeatFactor = assessment.RepeatFactor is double factor
                ? factor.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)
                : "nicht bestimmbar";
            Console.WriteLine($"  {assessment.Recommendation}: {assessment.PlaylistFileName}{rank}");
            Console.WriteLine($"    Status: {assessment.Status}; Laufzeit: {duration}; PlayItems: {assessment.PlayItemCount?.ToString() ?? "unbekannt"}; eindeutige Clips: {assessment.UniqueClipCount?.ToString() ?? "unbekannt"}; eindeutige M2TS-Dateien: {assessment.UniqueM2tsFileCount?.ToString() ?? "unbekannt"}");
            Console.WriteLine($"    Kapitel: {assessment.ChapterCount?.ToString() ?? "unbekannt"}; Audio-Varianten: {assessment.AudioVariantCount?.ToString() ?? "unbekannt"}; Untertitel-Varianten: {assessment.SubtitleVariantCount?.ToString() ?? "unbekannt"}; Wiederholungsfaktor: {repeatFactor}");
            foreach (var variant in assessment.AudioVariants)
                Console.WriteLine($"    Audio-Variante: {variant}");
            foreach (var variant in assessment.SubtitleVariants)
                Console.WriteLine($"    Untertitel-Variante: {variant}");
            foreach (var reason in assessment.RecommendationReasons)
                Console.WriteLine($"    Begründung: {reason}");
            foreach (var ambiguity in assessment.Ambiguities)
                Console.WriteLine($"    Mehrdeutigkeit: {ambiguity}");
            foreach (var caveat in assessment.Caveats)
                Console.WriteLine($"    Caveat: {caveat}");
        }
        foreach (var file in report.M2tsFileAnalyses)
        {
            Console.WriteLine($"M2TS {file.FileName}: {file.BytesScanned}/{file.FileLengthBytes} Bytes gelesen");
            foreach (var stream in file.Streams)
            {
                var video = stream.Width is int width && stream.Height is int height
                    ? $", {width}x{height}"
                    : "";
                var frameRate = stream.FrameRateFramesPerSecond is double rate
                    ? $", {rate:0.###} fps ({stream.FrameRateNumerator}/{stream.FrameRateDenominator})"
                    : "";
                var language = stream.Languages.Count > 0
                    ? $", Sprache {string.Join(", ", stream.Languages)}"
                    : ", Sprache nicht angegeben";
                Console.WriteLine($"  {stream.Kind} PID 0x{stream.Pid:X4}: {stream.Codec}{video}{frameRate}{language}");
            }
            foreach (var warning in file.Warnings)
                Console.WriteLine($"  Hinweis: {warning}");
        }
        if (!report.Success)
        {
            logger.LogError("ISO-Analyse fehlgeschlagen: {Error}", report.Error);
            foreach (var error in report.PlaylistErrors)
                logger.LogError("{Playlist}: {Error}", error.FileName, error.Error);
            foreach (var error in report.M2tsErrors)
                logger.LogError("{Playlist}, PlayItem {PlayItem}, {FileName}: {Error}",
                    error.PlaylistFile, error.PlayItemIndex, error.FileName, error.Error);
            return 1;
        }

        Console.WriteLine($"ISO-Größe: {report.SizeBytes} Bytes; BDMV: {report.BdmvPath}");
        Console.WriteLine($"Playlists: {report.PlaylistCandidates.Length}; Streams: {report.StreamCount}; Clip-Informationen: {report.ClipInfoCount}");
        Console.WriteLine(verifyHash
            ? "ISO unverändert (SHA-256, Größe, Änderungsdatum und Attribute). M2TS-PAT/PMT und Videoeigenschaften wurden lesend ausgewertet; die Videosequenzsuche ist pro Datei begrenzt."
            : "ISO unverändert (Größe, Änderungsdatum und Attribute; Schreibzugriff anderer Clients während der Analyse gesperrt). M2TS-PAT/PMT und Videoeigenschaften wurden lesend ausgewertet; die Videosequenzsuche ist pro Datei begrenzt.");
        return 0;
    }

    var result = new DirectorySourceAnalyzer().Analyze(new DiscSource(kind.Value, args[2]));
    Console.WriteLine($"BDMV: {result.BdmvPath}");
    Console.WriteLine($"Playlists: {result.PlaylistCount}; Streams: {result.StreamCount}; Clip-Informationen: {result.ClipInfoCount}");
    foreach (var playlist in result.PlaylistFiles)
        Console.WriteLine($"Playlist-Kandidat: {playlist}");
    Console.WriteLine("Nur Struktur erkannt; Inhalte, Verschlüsselung, Hauptfilm und Spuren wurden nicht geprüft.");
    return 0;
}
catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
{
    var message = kind == SourceKind.Iso || ex is InvalidDataException or NotSupportedException
        ? ex.Message
        : "Quelle nicht lesbar oder Pfad ungültig.";
    logger.LogError("{ErrorType}: {Message}", ex.GetType().Name, message);
    return 1;
}

static string FormatTime(long ticks45kHz) => TimeSpan.FromSeconds(ticks45kHz / 45000d).ToString("c");
