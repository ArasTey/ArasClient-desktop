using ArasClient.Desktop.Common;
using Avalonia.Automation;
using Avalonia.Input.Platform;
using Avalonia.Layout;

namespace ArasClient.Desktop.Views;

/// <summary>Shows PattN's own attribution and copyable public support destinations. Never processes payment.</summary>
public partial class DonateWindow : Window
{
    public DonateWindow()
    {
        InitializeComponent();
        foreach (var (network, address) in Global.DonationWallets)
            walletRows.Children.Add(CreateWalletRow(network, address));

        lnkAuthor.Content = Global.AuthorId;
        lnkAuthor.Click += (_, _) => ProcUtils.ProcessStart(Global.AuthorTelegramUrl);
        AutomationProperties.SetName(lnkAuthor, $"PattN {Global.AuthorId}");
        ToolTip.SetTip(lnkAuthor, Global.AuthorTelegramUrl);
        btnOk.Click += (_, _) => Close();
        CanMinimize = false;
    }

    private Border CreateWalletRow(string network, string address)
    {
        var row = new Border { Padding = new Thickness(10) };
        row.Classes.Add("ArasSubCard");
        var column = new StackPanel { Spacing = 6 };
        row.Child = column;
        var heading = new TextBlock { Text = network, FontWeight = FontWeight.SemiBold };
        heading.Classes.Add("pattn-wallet-heading");
        column.Children.Add(heading);
        var field = new TextBox
        {
            IsReadOnly = true,
            Text = address,
            TextWrapping = TextWrapping.Wrap,
            FlowDirection = FlowDirection.LeftToRight,
            FontFamily = new FontFamily("Cascadia Code, Consolas, monospace"),
            FontSize = 12,
        };
        AutomationProperties.SetName(field, network);
        column.Children.Add(field);
        var copy = new Button
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            MinWidth = 104,
        };
        copy.Classes.Add("ArasSecondaryButton");
        AutomationProperties.SetName(copy, $"{ResUI.menuEditCopy} {network}");
        column.Children.Add(copy);

        var copyContent = ArasIcons.CreateLabel(ResUI.menuEditCopy, ArasGlyph.Copy, 14).Panel;
        var copiedContent = ArasIcons.CreateLabel(
            CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fa" ? "کپی شد" : "Copied",
            ArasGlyph.Check, 14).Panel;
        copy.Content = copyContent;
        var click = 0;
        copy.Click += async (_, _) =>
        {
            int revision = ++click;
            bool success = false;
            try
            {
                if (Clipboard is { } clipboard)
                {
                    await clipboard.SetTextAsync(address);
                    success = true;
                }
            }
            catch (Exception ex)
            {
                Logging.SaveLog(nameof(DonateWindow), ex);
            }
            if (!IsVisible || revision != click) return;
            copy.Content = success ? copiedContent : (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fa" ? "کپی نشد" : "Copy failed");
            await Task.Delay(1250);
            if (IsVisible && revision == click) copy.Content = copyContent;
        };
        return row;
    }
}
