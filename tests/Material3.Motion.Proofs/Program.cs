using ArasClient.Desktop.Controls;
using ArasClient.Desktop.Motion;
using V = ArasClient.Desktop.Controls.MaterialConnectionGeometry.Vertex;

long cases = 0, checks = 0;
void Require(bool value, string message) { ++checks; if (!value) throw new Exception(message); }
var shape = new V[MaterialConnectionGeometry.Nodes];
void Check(float busy, float online, float rejected=0)
{
    MaterialConnectionGeometry.Fill(shape, busy, online, rejected);
    ++cases;
    double cx = 0, cy = 0;
    for (int i = 0; i < shape.Length; ++i)
    {
        var p = shape[i]; var q = shape[(i+1)%shape.Length];
        var rad = Math.Sqrt(p.X*p.X+p.Y*p.Y);
        Require(double.IsFinite(rad) && rad>.799 && rad<1.001, "radius / projected weight");
        Require(p.X*q.Y-p.Y*q.X>0, "consistent polar correspondence and winding");
        cx += p.X; cy += p.Y;
    }
    Require(Math.Abs(cx) + Math.Abs(cy) < .0001,"stationary center");
}
for (int i=-2;i<=22;i++) for(int j=-2;j<=22;j++) foreach (var e in new[]{0f,.35f,1f}) Check(i/20f,j/20f,e);
void Endpoint(int busy,int online,int peaks)
{
    Check(busy,online);
    var rr=shape.Select(p=>Math.Sqrt(p.X*p.X+p.Y*p.Y)).ToArray();
    if(peaks==0) {Require(rr.Max()-rr.Min()<.00001,"settled circle");return;}
    Require(Enumerable.Range(0,rr.Length).Count(i=>rr[i]>rr[(i+1)%rr.Length]+.0001 && rr[i]>rr[(i+rr.Length-1)%rr.Length]+.0001)==peaks,"silhouette lobes");
}
Endpoint(0,0,8); Endpoint(1,0,4); Endpoint(0,1,0); Check(0,0,1);
Require(shape[0].X<.90 && shape[8].X>.69, "rejected rounded-square silhouette distinct from circle and diamond");
var spec=new MotionSpec(470,.95);var rng=new Random(709);
var b=new ArasSpring(0);var o=new ArasSpring(0);
for(int i=0; i<480; i++)
{
    var next=rng.Next(3);
    var x=b.Value;var y=o.Value;var dx=b.Velocity;var dy=o.Velocity;
    b.To(next==1?1:0,spec); o.To(next==2?1:0,spec);
    Require(b.Value==x && o.Value==y && b.Velocity==dx && o.Velocity==dy,"retarget continuity");
    var n=rng.Next(1,8);
    for (int j=0;j<n;j++){ var dt=1.0/rng.Next(40,145); b.Step(dt);o.Step(dt);Check((float)b.Value,(float)o.Value); }
}
b.To(0,spec);o.To(1,spec);b.Step(2);o.Step(2);
Require(!b.IsRunning && !o.IsRunning && b.Value==0 && o.Value==1,"zero idle morph after settling");
Console.WriteLine($"PASS: {cases} endpoint/intermediate contours; {checks} numerical assertions; 480 deterministic rapid retargets.");
