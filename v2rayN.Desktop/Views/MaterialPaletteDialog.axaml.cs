using ArasClient.Desktop.Common;
using Avalonia.Automation;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;

namespace ArasClient.Desktop.Views;

/// <summary>Independent appearance transaction. Nothing is persisted by browsing, reset, or cancel.</summary>
public partial class MaterialPaletteDialog : Window
{
    private static readonly string[] Modes = ["dark", "light", "system"];
    private readonly Dictionary<string,(Button Control, PaletteMiniature Plate, PathIcon Mark)> _cards = new();
    private string _key=MaterialPalette.SelectedKey, _mode=MaterialPalette.Appearance, _seed=MaterialPalette.CustomHex;
    private bool _initializing=true, _controlsSync, _committed;
    private static bool IsFa => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="fa";
    private static string L(string en,string fa)=> IsFa ? fa : en;
    public MaterialPaletteDialog()
    {
        InitializeComponent();
        if(IsFa) FlowDirection=FlowDirection.RightToLeft;
        Title=title.Text=L("Color studio","استودیوی رنگ");
        eyebrow.Text=L("MATERIAL 3 EXPRESSIVE","متریال ۳ اکسپرسیو");
        help.Text=L("Try a palette across the app. Apply to keep it, or cancel to restore your colors.",
                    "پالت را زنده در برنامه امتحان کن. با تأیید ذخیره می‌شود؛ لغو، رنگ قبلی را برمی‌گرداند.");
        appearanceLabel.Text=L("Appearance","ظاهر");
        AutomationProperties.SetName(appearance,appearanceLabel.Text);
        appearance.ItemsSource=new[]{L("Dark","تیره"),L("Light","روشن"),L("System","سیستم")};
        appearance.SelectedIndex=Math.Max(0,Array.IndexOf(Modes,_mode));
        restore.Content=L("Reset preview to Aras Signature","بازنشانی پیش‌نمایش به پالت ارس");
        cancel.Content=L("Cancel","لغو");
        string applyLabel=L("Apply","اعمال");
        apply.Content=ArasIcons.CreateLabel(applyLabel,ArasGlyph.Check,15,material:true).Panel;
        AutomationProperties.SetName(apply,applyLabel);
        customLabel.Text=L("Custom seed color","رنگ پایهٔ دلخواه");
        AutomationProperties.SetName(seedInput,L("Hex color, six digits","کد رنگ شش‌رقمی"));
        seedInput.FlowDirection=FlowDirection.LeftToRight;
        AutomationProperties.SetName(red,L("Red","قرمز"));AutomationProperties.SetName(green,L("Green","سبز"));AutomationProperties.SetName(blue,L("Blue","آبی"));
        AutomationProperties.SetLiveSetting(status,AutomationLiveSetting.Polite);
        seedProblem.Text=L("Enter six hexadecimal digits, for example #DDB6FF.","شش رقم هگز وارد کن، برای مثال ‎#DDB6FF.");
        recentTitle.Text=L("Recent colors","رنگ‌های اخیر");
        foreach(var choice in MaterialPalette.Choices)
        {
            var mini=new PaletteMiniature();
            var text=new TextBlock {Text=choice.Name,FontSize=13,FontWeight=FontWeight.SemiBold,TextWrapping=TextWrapping.Wrap};
            var mark=ArasIcons.Create(ArasGlyph.Check,13,material:true);
            // Reserve the slot in every swatch so the label doesn't shift on selection.
            mark.Opacity=0;
            mark.Margin=new Thickness(4,0);
            var nameRow=new DockPanel();DockPanel.SetDock(mark,Dock.Right); nameRow.Children.Add(mark);nameRow.Children.Add(text);
            var col=new StackPanel {Spacing=5,Children={mini,nameRow}};
            var button=new Button {Content=col};
            button.Classes.Add("choice");
            AutomationProperties.SetAutomationId(button,"MaterialPalette_"+choice.Key);
            AutomationProperties.SetName(button,choice.Name);
            string key=choice.Key;
            button.Click+=(_,_)=>{_key=key; Preview(); if(key=="custom")Dispatcher.UIThread.Post(()=>{seedInput.BringIntoView();seedInput.Focus();});};
            _cards.Add(key,(button,mini,mark));palettes.Children.Add(button);
        }
        palettes.KeyDown += (_,e) =>
        {
            if(e.Source is not Button current || e.Key is not (Key.Left or Key.Right or Key.Up or Key.Down or Key.Home or Key.End)) return;
            var buttons=_cards.Values.Select(c=>c.Control).ToArray();
            int index=Array.IndexOf(buttons,current); if(index<0)return;
            int columns=scroller.Bounds.Width-19>=370?2:1;
            int horizontal=FlowDirection==FlowDirection.RightToLeft?-1:1;
            int next=e.Key switch{Key.Left=>index-horizontal,Key.Right=>index+horizontal,Key.Up=>index-columns,Key.Down=>index+columns,Key.Home=>0,_=>buttons.Length-1};
            next=Math.Clamp(next,0,buttons.Length-1);
            buttons[next].Focus(NavigationMethod.Directional);buttons[next].BringIntoView(); e.Handled=true;
        };
        foreach (var hex in MaterialPalette.RecentColors)
        {
            if(!MaterialPalette.IsValidHex(hex)) continue;
            var b=new Button{Content=hex,Margin=new Thickness(0,0,5,4),CornerRadius=new CornerRadius(14)};
            AutomationProperties.SetName(b,L("Use recent color ","انتخاب رنگ اخیر ")+hex);
            b.Click+=(_,_)=>{seedInput.Text=hex;}; recent.Children.Add(b);
        }
        recentTitle.IsVisible=recent.Children.Count>0;
        appearance.SelectionChanged+=(_,_)=>{if(!_initializing && !_controlsSync && appearance.SelectedIndex>=0){_mode=Modes[appearance.SelectedIndex];Preview();}};
        scroller.SizeChanged+=(_,_)=>ResizeCards();
        Opened+=(_,_)=>{
            if(Owner is Window owner && Screens.ScreenFromWindow(owner) is { } screen)
            {
                int maximumWidth=(int)(screen.WorkingArea.Width/screen.Scaling)-26;
                int maximumHeight=(int)(screen.WorkingArea.Height/screen.Scaling)-50;
                MinWidth=Math.Min(280,Math.Max(160,maximumWidth)); MinHeight=Math.Min(300,Math.Max(160,maximumHeight));
                Width=Math.Max(MinWidth,Math.Min(Width,maximumWidth)); Height=Math.Max(MinHeight, Math.Min(Height,maximumHeight));
            }
            ResizeCards(); _cards.GetValueOrDefault(_key).Control?.Focus();
        };
        seedInput.TextChanged+=(_,_)=>{if(_controlsSync || _initializing)return; _seed=seedInput.Text??""; SyncSliders(); Preview();};
        red.ValueChanged+=SliderChanged;green.ValueChanged+=SliderChanged;blue.ValueChanged+=SliderChanged;
        restore.Click+=(_,_)=>{_key="aras-signature";_mode="dark";_seed="#DDB6FF";SyncFields();Preview();};
        cancel.Click+=(_,_)=>Close();
        apply.Click+=(_,_)=>{
            if(_key=="custom"&&!MaterialPalette.IsValidHex(_seed))return;
            if(!MaterialPalette.TryApply(_key,_mode,SafeSeed())){status.Text=L("Could not save these colors.","نتوانستم این پالت را ذخیره کنم.");return;}
            _committed=true;Close();
        };
        Closed+=(_,_)=>{if(!_committed)MaterialPalette.CancelPreview();};
        SyncFields();_initializing=false;Refresh();
    }
    private string SafeSeed()=> MaterialPalette.IsValidHex(_seed)?_seed : MaterialPalette.CustomHex;
    private void SyncFields()
    {
        _controlsSync=true;appearance.SelectedIndex=Math.Max(0,Array.IndexOf(Modes,_mode));seedInput.Text=_seed;_controlsSync=false;SyncSliders();
    }
    private void SliderChanged(object? sender,RangeBaseValueChangedEventArgs e)
    {
        if(_controlsSync || _initializing)return;
        string hex=$"#{(int)Math.Round(red.Value):X2}{(int)Math.Round(green.Value):X2}{(int)Math.Round(blue.Value):X2}";
        seedInput.Text=hex;
    }
    private void SyncSliders()
    {
        if(!MaterialPalette.IsValidHex(_seed))return;
        var color=Color.Parse("#"+_seed.Trim().TrimStart('#'));
        _controlsSync=true;red.Value=color.R;green.Value=color.G;blue.Value=color.B;_controlsSync=false;
        seedSample.Background=new SolidColorBrush(color);
    }
    private void ResizeCards()
    {
        double available=Math.Max(1,scroller.Bounds.Width-19);
        var width=available>=370 ? Math.Floor(available/2)-6 : Math.Max(1,available-6);
        foreach(var (_,v) in _cards)v.Control.Width=width;
    }
    private void Preview()
    {
        if(_initializing)return;
        if(_key!="custom"||MaterialPalette.IsValidHex(_seed))
            MaterialPalette.TryPreview(_key,_mode,SafeSeed());
        Refresh();
    }
    private string? _previousPlateMode; private string? _previousPlateSeed;
    private void Refresh()
    {
        var valid=_key!="custom" || MaterialPalette.IsValidHex(_seed);
        customPanel.IsVisible=_key=="custom";seedProblem.IsVisible=!valid; apply.IsEnabled=valid;
        var seed=SafeSeed();
        foreach(var (key,c) in _cards)
        {
            var selected=key==_key;
            c.Control.Classes.Set("picked",selected);c.Mark.Opacity=selected?1:0;
            if(_previousPlateMode!=_mode || (key=="custom" && _previousPlateSeed!=seed)){
                var choice=MaterialPalette.Preview(key,_mode,seed);
                c.Plate.Update(choice.Background,choice.Primary,choice.Secondary,choice.Tertiary);
            }
            AutomationProperties.SetHelpText(c.Control,selected?L("Selected","انتخاب‌شده"):L("Preview palette","پیش‌نمایش پالت"));
            if(selected)status.Text=L("Preview: ","پیش‌نمایش: ")+MaterialPalette.Choices.First(x=>x.Key==key).Name;
        }
        _previousPlateMode=_mode;_previousPlateSeed=seed;
    }
}
