type: fix

Template text parameters are now escaped for where they land: `--author` and `--description` are XML-encoded in the generated csproj (so `&` or `<` no longer break it), and `cwsubcmd` / `cwsubcmdetl` escape `"` and `\` in `--description` and `--alternative-name` so the generated command compiles.
