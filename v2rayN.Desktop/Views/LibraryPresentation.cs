using Avalonia.Controls.Templates;
using Avalonia.Data.Converters;
using ArasClient.Desktop.Common;

namespace ArasClient.Desktop.Views;

/// <summary>Matching only an authoritative verified runtime profile, never the persisted selection.</summary>
public sealed class VerifiedRowConverter : IMultiValueConverter
{
    public object Convert(IList<object?> values, Type target, object? parameter, CultureInfo culture)
        => values.Count == 2 && values[0] is string { Length: > 0 } id && values[1] is string running && id == running;
}

public static class LibraryCopy
{
    internal static bool Persian => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fa";
    private static string L(string en, string fa) => Persian ? fa : en;
    public static string Title => L("Configs", "پیکربندی‌ها");
    public static string PreparingWorkspace => L("Preparing the configuration library…", "در حال آماده‌سازی کتابخانهٔ پیکربندی…");
    public static string PreparingConnection => L("Preparing connection controls…", "در حال آماده‌سازی کنترل‌های اتصال…");
    public static string Search => L("Find a configuration…", "جستجوی پیکربندی…");
    public static string SearchTip => L("Search by name, group, protocol or endpoint", "جستجو با نام، گروه، پروتکل یا نشانی");
    public static string Refresh => L("Refresh library", "تازه‌سازی فهرست");
    public static string Order => L("Sort configurations", "ترتیب پیکربندی‌ها");
    public static string Manual => L("Manual order", "ترتیب دستی");
    public static string Lowest => L("Lowest latency first", "کمترین تأخیر ابتدا");
    public static string Highest => L("Highest latency first", "بیشترین تأخیر ابتدا");
    public static string NameA => L("Name · ascending", "نام · صعودی");
    public static string NameZ => L("Name · descending", "نام · نزولی");
    public static string Reachable => L("With a successful test", "فقط با تست موفق");
    public static string Chosen => L("Selected profile, not connection status", "پیکربندی انتخابی، نه وضعیت اتصال");
    public static string Choose => L("Select configuration", "انتخاب پیکربندی");
    public static string ConnectUsing => L("Connect using this configuration", "اتصال با این پیکربندی");
    public static string SelectOnDoubleClick => L("Double-click selects a configuration without connecting", "دوبار کلیک پیکربندی را بدون اتصال انتخاب می‌کند");
    public static string Online => L("Verified connection using this profile", "اتصال تأییدشده با این پیکربندی");
    public static string EmptyTitle => L("Your configuration library", "کتابخانهٔ پیکربندی‌های شما");
    public static string EmptyHint => L("Add your first configuration or import a subscription to get started.", "برای شروع یک پیکربندی اضافه یا اشتراکی وارد کنید.");
    public static string NoMatch => L("No matching configurations", "پیکربندی مطابق پیدا نشد");
    public static string NoMatchHint => L("Try another name or clear the current filters.", "نام دیگری امتحان کنید یا فیلترها را پاک کنید.");
    public static string Clear => L("Clear search and filters", "پاک‌کردن جستجو و فیلترها");
    public static string Add => L("Add configuration", "افزودن پیکربندی");
    public static string Paste => L("Import from clipboard", "واردکردن از حافظهٔ موقت");
    public static string All => L("All groups", "همهٔ گروه‌ها");
    internal static string Loading => L("Loading configurations…", "در حال بارگیری پیکربندی‌ها…");
    internal static string LoadFailed => L("Configurations couldn’t be loaded.", "بارگیری پیکربندی‌ها ممکن نشد.");
    internal static string LoadCancelled => L("Loading was cancelled.", "بارگیری لغو شد.");
    internal static string RefreshFailed => L("Refresh didn’t finish. Showing the last results.", "تازه‌سازی کامل نشد. آخرین نتایج نمایش داده می‌شوند.");
    internal static string RetryLoad => L("Try again", "تلاش دوباره");
    public static string Count(int results, int total, string group)
    {
        string n = results == total ? $"{total:N0}" : $"{results:N0} / {total:N0}";
        return Persian ? $"{n} پیکربندی · {group}" : $"{n} {(total == 1 ? "configuration" : "configurations")} · {group}";
    }
}

public partial class ProfilesView
{
    public static readonly StyledProperty<string?> VerifiedProfileIdProperty =
        AvaloniaProperty.Register<ProfilesView, string?>(nameof(VerifiedProfileId));
    public string? VerifiedProfileId { get => GetValue(VerifiedProfileIdProperty); private set => SetValue(VerifiedProfileIdProperty, value); }
    private readonly DeferredLoadingVisual _libraryLoading;
    private bool? _largePresentation;
    private bool _libraryUpdatePending;

    private void VerifiedConnectionChanged()
    {
        var current = PattnConnectionPresentation.Instance.Snapshot;
        VerifiedProfileId = current.IsVerified && current.IsRunning ? current.ProfileId : null;
    }

    private void UpdateEmptyState()
    {
        if (_libraryUpdatePending) return;
        _libraryUpdatePending = true;
        Dispatcher.UIThread.Post(() =>
        {
            _libraryUpdatePending = false;
            var vm = ViewModel;
            var count = vm?.ProfileItems?.Count ?? 0;
            var total = vm?.LibraryCount ?? 0;
            var load = vm?.LibraryLoad ?? default;
            var blocked = load.BlocksPreviousContent && !Design.IsDesignMode;
            var terminalError = load.Stage is LocalFetchStage.Failed or LocalFetchStage.Cancelled;
            var filtered = !string.IsNullOrWhiteSpace(vm?.ServerFilter) || vm?.ReachableOnly == true;
            var group = vm?.SelectedSub;
            var groupName = string.IsNullOrEmpty(group?.Id) || string.IsNullOrWhiteSpace(group.Remarks) ? LibraryCopy.All : group.Remarks;
            libraryCount.Text = blocked
                ? (load.Stage == LocalFetchStage.Cancelled ? LibraryCopy.LoadCancelled :
                    load.Stage == LocalFetchStage.Failed ? LibraryCopy.LoadFailed : LibraryCopy.Loading)
                : terminalError ? LibraryCopy.RefreshFailed : LibraryCopy.Count(count, total, groupName);
            ToolTip.SetTip(libraryCount, libraryCount.Text);
            libraryLists.IsVisible = !blocked;
            libraryLoadFailure.IsVisible = blocked && terminalError;
            libraryLoadFailureText.Text = load.Stage == LocalFetchStage.Cancelled ? LibraryCopy.LoadCancelled : LibraryCopy.LoadFailed;
            _libraryLoading.Refresh();
            brdEmptyState.IsVisible = !blocked && count == 0;
            emptyHeading.Text = filtered ? LibraryCopy.NoMatch : LibraryCopy.EmptyTitle;
            emptyHint.Text = filtered ? LibraryCopy.NoMatchHint : LibraryCopy.EmptyHint;
            btnEmptyAddServer.IsVisible = btnEmptyImportClipboard.IsVisible = !filtered;
            clearFilter.IsVisible = filtered;
            var key = vm?.LibraryOrder ?? "manual";
            foreach (var item in new[] { sortManual, mnuSortByPing, sortHigh, sortNameA, sortNameZ })
                item.IsChecked = item.Tag is string tag && tag == key;

            // Keep the original fluid tile layout for small libraries; the native recycling
            // viewport handles larger sets without realizing a WrapPanel of thousands of controls.
            bool large = count > 64;
            if (_largePresentation != large && Resources[large ? "LibraryVirtualRows" : "LibraryTiles"] is ITemplate<Panel?> panel)
            {
                _largePresentation = large;
                lstProfileCards.ItemsPanel = panel;
                if (!large) UpdateResponsiveCardWidth(svProfileCards.Bounds.Width);
            }
        }, DispatcherPriority.Normal);
    }
    private async void LibrarySort_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: string key } && ViewModel is { } vm)
            await vm.ApplyLibraryOrderAsync(key);
    }
    private async void LibraryRefresh_Click(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is { } vm) await vm.RefreshServers();
    }
    private void ClearLibraryQuery_Click(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not { } vm) return;
        vm.ReachableOnly = false; vm.ServerFilter = string.Empty; txtServerFilter.Focus();
    }
}
