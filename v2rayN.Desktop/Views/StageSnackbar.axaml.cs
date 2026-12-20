using System.Diagnostics;
using Avalonia.Automation;
using ArasClient.Desktop.Common;
using ArasClient.Desktop.Motion;

namespace ArasClient.Desktop.Views;

/// <summary>A single in-layout message with a bounded priority queue and no idle timer or screen overlay.</summary>
public partial class StageSnackbar : UserControl
{
    private readonly UiNoticeQueue _pending = new();
    private readonly DispatcherTimer _expiry = new();
    private readonly ArasMotionTrack _motion;
    private readonly TranslateTransform _shift = new();
    private static readonly MotionSpec Travel = new(240, .96);
    private UiNotice? _visible;
    private bool _closing, _closed;
    private long _started;
    private TimeSpan _left;
    internal event Action? OpenLoggedNotice;
    public StageSnackbar()
    {
        InitializeComponent();
        card.RenderTransform = _shift;
        _motion = new(card, 0, Paint);
        bool fa = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fa";
        action.Content = fa ? "گزارش‌ها" : "Logs";
        AutomationProperties.SetName(close, fa ? "بستن اعلان" : "Dismiss notification");
        ToolTip.SetTip(close, fa ? "بستن اعلان (Esc)" : "Dismiss (Esc)");
        close.Click += (_, _) => Dismiss();
        action.Click += (_, _) => { if (_visible?.Logged == true) { Dismiss(); OpenLoggedNotice?.Invoke(); } };
        _expiry.Tick += (_, _) => { StopClock(); Dismiss(); };
        PointerEntered += (_, _) => StopClock();
        PointerExited += (_, _) => ResumeClock();
        GotFocus += (_, _) => StopClock();
        LostFocus += (_, _) => ResumeClock();
        DetachedFromVisualTree += (_, _) => Clear();
    }

    internal void Publish(UiNotice notice)
    {
        if (_closed || string.IsNullOrWhiteSpace(notice.Text) || _visible == notice && !_closing) return;
        // Store bounded presentation text, never stack traces/whole payloads in the UI queue.
        if (notice.Text.Length > 640) notice = notice with { Text = notice.Text[..639] + "…" };
        if (_visible == notice && !_closing) return;
        _pending.Enqueue(notice);
        if (_visible == null) Next();
        else if (notice.Kind == NoticeKind.Error && (_visible.Kind is NoticeKind.Information or NoticeKind.Success)) Dismiss();
    }

    private void Next()
    {
        _closing = false;
        _visible = _pending.Take();
        if (_visible is not { } n || _closed) { IsVisible = false; return; }
        copy.Text = n.Text; ToolTip.SetTip(copy, n.Text);
        AutomationProperties.SetLiveSetting(copy, n.Kind == NoticeKind.Error ? AutomationLiveSetting.Assertive : AutomationLiveSetting.Polite);
        AutomationProperties.SetName(copy, n.Text);
        symbol.Data = ArasIcons.Shape(n.Kind switch
        {
            NoticeKind.Success => ArasGlyph.Success,
            NoticeKind.Warning => ArasGlyph.Warning,
            NoticeKind.Error => ArasGlyph.Error,
            _ => ArasGlyph.Info
        });
        closeGlyph.Data = ArasIcons.Shape(ArasGlyph.Close);
        action.IsVisible = n.Logged;
        IsVisible = true;
        _left = TimeSpan.FromSeconds(n.Kind == NoticeKind.Warning ? 8 : 5);
        _motion.Snap(0);
        _motion.To(1, Travel);
        ResumeClock();
    }

    private void ResumeClock()
    {
        if (_visible is null || _closing || _closed || !IsEffectivelyVisible ||
            _visible.Kind == NoticeKind.Error || _expiry.IsEnabled || IsPointerOver || IsKeyboardFocusWithin) return;
        _started = Stopwatch.GetTimestamp();
        _expiry.Interval = _left < TimeSpan.FromMilliseconds(1) ? TimeSpan.FromMilliseconds(1) : _left;
        _expiry.Start();
    }
    private void StopClock()
    {
        if (!_expiry.IsEnabled) return;
        _expiry.Stop();
        _left -= Stopwatch.GetElapsedTime(_started);
    }

    internal bool Dismiss()
    {
        if (_visible == null || _closed || _closing) return false;
        _closing = true;
        StopClock();
        _motion.To(0, Travel);
        // A dismissal on the first frame is already at its final visual position.
        if (!_motion.IsRunning && _motion.Value == 0 && _closing) FinishDismiss();
        return true;
    }
    private void Paint(double value)
    {
        double p = Math.Clamp(value, 0, 1);
        _shift.Y = 16 * (1 - p);
        card.Opacity = p;
        if (_closing && value == 0)
        {
            // Never mutate a spring's new target from inside its own sampling callback.
            var previous = _visible;
            Dispatcher.UIThread.Post(() => { if (_closing && ReferenceEquals(previous, _visible)) FinishDismiss(); });
        }
    }
    private void FinishDismiss() { _closing = false; _visible = null; Next(); }
    private void Clear()
    {
        StopClock(); _pending.Clear(); _closing = false; _visible = null;
        _motion.Snap(0); IsVisible = false;
    }
    internal void Shutdown() { _closed = true; Clear(); _motion.Dispose(); OpenLoggedNotice = null; }
}
