using System.Collections;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using ServiceLib.Common;

static void Check(bool value, string reason)
{
    if (!value) throw new Exception(reason);
}
var rng = new Random(83951);
int[] required = [1,2,9,10,11,20,50,99,100,101,150,250,999,1000,2000,10000];
var corpus = new List<ProfileLatency>(required.Select(ProfileLatency.FromMeasurement));
corpus.AddRange(Enum.GetValues<LatencyState>().Where(s => s!=LatencyState.Success).Select(s => new ProfileLatency(s,null)));
corpus.Add(new(LatencyState.Success, null)); corpus.Add(new(LatencyState.Success,-21)); corpus.Add(new(LatencyState.Success,0));
var seenMs = new HashSet<int>(); var seenRaw = new HashSet<LatencyState>();
var sw = Stopwatch.StartNew();
for (int i=0;i<10000;i++)
{
    var vals=Enumerable.Range(0,rng.Next(1,30)).Select(j=>new Row($"{j:D3}",rng.Next(4),
        corpus[rng.Next(corpus.Count)],"۱۱ میلی‌ثانیه")).ToArray();
    foreach(var r in vals) { if(r.Sample.Valid) seenMs.Add(r.Sample.Milliseconds!.Value); seenRaw.Add(r.Sample.State); }
    var asc=(i&1)==0;
    var ordered=ProfileLatency.Order(vals,r=>r.Sample,r=>r.Prior,r=>r.Id,asc).ToArray();
    // Independent comparator: no reference to the production SortKey or Valid property.
    var oracle=(Row[])vals.Clone();
    Array.Sort(oracle,(a,b)=>{
        static int Band(ProfileLatency x)=>x.State==LatencyState.Success && x.Milliseconds>0 ? 0 : x.State switch {
          LatencyState.Pending=>1,LatencyState.Unknown or LatencyState.Success=>2,LatencyState.Timeout=>3,
          LatencyState.Unavailable=>4,LatencyState.Error=>5,LatencyState.Cancelled=>6,_=>throw new Exception()};
        var d=Band(a.Sample).CompareTo(Band(b.Sample));
        if(d==0 && Band(a.Sample)==0) d=(asc?1:-1)*a.Sample.Milliseconds!.Value.CompareTo(b.Sample.Milliseconds!.Value);
        if(d==0) d=a.Prior.CompareTo(b.Prior); if(d==0) d=string.CompareOrdinal(a.Id,b.Id); return d;
    });
    Check(ordered.SequenceEqual(oracle),"ordering");
    Check(ProfileLatency.Order(vals.Reverse(),r=>r.Sample,r=>r.Prior,r=>r.Id,asc).SequenceEqual(oracle),"deterministic ties");
    var wanted=vals[rng.Next(vals.Length)];
    Check(ProfileSelectionIdentity.Select(ordered,r=>r.Id,wanted.Id,vals[0].Id,false)==wanted,"selected wrong row after sort");
    var remaining=ordered.Where(r=>r.Id!=wanted.Id).ToArray();
    Check(ProfileSelectionIdentity.Select(remaining,r=>r.Id,wanted.Id,vals[0].Id,true)==null,"filter selected unrelated row");
    Check(ProfileSelectionIdentity.Select(ordered,r=>r.Id,wanted.Id,vals[0].Id,true)==wanted,"filter restore");
}
Check(seenMs.SetEquals(required) && seenRaw.SetEquals(Enum.GetValues<LatencyState>()),"missing mandatory coverage");
var book=new ProfileProbeBook(); int commits=0;
for(int i=0;i<10000;i++)
{
    var id=i.ToString(); var old=book.Begin([id]); var next=book.Begin([id]);
    var success=ProfileLatency.FromMeasurement(10);
    Check(book.Apply(id,next,success,()=>commits++),"current sample rejected");
    Check(!book.Apply(id,old,new(LatencyState.Timeout,null),()=>commits++),"stale sample accepted");
    Check(book.Read(id,0)==success && !book.IsCurrent(id,old),"stale sample overwrote result");
    book.Forget(id);
    Check(!book.Apply(id,next,success,()=>commits++),"update after edit/delete accepted");
}
Check(commits==10000,"stale callbacks ran");
var rows=Enumerable.Range(0,10000).Select(i=>new Row($"R{i:D5}",i,ProfileLatency.FromMeasurement(rng.Next(1,10000)),ProfileSearchText.Fold($"تهران كيان {i} group"))).ToArray();
for(int i=0;i<1000;i++)
{
    var needle=(i%2==0?"کیان":"كيان")+" "+i;
    var tokens=ProfileSearchText.Tokens(needle);
    Check(ProfileSearchText.Matches(rows[i].Label,tokens),"literal unicode match");
    Check(!ProfileSearchText.Matches(rows[i].Label,ProfileSearchText.Tokens(needle+" nope")),"spurious match");
}
var times=new List<object>();
foreach(int n in new[]{0,1,10,100,1000,5000,10000})
{
    var subset=rows.Take(n).ToArray();
    var runs=new double[15];
    for(int i=0;i<runs.Length;i++){var watch=Stopwatch.StartNew(); var sorted=ProfileLatency.Order(subset,r=>r.Sample,r=>r.Prior,r=>r.Id,true).ToArray(); watch.Stop();Check(sorted.Length==n,"size"); runs[i]=watch.Elapsed.TotalMilliseconds;}
    Array.Sort(runs);times.Add(new{rows=n,p50_ms=runs[7],max_ms=runs[^1]});
}
int serialized=0;
if(args.Length>0)
{
    // Invoke the actual, built production encoder and decoder, not a reimplementation.
    var dir=Path.GetFullPath(args[0]);
    AssemblyLoadContext.Default.Resolving+=(_,name)=>{var file=Path.Combine(dir,name.Name+".dll");return File.Exists(file)?AssemblyLoadContext.Default.LoadFromAssemblyPath(file):null;};
    var asm=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dir,"ServiceLib.dll"));
    var item=asm.GetType("ServiceLib.Models.Entities.ProfileItem",true)!;
    var tag=asm.GetType("ServiceLib.Enums.EConfigType",true)!;
    var inner=asm.GetType("ServiceLib.Handler.Fmt.InnerFmt",true)!;
    var to=inner.GetMethod("ToUri")!;var from=inner.GetMethod("Resolve")!;
    var listType=typeof(List<>).MakeGenericType(item);
    string[] fields=["Remarks","Address","ProtoExtra","TransportExtra","IndexId","ConfigType","Port","TargetStrategy"];
    var props=fields.ToDictionary(k=>k,k=>item.GetProperty(k)!);
    for(int i=0;i<5000;i++)
    {
        var ent=Activator.CreateInstance(item)!;string id="offline-"+i;
        var title="کیان #"+i;var extra="{\"FutureSyntheticField\":"+i+"}";
        props["IndexId"].SetValue(ent,id);props["ConfigType"].SetValue(ent,Enum.Parse(tag,"VLESS"));
        props["Port"].SetValue(ent,443);props["Address"].SetValue(ent,"node.invalid");props["Remarks"].SetValue(ent,title);
        props["ProtoExtra"].SetValue(ent,extra);props["TransportExtra"].SetValue(ent,extra);props["TargetStrategy"].SetValue(ent,"AsIs");
        var src=(IList)Activator.CreateInstance(listType)!;src.Add(ent);
        var uri=(string)to.Invoke(null,[src])!;
        var decoded=(IList)from.Invoke(null,[uri,"fixture"])!;
        Check(decoded.Count==1,"lost config");var e=decoded[0]!;
        Check((string)props["IndexId"].GetValue(e)! != id && (string)props["Remarks"].GetValue(e)! == title && (int)props["Port"].GetValue(e)! ==443,"semantics");
        Check(string.IsNullOrEmpty((string?)props["TargetStrategy"].GetValue(e)),"leaked local-only field");
        foreach(var f in new[]{"ProtoExtra","TransportExtra"}){using var js=JsonDocument.Parse((string)props[f].GetValue(e)!); Check(js.RootElement.GetProperty("FutureSyntheticField").GetInt32()==i,"lost extension");}
        serialized++;
    }
}
Console.WriteLine(JsonSerializer.Serialize(new{fixture="offline deterministic production-source replay; no OS profiles/network/GUI",randomSeed=83951,sortCases=10000,identityCases=10000,staleCallbacksCases=10000,unicodeQueries=1000,innerUriRoundTrips=serialized,totalMs=sw.ElapsedMilliseconds,sortBenchmark=times},new JsonSerializerOptions{WriteIndented=true}));
record Row(string Id,int Prior,ProfileLatency Sample,string Label);
