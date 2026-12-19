namespace ArasClient.Desktop.Views;

public partial class AetherKeysMissingDialog : Window
{
    public AetherKeysMissingDialog()
        : this(new AetherKeysQuestion(false, true))
    {
    }

    public AetherKeysMissingDialog(AetherKeysQuestion question)
    {
        InitializeComponent();

        Title = Global.AppName;
        txtMessage.Text = ResUI.MsgAetherKeysMissing;
        btnGet.IsVisible = question.CanGetKeys;
        btnAnyway.Content = question.Scan ? ResUI.TbAetherScanAnyway : ResUI.TbAetherSaveAnyway;
        if (question.CanGetKeys)
        {
            btnGet.IsDefault = true;
        }
        else
        {
            btnAnyway.IsDefault = true;
        }

        btnGet.Click += (_, _) => Close(EAetherKeysChoice.GetKeys);
        btnAnyway.Click += (_, _) => Close(EAetherKeysChoice.Anyway);
        btnCancel.Click += (_, _) => Close(EAetherKeysChoice.Cancel);

        Opened += (_, _) =>
        {
            if (question.CanGetKeys)
            {
                btnGet.Focus();
            }
            else
            {
                btnAnyway.Focus();
            }
        };
        CanMinimize = false;
    }
}
