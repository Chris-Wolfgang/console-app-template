type: fix

`cwconsole-aot`: the generated app no longer passes its command line to the host builder, so `-n=value` no longer crashes with a `FormatException` and CLI options are no longer copied into configuration (where `--environment` and similar names changed host behaviour).
