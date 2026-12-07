type: fix

`cwsubcmdetl`: `ExecuteEtlAsync` now takes the cancellable ETL abstractions and forwards the command's `CancellationToken` to extract, transform and load (with `--resilience`, the per-attempt token Polly passes), so Ctrl+C, host shutdown or an attempt timeout stops a running pass. Code that passes an extractor/transformer/loader implementing only the non-cancellable interfaces must implement the cancellable ones (the ETL base classes already do).
