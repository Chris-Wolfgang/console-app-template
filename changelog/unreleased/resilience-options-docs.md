type: docs

`cwsubcmdetl --resilience`: `ResilienceOptions` no longer says `MaxRetryAttempts` 0 disables retries (Polly requires at least 1; the doc says how to drop the retry instead), and its Program.cs TODO now gives the `using` the binding line needs to compile.
