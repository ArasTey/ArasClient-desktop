namespace ServiceLib.ViewModels;

public partial class SubscriptionWorkflowViewModel : MyReactiveObject
{
    private readonly Config _config;
    private readonly ProfilesViewModel _profilesViewModel;
    private Task<List<SubItem>?>? _subscriptionRead;
    private int _loadRevision;
    private bool _loadingSubscriptions;
    private LocalFetchState _subscriptionLoad;
    public bool IsLoadingLocalSubscriptions => _loadingSubscriptions;
    public LocalFetchState SubscriptionLoad
    {
        get => _subscriptionLoad;
        private set => this.RaiseAndSetIfChanged(ref _subscriptionLoad, value);
    }

    public Task? RunningTask { get; private set; }

    public BulkObservableCollection<SubscriptionWorkflowModel> Subscriptions { get; } = [];

    [Reactive] public partial bool UseProxy { get; set; }
    [Reactive] public partial bool AutoTestAfterUpdateSubscription { get; set; } = true;
    [Reactive] public partial bool AutoRemoveInvalidAfterTest { get; set; }
    [Reactive] public partial bool AutoSortAfterTest { get; set; } = true;
    [Reactive] public partial bool IsBusy { get; set; }

    public ReactiveCommand<RxVoid, RxVoid> RunCmd { get; }

    public SubscriptionWorkflowViewModel(ProfilesViewModel profilesViewModel)
    {
        _config = ConfigTextHandler.Config;
        _profilesViewModel = profilesViewModel;

        RunCmd = ReactiveCommand.Create(RunWorkflow, this.WhenAnyValue(x => x.IsBusy, busy => !busy));
    }

    public async Task LoadSubscriptionsAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy && !_loadingSubscriptions || cancellationToken.IsCancellationRequested) return;

        var revision = ++_loadRevision;
        var hasSnapshot = SubscriptionLoad.HasSnapshot;
        _loadingSubscriptions = true;
        IsBusy = true;
        SubscriptionLoad = LocalFetchState.Reading(hasSnapshot);
        try
        {
            // SQLite has no cancellable row API here. Closing cancels this consumer;
            // a fast reopen shares the still-running read instead of queuing another.
            if (_subscriptionRead is null || _subscriptionRead.IsCompleted)
                _subscriptionRead = ReadLocalSubscriptionDirectoryAsync();
            var subscriptions = await _subscriptionRead.WaitAsync(cancellationToken)
                ?? throw new InvalidOperationException("Could not load subscriptions.");
            if (revision != _loadRevision || cancellationToken.IsCancellationRequested) return;
            var options = _config.SubscriptionWorkflowItem;
            UseProxy = options.UseProxy;
            AutoTestAfterUpdateSubscription = options.AutoTestAfterUpdateSubscription;
            AutoRemoveInvalidAfterTest = options.AutoRemoveInvalidAfterTest;
            AutoSortAfterTest = options.AutoSortAfterTest;
            var selectedIds = options.SubIds?.ToHashSet();
            var availableSubscriptions = subscriptions
                .Where(item => item.Enabled && item.IsSubscription())
                .Select(item => new SubscriptionWorkflowModel
                {
                    Id = item.Id,
                    Remarks = item.Remarks,
                    IsSelected = selectedIds == null || selectedIds.Contains(item.Id)
                })
                .ToList();
            Subscriptions.ReplaceRange(availableSubscriptions);
            SubscriptionLoad = new(LocalFetchStage.Ready, true);
            if (Subscriptions.Count == 0)
            {
                NoticeManager.Instance.SendMessageAndEnqueue(ResUI.LvSubscriptionWorkflowNoSubscriptions);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            if (revision == _loadRevision) SubscriptionLoad = new(LocalFetchStage.Cancelled, hasSnapshot);
        }
        catch (Exception ex)
        {
            if (revision != _loadRevision) return;
            SubscriptionLoad = new(LocalFetchStage.Failed, hasSnapshot);
            // Do not turn either a failed read or a good cached list into a false empty state.
            Logging.SaveLog(nameof(LoadSubscriptionsAsync), ex);
        }
        finally
        {
            if (revision == _loadRevision)
            {
                if (_subscriptionRead is { IsCompleted: true }) _subscriptionRead = null;
                _loadingSubscriptions = false;
                IsBusy = false;
            }
        }
    }

    private static async Task<List<SubItem>?> ReadLocalSubscriptionDirectoryAsync()
        => DesktopConnectionPolicy.UseExplicitConnect
            ? await ConfigDbQuery.SubscriptionSubItemsForDesktop().ConfigureAwait(false)
            : await ConfigDbQuery.SubscriptionSubItems().ConfigureAwait(false);

    private void SaveOptions()
    {
        var options = _config.SubscriptionWorkflowItem;
        options.UseProxy = UseProxy;
        options.AutoTestAfterUpdateSubscription = AutoTestAfterUpdateSubscription;
        options.AutoRemoveInvalidAfterTest = AutoRemoveInvalidAfterTest;
        options.AutoSortAfterTest = AutoSortAfterTest;
        options.SubIds = Subscriptions.Where(item => item.IsSelected).Select(item => item.Id).ToList();
    }

    private void RunWorkflow()
    {
        if (IsBusy)
        {
            return;
        }

        SaveOptions();
        var subIds = Subscriptions.Where(item => item.IsSelected).Select(item => item.Id).ToList();
        if (subIds.Count == 0)
        {
            NoticeManager.Instance.SendMessageAndEnqueue(ResUI.LvSubscriptionWorkflowSelectNone);
            return;
        }

        var options = new SubscriptionWorkflowItem
        {
            SubIds = subIds,
            UseProxy = UseProxy,
            AutoTestAfterUpdateSubscription = AutoTestAfterUpdateSubscription,
            AutoRemoveInvalidAfterTest = AutoRemoveInvalidAfterTest,
            AutoSortAfterTest = AutoSortAfterTest,
        };
        IsBusy = true;
        try
        {
            NoticeManager.Instance.SendMessageAndEnqueue(ResUI.LvSubscriptionWorkflowRunTips);
            RunningTask = ExecuteWorkflowAsync(options, _config.IndexId);
        }
        catch (Exception ex)
        {
            Logging.SaveLog(nameof(SubscriptionWorkflowViewModel), ex);
            NoticeManager.Instance.SendMessageAndEnqueue($"Workflow failed: {ex.Message}");
            IsBusy = false;
        }
    }

    private async Task ExecuteWorkflowAsync(SubscriptionWorkflowItem options, string? previousIndexId)
    {
        try
        {
            var handler = new SubscriptionWorkflowHandler(_config, (_, message) =>
            {
                NoticeManager.Instance.SendMessageEx(message);
                return Task.CompletedTask;
            });

            var success = await Task.Run(() => handler.RunAsync(options));
            var resultMessage = ResUI.LvSubscriptionWorkflowCompleted;          
            NoticeManager.Instance.SendMessageAndEnqueue(resultMessage);
        }
        catch (Exception ex)
        {
            Logging.SaveLog(nameof(SubscriptionWorkflowViewModel), ex);
            NoticeManager.Instance.SendMessageAndEnqueue($"Workflow failed: {ex.Message}");
        }
        finally
        {
            _profilesViewModel.RefreshServersRequested.Publish();
            if (_config.IndexId != previousIndexId)
            {
                _profilesViewModel.ReloadRequested.Publish();
            }
            IsBusy = false;
        }
    }
}
