type: fix

Generated commands (`cwconsole`'s sample and health commands, `cwsubcmd`, `cwsubcmdetl`) report exit code 12 (Canceled) only when the command's own cancellation token was cancelled; an `OperationCanceledException` from anything else, such as an `HttpClient` timeout, is now logged as an error and exits 11.
