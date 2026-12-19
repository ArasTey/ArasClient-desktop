using ArasClient.Desktop.Motion;

namespace ArasClient.Desktop.Views;

/// <summary>One measured material for the current destination. Moving it affects painting, not layout.</summary>
public sealed class NavigationInk : Control
{
    public static readonly StyledProperty<IBrush?> FillProperty =
        AvaloniaProperty.Register<NavigationInk, IBrush?>(nameof(Fill));
    public IBrush? Fill { get => GetValue(FillProperty); set => SetValue(FillProperty, value); }
    private ArasMotionTrack? _left, _width;
    private double _x, _w;
    internal Rect Anchor { get; private set; }

    static NavigationInk() => AffectsRender<NavigationInk>(FillProperty);

    internal void SetAnchor(Rect rect, bool snap)
    {
        if (rect.Width <= 0 || rect.Height <= 0 || !double.IsFinite(rect.Width) || !double.IsFinite(rect.X)) return;
        if (_left is null)
        {
            snap = true;
            _left = new(this, rect.X, v => { _x = v; InvalidateVisual(); });
            _width = new(this, rect.Width, v => { _w = v; InvalidateVisual(); });
        }
        Anchor = rect;
        if (snap) { _left.Snap(rect.X); _width!.Snap(rect.Width); }
        else { _left.To(rect.X, ArasMotionTokens.Navigation); _width!.To(rect.Width, ArasMotionTokens.Navigation); }
    }

    public override void Render(DrawingContext context)
    {
        var x = Math.Clamp(_x, 0, Bounds.Width);
        var w = Math.Clamp(_w, 0, Bounds.Width - x);
        if (w <= 0 || Anchor.Height <= 0) return;
        var radius = Math.Min(22, Math.Min(w, Anchor.Height) * .5);
        context.DrawRectangle(Fill, null, new Rect(x, Anchor.Y, w, Anchor.Height), radius, radius);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _left?.Dispose(); _width?.Dispose();
        _left = _width = null;
        Anchor = default;
        base.OnDetachedFromVisualTree(e);
    }
}

/// <summary>
/// Entrance motion on an existing presenter, never on its view model. Make the first frame readable,
/// and snap to the integer, untransformed resting position. No delayed hide, command, or focus transfer.
/// </summary>
internal sealed class SurfaceEntrance : IDisposable
{
    private readonly TranslateTransform _transform = new();
    private readonly ArasMotionTrack _track;
    private readonly Control _surface;
    private double _distance;
    private bool _vertical;
    public SurfaceEntrance(Control surface)
    {
        _surface = surface;
        _track = new(surface, 0, Paint);
    }

    public void Play(double distance, bool vertical, MotionSpec spec)
    {
        if (!_surface.IsEffectivelyVisible || ArasMotionPreferences.IsReduced(_surface)) { Rest(); return; }
        // A rapid return to a presenter should continue its reveal, not rewind or reverse it.
        if (_track.IsRunning) return;
        _vertical = vertical;
        _distance = distance;
        _surface.RenderTransform = _transform;
        _track.Snap(1);
        _track.To(0, spec);
    }

    public void Rest() => _track.Snap(0);

    private void Paint(double envelope)
    {
        var displace = Math.Clamp(envelope, -0.035, 1) * _distance;
        _transform.X = _vertical ? 0 : displace;
        _transform.Y = _vertical ? displace : 0;
        _surface.Opacity = 1 - .12 * Math.Clamp(envelope, 0, 1);
    }

    public void Dispose() { _track.Dispose(); Paint(0); }
}

internal static class NavigationStrings
{
    // New presentation-only labels, kept apart from the shared backend language resources.
    internal static string Get(string key)
    {
        var index = key switch { "reduce" => 0, "immediate" => 1, "saveError" => 2, "connect" => 3, _ => 4 };
        return (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName switch
        {
            "fa" => Persian,
            "fr" => French, "ru" => Russian, "hu" => Hungarian, "az" => Azerbaijani, "id" => Indonesian,
            "zh" => CultureInfo.CurrentUICulture.Name.Contains("Hant", StringComparison.OrdinalIgnoreCase) ||
                    CultureInfo.CurrentUICulture.Name.EndsWith("TW", StringComparison.OrdinalIgnoreCase) ? Traditional : Simplified,
            _ => English
        })[index];
    }
    private static readonly string[] English = ["Reduce motion", "Applies immediately. System reduced motion is always respected.", "Couldn't save the motion preference.", "Connect", "Disconnect"];
    private static readonly string[] Persian = ["کاهش حرکت", "فوراً اعمال می‌شود. تنظیم کاهش حرکت سیستم همیشه رعایت می‌شود.", "تنظیم کاهش حرکت ذخیره نشد.", "اتصال", "قطع اتصال"];
    private static readonly string[] French = ["Réduire les animations", "Effet immédiat. Le réglage du système reste prioritaire.", "Impossible d’enregistrer ce réglage.", "Connecter", "Déconnecter"];
    private static readonly string[] Russian = ["Уменьшить движение", "Применяется сразу. Системная настройка имеет приоритет.", "Не удалось сохранить настройку.", "Подключиться", "Отключиться"];
    private static readonly string[] Hungarian = ["Mozgás csökkentése", "Azonnal érvényes. A rendszerbeállítás elsőbbséget élvez.", "A beállítás mentése nem sikerült.", "Csatlakozás", "Kapcsolat bontása"];
    private static readonly string[] Azerbaijani = ["Hərəkəti azalt", "Dərhal tətbiq olunur. Sistem ayarı üstün tutulur.", "Ayar saxlanmadı.", "Qoşul", "Əlaqəni kəs"];
    private static readonly string[] Indonesian = ["Kurangi gerakan", "Langsung berlaku. Pengaturan sistem tetap diutamakan.", "Pengaturan tidak dapat disimpan.", "Hubungkan", "Putuskan"];
    private static readonly string[] Simplified = ["减弱动态效果", "立即生效。始终优先尊重系统设置。", "无法保存动态效果设置。", "连接", "断开连接"];
    private static readonly string[] Traditional = ["減少動態效果", "立即生效。以系統設定為優先。", "無法儲存動態效果設定。", "連線", "中斷連線"];
}


// Names for icon-only controls in the optional Material shell. These affect only
// screen-reader/automation metadata and do not replace any native control or command.
internal enum MaterialAction { Add, Update, More, Minimize, Close, Tun }
internal static class MaterialActionLabels
{
    private static readonly string[] En = ["Add server or subscription", "Update subscriptions", "More options", "Minimize", "Close or hide to tray", "TUN mode"];
    private static readonly string[] Fa = ["افزودن سرور یا اشتراک", "به‌روزرسانی اشتراک‌ها", "گزینه‌های بیشتر", "کوچک کردن پنجره", "بستن یا پنهان کردن در سینی سیستم", "حالت تونل TUN"];
    private static readonly string[] Fr = ["Ajouter un serveur ou un abonnement", "Mettre à jour les abonnements", "Plus d’options", "Réduire la fenêtre", "Fermer ou masquer dans la zone de notification", "Mode TUN"];
    private static readonly string[] Ru = ["Добавить сервер или подписку", "Обновить подписки", "Другие параметры", "Свернуть окно", "Закрыть или свернуть в трей", "Режим TUN"];
    private static readonly string[] Hu = ["Szerver vagy előfizetés hozzáadása", "Előfizetések frissítése", "További lehetőségek", "Kis méret", "Bezárás vagy elrejtés a tálcán", "TUN mód"];
    private static readonly string[] Az = ["Server və ya abunə əlavə et", "Abunələri yenilə", "Digər seçimlər", "Pəncərəni kiçilt", "Bağla və ya sistem sinisində gizlət", "TUN rejimi"];
    private static readonly string[] Id = ["Tambah server atau langganan", "Perbarui langganan", "Opsi lainnya", "Minimalkan", "Tutup atau sembunyikan ke baki sistem", "Mode TUN"];
    private static readonly string[] Hans = ["添加服务器或订阅", "更新订阅", "更多选项", "最小化", "关闭或隐藏到系统托盘", "TUN 模式"];
    private static readonly string[] Hant = ["新增伺服器或訂閱", "更新訂閱", "更多選項", "最小化", "關閉或隱藏至系統匣", "TUN 模式"];

    internal static void Apply(Control control, MaterialAction action, bool active)
    {
        if (!active)
        {
            control.ClearValue(Avalonia.Automation.AutomationProperties.NameProperty);
            return;
        }
        var culture = CultureInfo.CurrentUICulture;
        var labels = culture.TwoLetterISOLanguageName switch
        {
            "fa" => Fa, "fr" => Fr, "ru" => Ru, "hu" => Hu, "az" => Az, "id" => Id,
            "zh" when culture.Name.Contains("Hant", StringComparison.OrdinalIgnoreCase)
                || culture.Name.EndsWith("TW", StringComparison.OrdinalIgnoreCase) => Hant,
            "zh" => Hans, _ => En
        };
        Avalonia.Automation.AutomationProperties.SetName(control, labels[(int)action]);
    }
}
