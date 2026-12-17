type: fix

`cwconsole -n My-App` (any name with a dash, space or leading digit) now generates companion test and benchmark projects that build and see the app's internals, sets `RootNamespace` so `cwsubcmd`/`cwsubcmdetl` emit `namespace My_App.Command;`, and uses the project name as written for the root command name and the log file name.
