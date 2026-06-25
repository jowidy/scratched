using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Forms = System.Windows.Forms;
using Scratched.App.Services;
using Scratched.Core;
using Scratched.Core.Safety;
using MediaColor = System.Windows.Media.Color;
using WpfMessageBox = System.Windows.MessageBox;

namespace Scratched.App;

public partial class MainWindow : Window
{
    private readonly AppBootstrapper _app;
    private readonly ObservableCollection<string> _runs = new();
    private readonly ObservableCollection<AccountListItem> _accounts = new();
    private readonly ObservableCollection<string> _categories = new();
    private readonly ObservableCollection<UndoListItem> _undoPoints = new();
    private readonly ObservableCollection<OpenLoopListItem> _openLoops = new();
    private Forms.NotifyIcon? _trayIcon;
    private DraftRecord? _currentDraft;
    private OpenLoopItem? _currentDraftLoop;

    public MainWindow(AppBootstrapper app)
    {
        _app = app;
        InitializeComponent();
        RunsList.ItemsSource = _runs;
        AccountsList.ItemsSource = _accounts;
        CategoriesList.ItemsSource = _categories;
        UndoList.ItemsSource = _undoPoints;
        OpenLoopsList.ItemsSource = _openLoops;
        DataRootText.Text = _app.Paths.Root;
        Loaded += async (_, _) =>
        {
            WindowEffects.TryEnableMica(this);
            BuildTrayIcon();
            await RefreshAsync();
        };
    }

    public void OpenSettings()
    {
        MainTabs.SelectedIndex = 6;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (_trayIcon is not null && IsVisible)
        {
            e.Cancel = true;
            Hide();
            _trayIcon.ShowBalloonTip(1800, "Scratched is still running", "Use the tray icon to reopen or exit.", Forms.ToolTipIcon.Info);
            return;
        }

        _trayIcon?.Dispose();
        base.OnClosing(e);
    }

    private async Task RefreshAsync()
    {
        await _app.RunLedger.InitializeAsync(CancellationToken.None);
        var settings = await _app.SettingsStore.LoadAsync(CancellationToken.None);
        var accounts = await _app.AccountRegistry.LoadAsync(CancellationToken.None);
        var categories = await _app.CategoryStore.LoadCategoriesAsync(CancellationToken.None);
        var runs = await _app.RunLedger.GetRecentRunsAsync(12, CancellationToken.None);
        var policy = await _app.PolicyStore.LoadPolicyAsync(CancellationToken.None);
        var state = await _app.StateStore.LoadAsync(CancellationToken.None);

        _accounts.Clear();
        foreach (var account in accounts)
        {
            _accounts.Add(new AccountListItem(account));
        }

        _categories.Clear();
        foreach (var category in categories)
        {
            _categories.Add($"{category.Prefix}  {category.Name}  {category.HexColor}  - {category.Description}");
        }

        _runs.Clear();
        foreach (var run in runs)
        {
            _runs.Add($"{run.StartedAt:g}  {run.Mode}  {run.Summary}");
        }

        _openLoops.Clear();
        foreach (var loop in state.OpenLoops)
        {
            _openLoops.Add(new OpenLoopListItem(loop));
        }

        AccountCountText.Text = accounts.Count.ToString();
        OpenLoopCountText.Text = $"{state.OpenLoops.Count} waiting";
        ProviderText.Text = $"{settings.Provider.Kind} / {settings.Provider.Model}";
        PolicyBox.Text = policy;
        ProviderCombo.SelectedIndex = settings.Provider.Kind == ProviderKind.Anthropic ? 1 : 0;
        ModelBox.Text = settings.Provider.Model;
        ScheduleHourBox.Text = settings.ScheduleHour.ToString();
        ScheduleMinuteBox.Text = settings.ScheduleMinute.ToString();
        NotifyCheckBox.IsChecked = settings.NotifyOnRun;
        StatusText.Text = accounts.Count == 0 ? "Setup needed" : "Ready";
        StatusLight.Fill = accounts.Count == 0
            ? new SolidColorBrush(MediaColor.FromRgb(255, 207, 74))
            : new SolidColorBrush(MediaColor.FromRgb(139, 255, 176));
    }

    private async void DryRunButton_Click(object sender, RoutedEventArgs e)
    {
        await RunSweepAsync(RunMode.DryRun);
    }

    private async void RunButton_Click(object sender, RoutedEventArgs e)
    {
        var result = WpfMessageBox.Show(
            "Run a live sweep? Scratched will only remove Inbox labels after adding recovery labels.",
            "Run Scratched",
            MessageBoxButton.OKCancel,
            MessageBoxImage.Question);
        if (result != MessageBoxResult.OK)
        {
            return;
        }

        await RunSweepAsync(RunMode.Live);
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        await RefreshAsync();
    }

    private void OpenLoopsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (OpenLoopsList.SelectedItem is OpenLoopListItem item)
        {
            DraftContextText.Text = $"Selected: {item.Loop.Thread.Subject} from {item.Loop.Thread.SenderName}";
        }
    }

    private void OpenSelectedLoopButton_Click(object sender, RoutedEventArgs e)
    {
        if (OpenLoopsList.SelectedItem is not OpenLoopListItem item)
        {
            WpfMessageBox.Show("Select an open loop first.", "Scratched", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var url = $"https://mail.google.com/mail/?authuser={Uri.EscapeDataString(item.Loop.Account.Email)}#all/{Uri.EscapeDataString(item.Loop.Thread.ThreadId)}";
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }

    private async void DismissSelectedLoopButton_Click(object sender, RoutedEventArgs e)
    {
        if (OpenLoopsList.SelectedItem is not OpenLoopListItem item)
        {
            WpfMessageBox.Show("Select an open loop first.", "Scratched", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var label = ScratchedLabels.Undo(DateTimeOffset.Now, "manual-" + ScratchedLabels.BuildRunId(DateTimeOffset.Now));
        var category = item.Loop.Decision.CategoryName is null ? null : ScratchedLabels.Category(item.Loop.Decision.CategoryName);
        await _app.MailProvider.ArchiveThreadAsync(item.Loop.Account, item.Loop.Thread, label, category, CancellationToken.None);
        await RemoveOpenLoopAsync(item.Loop.Thread.ThreadId, item.Loop.Account.Id);
        await RefreshAsync();
    }

    private async void DraftSelectedLoopButton_Click(object sender, RoutedEventArgs e)
    {
        if (OpenLoopsList.SelectedItem is not OpenLoopListItem item)
        {
            WpfMessageBox.Show("Select an open loop first.", "Scratched", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        MainTabs.SelectedIndex = 3;
        DraftPreviewBox.Text = "Drafting locally...";
        _currentDraftLoop = item.Loop;
        _currentDraft = await _app.ReplyDrafter.DraftAsync(item.Loop.Account, item.Loop.Thread, null, CancellationToken.None);
        DraftPreviewBox.Text = _currentDraft.Body;
        DraftContextText.Text = $"Draft for {item.Loop.Thread.SenderName} <{item.Loop.Thread.SenderEmail}>. Review before sending.";
    }

    private async void AddAccountButton_Click(object sender, RoutedEventArgs e)
    {
        var email = AccountEmailBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(email))
        {
            WpfMessageBox.Show("Enter the Gmail address first.", "Scratched", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var displayName = string.IsNullOrWhiteSpace(AccountNameBox.Text) ? email : AccountNameBox.Text.Trim();
        var accounts = (await _app.AccountRegistry.LoadAsync(CancellationToken.None)).ToList();
        if (accounts.Any(account => string.Equals(account.Email, email, StringComparison.OrdinalIgnoreCase)))
        {
            WpfMessageBox.Show("That account is already registered.", "Scratched", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        accounts.Add(new AccountProfile(SafeId(email), email, displayName));
        await _app.AccountRegistry.SaveAsync(accounts, CancellationToken.None);
        AccountEmailBox.Clear();
        AccountNameBox.Clear();
        await RefreshAsync();
    }

    private async void ConnectSelectedAccountButton_Click(object sender, RoutedEventArgs e)
    {
        if (AccountsList.SelectedItem is not AccountListItem item)
        {
            WpfMessageBox.Show("Select an account first.", "Scratched", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            StatusText.Text = "Connecting Gmail";
            var profileEmail = await _app.GmailProvider.GetProfileEmailAsync(item.Account, CancellationToken.None);
            WpfMessageBox.Show($"Connected Gmail profile: {profileEmail}", "Scratched", MessageBoxButton.OK, MessageBoxImage.Information);
            StatusText.Text = "Gmail connected";
        }
        catch (Exception ex)
        {
            WpfMessageBox.Show(ex.Message, "Gmail connection failed", MessageBoxButton.OK, MessageBoxImage.Error);
            StatusText.Text = "Setup needed";
        }
    }

    private void OpenGoogleGuideButton_Click(object sender, RoutedEventArgs e)
    {
        Process.Start(new ProcessStartInfo("https://developers.google.com/workspace/guides/create-credentials") { UseShellExecute = true });
    }

    private void OpenAiGuideButton_Click(object sender, RoutedEventArgs e)
    {
        Process.Start(new ProcessStartInfo("https://developers.openai.com/api/docs/quickstart") { UseShellExecute = true });
    }

    private async void SaveCredentialsButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(GoogleJsonBox.Text))
        {
            await _app.SecretStore.SaveSecretAsync("google-client-secret-json", GoogleJsonBox.Text.Trim(), CancellationToken.None);
            GoogleJsonBox.Clear();
        }

        if (!string.IsNullOrWhiteSpace(OpenAiKeyBox.Password))
        {
            await _app.SecretStore.SaveSecretAsync("openai-api-key", OpenAiKeyBox.Password.Trim(), CancellationToken.None);
            OpenAiKeyBox.Clear();
        }

        if (!string.IsNullOrWhiteSpace(AnthropicKeyBox.Password))
        {
            await _app.SecretStore.SaveSecretAsync("anthropic-api-key", AnthropicKeyBox.Password.Trim(), CancellationToken.None);
            AnthropicKeyBox.Clear();
        }

        WpfMessageBox.Show("Credentials saved locally with DPAPI.", "Scratched", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async void SavePolicyButton_Click(object sender, RoutedEventArgs e)
    {
        await _app.PolicyStore.SavePolicyAsync(PolicyBox.Text, CancellationToken.None);
        StatusText.Text = "Rules saved";
    }

    private async void SaveVoiceNoteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDraft is null)
        {
            WpfMessageBox.Show("Generate a draft before saving a voice note.", "Scratched", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (string.Equals(_currentDraft.OriginalBody.Trim(), DraftPreviewBox.Text.Trim(), StringComparison.Ordinal))
        {
            WpfMessageBox.Show("No edit detected yet.", "Scratched", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        await _app.LearningStore.AddNoteAsync(new LearningNote(
            Guid.NewGuid().ToString("N"),
            "draft-edit",
            "User edited draft from: " + _currentDraft.OriginalBody.Trim() + "\nTo: " + DraftPreviewBox.Text.Trim(),
            DateTimeOffset.Now),
            CancellationToken.None);
        StatusText.Text = "Voice note saved";
    }

    private async void SendDraftButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDraft is null || _currentDraftLoop is null)
        {
            WpfMessageBox.Show("Generate and review a draft first.", "Scratched", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var result = WpfMessageBox.Show(
            "Send this reviewed reply through Gmail?",
            "Send reply",
            MessageBoxButton.OKCancel,
            MessageBoxImage.Question);
        if (result != MessageBoxResult.OK)
        {
            return;
        }

        var finalBody = DraftPreviewBox.Text.Trim();
        if (!string.Equals(_currentDraft.OriginalBody.Trim(), finalBody, StringComparison.Ordinal))
        {
            await _app.LearningStore.AddNoteAsync(new LearningNote(
                Guid.NewGuid().ToString("N"),
                "sent-draft-edit",
                "User sent edited draft from: " + _currentDraft.OriginalBody.Trim() + "\nTo: " + finalBody,
                DateTimeOffset.Now),
                CancellationToken.None);
        }

        var gmailDraft = await _app.MailProvider.CreateDraftAsync(
            _currentDraftLoop.Account,
            _currentDraftLoop.Thread.ThreadId,
            finalBody,
            CancellationToken.None);
        await _app.MailProvider.SendDraftAsync(_currentDraftLoop.Account, gmailDraft, CancellationToken.None);
        await RemoveOpenLoopAsync(_currentDraftLoop.Thread.ThreadId, _currentDraftLoop.Account.Id);
        _currentDraft = null;
        _currentDraftLoop = null;
        DraftContextText.Text = "Sent. The loop was removed from local state.";
        await RefreshAsync();
    }

    private async void SaveSettingsButton_Click(object sender, RoutedEventArgs e)
    {
        var current = await _app.SettingsStore.LoadAsync(CancellationToken.None);
        var provider = ProviderCombo.SelectedIndex == 1 ? ProviderKind.Anthropic : ProviderKind.OpenAi;
        var model = string.IsNullOrWhiteSpace(ModelBox.Text)
            ? (provider == ProviderKind.OpenAi ? "gpt-5.4-mini" : "claude-sonnet-4-5")
            : ModelBox.Text.Trim();

        if (!int.TryParse(ScheduleHourBox.Text, out var hour) || hour is < 0 or > 23)
        {
            WpfMessageBox.Show("Schedule hour must be between 0 and 23.", "Scratched", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(ScheduleMinuteBox.Text, out var minute) || minute is < 0 or > 59)
        {
            WpfMessageBox.Show("Schedule minute must be between 0 and 59.", "Scratched", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var updated = current with
        {
            Provider = new ProviderConfig(provider, model, true),
            ScheduleHour = hour,
            ScheduleMinute = minute,
            NotifyOnRun = NotifyCheckBox.IsChecked == true
        };
        await _app.SettingsStore.SaveAsync(updated, CancellationToken.None);
        await RefreshAsync();
    }

    private async void InstallScheduleButton_Click(object sender, RoutedEventArgs e)
    {
        var settings = await _app.SettingsStore.LoadAsync(CancellationToken.None);
        await _app.Scheduler.InstallAsync(settings, CancellationToken.None);
        StatusText.Text = "Schedule installed";
    }

    private async void RemoveScheduleButton_Click(object sender, RoutedEventArgs e)
    {
        await _app.Scheduler.RemoveAsync(CancellationToken.None);
        StatusText.Text = "Schedule removed";
    }

    private async void LoadUndoButton_Click(object sender, RoutedEventArgs e)
    {
        _undoPoints.Clear();
        var accounts = await _app.AccountRegistry.LoadAsync(CancellationToken.None);
        foreach (var account in accounts)
        {
            try
            {
                var points = await _app.MailProvider.GetUndoPointsAsync(account, CancellationToken.None);
                foreach (var point in points)
                {
                    _undoPoints.Add(new UndoListItem(account, point));
                }
            }
            catch (Exception ex)
            {
                _undoPoints.Add(new UndoListItem(account, new UndoPoint(account.Id, "Could not load: " + ex.Message, DateOnly.FromDateTime(DateTime.Today), 0, "")));
            }
        }
    }

    private async void RestoreUndoButton_Click(object sender, RoutedEventArgs e)
    {
        if (UndoList.SelectedItem is not UndoListItem item || !ScratchedLabels.IsUndoLabel(item.Point.LabelName))
        {
            WpfMessageBox.Show("Select a valid undo label first.", "Scratched", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        await _app.MailProvider.RestoreUndoLabelAsync(item.Account, item.Point.LabelName, CancellationToken.None);
        await LoadUndoPointsSilentlyAsync();
    }

    private async Task RunSweepAsync(RunMode mode)
    {
        try
        {
            DryRunButton.IsEnabled = false;
            RunButton.IsEnabled = false;
            RunProgress.Value = 0;
            StatusText.Text = mode == RunMode.DryRun ? "Previewing" : "Running";
            StatusLight.Fill = new SolidColorBrush(MediaColor.FromRgb(70, 217, 255));

            var progress = new Progress<RunProgress>(item =>
            {
                ProgressText.Text = item.Message;
                RunProgress.Maximum = Math.Max(1, item.Total);
                RunProgress.Value = item.Completed;
            });

            var run = await _app.SweepService.RunAsync(mode, progress, CancellationToken.None);
            ProgressText.Text = run.Summary;
            StatusText.Text = "Complete";
            StatusLight.Fill = new SolidColorBrush(MediaColor.FromRgb(139, 255, 176));
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            StatusText.Text = "Error";
            StatusLight.Fill = new SolidColorBrush(MediaColor.FromRgb(255, 100, 124));
            WpfMessageBox.Show(ex.Message, "Scratched run failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            DryRunButton.IsEnabled = true;
            RunButton.IsEnabled = true;
        }
    }

    private async Task LoadUndoPointsSilentlyAsync()
    {
        _undoPoints.Clear();
        var accounts = await _app.AccountRegistry.LoadAsync(CancellationToken.None);
        foreach (var account in accounts)
        {
            var points = await _app.MailProvider.GetUndoPointsAsync(account, CancellationToken.None);
            foreach (var point in points)
            {
                _undoPoints.Add(new UndoListItem(account, point));
            }
        }
    }

    private async Task RemoveOpenLoopAsync(string threadId, string accountId)
    {
        var state = await _app.StateStore.LoadAsync(CancellationToken.None);
        var remaining = state.OpenLoops
            .Where(loop => loop.Thread.ThreadId != threadId || loop.Account.Id != accountId)
            .ToArray();
        await _app.StateStore.SaveAsync(state with { UpdatedAt = DateTimeOffset.Now, OpenLoops = remaining }, CancellationToken.None);
    }

    private void BuildTrayIcon()
    {
        _trayIcon = new Forms.NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application,
            Text = "Scratched",
            Visible = true,
            ContextMenuStrip = new Forms.ContextMenuStrip()
        };
        _trayIcon.ContextMenuStrip.Items.Add("Open", null, (_, _) => ShowFromTray());
        _trayIcon.ContextMenuStrip.Items.Add("Run dry preview", null, async (_, _) => await Dispatcher.InvokeAsync(async () => await RunSweepAsync(RunMode.DryRun)));
        _trayIcon.ContextMenuStrip.Items.Add("Exit", null, (_, _) =>
        {
            _trayIcon.Dispose();
            _trayIcon = null;
            Close();
        });
        _trayIcon.DoubleClick += (_, _) => Dispatcher.Invoke(ShowFromTray);
    }

    private void ShowFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    private static string SafeId(string email)
    {
        return string.Concat(email.ToLowerInvariant().Select(ch => char.IsLetterOrDigit(ch) ? ch : '-')).Trim('-');
    }

    private sealed record UndoListItem(AccountProfile Account, UndoPoint Point)
    {
        public override string ToString()
        {
            return $"{Account.Email}  {Point.Date:yyyy-MM-dd}  {Point.ThreadCount} threads  {Point.LabelName}";
        }
    }

    private sealed record AccountListItem(AccountProfile Account)
    {
        public override string ToString()
        {
            return $"{Account.DisplayName}  <{Account.Email}>  {(Account.Enabled ? "enabled" : "paused")}";
        }
    }

    private sealed record OpenLoopListItem(OpenLoopItem Loop)
    {
        public override string ToString()
        {
            return $"{Loop.Account.Email}  {Loop.Decision.Action}  {Loop.Thread.SenderName}: {Loop.Thread.Subject}  - {Loop.Decision.Reason}";
        }
    }
}
