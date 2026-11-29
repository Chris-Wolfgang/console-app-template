type: fix

`cwsubcmd` and `cwsubcmdetl` now apply `--alternative-name`: when it is given, the generated command has `Name = "<value>",`; without it the commented-out hint is kept (and now compiles when uncommented).
