using ArasClient.Desktop.Common;

namespace ArasClient.Desktop.ViewModels;

public partial class ThemeSettingViewModel : MyReactiveObject
{
    [Reactive] public partial string CurrentTheme { get; set; }

    [Reactive] public partial int CurrentFontSize { get; set; }

    [Reactive] public partial string CurrentLanguage { get; set; }

    public ThemeSettingViewModel()
    {
        _config = ConfigTextHandler.Config;

        BindingUI();
        RestoreUI();

        ArasThemeManager.ThemeChanged += OnExternalThemeChanged;
    }

    private void OnExternalThemeChanged(string themeKey)
    {
        if (CurrentTheme != themeKey)
        {
            CurrentTheme = themeKey;
        }
    }

    private void RestoreUI()
    {
        ModifyTheme();
        ModifyFontFamily();
        ModifyFontSize();
    }

    private void BindingUI()
    {
        var normalized = ArasThemeManager.NormalizeThemeKey(_config.UiItem.CurrentTheme);
        _config.UiItem.CurrentTheme = normalized;
        CurrentTheme = normalized;
        CurrentFontSize = _config.UiItem.CurrentFontSize;
        CurrentLanguage = _config.UiItem.CurrentLanguage;

        // Set Default Value
        ModifyFontSizeEx(12);

        this.WhenAnyValue(x => x.CurrentTheme)
            .Where(y => y.IsNotEmpty())
            .SubscribeAsync(async _ =>
            {
                var validKey = ArasThemeManager.NormalizeThemeKey(CurrentTheme);
                if (_config.UiItem.CurrentTheme != validKey)
                {
                    _config.UiItem.CurrentTheme = validKey;
                    ModifyTheme();
                    await ConfigTextHandler.SaveConfig();
                }
            });

        this.WhenAnyValue(x => x.CurrentFontSize)
            .Where(y => y > 0)
            .SubscribeAsync(async _ =>
            {
                if (_config.UiItem.CurrentFontSize != CurrentFontSize && CurrentFontSize >= Global.MinFontSize)
                {
                    _config.UiItem.CurrentFontSize = CurrentFontSize;
                    ModifyFontSize();
                    await ConfigTextHandler.SaveConfig();
                }
            });

        this.WhenAnyValue(x => x.CurrentLanguage)
            .Where(y => !y.IsNullOrEmpty())
            .SubscribeAsync(async _ =>
            {
                if (CurrentLanguage.IsNotEmpty() && _config.UiItem.CurrentLanguage != CurrentLanguage)
                {
                    _config.UiItem.CurrentLanguage = CurrentLanguage;
                    Thread.CurrentThread.CurrentUICulture = new(CurrentLanguage);
                    await ConfigTextHandler.SaveConfig();
                    NoticeManager.Instance.Enqueue(ResUI.NeedRebootTips);
                }
            });
    }

    private void ModifyTheme()
    {
        ArasThemeManager.ApplyTheme(CurrentTheme);
    }

    private void ModifyFontSize()
    {
        double size = CurrentFontSize;
        if (size < Global.MinFontSize)
        {
            return;
        }
        Application.Current!.Resources["AppFontSize"] = size;
        ModifyFontSizeEx(size);
    }

    private void ModifyFontSizeEx(double size)
    {
        var rowHeight = 20 + (size / 2);
        Application.Current!.Resources["DataGridRowHeight"] = rowHeight;
    }

    private void ModifyFontFamily()
    {
        var currentFontFamily = _config.UiItem.CurrentFontFamily;
        if (currentFontFamily.IsNullOrEmpty())
        {
            return;
        }

        try
        {
            Application.Current!.Resources["AppFontFamily"] = new FontFamily(currentFontFamily);
        }
        catch (Exception ex)
        {
            Logging.SaveLog("ModifyFontFamily", ex);
        }
    }
}
