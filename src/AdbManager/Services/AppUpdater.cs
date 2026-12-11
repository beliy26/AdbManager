using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace AdbManager.Services;

internal sealed class AppUpdater : IDisposable
{
    private readonly string _staging;
    private bool _handedOff;

    private AppUpdater(string staging) => _staging = staging;

    public static bool CanInstall =>
        string.Equals(Path.GetFileName(Environment.ProcessPath), "AdbManager.exe", StringComparison.OrdinalIgnoreCase)
        && File.Exists(Path.Combine(AppContext.BaseDirectory, "coreclr.dll"))
        && File.Exists(Path.Combine(AppContext.BaseDirectory, "AdbManager.pri"));

    public static async Task<AppUpdater> PrepareAsync(UpdateAsset asset, CancellationToken ct)
    {
        var staging = Path.Combine(AppContext.BaseDirectory, $".adbm-update-{Guid.NewGuid():N}");
        Directory.CreateDirectory(staging);
        var updater = new AppUpdater(staging);
        try
        {
            var archive = Path.Combine(staging, "update.zip");
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromMinutes(10));
            using var http = new HttpClient();
            using var response = await http.GetAsync(asset.Url, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            response.EnsureSuccessStatusCode();
            await using (var source = await response.Content.ReadAsStreamAsync(timeout.Token))
            await using (var output = File.Create(archive))
            {
                var buffer = new byte[81920];
                int count;
                while ((count = await source.ReadAsync(buffer, timeout.Token)) > 0)
                {
                    if (output.Length + count > asset.Size) throw new InvalidDataException();
                    await output.WriteAsync(buffer.AsMemory(0, count), timeout.Token);
                }
                if (output.Length != asset.Size) throw new InvalidDataException();
                output.Position = 0;
                var hash = await SHA256.HashDataAsync(output, timeout.Token);
                if (!Convert.ToHexString(hash).Equals(asset.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException();
            }

            var payload = Path.Combine(staging, "payload");
            await Task.Run(() => ZipFile.ExtractToDirectory(archive, payload), ct);
            ct.ThrowIfCancellationRequested();
            if (!File.Exists(Path.Combine(payload, "AdbManager.exe"))
                || !File.Exists(Path.Combine(payload, "AdbManager.pri"))
                || !File.Exists(Path.Combine(payload, "coreclr.dll")))
                throw new InvalidDataException();
            File.Delete(archive);
            return updater;
        }
        catch
        {
            updater.Dispose();
            throw;
        }
    }

    public void Restart()
    {
        var executable = Environment.ProcessPath!;
        var install = Path.GetDirectoryName(executable)!;
        var pathHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(install.ToUpperInvariant())));
        using var currentExe = File.OpenRead(executable);
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,
            "WindowsPowerShell", "v1.0", "powershell.exe"))
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = install
        };
        foreach (var argument in new[] { "-NoLogo", "-NoProfile", "-NonInteractive", "-EncodedCommand",
                     Convert.ToBase64String(Encoding.Unicode.GetBytes(ApplyScript)) })
            start.ArgumentList.Add(argument);
        start.Environment["ADBM_UPDATE_STAGE"] = _staging;
        start.Environment["ADBM_UPDATE_EXE"] = executable;
        start.Environment["ADBM_UPDATE_HASH"] = Convert.ToHexString(SHA256.HashData(currentExe));
        start.Environment["ADBM_UPDATE_MUTEX"] = $"Local\\AdbManager-Update-{pathHash}";
        start.Environment["ADBM_UPDATE_PID"] = Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        using var process = Process.Start(start) ?? throw new InvalidOperationException();
        _handedOff = true;
    }

    public void Dispose()
    {
        if (_handedOff) return;
        try { Directory.Delete(_staging, recursive: true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    // Отдельный процесс ждёт освобождения файлов WinUI и возвращает заменённые файлы при ошибке.
    private const string ApplyScript = """
        $ErrorActionPreference = 'Stop'
        $stage = $env:ADBM_UPDATE_STAGE
        $exe = $env:ADBM_UPDATE_EXE
        $install = [IO.Path]::GetDirectoryName($exe)
        $payload = Join-Path $stage 'payload'
        $backup = Join-Path $stage 'backup'
        $mutex = [Threading.Mutex]::new($false, $env:ADBM_UPDATE_MUTEX)
        $locked = $false
        $installed = [Collections.Generic.List[string]]::new()
        $saved = [Collections.Generic.List[string]]::new()
        $restoreFailed = $false
        try {
            $app = Get-Process -Id $env:ADBM_UPDATE_PID -ErrorAction SilentlyContinue
            if ($app -and -not $app.WaitForExit(60000)) { return }
            try { $locked = $mutex.WaitOne(60000) }
            catch [Threading.AbandonedMutexException] { $locked = $true }
            if (-not $locked) { return }
            if ((Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash -ne $env:ADBM_UPDATE_HASH) {
                throw 'The installation changed while the update was pending.'
            }
            foreach ($file in [IO.Directory]::GetFiles($payload, '*', [IO.SearchOption]::AllDirectories)) {
                $relative = $file.Substring($payload.Length + 1)
                $target = Join-Path $install $relative
                $original = Join-Path $backup $relative
                $directory = [IO.Path]::GetDirectoryName($target)
                for ($parent = $directory; $parent -ne $install; $parent = [IO.Path]::GetDirectoryName($parent)) {
                    if ([IO.Directory]::Exists($parent) -and
                        ([IO.File]::GetAttributes($parent) -band [IO.FileAttributes]::ReparsePoint)) {
                        throw 'An update directory is a reparse point.'
                    }
                }
                [void][IO.Directory]::CreateDirectory($directory)
                if ([IO.File]::Exists($target)) {
                    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($original))
                    [IO.File]::Move($target, $original)
                    $saved.Add($relative)
                }
                [IO.File]::Move($file, $target)
                $installed.Add($target)
            }
            Start-Process -FilePath $exe -WorkingDirectory $install
        }
        catch {
            foreach ($file in $installed) {
                try { [IO.File]::Delete($file) } catch { $restoreFailed = $true }
            }
            foreach ($relative in $saved) {
                try { [IO.File]::Move((Join-Path $backup $relative), (Join-Path $install $relative)) }
                catch { $restoreFailed = $true }
            }
            if (-not $restoreFailed) {
                Start-Process -FilePath $exe -WorkingDirectory $install -ArgumentList '--update-failed'
            }
        }
        finally {
            if ($locked) { $mutex.ReleaseMutex() }
            $mutex.Dispose()
            if (-not $restoreFailed) {
                Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction SilentlyContinue
            }
        }
        """;
}
