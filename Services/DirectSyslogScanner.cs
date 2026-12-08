using System.IO;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace O2_iPhone_Extractor.Services;

public sealed class DirectSyslogScanner
{
    private static readonly HashSet<string> AllowedDomains = new(StringComparer.OrdinalIgnoreCase)
        { "gmail.com", "hotmail.com", "outlook.com", "yahoo.com", "icloud.com" };
    private static readonly Regex EmailRx = new(@"(?<![A-Z0-9.!#$%&'*+/=?^_`{|}~-])[A-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[A-Z0-9.-]+\.[A-Z]{2,}(?![A-Z0-9-])", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex PhoneRx = new(@"(?<!\d)(?:\+?\d[\d ()-]{5,}\d)(?!\d)", RegexOptions.Compiled);
    private readonly string _tools;
    public DirectSyslogScanner(string baseDir) => _tools = Path.Combine(baseDir, "tools");

    public async Task<(Dictionary<string,int> Emails, Dictionary<string,int> Phones)> ScanAsync(string udid, Action<string> log, TimeSpan duration, CancellationToken ct)
    {
        var exe = Path.Combine(_tools, "idevicesyslog.exe");
        if (!File.Exists(exe)) throw new FileNotFoundException("idevicesyslog.exe was not found in the tools folder.", exe);
        var emails = new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
        var phones = new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
        var psi = new ProcessStartInfo { FileName = exe, WorkingDirectory = _tools, UseShellExecute = false,
            RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
        psi.ArgumentList.Add("-u"); psi.ArgumentList.Add(udid);
        using var p = new Process { StartInfo = psi, EnableRaisingEvents = true };
        var gate = new object();
        void Parse(string? line)
        {
            if (string.IsNullOrEmpty(line)) return;
            lock (gate)
            {
                foreach (Match m in EmailRx.Matches(line))
                {
                    var value = m.Value.TrimEnd('.', ',', ';', ':', ')', ']');
                    var at = value.LastIndexOf('@');
                    if (at <= 0 || !AllowedDomains.Contains(value[(at+1)..])) continue;
                    emails[value] = emails.TryGetValue(value, out var n) ? n + 1 : 1;
                }
                foreach (Match m in PhoneRx.Matches(line))
                {
                    var value = Regex.Replace(m.Value, @"\s+", " ").Trim();
                    var digits = value.Count(char.IsDigit);
                    if (digits is >= 7 and <= 16) phones[value] = phones.TryGetValue(value, out var n) ? n + 1 : 1;
                }
            }
        }
        p.OutputDataReceived += (_, e) => Parse(e.Data);
        p.ErrorDataReceived += (_, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) log("Device log: " + e.Data); };
        if (!p.Start()) throw new InvalidOperationException("Could not start idevicesyslog.");
        p.BeginOutputReadLine(); p.BeginErrorReadLine();
        log($"Live diagnostic scan started for selected device ({duration.TotalSeconds:0} seconds).");
        try { await Task.Delay(duration, ct); }
        finally
        {
            try { if (!p.HasExited) p.Kill(entireProcessTree: true); } catch { }
            try { await p.WaitForExitAsync(CancellationToken.None); } catch { }
        }
        log("Live diagnostic capture ended. Results are only addresses/numbers visible in accessible log lines; they do not confirm account ownership or sign-in status.");
        lock (gate) return (emails, phones);
    }
}
