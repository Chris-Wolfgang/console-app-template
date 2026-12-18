type: fix

`cwsubcmdetl` now adds Wolfgang.Etl.Abstractions and Polly.Core at the versions the template is built and tested against (0.29.0 and 8.9.1) instead of the latest, so a later breaking Abstractions release no longer leaves a freshly generated command that fails to compile.
