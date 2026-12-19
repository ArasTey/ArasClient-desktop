using Avalonia.Threading;
using DialogHostAvalonia;

namespace ArasClient.Desktop.Views;

/// <summary>The native presentation of PattN's existing subscription workflow.</summary>
public partial class SubscriptionWorkflowView : ReactiveUserControl<SubscriptionWorkflowViewModel>
{
    private bool _dispatching;
    private bool _previousBusy;
    private bool _activated;

    public SubscriptionWorkflowView()
    {
        InitializeComponent();
        btnClose.Click += (_, _) => CloseWorkflow();
        btnCancelConfirm.Click += (_, _) => DismissConfirmation();
        btnRun.Click += async (_, _) =>
        {
            if (ViewModel is not { IsBusy: false } vm || _dispatching)
                return;
            if (vm.Subscriptions.Any(item => item.IsSelected) && vm.AutoTestAfterUpdateSubscription && vm.AutoRemoveInvalidAfterTest)
            {
                txtConfirm.Text = WorkflowStrings.RemovalConfirmation;
                panelConfirm.IsVisible = true;
                UpdateChrome(vm);
                btnCancelConfirm.Focus();
                return;
            }
            await RunAsync();
        };
        btnConfirmRun.Click += async (_, _) => await RunAsync();
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key != Key.Escape || !panelConfirm.IsVisible)
                return;
            DismissConfirmation();
            e.Handled = true;
        }, RoutingStrategies.Tunnel);

        DetachedFromVisualTree += (_, _) => { _activated = false; panelConfirm.IsVisible = false; };

        this.WhenActivated(disposables =>
        {
            _activated = true;
            this.OneWayBind(ViewModel, vm => vm.Subscriptions, view => view.subscriptionList.ItemsSource).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.UseProxy, view => view.chkUseProxy.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.AutoTestAfterUpdateSubscription, view => view.chkAutoTest.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.AutoRemoveInvalidAfterTest, view => view.chkAutoRemove.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.AutoSortAfterTest, view => view.chkAutoSort.IsChecked).DisposeWith(disposables);
            var busyChanges = this.WhenAnyValue(v => v.ViewModel)
                .Where(vm => vm is not null)
                .Select(vm => vm!.WhenAnyValue(x => x.IsBusy));
            ReactiveUI.Primitives.LinqExtensions.Switch(busyChanges)
                .Subscribe(_ =>
                {
                    if (Dispatcher.UIThread.CheckAccess()) UpdateChrome(ViewModel);
                    else Dispatcher.UIThread.Post(() => { if (_activated) UpdateChrome(ViewModel); });
                })
                .DisposeWith(disposables);
            panelConfirm.IsVisible = false;
            _previousBusy = false;
            if (ViewModel is { } vm) _ = LoadAsync(vm);
        });
    }

    private async Task LoadAsync(SubscriptionWorkflowViewModel vm)
    {
        await vm.LoadSubscriptionsAsync();
        if (_activated && ReferenceEquals(vm, ViewModel)) UpdateChrome(vm);
    }

    private void UpdateChrome(SubscriptionWorkflowViewModel? vm)
    {
        var busy = vm?.IsBusy == true;
        var confirming = panelConfirm.IsVisible;
        if (busy != _previousBusy)
            txtBusy.Text = WorkflowStrings.Busy;
        _previousBusy = busy;
        txtBusy.IsVisible = busy;
        progress.IsVisible = busy;
        txtEmpty.IsVisible = !busy && vm?.Subscriptions.Count == 0;
        subscriptionList.IsEnabled = !busy && !confirming && !_dispatching;
        subscriptionOptions.IsEnabled = subscriptionList.IsEnabled;
        btnRun.IsEnabled = !busy && !confirming && !_dispatching && vm?.Subscriptions.Count > 0;
        btnConfirmRun.IsEnabled = !busy && !_dispatching;
    }

    private void CloseWorkflow() => DialogHost.Close(null);
    private void DismissConfirmation()
    {
        panelConfirm.IsVisible = false;
        UpdateChrome(ViewModel);
        btnRun.Focus();
    }

    private async Task RunAsync()
    {
        if (ViewModel is not { IsBusy: false } vm || _dispatching) return;
        _dispatching = true;
        panelConfirm.IsVisible = false;
        UpdateChrome(vm);
        try
        {
            await vm.RunCmd.Execute(RxVoid.Default).ToTask();
        }
        catch (Exception ex)
        {
            Logging.SaveLog(nameof(SubscriptionWorkflowView), ex);
            NoticeManager.Instance.SendMessageAndEnqueue(WorkflowStrings.Error);
        }
        finally
        {
            _dispatching = false;
            if (_activated && ReferenceEquals(vm, ViewModel)) UpdateChrome(vm);
        }
    }

    private static class WorkflowStrings
    {
        private static bool Persian => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fa";
        internal static string RemovalConfirmation => Persian
            ? "در اشتراک‌های انتخاب‌شده، پیکربندی‌هایی که در آزمون نامعتبر تشخیص داده شوند حذف می‌شوند. ادامه می‌دهید؟"
            : "Profiles marked invalid by the test will be removed from the selected subscriptions. Continue?";
        internal static string Busy => Persian ? "در حال پردازش…" : "Working…";
        internal static string Error => Persian ? "اجرای فرایند ممکن نشد." : "The workflow could not run.";
    }
}
