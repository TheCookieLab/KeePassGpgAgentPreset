# KeePassGpgAgentPreset

KeePassGpgAgentPreset is a small KeePass 2.x plugin for Windows that seeds `gpg-agent` from an unlocked KeePass database using GnuPG's official `gpg-preset-passphrase.exe --preset <keygrip>` path.

It is built for people who sign Git commits with a passphrase-protected GPG key and do not want fragile Git/GPG wrappers, command-line passphrases, KeePass trigger scripts, clipboard hops, or an unencrypted signing key.

## Security Model

- The PGP private key remains passphrase-protected.
- The passphrase stays in KeePass until the plugin writes it to `gpg-preset-passphrase.exe` through redirected standard input.
- The process command line contains only `--preset <keygrip>`.
- The plugin does not use `-P`, `--passphrase`, environment variables, temp files, logs, KeePass triggers, the clipboard, network APIs, or a background service.
- The plugin validates `gpg-agent.conf` contains `allow-preset-passphrase` before reading the KeePass password or starting `gpg-preset-passphrase.exe`.

This does not make the passphrase inaccessible to code running in the same unlocked desktop session. It narrows the automation path to the same local trust boundary as KeePass, GnuPG, and the signed Git operation.

## Requirements

- Windows with KeePass 2.x installed at `C:\Program Files\KeePass Password Safe 2\KeePass.exe`.
- GnuPG installed at `C:\Program Files\GnuPG\bin`.
- A passphrase-protected GPG signing key.
- `gpg-agent.conf` for the current Windows user contains this non-comment line:

```text
allow-preset-passphrase
```

After changing `gpg-agent.conf`, restart the agent:

```powershell
gpgconf --kill gpg-agent
```

## KeePass Entry

Create exactly one KeePass entry with this shape:

| Field | Value |
| --- | --- |
| Tag | `gpg-agent-preset` |
| Title | `GPG signing key` |
| User name | `B25C28B57BEDB05C` |
| Password | Your PGP signing key passphrase |
| Custom field `GpgKeygrip` | `F9CEDFE18F1C317E3CBAE70B9865ACF6E01BEB6D` |

The title is exact so the entry is easy to recognize. The user name may be any 16-character GPG key ID or 40-character fingerprint. The keygrip must be a 40-character GnuPG keygrip because it is the identifier passed to `gpg-preset-passphrase.exe`.

The plugin refuses to run if the entry is missing, duplicated, malformed, or has an invalid key ID or keygrip.

## Build And Test

From the repository root:

```powershell
.\build.ps1
```

The build script uses the .NET Framework C# compiler installed with Windows and references the official installed `KeePass.exe`. It builds `bin\Release\KeePassGpgAgentPreset.dll` and runs the mocked unit test harness.

To install into KeePass:

```powershell
.\build.ps1 -Install
```

The install step copies the DLL into `C:\Program Files\KeePass Password Safe 2\Plugins`. Run the command from elevated PowerShell when Windows denies writes to Program Files.

## Runtime Flow

1. Start KeePass.
2. Unlock the database containing the tagged signing entry.
3. The plugin presets `gpg-agent` automatically after the database opens.
4. For an explicit retry, use `Tools > KeePassGpgAgentPreset > Preset GPG Signing Passphrase`.
5. If validation fails, KeePass shows a warning and the plugin does not run `gpg-preset-passphrase.exe`.

## Manual Smoke Test

Clear the cache, unlock KeePass, run the plugin action, then create a disposable signed commit in a scratch repository:

```powershell
& 'C:\Program Files\GnuPG\bin\gpg-preset-passphrase.exe' --forget F9CEDFE18F1C317E3CBAE70B9865ACF6E01BEB6D
$Scratch = Join-Path $env:TEMP 'gpg-signing-smoke'
Remove-Item -LiteralPath $Scratch -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Path $Scratch | Out-Null
Set-Location $Scratch
git init
git commit --allow-empty -S -m 'smoke: verify KeePass GPG preset'
git verify-commit HEAD
```

No pinentry prompt should appear after the plugin successfully presets the passphrase.

## Project Status

v0.0.1 is intentionally narrow: one local signing key entry, one Windows GnuPG install path, no network surface. That keeps the first public release auditable and easy to reason about.

Future versions can make the title and executable paths configurable without weakening the default security posture.
