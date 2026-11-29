namespace ER.MkvRemux.Domain;

public enum SourceKind
{
    BdmvDirectory,
    MountedDrive,
    Iso
}

public sealed record DiscSource(SourceKind Kind, string Path);

public sealed record DiscStructure(
    string BdmvPath,
    IReadOnlyList<string> PlaylistFiles,
    int StreamCount,
    int ClipInfoCount)
{
    public int PlaylistCount => PlaylistFiles.Count;
}
