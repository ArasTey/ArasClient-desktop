namespace ArasClient.Desktop.Views;

public static class AetherEditorCopy
{
    private static string T(string english, string persian) =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fa" ? persian : english;

    public static string General => T("General", "عمومی");
    public static string TransportPreference => T("Transport preference", "ترجیح انتقال");
    public static string MasqueMode => T("MASQUE transport", "انتقال MASQUE");
    public static string ConfigurationPreview => T("Expected from these settings", "نتیجهٔ مورد انتظار از این تنظیمات");
    public static string RestoreTransport => T("Restore transport default", "بازگردانی پیش‌فرض انتقال");

    public static string Describe(AetherEditorTransportState state) => state switch
    {
        AetherEditorTransportState.NotApplicable => T(
            "This configuration does not use a MASQUE transport. Your stored preference is kept.",
            "این پیکربندی از انتقال MASQUE استفاده نمی‌کند. ترجیح ذخیره‌شده حفظ می‌شود."),
        AetherEditorTransportState.CoreDefault => T(
            "Core default: normally HTTP/3. This is not an automatic fallback or a live connection result.",
            "پیش‌فرض هسته معمولاً HTTP/3 است. این گزینه به معنی تغییر خودکار پروتکل یا نتیجهٔ اتصال زنده نیست."),
        AetherEditorTransportState.Http2 => T(
            "HTTP/2 is requested. The protocol used on a live connection has not been measured here.",
            "HTTP/2 درخواست می‌شود. پروتکل اتصال زنده در اینجا اندازه‌گیری نشده است."),
        AetherEditorTransportState.Http3 => T(
            "HTTP/3 is requested. The protocol used on a live connection has not been measured here.",
            "HTTP/3 درخواست می‌شود. پروتکل اتصال زنده در اینجا اندازه‌گیری نشده است."),
        AetherEditorTransportState.ConstrainedToHttp2 => T(
            "This configuration requires HTTP/2. Your stored preference is kept for when the constraint is removed.",
            "این پیکربندی به HTTP/2 نیاز دارد. ترجیح ذخیره‌شده برای زمانی که این محدودیت برطرف شود حفظ می‌شود."),
        AetherEditorTransportState.CustomCommand => T(
            "A custom command overrides this selector. These settings are not the active configuration.",
            "دستور سفارشی بر این گزینه اولویت دارد. این گزینه‌ها تنظیمات فعال را تعیین نمی‌کنند."),
        _ => string.Empty,
    };
}
