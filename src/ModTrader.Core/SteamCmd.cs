using System.Diagnostics;
using System.Formats.Tar;
using System.IO.Compression;
using System.Runtime.InteropServices;

namespace ModTrader;

/// <summary>
/// The app's own copy of Valve's SteamCMD, downloaded from Valve's servers into <see cref="Folder"/> when the player agrees, and only ever
/// logged in anonymously. It never reads, copies or runs another SteamCMD, so a SteamCMD that holds someone's saved login is never touched.
/// </summary>
public sealed class SteamCmd(string folder, HttpClient http)
{
    /// <summary>
    /// Where SteamCMD lives.
    /// </summary>
    public string Folder { get; } = folder;

    /// <summary>
    /// Where SteamCMD puts downloaded items (its <c>force_install_dir</c>); the items land under <c>steamapps/workshop/content/233860</c>.
    /// </summary>
    public string DownloadRoot => Path.Combine(Folder, "downloads");

    /// <summary>
    /// The program to start.
    /// </summary>
    public string Executable => Path.Combine(Folder, OperatingSystem.IsWindows() ? "steamcmd.exe" : "steamcmd.sh");

    /// <summary>
    /// Whether SteamCMD has been downloaded.
    /// </summary>
    public bool IsInstalled => File.Exists(Executable);

    /// <summary>
    /// Valve's download for this platform.
    /// </summary>
    public static Uri DownloadUrl => new("https://steamcdn-a.akamaihd.net/client/installer/" + (OperatingSystem.IsWindows() ? "steamcmd.zip"
        : OperatingSystem.IsMacOS() ? "steamcmd_osx.tar.gz" : "steamcmd_linux.tar.gz"));

    /// <summary>
    /// Downloads SteamCMD from Valve and unpacks it into <see cref="Folder"/>. On Windows the program must carry a valid Authenticode
    /// signature from Valve, or it is deleted and an exception thrown.
    /// </summary>
    public async Task InstallAsync(CancellationToken cancel)
    {
        Directory.CreateDirectory(Folder);
        string archive = Path.Combine(Folder, Path.GetFileName(DownloadUrl.AbsolutePath) + ".part");
        try
        {
            await DownloadAsync(archive, cancel);
            Unpack(archive);
        }
        finally
        {
            File.Delete(archive);
        }

        if (!OperatingSystem.IsWindows()) MakeExecutable();
        else if (!ValveSignature.IsValid(Executable))
        {
            File.Delete(Executable);
            throw new InvalidOperationException("The downloaded SteamCMD is not signed by Valve, so it was deleted.");
        }
    }

    /// <summary>
    /// Downloads Workshop item <paramref name="id"/> of Kenshi anonymously. <paramref name="output"/> gets SteamCMD's lines as they come. On
    /// the first run SteamCMD only updates itself and a login can fail on a busy Steam server, so either is run once more.
    /// </summary>
    public async Task<SteamCmdOutcome> DownloadItemAsync(ulong id, Action<string>? output, CancellationToken cancel)
    {
        string[] arguments =
        [
            "+force_install_dir", DownloadRoot, "+login", "anonymous",
            "+workshop_download_item", Kenshi.AppId.ToString(), id.ToString(), "validate", "+quit",
        ];

        var outcome = SteamCmdOutput.Parse(await RunAsync(arguments, output, cancel), id);
        if (outcome.WorthRetrying) outcome = SteamCmdOutput.Parse(await RunAsync(arguments, output, cancel), id);
        return outcome.Downloaded ? outcome with { Folder = ItemFolder(id) } : outcome;
    }

    /// <summary>
    /// Where SteamCMD keeps item <paramref name="id"/>. Used instead of the path in its output, so nothing outside <see cref="DownloadRoot"/>
    /// is ever read.
    /// </summary>
    public string ItemFolder(ulong id) =>
        Path.Combine(DownloadRoot, "steamapps", "workshop", "content", Kenshi.AppId.ToString(), id.ToString());

    /// <summary>
    /// Deletes SteamCMD's copy of an item once it has been installed into the mods folder.
    /// </summary>
    public void DeleteItem(ulong id)
    {
        string folder = ItemFolder(id);
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
    }

    /// <summary>
    /// Saves Valve's archive to <paramref name="path"/>.
    /// </summary>
    async Task DownloadAsync(string path, CancellationToken cancel)
    {
        using var response = await http.GetAsync(DownloadUrl, HttpCompletionOption.ResponseHeadersRead, cancel);
        response.EnsureSuccessStatusCode();
        await using var file = File.Create(path);
        await response.Content.CopyToAsync(file, cancel);
    }

    /// <summary>
    /// Unpacks the zip (Windows) or gzipped tar (Linux, macOS) into <see cref="Folder"/>. Both extractors refuse entries that would land outside it.
    /// </summary>
    void Unpack(string archive)
    {
        if (archive.EndsWith(".zip.part", StringComparison.Ordinal))
        {
            ZipFile.ExtractToDirectory(archive, Folder, overwriteFiles: true);
            return;
        }

        using var file = File.OpenRead(archive);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        TarFile.ExtractToDirectory(gzip, Folder, overwriteFiles: true);
    }

    /// <summary>
    /// Marks the shell script and the binaries it starts as executable (Linux, macOS).
    /// </summary>
    void MakeExecutable()
    {
        if (OperatingSystem.IsWindows()) return;

        foreach (string file in Directory.EnumerateFiles(Folder, "*", SearchOption.AllDirectories))
        {
            if (!file.EndsWith(".sh", StringComparison.Ordinal) && Path.GetExtension(file).Length > 0) continue;

            File.SetUnixFileMode(file, File.GetUnixFileMode(file) | UnixFileMode.UserExecute | UnixFileMode.GroupExecute);
        }
    }

    /// <summary>
    /// Runs SteamCMD with <paramref name="arguments"/> and returns its output lines. Cancelling ends the process and its children.
    /// </summary>
    async Task<List<string>> RunAsync(string[] arguments, Action<string>? output, CancellationToken cancel)
    {
        var start = new ProcessStartInfo(Executable)
        {
            WorkingDirectory = Folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (string argument in arguments) start.ArgumentList.Add(argument);

        using var process = Process.Start(start) ?? throw new InvalidOperationException("SteamCMD could not be started.");
        var lines = new List<string>();
        void Take(string? line)
        {
            if (line is null) return;

            lock (lines) lines.Add(line);
            output?.Invoke(line);
        }
        process.OutputDataReceived += (_, e) => Take(e.Data);
        process.ErrorDataReceived += (_, e) => Take(e.Data);
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        try
        {
            await process.WaitForExitAsync(cancel);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }

        process.WaitForExit();
        lock (lines) return [.. lines];
    }
}

/// <summary>
/// Checks a Windows program's Authenticode signature (<c>WinVerifyTrust</c>) and that Valve signed it.
/// </summary>
static partial class ValveSignature
{
    /// <summary>
    /// Whether <paramref name="path"/> has a valid signature whose signer names Valve.
    /// </summary>
    public static bool IsValid(string path)
    {
        if (!OperatingSystem.IsWindows()) return false;
        if (!WinTrust.Verify(path)) return false;

        try
        {
#pragma warning disable SYSLIB0057 // The signer's certificate of a signed file; no replacement API reads it.
            using var signer = System.Security.Cryptography.X509Certificates.X509Certificate.CreateFromSignedFile(path);
#pragma warning restore SYSLIB0057
            return signer.Subject.Contains("Valve", StringComparison.Ordinal);
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return false;
        }
    }

    /// <summary>
    /// <c>WinVerifyTrust</c> with the generic Authenticode policy, checking the whole chain without revocation lookups (offline-safe).
    /// </summary>
    static partial class WinTrust
    {
        static readonly Guid GenericVerifyV2 = new("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");

        [StructLayout(LayoutKind.Sequential)]
        struct FileInfo
        {
            public uint Size;
            public IntPtr FilePath;
            public IntPtr File;
            public IntPtr KnownSubject;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct TrustData
        {
            public uint Size;
            public IntPtr PolicyCallbackData;
            public IntPtr SipClientData;
            public uint UiChoice;
            public uint RevocationChecks;
            public uint UnionChoice;
            public IntPtr File;
            public uint StateAction;
            public IntPtr StateData;
            public IntPtr UrlReference;
            public uint ProvFlags;
            public uint UiContext;
            public IntPtr SignatureSettings;
        }

        [LibraryImport("wintrust.dll")]
        private static partial int WinVerifyTrust(IntPtr window, ref Guid action, ref TrustData data);

        /// <summary>
        /// Whether the file's embedded signature is valid.
        /// </summary>
        public static bool Verify(string path)
        {
            IntPtr pathPointer = Marshal.StringToHGlobalUni(path);
            IntPtr filePointer = IntPtr.Zero;
            try
            {
                var file = new FileInfo { Size = (uint)Marshal.SizeOf<FileInfo>(), FilePath = pathPointer };
                filePointer = Marshal.AllocHGlobal(Marshal.SizeOf<FileInfo>());
                Marshal.StructureToPtr(file, filePointer, false);

                var data = new TrustData
                {
                    Size = (uint)Marshal.SizeOf<TrustData>(),
                    UiChoice = 2, // WTD_UI_NONE
                    RevocationChecks = 0, // WTD_REVOKE_NONE
                    UnionChoice = 1, // WTD_CHOICE_FILE
                    File = filePointer,
                    StateAction = 0, // WTD_STATEACTION_IGNORE
                    ProvFlags = 0x10, // WTD_REVOCATION_CHECK_NONE
                };
                var action = GenericVerifyV2;
                return WinVerifyTrust(new IntPtr(-1), ref action, ref data) == 0;
            }
            finally
            {
                if (filePointer != IntPtr.Zero) Marshal.FreeHGlobal(filePointer);
                Marshal.FreeHGlobal(pathPointer);
            }
        }
    }
}
