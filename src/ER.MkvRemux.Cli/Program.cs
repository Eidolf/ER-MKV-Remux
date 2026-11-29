using ER.MkvRemux.Domain;
using ER.MkvRemux.Infrastructure;
using Microsoft.Extensions.Logging;

using var loggerFactory = LoggerFactory.Create(builder =>
    builder.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace));
var logger = loggerFactory.CreateLogger("ER.MkvRemux");

if (args.Length != 3 || args[0] != "analyze")
{
    Console.Error.WriteLine("Verwendung: ER.MkvRemux.Cli analyze <bdmv|drive|iso> <Pfad>");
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
    var message = ex is InvalidDataException or NotSupportedException
        ? ex.Message
        : "Quelle nicht lesbar oder Pfad ungültig.";
    logger.LogError("{ErrorType}: {Message}", ex.GetType().Name, message);
    return 1;
}
