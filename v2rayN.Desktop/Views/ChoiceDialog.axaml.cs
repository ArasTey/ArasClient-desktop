using Avalonia;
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
                MinWidth = 92,
                Height = 34,
                Padding = new Thickness(14, 0),
                CornerRadius = new CornerRadius(17),
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                IsDefault = index == 0,
                IsCancel = index == cancelIndex,
            };
            button.Classes.Add(index == 0 ? "ArasAccentButton" : "ArasQuickAction");
            button.Click += (_, _) => Close(choice);
            panelButtons.Children.Add(button);
        }

        CanMinimize = false;
    }
}
