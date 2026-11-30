using System.Diagnostics;
using System.Text.Json;
using DiscUtils.Udf;

namespace ER.MkvRemux.Infrastructure;

public sealed class MkvMergeRemuxer
{
    public async Task RemuxAsync(
        IsoAnalysisReport report, MplsPlaylistAnalysis selectedPlaylist,
        IReadOnlyList<MplsStream> audio, IReadOnlyList<MplsStream> subtitles,
        string destination, string mkvmerge, IProgress<string>? progress = null)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(selectedPlaylist);
        ArgumentNullException.ThrowIfNull(audio);
        ArgumentNullException.ThrowIfNull(subtitles);
        ArgumentException.ThrowIfNullOrWhiteSpace(destination);
        ArgumentException.ThrowIfNullOrWhiteSpace(mkvmerge);
        if (!report.Success)
            throw new InvalidDataException("Ein vollständiger erfolgreicher Analyselauf ist erforderlich.");
        var target = Path.GetFullPath(destination);
        var targetDirectory = Path.GetDirectoryName(target)
            ?? throw new ArgumentException("Das Zielverzeichnis konnte nicht bestimmt werden.");
        if (!Directory.Exists(targetDirectory))
            throw new DirectoryNotFoundException("Das Zielverzeichnis existiert nicht.");
        if (!string.Equals(Path.GetExtension(target), ".mkv", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Die Zieldatei muss die Endung .mkv haben.");
        if (File.Exists(target) || Directory.Exists(target))
            throw new IOException("Die Zieldatei existiert bereits und wird nicht überschrieben.");
        if (!File.Exists(mkvmerge))
            throw new FileNotFoundException("mkvmerge.exe wurde nicht gefunden.", mkvmerge);

        var source = Path.GetFullPath(report.SourcePath);
        var iso = string.Equals(report.FileSystem, "UDF", StringComparison.Ordinal);
        var sourceRoot = !iso && string.Equals(Path.GetFileName(Path.TrimEndingDirectorySeparator(source)), "BDMV", StringComparison.OrdinalIgnoreCase)
            ? Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(source)) ?? source
            : source;
        if (!iso && IsWithin(targetDirectory, sourceRoot))
            throw new IOException("Das Ziel darf nicht im Quellverzeichnis liegen.");
        RejectReparsePoints(targetDirectory);
        if (!iso) RejectReparsePoints(source);
        ValidateSelection(selectedPlaylist, audio, subtitles);

        var scratch = Path.Combine(targetDirectory, $".er-mkv-remux-{Guid.NewGuid():N}");
        Directory.CreateDirectory(scratch);
        try
        {
            var stagedPlaylist = Path.Combine(scratch, "BDMV", "PLAYLIST", selectedPlaylist.FileName);
            if (Path.GetFileName(selectedPlaylist.FileName) != selectedPlaylist.FileName)
                throw new InvalidDataException("Ungültiger Playlist-Dateiname.");
            if (iso)
            {
                using var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read);
                using var udf = new UdfReader(input);
                var bdmv = FindUdf(udf.GetDirectories(""), "BDMV");
                var playlistDir = FindUdf(udf.GetDirectories(bdmv), "PLAYLIST");
                var streamDir = FindUdf(udf.GetDirectories(bdmv), "STREAM");
                var clipDir = FindUdf(udf.GetDirectories(bdmv), "CLIPINF");
                var indexPath = FindUdf(udf.GetFiles(bdmv), "index.bdmv");
                Stage(udf.OpenFile(indexPath, FileMode.Open, FileAccess.Read), Path.Combine(scratch, "BDMV", "index.bdmv"));
                var playlistPath = FindUdf(udf.GetFiles(playlistDir), selectedPlaylist.FileName);
                Stage(udf.OpenFile(playlistPath, FileMode.Open, FileAccess.Read), stagedPlaylist);
                StageClips(selectedPlaylist, scratch,
                    (name, clip) => udf.OpenFile(FindUdf(udf.GetFiles(clip ? clipDir : streamDir), name), FileMode.Open, FileAccess.Read),
                    progress);
            }
            else
            {
                var bdmv = report.BdmvPath ?? throw new InvalidDataException("BDMV-Pfad fehlt.");
                var playlistDir = DirectorySourceAnalyzer.FindEntry(bdmv, "PLAYLIST", true);
                var streamDir = DirectorySourceAnalyzer.FindEntry(bdmv, "STREAM", true);
                var clipDir = DirectorySourceAnalyzer.FindEntry(bdmv, "CLIPINF", true);
                RejectReparsePoints(playlistDir);
                RejectReparsePoints(streamDir);
                RejectReparsePoints(clipDir);
                Stage(OpenDirectoryFile(bdmv, "index.bdmv"), Path.Combine(scratch, "BDMV", "index.bdmv"));
                Stage(OpenDirectoryFile(playlistDir, selectedPlaylist.FileName), stagedPlaylist);
                StageClips(selectedPlaylist, scratch,
                    (name, clip) => OpenDirectoryFile(clip ? clipDir : streamDir, name), progress);
            }

            using (var playlistInput = File.OpenRead(stagedPlaylist))
            {
                var current = new MplsParser().Parse(playlistInput, selectedPlaylist.FileName);
                if (JsonSerializer.Serialize(current) != JsonSerializer.Serialize(selectedPlaylist with { M2tsReferences = [] }))
                    throw new IOException("Die Playlist hat sich seit der Analyse geändert. Bitte erneut analysieren.");
            }
            progress?.Report("Spuren mit mkvmerge identifizieren");
            var inputInfo = await IdentifyAsync(mkvmerge, stagedPlaylist);
            if (!inputInfo.IsPlaylist || inputInfo.ChapterCount != selectedPlaylist.Chapters.Count)
                throw new InvalidDataException("mkvmerge hat die Playlist oder ihre Kapitel nicht vollständig erkannt.");
            var audioIds = ResolveTracks(inputInfo, "audio", audio);
            var subtitleIds = ResolveTracks(inputInfo, "subtitles", subtitles);
            if (!inputInfo.Tracks.Any(track => track.Type == "video"))
                throw new InvalidDataException("mkvmerge hat keine Videospur erkannt.");
            var temporaryOutput = Path.Combine(scratch, "output.mkv");
            var arguments = new List<string> { "-o", temporaryOutput };
            if (audioIds.Length == 0) arguments.Add("--no-audio");
            else { arguments.Add("--audio-tracks"); arguments.Add(string.Join(",", audioIds)); }
            if (subtitleIds.Length == 0) arguments.Add("--no-subtitles");
            else { arguments.Add("--subtitle-tracks"); arguments.Add(string.Join(",", subtitleIds)); }
            arguments.Add(stagedPlaylist);
            progress?.Report("MKV verlustfrei muxen");
            await RunAsync(mkvmerge, arguments);
            progress?.Report("MKV mit mkvmerge prüfen");
            var outputInfo = await IdentifyAsync(mkvmerge, temporaryOutput);
            if (!outputInfo.Tracks.Any(track => track.Type == "video")
                || outputInfo.Tracks.Count(track => track.Type == "audio") != audioIds.Length
                || outputInfo.Tracks.Count(track => track.Type == "subtitles") != subtitleIds.Length
                || outputInfo.ChapterCount != selectedPlaylist.Chapters.Count
                || outputInfo.DurationNanoseconds is not long duration
                || Math.Abs(duration / 1_000_000_000d - selectedPlaylist.DurationSeconds) > 2)
                throw new InvalidDataException("Die erzeugte MKV enthält nicht die erwarteten Spuren, Kapitel oder die erwartete Laufzeit.");
            File.Move(temporaryOutput, target);
        }
        finally
        {
            Directory.Delete(scratch, true);
        }
    }

    private static bool IsWithin(string path, string root)
    {
        path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        return path.Equals(root, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    private static void RejectReparsePoints(string path)
    {
        var current = Path.GetFullPath(path);
        var root = Path.GetPathRoot(current);
        while (!string.Equals(current, root, StringComparison.OrdinalIgnoreCase))
        {
            if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Quell- und Zielverzeichnis dürfen keine Verweise enthalten.");
            current = Path.GetDirectoryName(current) ?? throw new IOException("Pfadprüfung fehlgeschlagen.");
        }
    }

    private static string FindUdf(IEnumerable<string> paths, string name)
    {
        var matches = paths.Where(path => string.Equals(
            path[(path.LastIndexOfAny(['\\', '/']) + 1)..], name, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
        return matches.Length == 1 ? matches[0]
            : throw new InvalidDataException($"ISO-Eintrag fehlt oder ist mehrdeutig: {name}");
    }

    private static Stream OpenDirectoryFile(string directory, string name)
    {
        var path = DirectorySourceAnalyzer.FindEntry(directory, name, false);
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new IOException($"Quelldatei ist ein Verweis: {path}");
        return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
    }

    private static void StageClips(MplsPlaylistAnalysis playlist, string scratch, Func<string, bool, Stream> open, IProgress<string>? progress)
    {
        if (playlist.Clips.Count == 0 || playlist.PlaybackType != 1
            || playlist.Clips.Any(clip => clip.StillMode != 0 || clip.AlternateAngles.Count != 0
                || clip.ClipId.Length != 5 || clip.ClipId.Any(c => c is < '0' or > '9')
                || !string.Equals(clip.ClipCodec, "M2TS", StringComparison.OrdinalIgnoreCase)))
            throw new NotSupportedException("Leere Playlists, andere Clips als M2TS, Zufallswiedergabe, Stillstände und alternative Winkel werden beim Remux noch nicht unterstützt.");
        foreach (var clip in playlist.Clips.Select(item => item.ClipId).Distinct(StringComparer.Ordinal))
        {
            progress?.Report($"Clip {clip} lesend vorbereiten");
            Stage(open(clip + ".clpi", true), Path.Combine(scratch, "BDMV", "CLIPINF", clip + ".clpi"));
            Stage(open(clip + ".m2ts", false), Path.Combine(scratch, "BDMV", "STREAM", clip + ".m2ts"));
        }
    }

    private static void Stage(Stream input, string target)
    {
        using (input)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            using var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            input.CopyTo(output, 1024 * 1024);
        }
    }

    private static void ValidateSelection(MplsPlaylistAnalysis playlist, IReadOnlyList<MplsStream> audio, IReadOnlyList<MplsStream> subtitles)
    {
        if (audio.Select(track => track.Pid).Distinct().Count() != audio.Count
            || subtitles.Select(track => track.Pid).Distinct().Count() != subtitles.Count)
            throw new InvalidDataException("Ausgewählte Spuren enthalten eine mehrdeutige oder doppelte PID.");
        foreach (var clip in playlist.Clips)
        {
            if (audio.Any(track => track.Role != "PrimaryAudio" || !clip.AudioStreams.Contains(track))
                || subtitles.Any(track => track.Role != "PrimarySubtitle" || !clip.SubtitleStreams.Contains(track)))
                throw new NotSupportedException("Ausgewählte Spuren müssen in jedem PlayItem eindeutig und unverändert vorhanden sein.");
        }
    }

    private static int[] ResolveTracks(Identification info, string type, IReadOnlyList<MplsStream> selected)
    {
        return selected.Select(track =>
        {
            var matches = info.Tracks.Where(item => item.Type == type && item.StreamId == track.Pid).ToArray();
            return matches.Length == 1 ? matches[0].Id
                : throw new InvalidDataException($"Ausgewählte PID 0x{track.Pid:X4} wurde von mkvmerge nicht eindeutig erkannt.");
        }).ToArray();
    }

    private static async Task<Identification> IdentifyAsync(string executable, string file)
    {
        var json = await RunAsync(executable, ["-J", file]);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var container = root.GetProperty("container");
        if (!container.GetProperty("recognized").GetBoolean() || !container.GetProperty("supported").GetBoolean())
            throw new InvalidDataException($"mkvmerge unterstützt die Eingabe nicht: {file}");
        var properties = container.GetProperty("properties");
        var tracks = root.GetProperty("tracks").EnumerateArray().Select(track =>
        {
            var properties = track.GetProperty("properties");
            return new IdentifiedTrack(track.GetProperty("id").GetInt32(), track.GetProperty("type").GetString() ?? "",
                properties.TryGetProperty("stream_id", out var id) ? id.GetInt32() : null);
        }).ToArray();
        var chapters = root.TryGetProperty("chapters", out var chapterArray)
            ? chapterArray.EnumerateArray().Sum(chapter => chapter.GetProperty("num_entries").GetInt32()) : 0;
        var isPlaylist = properties.TryGetProperty("playlist", out var playlist) && playlist.GetBoolean();
        long? duration = properties.TryGetProperty("duration", out var durationValue) ? durationValue.GetInt64() : null;
        return new Identification(tracks, chapters, isPlaylist, duration);
    }

    private static async Task<string> RunAsync(string executable, IEnumerable<string> arguments)
    {
        var start = new ProcessStartInfo(executable) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        foreach (var key in new[] { "MKVMERGE_DEBUG", "MKVTOOLNIX_DEBUG", "MTX_DEBUG", "MKVMERGE_ENGAGE", "MKVTOOLNIX_ENGAGE", "MTX_ENGAGE" })
            start.Environment.Remove(key);
        using var process = Process.Start(start) ?? throw new IOException("mkvmerge konnte nicht gestartet werden.");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        var output = await stdout;
        var error = await stderr;
        if (process.ExitCode != 0)
            throw new IOException($"mkvmerge meldet Exitcode {process.ExitCode}:\n{output}\n{error}");
        return output;
    }

    private sealed record IdentifiedTrack(int Id, string Type, int? StreamId);
    private sealed record Identification(IdentifiedTrack[] Tracks, int ChapterCount, bool IsPlaylist, long? DurationNanoseconds);
}
