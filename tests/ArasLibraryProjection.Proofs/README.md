# Large profile library projection proof

This .NET 10 console harness links the same pure comparison and single-worker coordinator used in the desktop ViewModel. It does not launch Avalonia, load any user profile, collect a socket connection, or change proxy settings. It compares against the original stable LINQ ordering with 10,000 synthetic entries, three culture comparers, duplicate ties, invalid/unknown/reachable samples, and diverse normalized search patterns. Adversarial cases replace 500 accepted requests; cancel a queued publication during application-close; cancel and resume; and verify latest-only owner-thread failure notification.

The timings printed here are small CPU-only diagnostics, not UI latency, refresh-rate, whole-app RSS, or proof of a specific memory budget. Workers offload filtering/sorting; UI still takes a bounded immutable input snapshot and publishes one batch without touching Avalonia from the worker.

Run locally with a compatible .NET SDK:

    dotnet run --project tests/ArasLibraryProjection.Proofs -c Release -p:PublishSingleFile=false
