using Avalonia.Layout;

namespace ArasClient.Desktop.Views;

public partial class ChoiceDialog : Window
{
    public ChoiceDialog()
        : this(string.Empty, string.Empty, [], -1)
    {
    }

    public ChoiceDialog(string title, string message, IReadOnlyList<string> buttons, int cancelIndex)
    {
        InitializeComponent();

        if (Design.IsDesignMode)
        {
            title = "Design Caption";
            message = "Design Message";
        }

        Title = title;
        txtMessage.Text = message;
        for (var index = 0; index < buttons.Count; index++)
        {
            var choice = index;
            var button = new Button
            {
                Content = buttons[index],
                MinWidth = 90,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                IsDefault = index == 0,
                IsCancel = index == cancelIndex,
            };
            button.Click += (_, _) => Close(choice);
            panelButtons.Children.Add(button);
        }

        CanMinimize = false;
    }
}
