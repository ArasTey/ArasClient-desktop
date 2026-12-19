namespace ArasClient.Desktop.Controls;

/// <summary>Activates only qualified setters on their real controls. In particular, do not
/// replace the application Styles collection while an Avalonia TabControl presents an
/// already-parented view. Separately hosted popups receive the same resource binding.</summary>
public sealed class ArasStyleScope : AvaloniaObject
{
    public static readonly AttachedProperty<bool> MaterialProperty =
        AvaloniaProperty.RegisterAttached<ArasStyleScope, Control, bool>("Material", false);
    public static readonly AttachedProperty<bool> ReducedProperty =
        AvaloniaProperty.RegisterAttached<ArasStyleScope, Control, bool>("Reduced", false);

    public static bool GetMaterial(Control owner) => owner.GetValue(MaterialProperty);
    public static void SetMaterial(Control owner, bool value) => owner.SetValue(MaterialProperty, value);
    public static bool GetReduced(Control owner) => owner.GetValue(ReducedProperty);
    public static void SetReduced(Control owner, bool value) => owner.SetValue(ReducedProperty, value);

    static ArasStyleScope()
    {
        MaterialProperty.Changed.AddClassHandler<Control>((c, _) => c.Classes.Set("ArasMaterial", GetMaterial(c)));
        ReducedProperty.Changed.AddClassHandler<Control>((c, _) => c.Classes.Set("ArasReducedMotion", GetReduced(c)));
    }
}
