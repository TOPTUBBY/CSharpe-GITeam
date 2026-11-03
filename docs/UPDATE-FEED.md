# Signed update feed

The preview implements signed feed verification, startup checking, Remind later and Skip this version. **Automatic file replacement is disabled** until a durable interruption-recovery path, compatibility enforcement and helper verification are complete. The current installer tests prove rollback from caught errors only, not recovery after power loss or process termination.

Configure a reachable read-only HTTP/HTTPS feed URL and a trusted RSA public key in Settings. Machines in the lab should use a LAN feed rather than depending on private GitHub releases. Do not embed passwords or tokens in a feed/package URL.

The feed is a JSON envelope with Payload and Signature. Payload is Base64 of UTF-8 JSON bytes; Signature is Base64 of the RSA-SHA256 signature of those exact bytes. The app verifies the signature before trusting any package metadata.

Payload fields currently read:

| Field | Value |
|---|---|
| Version | SemVer such as 1.0.1 |
| PackageUrl | Absolute HTTP/HTTPS ZIP URL |
| Size | Exact ZIP byte length |
| Sha256 | Exact ZIP SHA-256, 64 hex characters |
| Architecture | Planned compatibility metadata; not enforced in this preview |
| MinimumRuntime | Planned compatibility metadata; not enforced in this preview |

Generate and retain the private signing key outside the source repository. Only its public key belongs in client configuration. No production signing key or real feed was created during development.

The native worker extracts to a staging directory, validates paths and backs up files before replacement. Re-enabling its automatic launch requires the remaining updater acceptance work in PARITY.md, rather than simply changing the preview gate flag.

Snooze is persisted per Windows user/data folder: one hour, tomorrow (24 hours), or seven days. Skip suppresses the same version. Manual Check for updates can view an update regardless of snooze. Offline or unconfigured startup continues without blocking local Git work.

## Independent portable Git updates

The complete package already includes `tools/git/cmd/git.exe` and Git LFS. To offer Git updates independently, configure **Signed Git update feed** and the same trusted RSA public key in Settings. The Git feed uses the signed envelope and hash/size fields above, with a three-part Git version such as `2.54.0`. Its ZIP entries must be under `tools/git/` and include `tools/git/cmd/git.exe`; distribute the complete Git for Windows tree and its license notices, not a lone executable. Publish the ZIP and its signed manifest together on a reachable trusted server. The maintainer supplies and signs the actual Git distribution; this repository does not ship a Git binary or a production feed.

At startup, the app checks the Git feed only when the user has not entered a custom Git path. **Update** downloads and verifies the ZIP, stages it under `%LOCALAPPDATA%\DQT\GitManager\tools`, swaps the prior managed Git directory, checks the new `git --version`, and restores the old directory on a caught failure. **Remind later** and **Skip** are saved separately from application updates. If the user chooses their own `git.exe`, it stays selected and no managed Git is changed. The per-user copy takes precedence over the bundled copy. If interrupted after moving the old directory aside, the next startup restores it. The bundled Git in the application folder remains the fallback.
