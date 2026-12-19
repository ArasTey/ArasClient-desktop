using ServiceLib.Events;
var q = new UiNoticeQueue(); int checks = 0;
void Check(bool b) { checks++; if (!b) throw new Exception("Notice contract failed: " + checks); }
var fail = new UiNotice("failed", NoticeKind.Error, true);
var warning = new UiNotice("check", NoticeKind.Warning);
var ok = new UiNotice("good", NoticeKind.Success);
var info = new UiNotice("one");
q.Enqueue(info); q.Enqueue(fail); q.Enqueue(warning); q.Enqueue(fail); q.Enqueue(warning); q.Enqueue(ok);
Check(q.Count == 4);
Check(q.Take() == fail); Check(q.Take() == warning); Check(q.Take() == info); Check(q.Take() == ok); Check(q.Take() == null);
for (int i = 0; i < 10000; i++) { q.Enqueue(new(i.ToString(), NoticeKind.Error)); Check(q.Count <= UiNoticeQueue.Capacity); }
q.Enqueue(info); Check(q.Count == UiNoticeQueue.Capacity);
for (int i = 9992; i < 10000; i++) Check(q.Take() == new UiNotice(i.ToString(), NoticeKind.Error));
q.Enqueue(fail); for(int i=0;i<7;i++) q.Enqueue(new(i.ToString())); q.Enqueue(warning);
Check(q.Count == 8); Check(q.Take() == fail); Check(q.Take() == warning); Check(q.Take()?.Text == "1");
q.Clear(); Check(q.Count == 0); Check(q.Take() == null);
Console.WriteLine($"{checks:N0} assertions passed: stable priority, duplicate suppression, capacity, admission, eviction, clearing, 10000-event pressure.");
