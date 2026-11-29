type: fix

`cwsubcmd` and `cwsubcmdetl` now name the class and file from `-n`/`--name` (for example `dotnet new cwsubcmd -n Report` creates `Report.cs` with `class Report`); `--ClassName` still works and wins when both are given, and with neither the defaults stay `SubCommand` / `EtlSubCommand`.
