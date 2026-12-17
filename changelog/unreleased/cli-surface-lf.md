type: fix

`--cli-contract`: the `cli-surface` manifest is now written with LF line endings on every OS, and `check-cli-contract.sh` ignores CR line endings, so a baseline refreshed on Windows no longer reports every line as drift on Linux CI.
