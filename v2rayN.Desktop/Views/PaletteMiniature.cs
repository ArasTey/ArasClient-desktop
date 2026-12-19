using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace ArasClient.Desktop.Views;
/// <summary>A compact drawing of the actual palette roles, not a screenshot and not animated.</summary>
public sealed class PaletteMiniature : Control
{
    private IBrush _base=Brushes.Black,_primary=Brushes.White,_secondary=Brushes.Gray,_tertiary=Brushes.LightGray;
    private IPen _down=new Pen(Brushes.White,1.6),_up=new Pen(Brushes.Gray,1.6);
    private Geometry? _flower,_waveA,_waveB;private Size _dimensions;
    private string _key="";
    public PaletteMiniature(){Height=54;IsHitTestVisible=false;ClipToBounds=true;}
    public void Update(string bg,string one,string two,string three){
        var id=bg+one+two+three;if(id==_key)return;_key=id;
        _base=new SolidColorBrush(Color.Parse(bg));_primary=new SolidColorBrush(Color.Parse(one));
        _secondary=new SolidColorBrush(Color.Parse(two));_tertiary=new SolidColorBrush(Color.Parse(three));
        _down=new Pen(_secondary,1.6);_up=new Pen(_primary,1.6);InvalidateVisual();
    }
    public override void Render(DrawingContext dc){
        base.Render(dc);var w=Bounds.Width;var h=Bounds.Height;if(w<20||h<12)return;
        if(_flower is null||_dimensions!=Bounds.Size){
            _dimensions=Bounds.Size;
            var flower=new StreamGeometry();using(var g=flower.Open()){
                for(int i=0;i<130;i++){double a=i*2*Math.PI/129;double r=(.9+.1*Math.Cos(8*a))*h*.205;var p=new Point(w*.5+r*Math.Cos(a),h*.27+r*Math.Sin(a));
                    if(i==0)g.BeginFigure(p,true);else g.LineTo(p);}
                g.EndFigure(true);
            }_flower=flower;
            StreamGeometry wave(int sign){var s=new StreamGeometry();using(var g=s.Open()){
                  for(int i=0;i<=36;i++){double t=i/36d; var xy=new Point((.08+.84*t)*w,(.72+sign*.058*Math.Sin(t*Math.PI*2.4))*h);
                    if(i==0)g.BeginFigure(xy,false);else g.LineTo(xy);}g.EndFigure(false);}
                return s;}
            _waveA=wave(1);_waveB=wave(-1);
        }
        dc.DrawRectangle(_base,null,new Rect(0,0,w,h),9,9);dc.DrawGeometry(_tertiary,null,_flower);
        dc.DrawRectangle(_primary,null,new Rect(.20*w,.51*h,.60*w,.085*h),3,3);
        dc.DrawGeometry(null,_down,_waveA);dc.DrawGeometry(null,_up,_waveB);
        dc.DrawRectangle(_secondary,null,new Rect(.40*w,.87*h,.20*w,2.3),1,1);
    }
}
