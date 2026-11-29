type: fix

An exception that escapes a command in a generated `cwconsole` app is now logged as a Fatal event (with its stack trace) to every configured Serilog sink: the entry point now owns the static `Log.Logger`, so it is no longer closed by the host before the top-level handlers run.
