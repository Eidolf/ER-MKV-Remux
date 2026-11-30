using ER.MkvRemux.Domain;

namespace ER.MkvRemux.Infrastructure;

public sealed class DirectoryContentAnalyzer
{
    public IsoAnalysisReport Analyze(string sourcePath)
    {
        var structure = new DirectorySourceAnalyzer().Analyze(new DiscSource(SourceKind.BdmvDirectory, sourcePath));
        var playlistDirectory = DirectorySourceAnalyzer.FindEntry(structure.BdmvPath, "PLAYLIST", true);
        var streamDirectory = DirectorySourceAnalyzer.FindEntry(structure.BdmvPath, "STREAM", true);
        // The shared assessment model is also used for in-memory directory analysis; no report is written.
        var report = new IsoAnalysisReport(Path.GetFullPath(sourcePath), "")
        {
            BdmvPath = structure.BdmvPath,
            BluRayStructureRecognized = true,
            PlaylistCandidates = structure.PlaylistFiles.ToArray(),
            StreamCount = structure.StreamCount,
            ClipInfoCount = structure.ClipInfoCount
        };
        var parser = new MplsParser();
        foreach (var path in Directory.EnumerateFiles(playlistDirectory)
            .Where(path => string.Equals(Path.GetExtension(path), ".mpls", StringComparison.OrdinalIgnoreCase))
            .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(Path.GetFileName, StringComparer.Ordinal))
        {
            try
            {
                using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                report.FilesRead.Add(path);
                report.PlaylistAnalyses.Add(parser.Parse(input, Path.GetFileName(path)));
            }
            catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
            {
                report.PlaylistErrors.Add(new MplsAnalysisError(Path.GetFileName(path), ex.ToString()));
            }
        }

        IsoSourceAnalyzer.AnalyzeReferencedStreams(
            Directory.EnumerateFiles(streamDirectory),
            path => new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read),
            report, report.FilesRead);
        report.PlaylistCandidateAssessments.AddRange(new PlaylistCandidateAnalyzer().Analyze(report));
        if (report.PlaylistErrors.Count > 0 || report.M2tsErrors.Count > 0)
            report.Error = $"{report.PlaylistErrors.Count} MPLS- und {report.M2tsErrors.Count} M2TS-Analysefehler.";
        else
            report.Success = true;
        return report;
    }
}
