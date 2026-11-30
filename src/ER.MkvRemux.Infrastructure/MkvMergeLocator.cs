using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace ER.MkvRemux.Infrastructure;

public sealed record MkvMergeInstallation(string Path, string Version);

public static partial class MkvMergeLocator
{
    public const string DownloadUrl = "https://mkvtoolnix.download/downloads.html#windows";
    private const string ExecutableName = "mkvmerge.exe";

    public static IReadOnlyList<string> CandidatePaths(string? configuredPath)
    {
        var candidates = new List<string>();
        if (!string.IsNullOrWhiteSpace(configuredPath))
            candidates.Add(configuredPath);
        candidates.Add(Path.Combine(AppContext.BaseDirectory, ExecutableName));
        foreach (var directory in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
            AddDirectory(candidates, directory.Trim().Trim('"'));
        foreach (var folder in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 })
            AddDirectory(candidates, Path.Combine(Environment.GetFolderPath(folder), "MKVToolNix"));
        AddDirectory(candidates, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "MKVToolNix"));
        AddDirectory(candidates, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "scoop", "apps", "mkvtoolnix", "current"));
        if (OperatingSystem.IsWindows())
            foreach (var directory in RegistryInstallDirectories())
                AddDirectory(candidates, directory);
        return candidates
            .Where(path => Path.IsPathFullyQualified(path) && File.Exists(path))
            .Select(Path.GetFullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static async Task<MkvMergeInstallation?> FindAsync(string? configuredPath, CancellationToken cancellationToken = default)
    {
        foreach (var candidate in CandidatePaths(configuredPath))
        {
            try
            {
                return await VerifyAsync(candidate, cancellationToken);
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or TimeoutException)
            {
            }
        }
        return null;
    }

    public static async Task<MkvMergeInstallation> VerifyAsync(string path, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException("mkvmerge.exe wurde nicht gefunden.", fullPath);
        var start = new ProcessStartInfo(fullPath)
        {
            UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true
        };
        start.ArgumentList.Add("--version");
        using var process = Process.Start(start) ?? throw new IOException("mkvmerge konnte nicht gestartet werden.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        var stdout = process.StandardOutput.ReadToEndAsync(timeout.Token);
        var stderr = process.StandardError.ReadToEndAsync(timeout.Token);
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            if (cancellationToken.IsCancellationRequested) throw;
            throw new TimeoutException("mkvmerge hat nicht rechtzeitig auf --version geantwortet.");
        }
        var output = await stdout;
        await stderr;
        var match = VersionPattern().Match(output);
        if (process.ExitCode != 0 || !match.Success)
            throw new InvalidDataException("Die gewählte Datei meldet sich nicht als mkvmerge aus MKVToolNix.");
        return new MkvMergeInstallation(fullPath, match.Groups[1].Value);
    }

    private static void AddDirectory(List<string> candidates, string directory)
    {
        if (!string.IsNullOrWhiteSpace(directory))
            candidates.Add(Path.Combine(directory, ExecutableName));
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static IEnumerable<string> RegistryInstallDirectories()
    {
        var directories = new List<string>();
        foreach (var hive in new[] { Registry.LocalMachine, Registry.CurrentUser })
        foreach (var root in new[] { @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall" })
        {
            try
            {
                using var uninstall = hive.OpenSubKey(root);
                if (uninstall is null) continue;
                foreach (var name in uninstall.GetSubKeyNames())
                {
                    using var entry = uninstall.OpenSubKey(name);
                    if (entry?.GetValue("DisplayName") is not string displayName
                        || !displayName.StartsWith("MKVToolNix", StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (entry.GetValue("InstallLocation") is string location)
                        directories.Add(location);
                    foreach (var value in new[] { "DisplayIcon", "UninstallString" })
                        if (entry.GetValue(value) is string executable && ExecutableDirectory(executable) is string directory)
                            directories.Add(directory);
                }
            }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
            {
            }
        }
        return directories;
    }

    private static string? ExecutableDirectory(string value)
    {
        var path = value.Trim();
        if (path.StartsWith('"'))
        {
            var end = path.IndexOf('"', 1);
            path = end > 0 ? path[1..end] : path.Trim('"');
        }
        else
        {
            var exe = path.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (exe > 0) path = path[..(exe + 4)];
        }
        var comma = path.LastIndexOf(',');
        if (comma > 0 && !path[(comma + 1)..].Contains('\\')) path = path[..comma];
        try
        {
            return Path.IsPathFullyQualified(path) ? Path.GetDirectoryName(path) : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    [GeneratedRegex(@"^mkvmerge v(\S+)", RegexOptions.Multiline)]
    private static partial Regex VersionPattern();
}

public sealed class UserSettings
{
    public string? MkvMergePath { get; set; }

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ER-MKV-Remux", "settings.json");

    public static UserSettings Load(string path)
    {
        try
        {
            return File.Exists(path)
                ? JsonSerializer.Deserialize<UserSettings>(File.ReadAllText(path)) ?? new UserSettings()
                : new UserSettings();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new UserSettings();
        }
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temporary, path, overwrite: true);
    }
}
