using AdbManager.Models;
using AdbManager.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace AdbManager;

public sealed partial class MainWindow
{
    private async void InstallKeyboard_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedDevice is not { IsOnline: true } device) return;

        InstallKeyboardButton.IsEnabled = false;
        try
        {
            await RunBusyAsync(async () =>
            {
                if ((await GetPropsAsync(device)).Type != DeviceType.Tv)
                {
                    ShowStatus(InfoBarSeverity.Warning, Res.Get("InstallKeyboardButton.Label"), Res.Get("KeyboardTvOnly"));
                    return;
                }

                var leanKey = TvLauncher.LeanKey;
                var choice = new RadioButtons();
                choice.Items.Add(leanKey.Name);
                choice.Items.Add(Res.Get("GboardFromFile"));
                choice.SelectedIndex = 0;
                var description = new TextBlock { TextWrapping = TextWrapping.Wrap, Text = leanKey.Description };
                choice.SelectionChanged += (_, _) => description.Text =
                    choice.SelectedIndex == 0 ? leanKey.Description : Res.Get("GboardFileDescription");
                var activate = new CheckBox { Content = Res.Get("MakeDefaultKeyboard") };
                var panel = new StackPanel { Spacing = 10, MaxWidth = 480 };
                panel.Children.Add(choice);
                panel.Children.Add(description);
                panel.Children.Add(activate);

                var dialog = new ContentDialog
                {
                    XamlRoot = Content.XamlRoot,
                    Title = Res.Get("InstallKeyboardButton.Label"),
                    PrimaryButtonText = Res.Get("KeyboardContinue"),
                    CloseButtonText = Res.Get("Cancel"),
                    Content = panel,
                };
                if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;

                var useLeanKey = choice.SelectedIndex == 0;
                var name = useLeanKey ? leanKey.Name : "Gboard";
                var package = useLeanKey ? leanKey.Package : ApkSignature.GboardPackage;
                string apk;
                if (useLeanKey)
                {
                    ShowStatus(InfoBarSeverity.Informational, Res.Get("Loading"), name);
                    var release = await leanKey.GetLatestAsync(await _adb.GetAbiListAsync(device.Serial));
                    apk = await leanKey.DownloadAsync(release, null);
                    if (!ApkSignature.HasPackage(apk, package))
                    {
                        ShowStatus(InfoBarSeverity.Error, Res.Get("InstallFailed"), Res.Get("LeanKeyWrongPackage"));
                        return;
                    }
                }
                else
                {
                    var picker = CreateOpenPicker();
                    picker.FileTypeFilter.Add(".apk");
                    if (await picker.PickSingleFileAsync() is not { } file) return;
                    apk = file.Path;
                    if (ApkSignature.GboardProblem(apk) is { } problem)
                    {
                        ShowStatus(InfoBarSeverity.Error, Res.Get("InstallFailed"), problem);
                        return;
                    }
                }

                var installed = await _adb.GetInstalledNamesAsync(device.Serial, includeUninstalled: true);
                var journal = await GetJournalAsync(device);
                await journal.EnsureBackupAsync(_adb, device.Serial);
                ShowStatus(InfoBarSeverity.Informational, Res.Get("Installing"), name);
                var result = await _adb.InstallAsync(device.Serial, [apk], allowDowngrade: false, grantPermissions: false);
                if (!result.Success || !result.Text.Contains("Success", StringComparison.Ordinal))
                {
                    ShowStatus(InfoBarSeverity.Error, Res.Get("InstallFailed"), await _adb.DescribeInstallErrorAsync(device.Serial, [apk], result.Text));
                    return;
                }
                if (!installed.Contains(package))
                    journal.Add(new JournalEntry(DateTime.Now, "install", package, name, false));

                AdbResult? switched = null;
                if (activate.IsChecked == true)
                {
                    var previous = await _adb.GetCurrentKeyboardAsync(device.Serial);
                    var target = await _adb.FindKeyboardAsync(device.Serial, package);
                    switched = target is null
                        ? new AdbResult(1, "", Res.Get("KeyboardImeUnavailable"))
                        : await _adb.SetKeyboardAsync(device.Serial, previous is null ? null : target);
                    if (switched.Success && previous != target)
                        journal.Add(new JournalEntry(DateTime.Now, "keyboard", ChangeJournal.KeyboardKey, name, false, previous));
                }

                await ReloadPackagesCoreAsync(device);
                var message = Res.Format("KeyboardInstalledFormat", name);
                if (switched is not null)
                    message += Environment.NewLine + (switched.Success ? Res.Get("KeyboardDefaultChanged") : LastLine(switched.Text));
                ShowStatus(switched?.Success == false ? InfoBarSeverity.Warning : InfoBarSeverity.Success,
                    Res.Get("InstallKeyboardButton.Label"), message);
            });
        }
        finally
        {
            UpdateLauncherButton();
        }
    }
}
