using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using TransubPlayer.Localization;
using TransubPlayer.Services;

namespace TransubPlayer;

public partial class MainWindow
{
    private void RefreshHealthIndicator()
    {
        if (HealthDot is null || HealthButton is null) return;
        var status = RuntimeHealth.Probe(_settings);
        // Only show when something needs fixing — green "ok" dot is noise in the caption bar.
        HealthButton.Visibility = status.Level == RuntimeHealthLevel.Ok
            ? Visibility.Collapsed
            : Visibility.Visible;
        if (status.Level == RuntimeHealthLevel.Ok) return;

        HealthDot.Fill = status.Level == RuntimeHealthLevel.Warning
            ? new SolidColorBrush(Color.FromRgb(0xFF, 0xC1, 0x32))
            : new SolidColorBrush(Color.FromRgb(0xE5, 0x39, 0x35));
        HealthDot.ToolTip = RuntimeHealth.Tooltip(status);
        HealthButton.ToolTip = RuntimeHealth.Tooltip(status);
    }

    private void HealthDot_Click(object sender, RoutedEventArgs e)
    {
        var status = RuntimeHealth.Probe(_settings);
        if (status.Level == RuntimeHealthLevel.Ok)
        {
            OpenSettings();
            return;
        }

        if (MpvLocator.Find() is null)
        {
            _ = OfferFetchMpvAsync();
            return;
        }

        if (SetupWizard.ShouldShow(_settings))
        {
            SetupWizardWindow.Show(this, _settings);
            RefreshHealthIndicator();
            return;
        }

        // Missing ASR / translation → Models tab (not Advanced).
        OpenSettings(SettingsWindow.TabModels);
    }

    // Vietnamese fork: no questions — always translate (install MT if needed), always allow model download.
    private Task<bool?> OfferEnglishSourceChoiceAsync() => Task.FromResult<bool?>(true);

    private async Task<bool> ConfirmAsrModelDownloadAsync()
    {
        // Wait for any silent startup install of the same model, then let the open path continue.
        await SetupWizard.InstallGate.WaitAsync().ConfigureAwait(false);
        SetupWizard.InstallGate.Release();
        return true;
    }

    private void ShortcutsHelp_Click(object sender, RoutedEventArgs e)
        => HelpWindow.Show(this, HelpWindow.HelpKind.Shortcuts, _settings);

    private void SubSourceHelp_Click(object sender, RoutedEventArgs e)
        => HelpWindow.Show(this, HelpWindow.HelpKind.SubSource);

    private async void StartPreviewAction_Click(object sender, RoutedEventArgs e)
        => await RetryPreviewCoreAsync();

    private async void SwitchToPreviewAction_Click(object sender, RoutedEventArgs e)
        => await RetryPreviewCoreAsync();

    private async void InstallPresetAction_Click(object sender, RoutedEventArgs e)
        => await InstallPresetAction_ClickAsync();

    private void WaitZhSkip_Click(object sender, RoutedEventArgs e)
        => _preview?.SkipWaitForFirstZh();

    private void WaitSwitchSource_Click(object sender, RoutedEventArgs e)
    {
        _preview?.WaitSwitchToSourceAndResume();
        RefreshModeButtons();
    }

    private void WaitJumpReady_Click(object sender, RoutedEventArgs e)
        => _preview?.WaitJumpToReadyAndResume();
}
