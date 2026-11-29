type: fix

With `--otel`, the OpenTelemetry console exporters are now off by default (set `OpenTelemetry:ConsoleExporter` to `true` to enable them), so telemetry no longer lands on stdout after `health --json` or `cli-surface` output; `AppSettings.Development.json` and `AppSettings.Production.json` now carry the `OpenTelemetry` section too.
