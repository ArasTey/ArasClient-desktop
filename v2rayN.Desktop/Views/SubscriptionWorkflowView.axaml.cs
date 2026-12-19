using Avalonia.Threading;
using DialogHostAvalonia;
using ArasClient.Desktop.Common;
using ArasClient.Desktop.Motion;

namespace ArasClient.Desktop.Views;

/// <summary>The native presentation of PattN's existing subscription workflow.</summary>
public partial class SubscriptionWorkflowView : ReactiveUserControl<SubscriptionWorkflowViewModel>
{
    private bool _dispatching;
    private readonly DeferredLoadingVisual _subscriptionLoading;
    private CancellationTokenSource? _loadOwner;
    private bool _activated;

    public SubscriptionWorkflowView()
    {
        InitializeComponent();
        _subscriptionLoading = new DeferredLoadingVisual(this, subscriptionsSkeleton, () => ViewModel?.SubscriptionLoad ?? default);
        btnWorkflowRetry.Content = WorkflowStrings.Retry;
        btnWorkflowRetry.Click += async (_, _) =>
        {
            if (ViewModel is { } vm && _loadOwner is { } owner) await LoadAsync(vm, owner.Token);
        };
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
            void MotionChanged() => UpdateChrome(ViewModel);
            ArasMotionPreferences.Changed += MotionChanged;
            var owner = new CancellationTokenSource();
            _loadOwner = owner;
            new ActionDisposable(() =>
            {
                _activated = false;
                ArasMotionPreferences.Changed -= MotionChanged;
                workflowActivity.IsIndeterminate = workflowActivity.IsVisible = false;
                if (ReferenceEquals(_loadOwner, owner)) _loadOwner = null;
                owner.Cancel();
                owner.Dispose();
            }).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.Subscriptions, view => view.subscriptionList.ItemsSource).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.UseProxy, view => view.chkUseProxy.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.AutoTestAfterUpdateSubscription, view => view.chkAutoTest.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.AutoRemoveInvalidAfterTest, view => view.chkAutoRemove.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.AutoSortAfterTest, view => view.chkAutoSort.IsChecked).DisposeWith(disposables);
            var busyChanges = this.WhenAnyValue(v => v.ViewModel)
                .Where(vm => vm is not null)
                .Select(vm => vm!.WhenAnyValue(x => x.IsBusy, x => x.SubscriptionLoad));
            ReactiveUI.Primitives.LinqExtensions.Switch(busyChanges)
                .Subscribe(_ =>
                {
                    if (Dispatcher.UIThread.CheckAccess()) UpdateChrome(ViewModel);
                    else Dispatcher.UIThread.Post(() => { if (_activated) UpdateChrome(ViewModel); });
                })
                .DisposeWith(disposables);
            panelConfirm.IsVisible = false;
            if (ViewModel is { } vm) _ = LoadAsync(vm, owner.Token);
        });
    }

    private async Task LoadAsync(SubscriptionWorkflowViewModel vm, CancellationToken cancellationToken)
    {
        await vm.LoadSubscriptionsAsync(cancellationToken);
        if (!cancellationToken.IsCancellationRequested && _activated && ReferenceEquals(vm, ViewModel)) UpdateChrome(vm);
    }

    private void UpdateChrome(SubscriptionWorkflowViewModel? vm)
    {
        var busy = vm?.IsBusy == true;
        var load = vm?.SubscriptionLoad ?? default;
        var confirming = panelConfirm.IsVisible;
        var terminalError = load.Stage is LocalFetchStage.Failed or LocalFetchStage.Cancelled;
        txtBusy.Text = load.Stage switch
        {
            LocalFetchStage.Preparing or LocalFetchStage.Reading => WorkflowStrings.Reading,
            LocalFetchStage.Failed => WorkflowStrings.ReadFailed,
            LocalFetchStage.Cancelled => WorkflowStrings.ReadCancelled,
            _ => WorkflowStrings.Busy
        };
        txtBusy.IsVisible = busy || terminalError || load.Stage == LocalFetchStage.Preparing;
        var indicateWorkflow = busy && vm?.IsLoadingLocalSubscriptions == false
            && _activated && ArasMotionPreferences.CanAnimate(this);
        workflowActivity.IsIndeterminate = workflowActivity.IsVisible = indicateWorkflow;
        btnWorkflowRetry.IsVisible = terminalError && !busy;
        txtEmpty.IsVisible = !busy && load.Stage == LocalFetchStage.Ready && vm?.Subscriptions.Count == 0;
        subscriptionList.IsVisible = !load.BlocksPreviousContent;
        subscriptionList.IsEnabled = !busy && !confirming && !_dispatching;
        subscriptionOptions.IsEnabled = subscriptionList.IsEnabled && !load.BlocksPreviousContent;
        btnRun.IsEnabled = subscriptionList.IsEnabled && vm?.Subscriptions.Count > 0;
        btnConfirmRun.IsEnabled = !busy && !_dispatching;
        _subscriptionLoading.Refresh();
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
        internal static string Reading => Persian ? "در حال بارگیری اشتراک‌ها…" : "Loading subscriptions…";
        internal static string ReadFailed => Persian ? "بارگیری اشتراک‌ها ممکن نشد." : "Subscriptions couldn’t be loaded.";
        internal static string ReadCancelled => Persian ? "بارگیری اشتراک‌ها لغو شد." : "Loading subscriptions was cancelled.";
        internal static string Retry => Persian ? "تلاش دوباره" : "Try again";
        internal static string Busy => Persian ? "در حال پردازش…" : "Working…";
        internal static string Error => Persian ? "اجرای فرایند ممکن نشد." : "The workflow could not run.";
    }
}
