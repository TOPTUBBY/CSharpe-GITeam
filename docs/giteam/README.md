# GITeam-Gitea Manager 1.0.0 development

This branch is the internal Gitea edition based on GitHub Desktop 3.7.0. The
upstream MIT license and other required open source notices remain in the
repository.

## Gitea access

Sign in through **File > Options > Accounts > Add Gitea account** or the
welcome screen. The initial server address is
`http://10.216.159.44:8008`, and it can be changed in the sign-in dialog.
The Gitea account provides the repository list, clone, publish to a personal
account or organization, and Git authentication.

Clone through **File > Clone repository > Gitea** or enter a URL in the URL
tab. Only a signed-in Gitea server origin is accepted. Fetch, pull, and push
also reject remotes outside signed-in Gitea origins. Recursive submodule
network operations are disabled for this edition. Existing local repositories
with external remotes remain on disk but cannot use app network actions until
the remote is changed to a signed-in Gitea server.

The original GitHub sign-in, repository list, clone and publish choices, Help
links, GitHub account API requests, and external usage reporting are disabled
in the internal edition. The inherited source still contains GitHub Desktop
implementation details and license attribution. This development build is not
yet a security boundary against arbitrary destinations in Git hooks, external
editors, manually opened browser links or a user-modified Git configuration.

If the Gitea server address changes, sign in to the new server and update each
existing repository's remote with
`git remote set-url origin http://NEW_IP:8008/owner/repository.git`.

The initial server address uses HTTP. For HTTPS Gitea API requests on Windows,
GITeam trusts the Windows certificate store alongside Node's standard CAs, so
an organization CA installed on the PC can be used without a launch environment
variable. The server must still present a valid certificate chain and matching
host name. Git clone, fetch, pull, and push use Git's separate certificate
handling, which may require the organization's revocation endpoints to be
reachable. Use HTTPS when the organization's Gitea server supports it to
protect credentials on the network.

## Windows packages

The `Build GITeam for Windows` workflow builds:

- `GITeamSetup-1.0.0-dev.3-x64.exe`: per-user installer
- `GITeamSetup-1.0.0-dev.3-x64.msi`: administrator-managed installer
- `GITeam-portable-1.0.0-dev.3-x64.zip`: extract and run `GITeam.exe`

The portable edition requires no admin rights or Node.js on the target PC.
Packages are unsigned until organization code signing is configured.
