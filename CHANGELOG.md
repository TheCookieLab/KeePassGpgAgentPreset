# Changelog

## v0.0.1 - 2026-05-04

- Added a KeePass 2.x plugin that presets `gpg-agent` from a tagged KeePass entry using GnuPG's official `gpg-preset-passphrase.exe --preset <keygrip>` command.
- Added a safer entry layout: title `GPG signing key`, user name as the GPG key ID or fingerprint, password as the signing passphrase, and custom field `GpgKeygrip`.
- Added validation for `allow-preset-passphrase`, duplicate/missing KeePass entries, malformed signing key IDs, malformed keygrips, missing executables, and nonzero preset exits.
- Added a build script, mocked unit tests, install path, and manual signed-commit smoke test.
