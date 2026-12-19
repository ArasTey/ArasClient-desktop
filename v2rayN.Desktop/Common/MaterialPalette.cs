using System.Text.Json;
using Avalonia.Platform;

namespace ArasClient.Desktop.Common;

public sealed record MaterialPaletteChoice(string Key, string Name, string Primary, string Secondary, string Tertiary, string Background);

// Preferences affect the desktop presentation only. The backend configuration is not serialized here.
// A preview is transient; confirming atomically replaces a single small, versioned sibling file.
public static class MaterialPalette
{
    internal const string Signature = "aras-signature", DefaultSeed = "#DDB6FF";
    private const string FileName = "aras-material-palette-v1.json";
    private sealed record Selection(string Key, string Appearance, string Seed);
    private static readonly Selection Default = new(Signature, "dark", DefaultSeed);
    private static Selection _saved = Default;
    private static Selection? _draft;
    private static bool _loaded;
    private static string[] _recent = [];
    private static IPlatformSettings? _listening;
    public static IReadOnlyList<MaterialPaletteChoice> Choices { get; } = Array.AsReadOnly(new MaterialPaletteChoice[]
    {
        new(Signature,"Aras Signature",DefaultSeed,"#E2B9FB","#A8FAC2","#180B19"),
        new("pixel-blue","Pixel Blue","#8AB4F8","#A8C7FA","#A8E6CF","#0E141D"),
        new("mint-garden","Mint Garden","#71E7B0","#A9EFCB","#9ACBFF","#0B1712"),
        new("lavender-dream","Lavender Dream","#C9A7FF","#E4C1FF","#FFB4DA","#171020"),
        new("ocean-depth","Ocean Depth","#60D9F5","#80CBC4","#A8BAFF","#08161C"),
        new("peach-bloom","Peach Bloom","#FFB59C","#FFD0B5","#E8B5DB","#20120F"),
        new("rose-quartz","Rose Quartz","#FFADD8","#F7B8CF","#C4B5FD","#1F101A"),
        new("solar-amber","Solar Amber","#FFD36A","#FFE1A4","#FFB68B","#1B160A"),
        new("forest","Forest","#99D98C","#B9E4AB","#91D8CB","#10180E"),
        new("arctic","Arctic","#B8DFFF","#C5E7F2","#BEC7FF","#10161C"),
        new("monochrome","Monochrome","#E4E4E7","#C8C8CE","#A9A9B2","#101012"),
        new("amoled-black","AMOLED Black","#CBB5FF","#A9F1D0","#AFC6FF","#000000"),
        new("custom","Custom Material You",DefaultSeed,"#E2B9FB","#A8FAC2","#180B19")
    });

    private static Selection Saved { get { EnsureLoaded(); return _saved; } }
    private static Selection Active => _draft ?? Saved;
    public static string SelectedKey => Saved.Key;
    public static string Appearance => Saved.Appearance;
    public static string CustomHex => Saved.Seed;
    public static IReadOnlyList<string> RecentColors { get { EnsureLoaded(); return Array.AsReadOnly(_recent); } }
    internal static bool Light => ResolveLight(Active.Appearance);
    internal static string CacheKey => $"{Active.Key}/{Light}/{(Active.Key == "custom" ? Active.Seed : "")}";
    internal static void DiscardPreview() => _draft = null;
    public static bool IsValidHex(string? text) => Normalize(text) != null;
    private static string? Normalize(string? text)
    {
        var value=text?.Trim();
        if(value?.StartsWith('#') == true) value = value[1..];
        return value?.Length == 6 && value.All(char.IsAsciiHexDigit) ? "#" + value.ToUpperInvariant() : null;
    }
    private static Selection? Validate(string? key, string? appearance, string? hex)
    {
        if (!Choices.Any(p => p.Key == key) || appearance is not ("dark" or "light" or "system")) return null;
        var seed = Normalize(hex);
        if (key=="custom" && seed is null) return null;
        return new(key!, appearance, seed ?? _saved.Seed);
    }
    private static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded=true;
        try
        {
            string file=Path.Combine(ServiceLib.Common.Utils.StartupPath(), "guiConfigs", FileName);
            if (!File.Exists(file) || new FileInfo(file).Length > 16384) return;
            using var doc=JsonDocument.Parse(File.ReadAllBytes(file), new JsonDocumentOptions{ MaxDepth=4 });
            var root=doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("version", out var version) || version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var ver) || ver != 1) return;
            string? Read(string k) => root.TryGetProperty(k,out var e) && e.ValueKind == JsonValueKind.String ? e.GetString() : null;
            _saved = Validate(Read("palette"),Read("appearance"),Read("seed")) ?? Default;
            if (root.TryGetProperty("recent", out var recent) && recent.ValueKind==JsonValueKind.Array)
                _recent=recent.EnumerateArray().Where(x=>x.ValueKind==JsonValueKind.String).Select(x=>Normalize(x.GetString())).OfType<string>().Distinct().Take(8).ToArray();
        }
        catch (Exception ex) when(ex is JsonException or IOException or UnauthorizedAccessException) { }
    }
    private static bool Store(Selection p, string[] recent)
    {
        string? tmp=null;
        try
        {
            var path=ServiceLib.Common.Utils.GetConfigPath(FileName);
            tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            using (var file=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                using var writer=new Utf8JsonWriter(file);
                writer.WriteStartObject(); writer.WriteNumber("version",1);
                writer.WriteString("palette",p.Key);writer.WriteString("appearance",p.Appearance);writer.WriteString("seed",p.Seed);
                writer.WriteStartArray("recent");foreach (var color in recent) writer.WriteStringValue(color);
                writer.WriteEndArray();writer.WriteEndObject();writer.Flush();file.Flush(flushToDisk:true);
            }
            File.Move(tmp,path,overwrite:true); tmp=null; return true;
        }
        catch (Exception e) when(e is IOException or UnauthorizedAccessException) {return false;}
        finally { if(tmp!=null) { try { File.Delete(tmp); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } } }
    }
    public static bool TryPreview(string key,string appearance,string customHex)
    {
        EnsureLoaded();
        if (Validate(key,appearance,customHex) is not { } value) return false;
        if (value==Active) return true;
        _draft=value;
        Refresh();return true;
    }
    public static void CancelPreview()
    {
        if (_draft==null) return;
        var repaint=_draft != Saved; _draft=null;
        if (repaint) Refresh();
    }
    public static bool TryApply(string key,string appearance,string customHex)
    {
        EnsureLoaded();
        if (Validate(key,appearance,customHex) is not { } p) return false;
        var recent = p.Key=="custom" ? new[]{p.Seed}.Concat(_recent).Distinct().Take(8).ToArray() : _recent;
        if (p!=_saved || !_recent.SequenceEqual(recent))
            if (!Store(p,recent)) return false;
        bool repaint=Active!=p; _recent=recent;_saved=p;_draft=null;
        if (repaint) Refresh();return true;
    }
    public static bool Reset() => TryApply(Signature,"dark",DefaultSeed);
    private static void Refresh()
    {
        if (ArasThemeManager.IsMaterialActive) ArasThemeManager.ApplyTheme(ArasThemeManager.MaterialKey);
    }
    internal static void ObserveSystem()
    {
        var platform=Application.Current?.PlatformSettings;
        if(platform==null || _listening==platform) return;
        if(_listening != null) _listening.ColorValuesChanged -= OnSystem;
        _listening=platform; platform.ColorValuesChanged += OnSystem;
    }
    private static void OnSystem(object? sender, PlatformColorValues e)
    {
        if (ArasThemeManager.IsMaterialActive && Active.Appearance=="system")
            Avalonia.Threading.Dispatcher.UIThread.Post(() => { if(Active.Appearance=="system") Refresh(); });
    }
    private static bool ResolveLight(string a) => a=="light" || (a=="system" && Application.Current?.PlatformSettings?.GetColorValues().ThemeVariant==PlatformThemeVariant.Light);

    public static MaterialPaletteChoice Preview(string key,string appearance,string customHex)
    {
        var colors=Make(Validate(key,appearance,customHex) ?? Default);
        var choice=Choices.FirstOrDefault(x=>x.Key==key) ?? Choices[0];
        return choice with { Primary=colors["Primary"], Secondary=colors["Secondary"], Tertiary=colors["Tertiary"], Background=colors["Background"] };
    }
    // The desktop accesses theme descriptions while retargeting windows. Keep the last
    // immutable-by-contract role map; never keep an unbounded dictionary of custom seeds.
    private static Selection? _cachedSelection;
    private static bool _cachedLight;
    private static IReadOnlyDictionary<string,string>? _cachedRoles;
    internal static IReadOnlyDictionary<string,string> ColorRoles()
    {
        var p=Active; bool light=ResolveLight(p.Appearance);
        if (_cachedRoles is not null && _cachedSelection==p && _cachedLight==light) return _cachedRoles;
        _cachedRoles=Make(p); _cachedSelection=p; _cachedLight=light; return _cachedRoles;
    }
    private static Dictionary<string,string> Make(Selection selection)
    {
        var c=Choices.First(x=>x.Key==selection.Key);
        bool light=ResolveLight(selection.Appearance), signature=c.Key==Signature;
        var primary=c.Primary; var secondary=c.Secondary; var tertiary=c.Tertiary; var background=c.Background;
        if(c.Key=="custom")
        {
            primary=Tone(selection.Seed,.81,.16); secondary=Tone(selection.Seed,.83,.078,18);
            tertiary=Tone(selection.Seed,.84,.105,78);background=Tone(selection.Seed,.15,.030);
        }
        string canvas=light ? Tone(primary,.982,.012) : background;
        string surface=light ? Tone(primary,.965,.015) : signature?"#190C1A":Tone(primary,.203,.026);
        string low=light ? Tone(primary,.946,.018) : signature?"#241224":Tone(primary,.225,.027);
        string card=light ? Tone(primary,.926,.021) : signature?"#2B1B2B":Tone(primary,.252,.031);
        string high=light ? Tone(primary,.902,.024) : signature?"#342136":Tone(primary,.295,.032);
        string highest=Tone(primary,light?.871:.337,.032);
        string accent=light?Tone(primary,.398,.142):primary;
        string second=light?Tone(secondary,.395,.100):secondary;
        string third=light?Tone(tertiary,.395,.104):tertiary;
        // Harmonize operational hues rather than replacing green/amber/red with a seed:
        // connected remains recognizably green while families subtly shift its highlight.
        string green=signature?"#A8FAC2":Mix("#A8FAC2",tertiary,.19);
        string blue=signature?"#A3B8FD":Mix("#A3B8FD",primary,.22);
        string down=light?Tone(green,.41,.118):green, up=second;
        string label=light?Tone(primary,.19,.029):signature?"#FFF5FA":Tone(primary,.978,.010);
        string sub=light?Tone(primary,.36,.031):signature?"#DDCFDF":Tone(primary,.859,.028);
        string success=light?Tone(green,.38,.109):green;
        string amber=light?"#755500":"#FFE08A", error=light?"#A92A2B":"#FFB4AB";
        string ink=light?"#FFFFFF":Tone(primary,.17,.029);
        string onPrimary=light?"#FFFFFF":signature?"#30163D":Tone(primary,.20,.046);
        string onGreen=light?"#FFFFFF":"#102719";
        string contrastContainer=light?Tone(primary,.87,.055):Tone(primary,.34,.058);
        var r=new Dictionary<string,string>(StringComparer.Ordinal)
        {
            ["Background"]=canvas,["Surface"]=surface,["SurfaceContainerLowest"]=light?"#FFFFFF":c.Key=="amoled-black"?"#000000":Tone(primary,.136,.021),
            ["SurfaceContainerLow"]=low,["SurfaceContainer"]=card,["SurfaceContainerHigh"]=high,["SurfaceContainerHighest"]=highest,
            ["Primary"]=accent,["OnPrimary"]=onPrimary,["PrimaryHover"]=Tone(primary,light?.36:.89,.108),["PrimaryPressed"]=Tone(primary,light?.32:.75,.116),
            ["PrimaryContainer"]=contrastContainer,["PrimaryContainerHover"]=Tone(primary,light?.83:.406,.063),["OnPrimaryContainer"]=light?Tone(primary,.23,.070):Tone(primary,.936,.032),
            ["Secondary"]=second,["OnSecondary"]=ink,["SecondaryContainer"]=Tone(secondary,light?.874:.328,.05),["OnSecondaryContainer"]=label,
            ["Tertiary"]=third,["OnTertiary"]=ink,["TertiaryContainer"]=Tone(tertiary,light?.876:.328,.06),["OnTertiaryContainer"]=label,
            ["OnSurface"]=label,["OnSurfaceVariant"]=sub,["OnSurfaceMuted"]=Tone(primary,light?.415:.747,.022),
            ["Outline"]=Tone(primary,light?.49:.71,.028),["OutlineVariant"]=Tone(primary,light?.76:.405,.040),
            ["HoverLayer"]=WithAlpha(label,"14"),["PressedLayer"]=WithAlpha(accent,"23"),["DisabledContent"]=Tone(primary,light?.505:.64,.014),["DisabledContainer"]=highest,
            ["DisconnectedContainer"]=low,["Disconnected"]=light?Tone(blue,.447,.125):blue,["OnDisconnected"]=light?"#FFFFFF":"#161831",
            ["ConnectingContainer"]=Tone("#FFE08A",light?.915:.30,.074),["Connecting"]=amber,["OnConnecting"]=light?"#FFFFFF":"#332600",
            ["ConnectedContainer"]=Tone(green,light?.922:.30,.061),["Connected"]=success,["OnConnected"]=onGreen,["Success"]=success,
            ["Warning"]=amber,["WarningContainer"]=Tone("#FFE08A",light?.916:.30,.061),["Error"]=error,["OnError"]=light?"#FFFFFF":"#42090C",
            ["ErrorContainer"]=Tone(error,light?.918:.33,.079),["OnErrorContainer"]=light?"#410508":"#FFDEDB",
            ["DownloadContainer"]=Tone(green,light?.926:.299,.044),["UploadContainer"]=Tone(secondary,light?.922:.303,.045),
            ["Download"]=down,["Upload"]=up,["OnBackground"]=label,["SurfaceDim"]=low,["SurfaceBright"]=highest,
            ["InverseSurface"]=light?Tone(primary,.26,.023):Tone(primary,.911,.017),["InverseOnSurface"]=light?"#FFF8FE":"#231C24",
            ["InversePrimary"]=Tone(primary,light?.83:.40,.128),["Shadow"]="#000000",["Scrim"]="#99000000",["Transparent"]="#00000000",
            ["LatencyExcellent"]=success,["LatencyGood"]=light?"#325A48":"#AADCC1",["LatencyPoor"]=amber,["LatencyTimeout"]=error,
            ["ServerSelector"]=accent,["OnServerSelector"]=onPrimary,["NavigationIndicator"]=accent,["OnNavigationIndicator"]=onPrimary,
            ["StatusIndicator"]=sub,["ConnectionReconnecting"]=amber,["ConnectionDisconnecting"]=Tone(secondary,light?.41:.84,.071)
        };
        foreach (var (alias, role) in new (string,string)[]{("ConnectionConnected","Connected"),("OnConnectionConnected","OnConnected"),("ConnectionConnecting","Connecting"),
                 ("OnConnectionConnecting","OnConnecting"),("ConnectionDisconnected","Disconnected"),("OnConnectionDisconnected","OnDisconnected"),("ConnectionError","Error"),
                 ("OnConnectionError","OnError"),("DownloadAccent","Download"),("UploadAccent","Upload"),("NetworkGraphDownload","Download"),("NetworkGraphUpload","Upload")})
            r[alias]=r[role];
        return r;
    }

    private static string Mix(string a,string b,double weight)
    {
        int x=Convert.ToInt32(a[1..],16), y=Convert.ToInt32(b[1..],16);
        int Byte(int shift) => (int)Math.Round(((x>>shift)&255)*(1-weight)+((y>>shift)&255)*weight);
        return $"#{Byte(16):X2}{Byte(8):X2}{Byte(0):X2}";
    }
    private static string WithAlpha(string hex, string alpha) => "#"+alpha+hex[1..];

    // Perceptual OKLCH fallback: find the requested tone at the seed hue, mapping to the sRGB
    // gamut by reducing chroma, not by clipping channels or simply substituting an accent.
    // Achromatic input intentionally produces neutral ramps.
    private static string Tone(string hex,double lightness,double chromaLimit,double hueOffset=0)
    {
        var value=Convert.ToInt32(hex[1..],16);
        static double Lin(int x) { double t=x/255d;return t<=.04045?t/12.92:Math.Pow((t+.055)/1.055,2.4); }
        double r=Lin((value>>16)&255),g=Lin((value>>8)&255),b=Lin(value&255);
        var l=Math.Cbrt(.4122214708*r+.5363325363*g+.0514459929*b);
        var m=Math.Cbrt(.2119034982*r+.6806995451*g+.1073969566*b);
        var s=Math.Cbrt(.0883024619*r+.2817188376*g+.6299787005*b);
        var a=1.9779984951*l-2.428592205*m+.4505937099*s;
        var d=.0259040371*l+.7827717662*m-.808675766*s;
        var hue=Math.Atan2(d,a)+hueOffset*Math.PI/180;
        var seedChroma=Math.Sqrt(a*a+d*d);
        var max=Math.Min(chromaLimit, seedChroma*1.1);
        (double r,double g,double b) ToRgb(double chroma)
        {
            var x=chroma*Math.Cos(hue);var y=chroma*Math.Sin(hue);
            var ll=Math.Pow(lightness+.3963377774*x+.2158037573*y,3);var mm=Math.Pow(lightness-.1055613458*x-.0638541728*y,3);var ss=Math.Pow(lightness-.0894841775*x-1.291485548*y,3);
            return (4.0767416621*ll-3.3077115913*mm+.2309699292*ss,-1.2684380046*ll+2.6097574011*mm-.3413193965*ss,-.0041960863*ll-.7034186147*mm+1.707614701*ss);
        }
        bool InGamut((double r,double g,double b) x)=> x.r is >=0 and <=1 && x.g is >=0 and <=1 && x.b is >=0 and <=1;
        var color=ToRgb(max);
        if(!InGamut(color)) { double lo=0,hi=max; for(int i=0;i<12;i++){var mid=(lo+hi)*.5;if(InGamut(ToRgb(mid)))lo=mid;else hi=mid;} color=ToRgb(lo); }
        static int Byte(double v) => (int)Math.Round(255*Math.Clamp(v<=.0031308?12.92*v:1.055*Math.Pow(v,1d/2.4)-.055,0,1));
        return $"#{Byte(color.r):X2}{Byte(color.g):X2}{Byte(color.b):X2}";
    }
}
