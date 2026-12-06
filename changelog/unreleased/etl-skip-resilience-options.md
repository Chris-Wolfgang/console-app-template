type: feature

`cwsubcmdetl --resilience --skip-resilience-options` generates a second (or later) resilient ETL command that reuses the existing `ResilienceOptions.cs` instead of being refused (exit 73) or overwriting it with `--force`; `ResilienceOptions` no longer names one command in its doc comment.
