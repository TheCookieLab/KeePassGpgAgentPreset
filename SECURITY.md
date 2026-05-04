# Security Policy

KeePassGpgAgentPreset handles local signing-key passphrases and should be treated as security-sensitive desktop automation.

## Supported Versions

| Version | Supported |
| --- | --- |
| 0.0.1 | Yes |

## Reporting A Vulnerability

Please report vulnerabilities through GitHub private vulnerability reporting when available, or by opening a minimal issue that does not include passphrases, private keys, database files, screenshots containing secrets, or command output with sensitive paths.

## Scope

Security issues include:

- Exposing the passphrase through command-line arguments, environment variables, temp files, logs, or clipboard state.
- Running a network listener or background service.
- Presetting the wrong keygrip or accepting ambiguous KeePass entries.
- Skipping the `allow-preset-passphrase` guard.

Expected local limitations:

- KeePass must be unlocked before this plugin can read the entry.
- Software running as the same Windows user in the same unlocked desktop session remains inside the local trust boundary.
