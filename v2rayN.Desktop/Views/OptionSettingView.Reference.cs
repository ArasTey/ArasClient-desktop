using ArasClient.Desktop.Common;
using Avalonia.Automation;
using Avalonia.Layout;
using Avalonia.LogicalTree;
namespace ArasClient.Desktop.Views;
public partial class OptionSettingView
{
    private readonly Dictionary<Border,(DockPanel Frame, Control Original)> _referenceRows=new();
    private readonly Dictionary<TabItem,string> _referenceHeaders=new();
    private readonly Dictionary<TabItem,(StackPanel Panel,TextBlock Text)> _checkedHeaders=new();
    private readonly Dictionary<TextBlock,string> _localizedLabels=new();
    private bool _referenceInstalled;
    private (StackPanel Stack,TextBlock Label,Grid Inline)? _protocolRow;
    private (FlowDirection Direction,string? Cancel)? _originalForm;
    private static readonly Dictionary<string,string> FaLabels=new() {
        ["Local Proxy"]="پروکسی محلی",["Mixed port"]="پورت ترکیبی",["Second mixed port"]="پورت ترکیبی دوم",["Enable UDP"]="فعال‌سازی UDP",
        ["Traffic Sniffing"]="شناسایی ترافیک",["Traffic sniffing"]="شناسایی ترافیک",["Sniffing protocols"]="پروتکل‌ها",["Route only"]="فقط مسیریابی",
        ["LAN Sharing"]="اشتراک در شبکه محلی",["Allow LAN connections"]="اتصال از شبکه محلی",["Separate LAN port"]="پورت جداگانه شبکه محلی",
        ["Auth username"]="نام کاربری",["Auth password"]="رمز عبور",["Logging"]="ثبت رویداد",["Connection Defaults"]="پیش‌فرض‌های اتصال",
        ["Protocols & Transport"]="پروتکل‌ها و انتقال",["Startup"]="راه‌اندازی",["Interface"]="رابط کاربری",["Sources & Updates"]="منابع و به‌روزرسانی",
        ["Test Settings"]="تنظیمات آزمون",["Test Endpoints"]="مقصدهای آزمون",["Exceptions"]="استثناها",["Windows System Proxy"]="پروکسی سیستم ویندوز",
        ["System Proxy Script"]="اسکریپت پروکسی سیستم",["TUN Interface"]="رابط TUN",["Addresses & Routes"]="نشانی‌ها و مسیرها",["Compatibility"]="سازگاری",["Protocol Cores"]="هسته‌های پروتکل",
        ["Theme"]="تم",["Basic"]="پایه",["App"]="برنامه",["Speedtest"]="آزمون سرعت",["Proxy"]="پروکسی",["Core"]="هسته"
    };
    private static bool Persian => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="fa";
    private static string L(string en,string fa)=>Persian?fa:en;
    private void ConfigureReferenceSettings()
    {
        var active=ArasThemeManager.IsMaterialActive;
        referenceSheetChrome.Classes.Set("ReferenceSettings",active);
        referenceBrand.IsVisible=referencePaletteLaunch.IsVisible=active;
        referencePaletteLabel.Text=L("Material palettes","پالت‌های متریال");
        AutomationProperties.SetName(referencePaletteLaunch,referencePaletteLabel.Text);
        if(_referenceHeaders.Count==0)
            foreach(var tab in settingsTabs.Items.OfType<TabItem>())
                if(tab.Header is string name)_referenceHeaders.Add(tab,name);
        UpdateReferenceTabHeaders();SetReferenceHeadingSize();
        if(active==_referenceInstalled)return;
        _referenceInstalled=active;
        if(!active){
            foreach(var(row,pair) in _referenceRows){pair.Frame.Children.Remove(pair.Original);row.Child=pair.Original;}
            _referenceRows.Clear();
            if(_protocolRow is {} p){p.Inline.Children.Clear();p.Stack.Children.Clear();Grid.SetColumn(clbdestOverride,0);p.Stack.Children.Add(p.Label);p.Stack.Children.Add(clbdestOverride);_protocolRow=null;}
            foreach(var(lb,value) in _localizedLabels)lb.Text=value;
            _localizedLabels.Clear();
            if(_originalForm is {} old){sheetBody.FlowDirection=old.Direction;btnCancel.Content=old.Cancel;_originalForm=null;}
            btnSave.Content="Confirm";
            AutomationProperties.SetName(btnSave,"Confirm");
            sheetHeading.Text="Settings";return;
        }
        _originalForm=(sheetBody.FlowDirection,btnCancel.Content as string);
        if(Persian){sheetBody.FlowDirection=FlowDirection.RightToLeft;btnCancel.Content="لغو";}
        sheetHeading.Text=L("Settings","تنظیمات");
        string confirm=L("Confirm","تأیید");
        btnSave.Content=ArasIcons.CreateLabel(confirm,ArasGlyph.Check,16,material:true).Panel;
        AutomationProperties.SetName(btnSave,confirm);
        foreach(var(tab,title) in _referenceHeaders){
            if(tab.Content is not Control section)continue;
            int n=0;
            foreach(var row in section.GetLogicalDescendants().OfType<Border>().Where(b=>b.Classes.Contains("ArasSettingRow")).ToArray()){
                if(row.Child is not Control original||_referenceRows.ContainsKey(row))continue;
                string label=original.GetLogicalDescendants().OfType<TextBlock>().FirstOrDefault()?.Text??title;
                if(original is StackPanel stack && stack.Children.Count==2 && stack.Children[0] is TextBlock pcl && ReferenceEquals(stack.Children[1],clbdestOverride)){
                    stack.Children.Clear();var inline=new Grid{ColumnDefinitions=new ColumnDefinitions("Auto,*")};
                    inline.Children.Add(pcl); Grid.SetColumn(clbdestOverride,1);inline.Children.Add(clbdestOverride);
                    stack.Children.Add(inline);_protocolRow=(stack,pcl,inline);
                }
                var glyph=label.ToLowerInvariant() switch{
                    var v when v.Contains("port")=>ArasGlyph.Server,var v when v.Contains("udp")=>ArasGlyph.Wifi,var v when v.Contains("protocol")=>ArasGlyph.Layers,
                    var v when v.Contains("sniff")=>ArasGlyph.Search,var v when v.Contains("route")=>ArasGlyph.Route,var v when v.Contains("lan")=>ArasGlyph.Lan,
                    var v when v.Contains("password")||v.Contains("auth")=>ArasGlyph.Security,var v when v.Contains("log")=>ArasGlyph.Logs,
                    _=>title switch{"Basic"=>ArasGlyph.Tuning,"TUN"=>ArasGlyph.Lan,"Speedtest"=>ArasGlyph.Chart,"Core"=>ArasGlyph.Server,"Proxy"=>ArasGlyph.Public,_=>ArasGlyph.Settings}
                };
                var icon=ArasIcons.Create(glyph,16,material:true);
                var badge=new Border{Width=31,Height=31,Margin=Persian?new Thickness(10,0,0,0):new Thickness(0,0,10,0),CornerRadius=new CornerRadius(16),VerticalAlignment=VerticalAlignment.Center,IsHitTestVisible=false,Child=icon};
                badge.Classes.Add("ReferenceIcon");if((n++ & 1)==1)badge.Classes.Add("Alt");
                var frame=new DockPanel();DockPanel.SetDock(badge,Dock.Left);row.Child=null;frame.Children.Add(badge);frame.Children.Add(original);row.Child=frame;_referenceRows[row]=(frame,original);
            }
            if(Persian)foreach(var lb in section.GetLogicalDescendants().OfType<TextBlock>())if(lb.Text is {} value && FaLabels.TryGetValue(value,out var fa)){_localizedLabels[lb]=value;lb.Text=fa;}
        }
    }
    private void SetReferenceHeadingSize(){
       sheetHeading.FontSize=ArasThemeManager.IsMaterialActive?(Bounds.Height is >0 and <600?34:43):27;
       sheetHeading.FontWeight=ArasThemeManager.IsMaterialActive?FontWeight.Black:FontWeight.Bold;
    }
    private void UpdateReferenceTabHeaders(){
        foreach(var(tab,label) in _referenceHeaders){
            var display=ArasThemeManager.IsMaterialActive&&Persian&&FaLabels.TryGetValue(label,out var fa)?fa:label;
            if(ArasThemeManager.IsMaterialActive && ReferenceEquals(settingsTabs.SelectedItem,tab)){
                if(!_checkedHeaders.TryGetValue(tab,out var selected)){
                    selected=ArasIcons.CreateLabel(display,ArasGlyph.Check,13,material:true);
                    _checkedHeaders.Add(tab,selected);
                }
                selected.Text.Text=display;
                if(!ReferenceEquals(tab.Header,selected.Panel))tab.Header=selected.Panel;
            }
            else if(tab.Header is not string value || value!=display)tab.Header=display;
            AutomationProperties.SetName(tab,display);
            if(ArasThemeManager.IsMaterialActive&&tab.IsSelected&&tab.IsLoaded)Dispatcher.UIThread.Post(()=>tab.BringIntoView(),DispatcherPriority.Background);
        }
    }
}
