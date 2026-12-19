namespace ArasClient.Desktop.Common;

internal sealed record PattnConnectionSnapshot(PattnConnectionPhase Phase, bool IsRunning,
    bool IsBusy, bool IsVerified, string StatusTextKey, long CoreEpoch, string? ProfileId,
    string? SelectedProfileId, DateTimeOffset? RunningSinceUtc, ESysProxyType ProxyMode, bool IsTunRunning)
{
    // A button can stop an existing process; only a verified snapshot can paint a success tick.
    public bool CanToggle => Phase != PattnConnectionPhase.Initializing && !IsBusy;
}

/// <summary>
/// Projects the sole PattN core into the Desktop. Does not create a process, listener, database,
/// probe, timer or second status source. All mutations call the existing PattN ViewModels.
/// </summary>
internal sealed class PattnConnectionPresentation
{
    private enum Request { None, Start, Stop, Mode }

    internal static PattnConnectionPresentation Instance { get; } = new();
    internal event Action? SnapshotChanged;

    private volatile MainWindowViewModel? _viewModel;
    private int _refreshQueued;
    private Request _request;
    private bool _failed, _cancelled, _verificationPending;
    private long _verifiedEpoch;
    private string? _verifiedProfile;

    internal PattnConnectionSnapshot Snapshot { get; private set; } = new(
        PattnConnectionPhase.Initializing, false, true, false, "initializing",
        0, null, null, null, ESysProxyType.Unchanged, false);

    internal void Attach(MainWindowViewModel viewModel)
    {
        Dispatcher.UIThread.VerifyAccess();
        if (ReferenceEquals(_viewModel, viewModel)) return;
        if (_viewModel is not null) Detach(_viewModel);

        _viewModel = viewModel;
        viewModel.PropertyChanged += ViewModelChanged;
        viewModel.StatusBarViewModel.PropertyChanged += StatusChanged;
        viewModel.StatusBarViewModel.DesktopAvailabilityObserved += AvailabilityObserved;
        CoreManager.Instance.DesktopCoreChanged += QueueRefresh;
        Refresh();
    }

    internal void Detach(MainWindowViewModel viewModel)
    {
        Dispatcher.UIThread.VerifyAccess();
        if (!ReferenceEquals(_viewModel, viewModel)) return;
        CoreManager.Instance.DesktopCoreChanged -= QueueRefresh;
        viewModel.StatusBarViewModel.DesktopAvailabilityObserved -= AvailabilityObserved;
        viewModel.StatusBarViewModel.PropertyChanged -= StatusChanged;
        viewModel.PropertyChanged -= ViewModelChanged;
        _viewModel = null;
        // Outstanding backend work remains PattN's responsibility. Do not synthesize disconnect
        // because a visual root closed, nor allow a previous root to publish after replacement.
        _request = Request.None;
        _verificationPending = _failed = _cancelled = false;
        _verifiedEpoch = 0;
        _verifiedProfile = null;
    }

    private void ViewModelChanged(object? _, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainWindowViewModel.BlReloadEnabled)) QueueRefresh();
    }

    private void StatusChanged(object? _, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(StatusBarViewModel.SystemProxySelected)
            or nameof(StatusBarViewModel.EnableTun) or nameof(StatusBarViewModel.RunningServerDisplay))
            QueueRefresh();
    }

    private void QueueRefresh()
    {
        if (Interlocked.Exchange(ref _refreshQueued, 1) != 0) return;
        Dispatcher.UIThread.Post(() =>
        {
            Interlocked.Exchange(ref _refreshQueued, 0);
            if (_viewModel is not null) Refresh();
        });
    }

    private void AvailabilityObserved(long epoch, string profileId, bool available)
    {
        var originatingViewModel = _viewModel;
        Dispatcher.UIThread.Post(() =>
        {
            if (originatingViewModel is null || !ReferenceEquals(_viewModel, originatingViewModel)) return;
            var core = CoreManager.Instance.ReadDesktopCore();
            if (!core.IsRunning || core.Epoch != epoch ||
                !string.Equals(ConfigTextHandler.Config.IndexId, profileId, StringComparison.Ordinal))
                return;
            _verifiedEpoch = available ? epoch : 0;
            _verifiedProfile = available ? profileId : null;
            Refresh();
        });
    }

    private void Refresh()
    {
        var vm = _viewModel;
        if (vm is null) return;
        var config = ConfigTextHandler.Config;
        var core = CoreManager.Instance.ReadDesktopCore();
        var selectedProfile = string.IsNullOrWhiteSpace(config.IndexId) ? null : config.IndexId;
        if (!string.Equals(Snapshot.SelectedProfileId, selectedProfile, StringComparison.Ordinal))
            _failed = _cancelled = false;

        if (!core.IsRunning || _verifiedEpoch != core.Epoch ||
            !string.Equals(selectedProfile, core.ProfileId, StringComparison.Ordinal))
        {
            _verifiedEpoch = 0;
            _verifiedProfile = null;
        }
        if (!core.IsRunning && core.Epoch != 0 &&
            string.Equals(core.ProfileId, selectedProfile, StringComparison.Ordinal) &&
            core.Operation == DesktopCoreOperation.Idle && _request == Request.None && vm.BlReloadEnabled)
            _failed = true; // An adopted process went away without our stop. Not a visual guess.

        var verified = core.IsRunning && core.Epoch != 0 && core.Epoch == _verifiedEpoch &&
            _verifiedProfile is not null && string.Equals(_verifiedProfile, core.ProfileId, StringComparison.Ordinal);
        var busy = _request != Request.None || !vm.BlReloadEnabled ||
            core.Operation != DesktopCoreOperation.Idle || !core.IsInitialized;

        var phase = PattnConnectionPhaseRules.Decide(new(
            Initialized: core.IsInitialized,
            Stopping: _request == Request.Stop || core.Operation == DesktopCoreOperation.Stopping,
            Loading: core.Operation == DesktopCoreOperation.Loading,
            Restarting: core.LoadingReplacesRunningCore,
            Starting: _request == Request.Start,
            Running: core.IsRunning,
            Verified: verified,
            HasSelection: selectedProfile is not null,
            DependencyMissing: selectedProfile is not null &&
                string.Equals(core.MissingDependencyForProfile, selectedProfile, StringComparison.Ordinal),
            Cancelled: _cancelled,
            Failed: _failed));
        var text = PattnConnectionPhaseRules.Key(phase);
        var snapshot = new PattnConnectionSnapshot(phase, core.IsRunning, busy, verified, text,
            core.Epoch, core.ProfileId, selectedProfile, core.IsRunning ? core.StartedUtc : null,
            config.SystemProxyItem.SysProxyType, core.IsTunRunning);
        if (snapshot == Snapshot) return;
        Snapshot = snapshot;
        SnapshotChanged?.Invoke();
    }

    internal async Task ToggleAsync()
    {
        Dispatcher.UIThread.VerifyAccess();
        if (_viewModel is not { } vm || !Snapshot.CanToggle) return;
        var process = CoreManager.Instance.ReadDesktopCore();
        if (!process.IsRunning && string.IsNullOrWhiteSpace(ConfigTextHandler.Config.IndexId))
        {
            Refresh(); // Home's existing profile controls remain the way to choose one.
            return;
        }

        await RunAsync(vm, process.IsRunning ? Request.Stop : Request.Start, async () =>
        {
            if (process.IsRunning)
            {
                await vm.StopDesktopCoreAsync();
                return !CoreManager.Instance.ReadDesktopCore().IsRunning;
            }

            await vm.ReloadDesktopCoreAsync();
            var running = CoreManager.Instance.ReadDesktopCore();
            if (!MatchesSelection(running)) return false;

            // Preserve the original orb's explicitly requested system-proxy action.
            // The setting is separate from, and doesn't attest to, backend readiness.
            await vm.StatusBarViewModel.SetDesktopSystemProxyAsync(ESysProxyType.ForcedChange);
            return MatchesSelection(CoreManager.Instance.ReadDesktopCore());
        });
    }

    internal async Task SetProxyModeAsync(ESysProxyType mode)
    {
        Dispatcher.UIThread.VerifyAccess();
        if (_viewModel is not { } vm || Snapshot.IsBusy || !Enum.IsDefined(mode)) return;
        if (mode == ESysProxyType.Pac && !OperatingSystem.IsWindows()) return;

        var startsCore = mode is ESysProxyType.ForcedChange or ESysProxyType.Pac &&
            !MatchesSelection(CoreManager.Instance.ReadDesktopCore());
        await RunAsync(vm, startsCore ? Request.Start : Request.Mode, async () =>
        {
            if (mode is ESysProxyType.ForcedChange or ESysProxyType.Pac)
            {
                if (string.IsNullOrWhiteSpace(ConfigTextHandler.Config.IndexId)) return false;
                if (!MatchesSelection(CoreManager.Instance.ReadDesktopCore()))
                    await vm.ReloadDesktopCoreAsync();
                if (!MatchesSelection(CoreManager.Instance.ReadDesktopCore())) return false;
            }
            await vm.StatusBarViewModel.SetDesktopSystemProxyAsync(mode);
            return true;
        });
    }

    internal async Task<AvailabilityCheckResult?> VerifyAsync()
    {
        Dispatcher.UIThread.VerifyAccess();
        if (_viewModel is not { } vm || _verificationPending || Snapshot.IsBusy ||
            !MatchesSelection(CoreManager.Instance.ReadDesktopCore()))
            return null;
        _verificationPending = true;
        var initialCore = CoreManager.Instance.ReadDesktopCore();
        try
        {
            var result = await vm.StatusBarViewModel.TestServerAvailability();
            var afterCore = CoreManager.Instance.ReadDesktopCore();
            return ReferenceEquals(_viewModel, vm) && initialCore.Epoch == afterCore.Epoch &&
                MatchesSelection(afterCore) ? result : null;
        }
        catch (Exception error)
        {
            Logging.SaveLog(nameof(VerifyAsync), error);
            return null;
        }
        finally
        {
            if (ReferenceEquals(_viewModel, vm)) _verificationPending = false;
        }
    }

    private static bool MatchesSelection(DesktopCoreObservation core) => core.IsRunning && core.ProfileId is not null &&
        string.Equals(core.ProfileId, ConfigTextHandler.Config.IndexId, StringComparison.Ordinal);

    private async Task RunAsync(MainWindowViewModel vm, Request request, Func<Task<bool>> call)
    {
        if (_request != Request.None) return;
        _request = request;
        _failed = _cancelled = false;
        Refresh();
        try
        {
            var ok = await call();
            if (ReferenceEquals(_viewModel, vm)) _failed = !ok;
        }
        catch (OperationCanceledException)
        {
            if (ReferenceEquals(_viewModel, vm)) _cancelled = true;
        }
        catch (Exception error)
        {
            Logging.SaveLog(nameof(PattnConnectionPresentation), error);
            if (ReferenceEquals(_viewModel, vm)) _failed = true;
        }
        finally
        {
            if (ReferenceEquals(_viewModel, vm))
            {
                _request = Request.None;
                Refresh();
            }
        }
    }
}
