using System.Text.Json;
using ServiceLib.Services.Statistics;
var checks = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new Exception(name);
    checks++;
}
var source = new TrafficMeasurement();
var owner = new TrafficOwner(1, "fixture");
Check(source.Observe(owner, new(4000,9000), 2000, 1000) == null, "cold baseline");
var first = source.Observe(owner,new(4200,9500),4000,1000);
Check(first?.Rate == new TrafficBytes(100,250), "sub-kB/s unequal direction and irregular interval");
Check(first?.Delta == new TrafficBytes(200,500), "volume != rate");
Check(source.Observe(owner,new(4300,9600),3500,1000)==null,"out-of-order drop");
Check(source.Observe(owner,new(4200,9500),5000,1000)?.Rate==new TrafficBytes(0,0),"measured idle");
Check(source.Observe(owner,new(10,10000),6000,1000)==null,"upload counter reset");
Check(source.Observe(owner,new(20,10010),7000,1000)?.Delta==new TrafficBytes(10,10),"reset no historical spike");
Check(source.Observe(new(2,owner.Profile),new(50,50),8000,1000)==null,"same profile restarted");
Check(source.Observe(new(2,"other"),new(50,50),9000,1000)==null,"changed profile");
Check(TrafficMeasurement.Clash("""{"up":79,"down":0}""")==new TrafficBytes(79,0),"Clash sub-kB upload");
Check(TrafficMeasurement.Clash("""{"up":0,"down":513}""")==new TrafficBytes(0,513),"Clash sub-kB download");
foreach (var bad in new[]{"","null","{}","[]","{\"up\":0}","{\"up\":-1,\"down\":1}"})
    Check(TrafficMeasurement.Clash(bad)==null,"missing Clash != zero");
foreach(var bad in new[]{"","{}", "[]", """{"stats":{"outbound":{"proxy":{"uplink":1}}}}"""})
    Check(TrafficMeasurement.Xray(bad)==null,"missing Xray != zero");
Check(TrafficMeasurement.Xray("""{"stats":{"outbound":{"proxy":{"uplink":1,"downlink":2},"proxy-2":{"uplink":3,"downlink":4},"direct":{"uplink":5,"downlink":6},"other":{"uplink":102,"downlink":650}}}}""")==new TrafficBytes(4,6,5,6),"Xray classified directions");
foreach(var bad in new[]{"", "{}", """{"ip":"127.0.0.1","country":"US"}""","""{"ip":"::ffff:10.0.0.1","country":"US"}""","""{"ip":"invalid","country":"GB"}""","""{"error":true,"ip":"1.1.1.1"}"""})
    Check(ExitIdentity.Parse(bad)==null,"no fabricated location");
Check(ExitIdentity.Parse("""{"ip":"1.1.1.1","location":{"country_code":"au"}}""")==("AU","1.1.1.1"),"provider field mapping (synthetic)");
Check(ExitIdentity.Parse("""{"query":"1.1.1.1"}""")==("unknown","1.1.1.1"),"Unknown when provider omits country");
if(args.Length == 1)
{
    using var file=JsonDocument.Parse(File.ReadAllText(args[0]));
    var r=file.RootElement;
    var baseline=TrafficMeasurement.Xray(r.GetProperty("before").GetRawText()) ?? throw new Exception("parse real baseline");
    var after=TrafficMeasurement.Xray(r.GetProperty("after").GetRawText()) ?? throw new Exception("parse real after");
    var watch=new TrafficMeasurement();
    watch.Observe(owner,baseline,0,1000000000);
    var read=watch.Observe(owner,after,r.GetProperty("elapsed_ns").GetInt64(),1000000000);
    Check(read?.Delta.Up==r.GetProperty("upload").GetInt64(),"real upload byte equality");
    Check(read?.Delta.Down==r.GetProperty("download").GetInt64(),"real download byte equality");
    Check(read?.Rate.Up > read?.Rate.Down && read?.Rate.Down > 0,"real rates direction");
    Console.WriteLine($"Loopback Xray: Δupload={read?.Delta.Up} Δdownload={read?.Delta.Down} elapsed={r.GetProperty("elapsed_ns").GetInt64()/1e9:F3}s measured UP={read?.Rate.Up} B/s DOWN={read?.Rate.Down} B/s");
}
Console.WriteLine($"{checks} checks passed");
