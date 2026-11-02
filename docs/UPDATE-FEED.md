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
