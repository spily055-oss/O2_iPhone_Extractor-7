using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Text;

namespace O2_iPhone_Extractor.Services;

public sealed class ToolRunner
{
    private readonly string _tools;
    public ToolRunner(string baseDir) => _tools = Path.Combine(baseDir, "tools");

    public async Task<(int ExitCode, string Output)> RunAsync(string exe, string args, CancellationToken ct = default)
    {
        var path = Path.Combine(_tools, exe);
        if (!File.Exists(path))
            throw new FileNotFoundException($"Required tool not found: {path}");

        var psi = new ProcessStartInfo
        {
            FileName = path,
            Arguments = args,
            WorkingDirectory = _tools,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        using var process = new Process { StartInfo = psi };
        try
        {
            if (!process.Start())
                throw new InvalidOperationException($"Could not start {exe}.");

            // Read both streams asynchronously to prevent pipe-buffer deadlocks.
            var stdoutTask = process.StandardOutput.ReadToEndAsync();
            var stderrTask = process.StandardError.ReadToEndAsync();
            try
            {
                await process.WaitForExitAsync(ct);
            }
            catch (OperationCanceledException)
            {
                try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch { }
                throw;
            }

            var stdout = await stdoutTask;
            var stderr = await stderrTask;
            return (process.ExitCode, JoinOutput(stdout, stderr));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new InvalidOperationException($"Failed while running {exe}: {ex.Message}", ex);
        }
    }

    private static string JoinOutput(string stdout, string stderr)
    {
        if (string.IsNullOrWhiteSpace(stdout)) return stderr;
        if (string.IsNullOrWhiteSpace(stderr)) return stdout;
        return stdout.TrimEnd() + Environment.NewLine + "[stderr]" + Environment.NewLine + stderr;
    }

    public static string Q(string s) => "\"" + s.Replace("\"", "\\\"") + "\"";
}
