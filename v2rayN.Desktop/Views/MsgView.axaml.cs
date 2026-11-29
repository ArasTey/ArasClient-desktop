using System.Text.RegularExpressions;
using DialogHostAvalonia;
using ArasClient.Desktop.Common;

namespace ArasClient.Desktop.Views;

public partial class MsgView : ReactiveUserControl<MsgViewModel>
{
    private static readonly Regex LeadingTimestampRegex = new(
        @"^(\[?\d{4}[-/]\d{2}[-/]\d{2}[\sT]\d{2}:\d{2}:\d{2}(?:\.\d+)?\]?\s*|\[\d{2}:\d{2}:\d{2}\]\s*)",
        RegexOptions.Compiled);

    private static readonly Regex CoreFileNameRegex = new(
        @"file\s*name\s*:\s*([^\)\s,;]+)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private string? _lastNormalizedLine;

    public MsgView()
    {
        InitializeComponent();
        txtMsg.TextArea.TextView.Options.EnableHyperlinks = false;

        this.WhenActivated(disposables =>
        {
            this.Bind(ViewModel, vm => vm.MsgFilter, v => v.cmbMsgFilter.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.AutoRefresh, v => v.togAutoRefresh.IsChecked).DisposeWith(disposables);

            ViewModel.ShowMsgInteraction.RegisterHandler(interaction =>
            {
                var msg = interaction.Input;
                ShowMsg(msg);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);
        });

        TextEditorKeywordHighlighter.Attach(txtMsg, Global.LogLevelColors.ToDictionary(
                kv => kv.Key,
                kv => (IBrush)new SolidColorBrush(Color.Parse(kv.Value))
            ));
    }

    private void ShowMsg(object msg)
    {
        var rawText = msg?.ToString();
        if (string.IsNullOrEmpty(rawText))
        {
            return;
        }

        CheckMissingCoreError(rawText);

        var filteredText = DeduplicateConsecutiveLines(rawText);
        if (string.IsNullOrEmpty(filteredText))
        {
            return;
        }

        if (txtMsg.LineCount > ViewModel?.NumMaxMsg)
        {
            ClearMsg();
        }

        txtMsg.AppendText(filteredText);
        if (togScrollToEnd.IsChecked ?? true)
        {
            txtMsg.ScrollToEnd();
            // Let layout finish without a nested dispatcher loop during a native window drag.
            Dispatcher.UIThread.Post(() =>
            {
                if (togScrollToEnd.IsChecked ?? true)
                {
                    txtMsg.ScrollTo(txtMsg.LineCount, 0, AvaloniaEdit.Rendering.VisualYPosition.TextBottom, txtMsg.Bounds.Height, 0);
                }
            }, DispatcherPriority.Background);
        }
    }

    private void CheckMissingCoreError(string text)
    {
        var isMissingCore =
            text.Contains("was not found under the folder", StringComparison.OrdinalIgnoreCase)
            || (text.Contains("Core file", StringComparison.OrdinalIgnoreCase)
                && (text.Contains("not found", StringComparison.OrdinalIgnoreCase)
                    || text.Contains("missing", StringComparison.OrdinalIgnoreCase)));

        if (!isMissingCore)
        {
            return;
        }

        txtCoreAlertTitle.Text = "Core binary missing — Xray/sing-box executable was not found in bin/";
        var match = CoreFileNameRegex.Match(text);
        if (match.Success && !string.IsNullOrWhiteSpace(match.Groups[1].Value))
        {
            var coreName = match.Groups[1].Value.Trim();
            txtCoreAlertDetail.Text = $"Missing executable: {coreName}. Open Core Updater to download it, or place it in the bin/ folder.";
        }
        else
        {
            txtCoreAlertDetail.Text = "Open Core Updater to download the required core or place the executable in the bin/ folder.";
        }

        brdCoreAlert.IsVisible = true;
    }

    private string DeduplicateConsecutiveLines(string text)
    {
        var sb = new StringBuilder(text.Length);
        var index = 0;
        var length = text.Length;

        while (index < length)
        {
            var newlineIndex = text.IndexOf('\n', index);
            var endIndex = newlineIndex >= 0 ? newlineIndex + 1 : length;
            var segment = text[index..endIndex];
            index = endIndex;

            var trimmed = segment.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                sb.Append(segment);
                continue;
            }

            var normalized = LeadingTimestampRegex.Replace(trimmed, string.Empty).Trim();
            if (string.IsNullOrEmpty(normalized))
            {
                normalized = trimmed;
            }

            if (string.Equals(normalized, _lastNormalizedLine, StringComparison.Ordinal))
            {
                continue;
            }

            _lastNormalizedLine = normalized;
            sb.Append(segment);
        }

        return sb.ToString();
    }

    public void ClearMsg()
    {
        _lastNormalizedLine = null;
        txtMsg.Clear();
        txtMsg.AppendText("----- Message cleared -----\n");
    }

    private void btnOpenCoreUpdater_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (TopLevel.GetTopLevel(this) is MainWindow mainWindow
                && mainWindow.ViewModel?.CheckUpdateViewModel is { } checkUpdateVm)
            {
                var checkUpdateView = new CheckUpdateView { ViewModel = checkUpdateVm };
                DialogHost.Show(checkUpdateView);
                AppEvents.HasUpdateNotified.Publish(false);
                return;
            }
        }
        catch
        {
            // Fall through to opening bin/ folder
        }

        try
        {
            var binPath = Utils.GetBinPath("");
            if (!Directory.Exists(binPath))
            {
                Directory.CreateDirectory(binPath);
            }
            ProcUtils.ProcessStart(binPath);
        }
        catch
        {
            // Ignore
        }
    }

    private void btnDismissCoreAlert_Click(object? sender, RoutedEventArgs e)
    {
        brdCoreAlert.IsVisible = false;
    }

    private void menuMsgViewSelectAll_Click(object? sender, RoutedEventArgs e)
    {
        Dispatcher.UIThread.Post(() =>
        {
            txtMsg.TextArea.Focus();
            txtMsg.SelectAll();
        }, DispatcherPriority.Render);
    }

    private async void menuMsgViewCopy_Click(object? sender, RoutedEventArgs e)
    {
        var data = txtMsg.SelectedText.TrimEx();
        await AvaUtils.SetClipboardData(this, data);
    }

    private async void menuMsgViewCopyAll_Click(object? sender, RoutedEventArgs e)
    {
        var data = txtMsg.Text.TrimEx();
        await AvaUtils.SetClipboardData(this, data);
    }

    private void menuMsgViewClear_Click(object? sender, RoutedEventArgs e)
    {
        ClearMsg();
    }
}
