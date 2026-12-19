namespace ArasClient.Desktop.Views;

/// <summary>Presentation wording only; the adapter and PattN own all lifecycle decisions.</summary>
internal static class PattnConnectionLabels
{
    internal static string Status(string key)
    {
        var index = key switch
        {
            "initializing" => 0, "select" => 1, "starting" => 2, "connecting" => 3, "running" => 4,
            "connected" => 5, "disconnecting" => 6, "restarting" => 7, "failed" => 8,
            "cancelled" => 9, "dependencyUnavailable" => 10, _ => 11
        };
        var culture = CultureInfo.CurrentUICulture;
        var labels = culture.TwoLetterISOLanguageName switch
        {
            "fa" => Fa, "fr" => Fr, "ru" => Ru, "hu" => Hu, "az" => Az, "id" => Id,
            "zh" when culture.Name.Contains("Hant", StringComparison.OrdinalIgnoreCase) ||
                culture.Name.EndsWith("TW", StringComparison.OrdinalIgnoreCase) => Hant,
            "zh" => Hans, _ => En
        };
        return labels[index];
    }

    private static readonly string[] En = ["Initializing…", "No server selected", "Starting…", "Connecting…", "Running, unverified", "Connected", "Disconnecting…", "Restarting…", "Couldn’t connect", "Cancelled", "Dependency unavailable", "Disconnected"];
    private static readonly string[] Fa = ["در حال آماده‌سازی…", "سروری انتخاب نشده", "در حال راه‌اندازی…", "در حال اتصال…", "اجرا شد، هنوز تأیید نشده", "متصل", "در حال قطع…", "در حال راه‌اندازی مجدد…", "اتصال ناموفق", "لغو شد", "پیش‌نیاز در دسترس نیست", "قطع"];
    private static readonly string[] Fr = ["Initialisation…", "Aucun serveur sélectionné", "Démarrage…", "Connexion…", "Actif, non vérifié", "Connecté", "Déconnexion…", "Redémarrage…", "Échec de la connexion", "Annulé", "Dépendance indisponible", "Déconnecté"];
    private static readonly string[] Ru = ["Инициализация…", "Сервер не выбран", "Запуск…", "Подключение…", "Запущено, без проверки", "Подключено", "Отключение…", "Перезапуск…", "Не удалось подключиться", "Отменено", "Компонент недоступен", "Отключено"];
    private static readonly string[] Hu = ["Előkészítés…", "Nincs kiválasztott szerver", "Indítás…", "Csatlakozás…", "Fut, nincs ellenőrizve", "Csatlakoztatva", "Kapcsolat bontása…", "Újraindítás…", "Sikertelen csatlakozás", "Megszakítva", "Függőség nem érhető el", "Nincs kapcsolat"];
    private static readonly string[] Az = ["Hazırlanır…", "Server seçilməyib", "İşə salınır…", "Qoşulur…", "İşləyir, təsdiqlənməyib", "Qoşulub", "Əlaqə kəsilir…", "Yenidən başladılır…", "Qoşulmaq mümkün olmadı", "Ləğv edildi", "Tələb olunan komponent yoxdur", "Əlaqə kəsilib"];
    private static readonly string[] Id = ["Menyiapkan…", "Belum memilih server", "Memulai…", "Menyambungkan…", "Berjalan, belum diverifikasi", "Terhubung", "Memutus sambungan…", "Memulai ulang…", "Gagal tersambung", "Dibatalkan", "Dependensi tidak tersedia", "Terputus"];
    private static readonly string[] Hans = ["正在初始化…", "未选择服务器", "正在启动…", "正在连接…", "正在运行，尚未验证", "已连接", "正在断开连接…", "正在重启…", "无法连接", "已取消", "依赖组件不可用", "未连接"];
    private static readonly string[] Hant = ["正在初始化…", "未選取伺服器", "正在啟動…", "正在連線…", "正在執行，尚未驗證", "已連線", "正在中斷連線…", "正在重新啟動…", "無法連線", "已取消", "相依元件無法使用", "未連線"];
}
