using Microsoft.Win32;
using O2_iPhone_Extractor.Models;
using O2_iPhone_Extractor.Services;
using System.Collections.ObjectModel;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
namespace O2_iPhone_Extractor;
public partial class MainWindow : Window
{
    private readonly ToolRunner _runner = new(AppContext.BaseDirectory);
    private readonly DirectSyslogScanner _directScanner = new(AppContext.BaseDirectory);
    private readonly ObservableCollection<ResultItem> _emails = new();
    private readonly Dictionary<string, int> _allEmails = new(StringComparer.OrdinalIgnoreCase);
    private readonly ObservableCollection<ResultItem> _phones = new();
    private CancellationTokenSource? _scanCts;
    private string? _udid;
    public MainWindow()
    {
        InitializeComponent(); EmailGrid.ItemsSource = _emails; PhoneGrid.ItemsSource = _phones;
        RevealCheck.Checked += (_, _) => RefreshDisplays(); RevealCheck.Unchecked += (_, _) => RefreshDisplays();
        foreach (var check in new[] { GmailCheck, HotmailCheck, OutlookCheck, YahooCheck, IcloudCheck })
        {
            check.Checked += (_, _) => ApplyEmailFilters();
            check.Unchecked += (_, _) => ApplyEmailFilters();
        }
        Loaded += async (_, _) => await RefreshDevices();
    }

    private void MinimizeWindow_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void MaximizeWindow_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void CloseWindow_Click(object sender, RoutedEventArgs e) => Close();

    private static void OpenSocialLink(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show("Could not open the link: " + ex.Message,
                "O2 iPhone Extractor", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Facebook_Click(object sender, RoutedEventArgs e) => OpenSocialLink("https://www.facebook.com/Ahmed.GSM.Ly/");
    private void Telegram_Click(object sender, RoutedEventArgs e) => OpenSocialLink("https://t.me/spider_unlocker");
    private void WhatsApp_Click(object sender, RoutedEventArgs e) => OpenSocialLink("https://wa.me/218910049258");
    private void Website_Click(object sender, RoutedEventArgs e) => OpenSocialLink("https://spider-unlocker.com/");

    private void Log(string s) { Dispatcher.Invoke(() => { LogBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {s}{Environment.NewLine}"); LogBox.ScrollToEnd(); }); }
    private async Task RefreshDevices()
    {
        try { var r = await _runner.RunAsync("idevice_id.exe", "-l"); DeviceCombo.ItemsSource = r.Output.Split(new[] {'\r','\n'}, StringSplitOptions.RemoveEmptyEntries).Distinct().ToList(); if (DeviceCombo.Items.Count > 0) DeviceCombo.SelectedIndex = 0; Log(DeviceCombo.Items.Count == 0 ? "No device detected. Unlock iPhone and tap Trust if prompted." : $"Found {DeviceCombo.Items.Count} device(s)."); }
        catch (Exception ex) { Log(ex.Message); }
    }
    private async void RefreshButton_Click(object sender, RoutedEventArgs e) => await RefreshDevices();
    private string? SelectedUdid() => DeviceCombo.SelectedItem as string;
    private async void InfoButton_Click(object sender, RoutedEventArgs e)
    {
        var id = SelectedUdid(); if (id == null) { Log("Connect and select an iPhone first."); return; }
        try { var r = await _runner.RunAsync("ideviceinfo.exe", $"-u {ToolRunner.Q(id)}"); System.Windows.MessageBox.Show(r.Output, "Device information", MessageBoxButton.OK, MessageBoxImage.Information); }
        catch (Exception ex) { Log(ex.Message); }
    }
    private async void ScanButton_Click(object sender, RoutedEventArgs e)
    {
        var id = SelectedUdid();
        if (id == null) { Log("Connect and select an iPhone first."); return; }
        if (_scanCts != null) { _scanCts.Cancel(); return; }
        _scanCts = new CancellationTokenSource();
        SetBusy(true); Progress.IsIndeterminate = true; _emails.Clear(); _allEmails.Clear(); _phones.Clear();
        try
        {
            Log("Starting Direct Scan over USB. Keep the iPhone unlocked and connected.");
            var result = await _directScanner.ScanAsync(id, Log, TimeSpan.FromSeconds(90), _scanCts.Token);
            foreach (var pair in result.Emails) _allEmails[pair.Key] = pair.Value;
            ApplyEmailFilters();
            foreach (var pair in result.Phones.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
                _phones.Add(new ResultItem { Value = pair.Key, Display = pair.Key, Occurrences = pair.Value });
            RefreshDisplays();
            CountText.Text = $"{_emails.Count} unique emails ({_emails.Sum(x => x.Occurrences)} occurrences) · {_phones.Count} unique phone numbers";
            Log("Direct Scan complete.");
        }
        catch (OperationCanceledException) { Log("Direct Scan cancelled."); }
        catch (Exception ex) { Log("Direct Scan failed: " + ex.Message); }
        finally { _scanCts.Dispose(); _scanCts = null; Progress.IsIndeterminate = false; SetBusy(false); }
    }
    private bool IsDomainEnabled(string email)
    {
        var domain = email[(email.LastIndexOf('@') + 1)..];
        return domain switch
        {
            "gmail.com" => GmailCheck.IsChecked == true,
            "hotmail.com" => HotmailCheck.IsChecked == true,
            "outlook.com" => OutlookCheck.IsChecked == true,
            "yahoo.com" => YahooCheck.IsChecked == true,
            "icloud.com" => IcloudCheck.IsChecked == true,
            _ => false
        };
    }
    private void ApplyEmailFilters()
    {
        if (GmailCheck == null) return;
        _emails.Clear();
        foreach (var pair in _allEmails.Where(x => IsDomainEnabled(x.Key)).OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
            _emails.Add(new ResultItem { Value = pair.Key, Display = RevealCheck.IsChecked == true ? pair.Key : Mask(pair.Key), Occurrences = pair.Value });
        CountText.Text = $"{_emails.Count} unique emails ({_emails.Sum(x => x.Occurrences)} occurrences) · {_phones.Count} unique phone numbers";
    }
    private void RefreshDisplays() { bool show = RevealCheck.IsChecked == true; foreach (var x in _emails) x.Display = show ? x.Value : Mask(x.Value); foreach (var x in _phones) x.Display = show ? x.Value : Mask(x.Value); EmailGrid.Items.Refresh(); PhoneGrid.Items.Refresh(); }
    private static string Mask(string s) { if (s.Contains('@')) { var p = s.Split('@'); return (p[0].Length <= 2 ? "••" : p[0][..2] + "••••") + "@" + p[1]; } var digits = new string(s.Where(char.IsDigit).ToArray()); return digits.Length < 4 ? "••••" : "••••••" + digits[^4..]; }
    private void CopyAll_Click(object sender, RoutedEventArgs e) { var text = "EMAILS\r\n" + string.Join("\r\n", _emails.Select(x => x.Value)) + "\r\n\r\nPHONE NUMBERS\r\n" + string.Join("\r\n", _phones.Select(x => x.Value)); if (_emails.Count + _phones.Count == 0) { Log("There are no results to copy."); return; } System.Windows.Clipboard.SetText(text); Log("All results copied to clipboard."); }
    private void SetBusy(bool busy) { RefreshButton.IsEnabled = InfoButton.IsEnabled = !busy; ScanButton.IsEnabled = true; ScanButton.Content = busy ? "■  Stop scan" : "⌕  Start Direct Scan"; }
}
