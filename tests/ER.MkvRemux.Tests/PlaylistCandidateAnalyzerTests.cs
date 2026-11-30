using ER.MkvRemux.Infrastructure;
using System.Text.Json;

internal static class PlaylistCandidateAnalyzerTests
{
    public static void Run()
    {
        var report = new IsoAnalysisReport("disc.iso", "report.json")
        {
            PlaylistCandidates =
            [
                "long-a.mpls",
                "long-b.mpls",
                "threshold.mpls",
                "short.mpls",
                "audio-only.mpls",
                "unrecognized.mpls",
                "broken.mpls",
                "unresolved.mpls",
                "recommended-a.mpls",
                "recommended-b.mpls",
                "incomplete-video.mpls",
                "subtitle-pid.mpls"
            ]
        };
        AddPlaylist(report, "long-a.mpls", 60 * 60, ["a"]);
        AddPlaylist(report, "long-b.mpls", 90 * 60, ["b", "b", "b"]);
        AddPlaylist(report, "recommended-a.mpls", 60 * 60, ["rec-a"], chapterCount: 2);
        AddPlaylist(report, "recommended-b.mpls", 90 * 60, ["rec-b1", "rec-b2"],
            chapterCount: 2, differentAudioPid: true, distinctSubtitleVariant: true);
        AddPlaylist(report, "incomplete-video.mpls", 90 * 60, ["incomplete"], chapterCount: 2);
        AddPlaylist(report, "subtitle-pid.mpls", 20 * 60, ["sub-pid-a", "sub-pid-b"],
            differentSubtitlePid: true);
        AddPlaylist(report, "threshold.mpls", 30 * 60, ["threshold"]);
        AddPlaylist(report, "short.mpls", 20 * 60, ["short"]);
        AddPlaylist(report, "audio-only.mpls", 70 * 60, ["audio"]);
        AddPlaylist(report, "unrecognized.mpls", 70 * 60, ["unrecognized"]);
        AddPlaylist(report, "unresolved.mpls", 80 * 60, ["missing"], referencesResolved: false);
        report.PlaylistErrors.Add(new MplsAnalysisError("broken.mpls", "Malformed playlist."));
        report.M2tsErrors.Add(new M2tsAnalysisError("unresolved.mpls", 0, "missing.m2ts", "Missing file."));

        AddM2ts(report, "a", video: true);
        AddM2ts(report, "b", video: true);
        AddM2ts(report, "threshold", video: true);
        AddM2ts(report, "short", video: true);
        AddM2ts(report, "audio", video: false);
        AddM2ts(report, "unrecognized", video: false, streamMetadataAvailable: false);
        AddM2ts(report, "rec-a", video: true);
        AddM2ts(report, "rec-b1", video: true);
        AddM2ts(report, "rec-b2", video: true);
        AddM2ts(report, "incomplete", video: true, completeVideoProperties: false);
        AddM2ts(report, "sub-pid-a", video: true);
        AddM2ts(report, "sub-pid-b", video: true);

        var results = new PlaylistCandidateAnalyzer().Analyze(report);
        var candidates = results.Where(result => result.Status == "Candidate").ToArray();
        Check(candidates.Length == 6, "Mehrere Langform-Kandidaten erhalten");
        Check(candidates[0].PlaylistFileName == "incomplete-video.mpls" && candidates[0].CandidateRank == 1
            && candidates[1].PlaylistFileName == "long-b.mpls" && candidates[1].CandidateRank == 2
            && candidates[2].PlaylistFileName == "recommended-b.mpls" && candidates[2].CandidateRank == 3
            && candidates[3].PlaylistFileName == "long-a.mpls" && candidates[3].CandidateRank == 4
            && candidates[4].PlaylistFileName == "recommended-a.mpls" && candidates[4].CandidateRank == 5
            && candidates[5].PlaylistFileName == "threshold.mpls" && candidates[5].CandidateRank == 6,
            "Kandidaten nachvollziehbar nach Laufzeit ordnen");
        var repeatedClip = results.Single(result => result.PlaylistFileName == "long-b.mpls");
        Check(repeatedClip.UniqueClipCount == 1 && repeatedClip.RepeatFactor == 3
            && repeatedClip.Ambiguities.Any(ambiguity => ambiguity.Contains("Wiederholungsfaktor")),
            "Wiederholte Clipreferenzen als Mehrdeutigkeit und Faktor dokumentieren, nicht verwerfen");
        Check(results.Single(result => result.PlaylistFileName == "short.mpls").Status == "BelowLongFormScreen",
            "Kürzere Videoplaylist sichtbar, aber nicht als Langform-Kandidat einstufen");
        var shortAssessment = results.Single(result => result.PlaylistFileName == "short.mpls");
        Check(shortAssessment.Recommendation == "Unlikely"
            && shortAssessment.RecommendationReasons.Any(reason => reason.Contains("Trailer")),
            "Kurze vollständig analysierte Videoplaylist mit begründeter Unlikely-Empfehlung einstufen");
        Check(results.Single(result => result.PlaylistFileName == "audio-only.mpls").Status == "NoVideoDetectedInSample",
            "Playlist ohne erkannten Videostream nicht als Kandidat einstufen");
        Check(results.Single(result => result.PlaylistFileName == "unrecognized.mpls").Status == "InsufficientData",
            "Fehlende PAT/PMT-Daten nicht als sicheren Ausschluss werten");
        Check(results.Single(result => result.PlaylistFileName == "broken.mpls").Status == "InsufficientData",
            "Nicht analysierbare Playlist als unvollständig markieren");
        Check(results.Single(result => result.PlaylistFileName == "unresolved.mpls").Status == "InsufficientData",
            "Nicht aufgelöste Referenz nicht als bestätigten Kandidaten bewerten");
        Check(results.All(result => result.Evidence.Count > 0 || result.Status == "InsufficientData"),
            "Ergebnisse mit nachvollziehbaren Merkmalen ausgeben");
        Check(results.All(result => result.RecommendationReasons.Count > 0),
            "Jede Playlist-Empfehlung enthält eine Begründung");

        var recommended = results.Single(result => result.PlaylistFileName == "recommended-b.mpls");
        Check(recommended.Recommendation == "Recommended"
            && recommended.PlayItemCount == 2
            && recommended.UniqueClipCount == 2
            && recommended.UniqueM2tsFileCount == 2
            && recommended.ChapterCount == 2
            && recommended.RepeatFactor == 1
            && recommended.AudioVariantCount == 2
            && recommended.SubtitleVariantCount == 2
            && recommended.RecommendationReasons.Count >= 3,
            "Empfehlung aus Laufzeit, Kapiteln, Streamvarianten und konsistenter Clipkette strukturiert ausgeben");
        var subtitlePidAssessment = results.Single(result => result.PlaylistFileName == "subtitle-pid.mpls");
        Check(subtitlePidAssessment.SubtitleVariantCount == 2
            && subtitlePidAssessment.SubtitleVariants.Any(variant => variant.Contains("PID 0x1200"))
            && subtitlePidAssessment.SubtitleVariants.Any(variant => variant.Contains("PID 0x1201")),
            "Untertitelvarianten mit unterschiedlichen PIDs getrennt zählen");
        Check(results.Count(result => result.Recommendation == "Recommended") == 2,
            "Mehrere Recommended-Empfehlungen gleichzeitig zulassen");
        Check(results.Single(result => result.PlaylistFileName == "long-b.mpls").Recommendation == "Possible",
            "Längste Playlist wegen wiederholter Clips nicht automatisch empfehlen");
        var incompleteVideo = results.Single(result => result.PlaylistFileName == "incomplete-video.mpls");
        Check(incompleteVideo.Recommendation == "Possible"
            && incompleteVideo.RecommendationReasons.Any(reason => reason.Contains("Auflösung oder Framerate")),
            "Unvollständige Videoeigenschaften begründen Possible statt Recommended");

        using var json = JsonDocument.Parse(JsonSerializer.Serialize(recommended));
        Check(json.RootElement.GetProperty("Recommendation").GetString() == "Recommended"
            && json.RootElement.GetProperty("RecommendationReasons").GetArrayLength() > 0
            && json.RootElement.GetProperty("Ambiguities").ValueKind == JsonValueKind.Array
            && json.RootElement.GetProperty("Caveats").ValueKind == JsonValueKind.Array,
            "Empfehlung, Begründungen, Mehrdeutigkeiten und Caveats strukturiert serialisieren");
    }

    private static void AddPlaylist(
        IsoAnalysisReport report,
        string fileName,
        int durationSeconds,
        string[] clipIds,
        bool referencesResolved = true,
        int chapterCount = 1,
        bool differentAudioPid = false,
        bool distinctSubtitleVariant = false,
        bool differentSubtitlePid = false)
    {
        var durationTicks = checked((uint)(durationSeconds * 45000 / clipIds.Length));
        var clips = clipIds.Select((clipId, index) => new MplsPlayItem(
            index,
            clipId,
            "M2TS",
            0,
            0,
            0,
            durationTicks,
            (long)index * durationTicks,
            0,
            null,
            [],
            [new MplsStream("PrimaryAudio", 1, differentAudioPid && index > 0 ? (ushort)0x1101 : (ushort)0x1100,
                0x81, "Dolby Digital", "eng", null, null, null)],
            [new MplsStream(
                "PrimarySubtitle",
                1,
                differentSubtitlePid && index > 0 ? (ushort)0x1201 : (ushort)0x1200,
                0x90,
                "Presentation Graphics",
                "eng",
                null,
                null,
                distinctSubtitleVariant && index > 0 ? (byte)0x01 : null)]))
            .ToArray();
        var playlist = new MplsPlaylistAnalysis(
            fileName,
            "0200",
            1,
            null,
            (long)durationTicks * clips.Length,
            clips,
            Enumerable.Range(0, chapterCount)
                .Select(index => new MplsChapter(0, (uint)index, index, 0xffff, 0))
                .ToArray())
        {
            M2tsReferences = clips.Select(clip => new M2tsClipReferenceAnalysis(
                clip.Index,
                clip.ClipId,
                clip.ClipCodec,
                false,
                clip.StcId,
                referencesResolved ? $"\\BDMV\\STREAM\\{clip.ClipId}.m2ts" : null)).ToArray()
        };
        report.PlaylistAnalyses.Add(playlist);
    }

    private static void AddM2ts(
        IsoAnalysisReport report,
        string clipId,
        bool video,
        bool streamMetadataAvailable = true,
        bool completeVideoProperties = true)
    {
        var streams = new List<M2tsStreamAnalysis>();
        if (video)
            streams.Add(new M2tsStreamAnalysis(
                1, 0x1011, 0x1b, "Video", "H.264/AVC", [],
                completeVideoProperties ? 1920 : null,
                completeVideoProperties ? 1080 : null,
                completeVideoProperties ? 24000 : null,
                completeVideoProperties ? 1001 : null,
                completeVideoProperties ? "H.264 SPS" : null));
        if (streamMetadataAvailable)
            streams.Add(new M2tsStreamAnalysis(
                1, 0x1100, 0x81, "Audio", "Dolby Digital", ["eng"], null, null, null, null, null));
        report.M2tsFileAnalyses.Add(new M2tsFileAnalysis(
            $"\\BDMV\\STREAM\\{clipId}.m2ts",
            192 * 1024,
            192 * 1024,
            true,
            streams,
            streamMetadataAvailable ? [] : ["In der gelesenen Anfangsprobe wurde kein Programm aus einer PAT/PMT erkannt."]));
    }

    private static void Check(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException($"Fehlgeschlagen: {description}");
    }
}
