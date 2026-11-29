using ER.MkvRemux.Application;
using ER.MkvRemux.Domain;

namespace ER.MkvRemux.Infrastructure;

public sealed class DirectorySourceAnalyzer : ISourceAnalyzer
{
    public DiscStructure Analyze(DiscSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(source.Path);

        if (source.Kind == SourceKind.Iso)
        {
            if (!File.Exists(source.Path))
                throw new FileNotFoundException("ISO-Datei nicht gefunden.", source.Path);
            throw new NotSupportedException("ISO-Analyse ist noch nicht implementiert; ein gemountetes Image kann als Verzeichnis untersucht werden.");
        }

        if (source.Kind is not (SourceKind.BdmvDirectory or SourceKind.MountedDrive))
            throw new ArgumentOutOfRangeException(nameof(source), "Unbekannter Quelltyp.");

        var root = Path.GetFullPath(source.Path);
        if (!Directory.Exists(root))
            throw new DirectoryNotFoundException("Quellverzeichnis nicht gefunden.");

        var bdmv = string.Equals(Path.GetFileName(Path.TrimEndingDirectorySeparator(root)), "BDMV", StringComparison.OrdinalIgnoreCase)
            ? root
            : FindEntry(root, "BDMV", directory: true);

        FindEntry(bdmv, "index.bdmv", directory: false);
        FindEntry(bdmv, "MovieObject.bdmv", directory: false);
        var playlist = FindEntry(bdmv, "PLAYLIST", directory: true);
        var stream = FindEntry(bdmv, "STREAM", directory: true);
        var clipInfo = FindEntry(bdmv, "CLIPINF", directory: true);

        return new DiscStructure(
            bdmv,
            Array.AsReadOnly(Directory.EnumerateFiles(playlist)
                .Where(path => string.Equals(Path.GetExtension(path), ".mpls", StringComparison.OrdinalIgnoreCase))
                .Select(path => Path.GetFileName(path.AsSpan()).ToString())
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(name => name, StringComparer.Ordinal)
                .ToArray()),
            CountFiles(stream, ".m2ts"),
            CountFiles(clipInfo, ".clpi"));
    }

    private static string FindEntry(string parent, string name, bool directory)
    {
        var matches = (directory ? Directory.EnumerateDirectories(parent) : Directory.EnumerateFiles(parent))
            .Where(path => string.Equals(Path.GetFileName(path), name, StringComparison.OrdinalIgnoreCase))
            .Take(2)
            .ToArray();

        return matches.Length switch
        {
            1 => matches[0],
            0 => throw new InvalidDataException($"Blu-ray-Struktur unvollständig: {name} fehlt."),
            _ => throw new InvalidDataException($"Blu-ray-Struktur mehrdeutig: {name} kommt mehrfach vor.")
        };
    }

    private static int CountFiles(string directory, string extension) =>
        Directory.EnumerateFiles(directory)
            .Count(path => string.Equals(Path.GetExtension(path), extension, StringComparison.OrdinalIgnoreCase));
}
