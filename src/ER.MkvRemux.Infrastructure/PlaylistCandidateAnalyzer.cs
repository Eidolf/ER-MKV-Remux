using System.Globalization;

namespace ER.MkvRemux.Infrastructure;

public sealed class PlaylistCandidateAnalyzer
{
    public const int MinimumDurationMinutes = 30;
    public const int MinimumRecommendationDurationMinutes = 60;
    public const string Method =
        "Vorsortierung: mindestens 30 Minuten nominale MPLS-Laufzeit und mindestens ein Video-Stream in einer referenzierten M2TS-Probe. Kandidaten werden zur Sichtung nach Laufzeit sortiert; der Rang ist keine Wahrscheinlichkeit. Kapitel, Clipvielfalt und Spuren werden als Belege ausgegeben, nicht gewichtet. Keine automatische Titelauswahl.";
    public const string RecommendationMethod =
        "Recommended: mindestens 60 Minuten nominale Laufzeit, Video mit bestimmter Auflösung und Framerate, mindestens zwei Kapitel, alle M2TS-Referenzen aufgelöst und kein wiederholter primärer PlayItem-Clip. Unlikely: unter 30 Minuten bei erkanntem Video und aufgelösten Referenzen oder kein Video in vollständig analysierten M2TS-Dateien. Alle anderen oder unvollständigen Fälle sind Possible. Jede Playlist wird unabhängig bewertet; mehrere Recommended sind möglich, keine wird automatisch ausgewählt.";

    private const double MinimumDurationSeconds = MinimumDurationMinutes * 60d;

    public IReadOnlyList<PlaylistCandidateAssessment> Analyze(IsoAnalysisReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var playlists = report.PlaylistAnalyses
            .GroupBy(playlist => playlist.FileName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.ToArray(), StringComparer.OrdinalIgnoreCase);
        var streams = report.M2tsFileAnalyses
            .GroupBy(file => file.FileName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

        var assessments = new List<PlaylistCandidateAssessment>(report.PlaylistCandidates.Length);
        foreach (var fileName in report.PlaylistCandidates)
        {
            if (!playlists.TryGetValue(fileName, out var playlistMatches) || playlistMatches.Length != 1)
            {
                var errors = report.PlaylistErrors
                    .Where(error => string.Equals(error.FileName, fileName, StringComparison.OrdinalIgnoreCase))
                    .Select(error => error.Error)
                    .ToArray();
                if (playlistMatches is { Length: > 1 })
                    errors = errors.Append("Mehrere analysierte Playlists haben denselben Dateinamen; eine eindeutige Bewertung ist nicht möglich.").ToArray();
                assessments.Add(new PlaylistCandidateAssessment(fileName, "InsufficientData", null)
                {
                    Recommendation = "Possible",
                    RecommendationReasons =
                    [
                        "Playlistdaten fehlen oder sind mehrdeutig; eine belastbare Einstufung ist deshalb nicht möglich."
                    ],
                    Ambiguities = ["Playlist konnte nicht eindeutig analysiert werden."],
                    Caveats = errors.Length == 0 ? ["Playlist konnte nicht analysiert werden."] : errors
                });
                continue;
            }

            var playlist = playlistMatches[0];
            var references = playlist.M2tsReferences;
            var referencedFiles = references
                .Where(reference => reference.StreamPath is not null)
                .Select(reference => reference.StreamPath!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Where(streams.ContainsKey)
                .Select(path => streams[path])
                .ToArray();
            var unresolvedReferences = references.Count == 0
                || references.Any(reference => reference.StreamPath is null || !streams.ContainsKey(reference.StreamPath));
            var playlistErrors = report.PlaylistErrors
                .Where(error => string.Equals(error.FileName, fileName, StringComparison.OrdinalIgnoreCase))
                .Select(error => error.Error)
                .ToArray();
            var m2tsErrors = report.M2tsErrors
                .Where(error => string.Equals(error.PlaylistFile, fileName, StringComparison.OrdinalIgnoreCase))
                .Select(error => error.Error)
                .ToArray();
            var referencesResolved = !unresolvedReferences
                && playlistErrors.Length == 0
                && m2tsErrors.Length == 0;

            var videoTracks = referencedFiles
                .SelectMany(file => file.Streams.Select(stream => (file.FileName, Stream: stream)))
                .Where(entry => entry.Stream.Kind == "Video")
                .DistinctBy(entry => (entry.FileName, entry.Stream.ProgramNumber, entry.Stream.Pid))
                .ToArray();
            var incompleteVideoMetadata = videoTracks.Count(entry =>
                entry.Stream.Width is null || entry.Stream.Height is null
                || entry.Stream.FrameRateNumerator is null || entry.Stream.FrameRateDenominator is null);
            var videoPropertiesComplete = videoTracks.Length > 0 && incompleteVideoMetadata == 0;
            var streamMetadataAvailable = referencedFiles.Length > 0
                && referencedFiles.All(file => file.Streams.Count > 0);
            var subtitleTracks = playlist.Clips
                .SelectMany(clip => clip.SubtitleStreams)
                .DistinctBy(stream => (stream.Role, stream.Pid, stream.Codec, stream.Language, stream.CharacterCode))
                .ToArray();
            var uniquePrimaryClips = playlist.Clips
                .Select(clip => (clip.ClipId, clip.ClipCodec))
                .Distinct()
                .ToArray();
            var uniqueClipCount = uniquePrimaryClips.Length;
            var playItemCount = playlist.Clips.Count;
            double? repeatFactor = uniqueClipCount == 0
                ? null
                : (double)playItemCount / uniqueClipCount;
            var alternateAngleCount = playlist.Clips.Sum(clip => clip.AlternateAngles.Count);
            var audioVariants = playlist.Clips
                .SelectMany(clip => clip.AudioStreams)
                .DistinctBy(stream => (stream.Role, stream.Pid, stream.Codec, stream.Language, stream.AudioFormatCode, stream.SampleRateCode))
                .Select(DescribeAudioVariant)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(variant => variant, StringComparer.Ordinal)
                .ToArray();
            var subtitleVariants = subtitleTracks
                .Select(DescribeSubtitleVariant)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(variant => variant, StringComparer.Ordinal)
                .ToArray();

            var status = videoTracks.Length > 0
                ? playlist.DurationSeconds >= MinimumDurationSeconds ? "Candidate" : "BelowLongFormScreen"
                : referencesResolved && streamMetadataAvailable ? "NoVideoDetectedInSample" : "InsufficientData";

            var evidence = new List<string>
            {
                $"Nominale MPLS-Laufzeit: {FormatDuration(playlist.DurationSeconds)}.",
                $"PlayItems: {playItemCount}; eindeutige primäre PlayItem-Clips: {uniqueClipCount}; "
                    + $"eindeutige analysierte M2TS-Dateien: {referencedFiles.Length}.",
                $"Erkannte M2TS-Video-Streams: {videoTracks.Length}; Audio-Varianten aus MPLS-Metadaten: {audioVariants.Length}; "
                    + $"Untertitel-Varianten aus MPLS-Metadaten: {subtitleVariants.Length}.",
                $"Wiederholungsfaktor (PlayItems / eindeutige primäre Clips): {FormatFactor(repeatFactor)}.",
                $"Kapitelmarken: {playlist.Chapters.Count}."
            };

            if (videoTracks.Length > 0)
                evidence.AddRange(DescribeVideoTracks(videoTracks.Select(entry => entry.Stream)));
            evidence.AddRange(audioVariants.Select(variant => $"Audio-Variante: {variant}."));
            evidence.AddRange(subtitleVariants.Select(variant => $"Untertitel-Variante: {variant}."));
            if (status == "Candidate")
                evidence.Add($"Erfüllt die allgemeine Langform-Vorsortierung von mindestens {MinimumDurationMinutes} Minuten und enthält erkannte Videostreams.");
            else if (status == "BelowLongFormScreen")
                evidence.Add($"Liegt unter der Langform-Vorsortierung von {MinimumDurationMinutes} Minuten; kurze Hauptfilme werden dadurch nicht ausgeschlossen.");
            else if (status == "NoVideoDetectedInSample")
                evidence.Add("In den analysierten M2TS-Proben wurde kein Videostream erkannt.");

            var ambiguities = new List<string>();
            if (repeatFactor is > 1)
            {
                var repeatedClipIds = playlist.Clips
                    .GroupBy(clip => (clip.ClipId, clip.ClipCodec))
                    .Where(group => group.Count() > 1)
                    .Select(group => group.Key.ClipId)
                    .Distinct(StringComparer.OrdinalIgnoreCase);
                ambiguities.Add(
                    $"Primäre PlayItem-Clips werden wiederholt: {string.Join(", ", repeatedClipIds)}; "
                    + $"Wiederholungsfaktor {FormatFactor(repeatFactor)}. Die nominale Laufzeit kann dadurch mehrdeutig sein.");
            }
            if (alternateAngleCount > 0)
                ambiguities.Add($"{alternateAngleCount} alternative Winkelreferenz(en); sie sind Alternativen und keine zusätzlichen PlayItems.");
            if (!referencesResolved)
                ambiguities.Add("Mindestens eine M2TS-Referenz ist nicht aufgelöst oder konnte nicht vollständig analysiert werden.");
            if (videoTracks.Length == 0 && !referencedFiles.All(file => file.ScanComplete))
                ambiguities.Add("In der begrenzten M2TS-Probe wurde kein Video erkannt; spätere Streambereiche sind nicht ausgeschlossen.");

            var caveats = new List<string>
            {
                "Die MPLS-Laufzeit summiert OUT minus IN und ist keine gemessene Wiedergabezeit.",
                "Die Empfehlung ist eine erklärbare Vorsortierung, kein Vertrauens- oder Wahrscheinlichkeitswert; es wird kein einzelner Hauptfilm ausgewählt.",
                "Der Wiederholungsfaktor verwendet primäre PlayItem-Clip-IDs; die Zahl eindeutiger M2TS-Dateien umfasst alle aufgelösten Referenzen einschließlich alternativer Winkel.",
                "Audio- und Untertitelvarianten sind MPLS-Deskriptoren (Rolle, PID, Codec, Sprache und formatspezifische Felder) über alle PlayItems; PIDs können clipabhängig sein und die Angaben belegen keine durchgehend verfügbaren oder abspielbaren Spuren.",
                "Aufgelöste Clipreferenzen beweisen weder eine nahtlose Clipkette noch die tatsächliche Hauptfilmfassung."
            };
            var limitedFiles = referencedFiles.Count(file => !file.ScanComplete);
            if (limitedFiles > 0)
                caveats.Add($"{limitedFiles} referenzierte M2TS-Datei(en) wurden nur teilweise (Standardprobe oder Scanlimit) untersucht; fehlende Eigenschaften können später im Stream vorkommen.");
            if (incompleteVideoMetadata > 0)
                caveats.Add($"Bei {incompleteVideoMetadata} erkannten Video-Stream(s) sind Auflösung oder Framerate nicht vollständig bestimmt.");
            if (playlistErrors.Length > 0 || m2tsErrors.Length > 0)
                caveats.Add($"Analysefehler verhindern eine vollständige Bewertung (MPLS: {playlistErrors.Length}, M2TS: {m2tsErrors.Length}); Details stehen in den Fehlerlisten des Berichts.");
            if (!referencesResolved)
                caveats.Add("Mindestens eine M2TS-Referenz ist nicht vollständig aufgelöst oder analysiert.");
            if (!streamMetadataAvailable)
                caveats.Add("Mindestens eine referenzierte M2TS-Probe enthält keine verwertbaren Streamdaten.");
            caveats.AddRange(referencedFiles
                .SelectMany(file => file.Warnings)
                .Distinct(StringComparer.Ordinal));

            var recommendation = EvaluateRecommendation(
                playlist.DurationSeconds,
                playlist.Chapters.Count,
                videoTracks.Length,
                videoPropertiesComplete,
                referencesResolved,
                repeatFactor,
                streamMetadataAvailable,
                referencedFiles.Length > 0 && referencedFiles.All(file => file.ScanComplete));

            assessments.Add(new PlaylistCandidateAssessment(fileName, status, null)
            {
                Recommendation = recommendation.Recommendation,
                RecommendationReasons = recommendation.Reasons,
                DurationSeconds = playlist.DurationSeconds,
                PlayItemCount = playItemCount,
                UniqueClipCount = uniqueClipCount,
                UniqueM2tsFileCount = referencedFiles.Length,
                RepeatFactor = repeatFactor,
                ChapterCount = playlist.Chapters.Count,
                AudioVariantCount = audioVariants.Length,
                AudioVariants = audioVariants,
                SubtitleVariantCount = subtitleVariants.Length,
                SubtitleVariants = subtitleVariants,
                VideoTrackCount = videoTracks.Length,
                ReferencesResolved = referencesResolved,
                Evidence = evidence,
                Ambiguities = ambiguities,
                Caveats = caveats
            });
        }

        var ranks = assessments
            .Select((assessment, index) => (Assessment: assessment, Index: index))
            .Where(item => item.Assessment.Status == "Candidate")
            .OrderByDescending(item => item.Assessment.DurationSeconds)
            .ThenBy(item => item.Assessment.PlaylistFileName, StringComparer.OrdinalIgnoreCase)
            .Select((item, rank) => (item.Index, Rank: rank + 1))
            .ToDictionary(item => item.Index, item => item.Rank);

        return assessments
            .Select((assessment, index) => ranks.TryGetValue(index, out var rank)
                ? assessment with { CandidateRank = rank }
                : assessment)
            .OrderBy(assessment => assessment.CandidateRank ?? int.MaxValue)
            .ThenBy(assessment => assessment.PlaylistFileName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static IEnumerable<string> DescribeVideoTracks(IEnumerable<M2tsStreamAnalysis> tracks) =>
        tracks.Select(stream =>
        {
            var resolution = stream.Width is int width && stream.Height is int height
                ? $"{width}x{height}"
                : "Auflösung unbekannt";
            var frameRate = stream.FrameRateFramesPerSecond is double rate
                ? $"{rate.ToString("0.###", CultureInfo.InvariantCulture)} fps"
                : "Framerate unbekannt";
            return $"{stream.Codec}, PID 0x{stream.Pid:X4}, {resolution}, {frameRate}.";
        }).Distinct(StringComparer.Ordinal);

    private static (string Recommendation, IReadOnlyList<string> Reasons) EvaluateRecommendation(
        double durationSeconds,
        int chapterCount,
        int videoTrackCount,
        bool videoPropertiesComplete,
        bool referencesResolved,
        double? repeatFactor,
        bool streamMetadataAvailable,
        bool scansComplete)
    {
        var minimumRecommendedDuration = MinimumRecommendationDurationMinutes * 60d;
        var minimumShortDuration = MinimumDurationMinutes * 60d;
        if (durationSeconds >= minimumRecommendedDuration
            && chapterCount >= 2
            && videoTrackCount > 0
            && videoPropertiesComplete
            && referencesResolved
            && repeatFactor == 1d)
        {
            return ("Recommended",
            [
                $"Nominale Laufzeit mindestens {MinimumRecommendationDurationMinutes} Minuten.",
                $"Videoeigenschaften vollständig bestimmt und {chapterCount} Kapitelmarken vorhanden.",
                "Alle M2TS-Referenzen sind aufgelöst; kein primärer PlayItem-Clip wird wiederholt."
            ]);
        }

        if (videoTrackCount == 0 && referencesResolved && streamMetadataAvailable && scansComplete)
        {
            return ("Unlikely",
            [
                "In allen vollständig analysierten referenzierten M2TS-Dateien wurde kein Videostream erkannt.",
                "Damit ist die Playlist als Hauptfilm unwahrscheinlich; eine automatische Inhaltsbestimmung erfolgt nicht."
            ]);
        }

        if (durationSeconds < minimumShortDuration
            && referencesResolved
            && videoTrackCount > 0)
        {
            var reasons = new List<string>
            {
                $"Nominale Laufzeit unter {MinimumDurationMinutes} Minuten; Trailer-, Extra- oder Menümaterial ist deshalb plausibler als ein Langfilm."
            };
            if (videoTrackCount == 0)
                reasons.Add("In vollständig analysierten M2TS-Dateien wurde kein Videostream erkannt.");
            if (repeatFactor is > 1)
                reasons.Add($"Zusätzlich werden PlayItem-Clips wiederholt (Faktor {FormatFactor(repeatFactor)}).");
            reasons.Add("Kurze Filme sind damit nicht ausgeschlossen; die Einstufung ist keine Inhaltsbestimmung.");
            return ("Unlikely", reasons);
        }

        var possibleReasons = new List<string>();
        if (durationSeconds >= minimumRecommendedDuration)
            possibleReasons.Add($"Laufzeit von mindestens {MinimumRecommendationDurationMinutes} Minuten ist ein positives Merkmal, reicht allein aber nicht für Recommended.");
        else if (durationSeconds >= minimumShortDuration)
            possibleReasons.Add($"Laufzeit von mindestens {MinimumDurationMinutes} Minuten ist ausreichend für Possible, erreicht aber nicht die strengere Recommended-Schwelle.");
        else
            possibleReasons.Add("Laufzeit oder Inhaltsmerkmale reichen nicht für eine belastbare Einstufung als Recommended oder Unlikely.");
        if (videoTrackCount == 0)
            possibleReasons.Add("In den M2TS-Proben wurde kein Video erkannt; nicht vollständig analysierte Proben können spätere Streambereiche verpassen.");
        else if (!videoPropertiesComplete)
            possibleReasons.Add("Auflösung oder Framerate mindestens eines erkannten Videostreams ist nicht vollständig bestimmt.");
        if (chapterCount < 2)
            possibleReasons.Add($"Nur {chapterCount} Kapitelmarke(n); mehrere Kapitel als stützendes Merkmal fehlen.");
        if (!referencesResolved)
            possibleReasons.Add("Nicht alle referenzierten M2TS-Dateien konnten aufgelöst und analysiert werden.");
        if (repeatFactor is > 1)
            possibleReasons.Add($"Wiederholte primäre Clipreferenzen (Faktor {FormatFactor(repeatFactor)}) machen die Clipkette und Laufzeit mehrdeutig.");
        if (repeatFactor is null)
            possibleReasons.Add("Wegen fehlender PlayItems kann kein Wiederholungsfaktor bestimmt werden.");
        return ("Possible", possibleReasons);
    }

    private static string DescribeAudioVariant(MplsStream stream) =>
        string.Join(", ", new[]
        {
            stream.Role,
            $"PID 0x{stream.Pid:X4}",
            stream.Codec,
            stream.Language,
            stream.AudioFormat,
            stream.SampleRate
        }.Where(value => !string.IsNullOrWhiteSpace(value)));

    private static string DescribeSubtitleVariant(MplsStream stream) =>
        string.Join(", ", new[]
            {
                stream.Role,
                $"PID 0x{stream.Pid:X4}",
                stream.Codec,
                stream.Language,
                stream.CharacterCode is byte characterCode ? $"Zeichensatz 0x{characterCode:X2}" : null
            }
            .Where(value => !string.IsNullOrWhiteSpace(value)));

    private static string FormatFactor(double? factor) =>
        factor is double value ? value.ToString("0.##", CultureInfo.InvariantCulture) : "nicht bestimmbar";

    private static string FormatDuration(double seconds) =>
        TimeSpan.FromSeconds(seconds).ToString("c", CultureInfo.InvariantCulture);
}

public sealed record PlaylistCandidateAssessment(string PlaylistFileName, string Status, int? CandidateRank)
{
    public string Recommendation { get; init; } = "Possible";
    public IReadOnlyList<string> RecommendationReasons { get; init; } = [];
    public double? DurationSeconds { get; init; }
    public int? PlayItemCount { get; init; }
    public int? UniqueClipCount { get; init; }
    public int? UniqueM2tsFileCount { get; init; }
    public double? RepeatFactor { get; init; }
    public int? ChapterCount { get; init; }
    public int? AudioVariantCount { get; init; }
    public IReadOnlyList<string> AudioVariants { get; init; } = [];
    public int? SubtitleVariantCount { get; init; }
    public IReadOnlyList<string> SubtitleVariants { get; init; } = [];
    public int? VideoTrackCount { get; init; }
    public bool ReferencesResolved { get; init; }
    public IReadOnlyList<string> Evidence { get; init; } = [];
    public IReadOnlyList<string> Ambiguities { get; init; } = [];
    public IReadOnlyList<string> Caveats { get; init; } = [];
}
