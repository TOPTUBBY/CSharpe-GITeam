# GITeam status

GITeam is based on the complete GitHub Desktop `release-3.7.0` source tree
(upstream commit `f13859b69e7c22f11913adbb4e775621c3908d97`). The original
MIT license remains at the repository root. The initial target repository's
license is retained in `ORIGINAL-REPOSITORY-LICENSE`.

## Gitea access

Use **File > Clone repository > URL** and enter a repository URL such as
`http://10.216.159.44:8008/owner/repository.git`. Replace `owner` and
`repository` with the actual Gitea path. When Gitea requires authentication,
the existing generic Git authentication dialog asks for the Gitea username and
password. If the Gitea account uses two-factor authentication or server policy
requires it, use a personal access token in the password field. Credentials
are handled by the upstream Git credential flow and OS credential storage;
none are included in this repository.

The current server URL uses HTTP. HTTP Basic authentication can expose the
username and password to anyone able to observe network traffic. Use HTTPS
when the organization's Gitea server supports it.

This is Git-over-HTTPS access. Gitea account browsing, server-side pull requests,
issues, and OAuth login are not integrated yet. GitHub-specific features remain
in the upstream UI. Test against the organization server before deployment.

## Windows packages

The `Build GITeam for Windows` GitHub Actions workflow builds:

- `GITeamSetup-x64.exe`: per-user Squirrel installer.
- `GITeamSetup-x64.msi`: administrator-managed installer.
- `GITeam-portable-x64.zip`: unpack and run `GITeam.exe` without installation.

The portable ZIP avoids installer elevation, but the app still writes user data
to the Windows profile and uses OS credential storage. Corporate application
control may still block an unsigned executable. These packages are unsigned
until organization code signing is configured. No update server is configured
for GITeam; install a later build explicitly.
