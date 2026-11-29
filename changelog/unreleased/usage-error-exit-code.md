type: fix

In a generated `cwconsole` app an unrecognised command or argument now exits with the new `ExitCode.UsageError` (1), the same code CommandLineUtils returns for a failed validation attribute, instead of exiting 10 as an unhandled exception and logging a Fatal event.
