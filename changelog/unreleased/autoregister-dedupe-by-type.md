type: fix

Automatic command registration now skips a command class already registered with `[Subcommand]` by its type, so an explicit `[Subcommand]` on a multi-word command no longer crashes startup, and two command classes that resolve to the same name now fail at startup with an error naming both instead of one being dropped silently.
