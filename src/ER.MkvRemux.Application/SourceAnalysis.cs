using ER.MkvRemux.Domain;

namespace ER.MkvRemux.Application;

public interface ISourceAnalyzer
{
    DiscStructure Analyze(DiscSource source);
}

// Future source adapters can provide readable content without exposing keys to the remuxer.
public interface ISourceContentAccess
{
    ValueTask<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken);
}

public interface ISourceContentProvider
{
    ValueTask<ISourceContentSession> OpenAsync(DiscSource source, CancellationToken cancellationToken);
}

public interface ISourceContentSession : ISourceContentAccess, IAsyncDisposable
{
}

public sealed record TrackSelection(int TrackId);

public sealed record RemuxRequest(
    DiscSource Source,
    string PlaylistId,
    IReadOnlyList<TrackSelection> Tracks,
    string OutputPath);

public interface IMkvRemuxer
{
    Task RemuxAsync(RemuxRequest request, IProgress<double>? progress, CancellationToken cancellationToken);
}
