type: fix

`--health-check`: the `health` command no longer creates or probes a `logs` directory when no Serilog file sink is configured (it passes with "No file sink configured"), and it now finds a file sink nested in a wrapper sink such as Async.
