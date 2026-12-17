type: fix

`cwconsole` and `cwconsole-aot`: an author or description containing `$(...)`, `@(...)` or `%xx` now reaches the built assembly unchanged; the values are MSBuild-escaped in the generated csproj as well as XML-encoded.
