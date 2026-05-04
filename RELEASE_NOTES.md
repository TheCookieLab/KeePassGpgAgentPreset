# v0.0.1 Release Notes

Initial public release of KeePassGpgAgentPreset.

This release targets one practical workflow: using KeePass 2.x to unlock a local GPG signing passphrase, then using GnuPG's official preset mechanism so Git commit signing works without repeated pinentry prompts.

The plugin validates the KeePass entry, validates `gpg-agent.conf`, and sends the passphrase only through redirected standard input to `gpg-preset-passphrase.exe`.
