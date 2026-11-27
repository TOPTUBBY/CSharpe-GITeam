# GITeam-Gitea Manager status

GITeam-Gitea Manager is based on the complete GitHub Desktop `release-3.7.0` source tree
(upstream commit `f13859b69e7c22f11913adbb4e775621c3908d97`). The original
MIT license remains at the repository root. The initial target repository's
license is retained in `ORIGINAL-REPOSITORY-LICENSE`.
The GITeam package version is 3.7.7 so the new Windows installer upgrades
the previous test builds.

## Gitea access

Open **File > Options > Accounts > Add Gitea account** (or choose **Sign in to
Gitea** on the welcome screen). The server defaults to
`http://10.216.159.44:8008`. Enter a Gitea username and password or personal
access token. GitHub.com and Gitea accounts can be signed in together.

Open **File > Clone repository > Gitea** to browse repositories accessible to
the selected Gitea account. The **GitHub** tab lists GitHub repositories
separately; both tabs are available when both services are signed in. You can
also use the **URL** tab and enter a repository URL such as
`http://10.216.159.44:8008/owner/repository.git`. Replace `owner` and
`repository` with the actual Gitea path. A saved Gitea account is used for
Git clone, fetch, and push on the same server origin. If no Gitea account is
saved, the existing Git authentication dialog asks for credentials. For
two-factor authentication, enter a current code during sign-in or use a
personal access token. Credentials are stored in OS credential storage;
only the server, login, and display name are stored in application settings.
When there are no local repositories yet, the start screen also shows separate
GitHub and Gitea repository sections for the signed-in accounts.
The **Publish repository** dialog lets you choose GitHub or Gitea. For Gitea,
choose the signed-in account and then its personal space or one of its
organizations. Publishing creates the repository, adds `origin`, and pushes
the current branch when it has commits. Later pushes use that remote.
Gitea clones start in `Documents/Gitea` and remember their last Gitea clone
folder separately from GitHub clones. **Options > Git > Author** offers email
addresses from both signed-in services. Git records one selected author per
commit; a repository can override the global author in its repository settings.
When a different Gitea user signs in, GITeam sets the global Git author to that
user's Gitea name and email once. Existing Gitea-only users are synced when
they next open Options. Later manual edits to Git author are retained until
the Gitea login changes again. Gitea repositories are grouped in the sidebar
by the owner in their default remote URL.

If the Gitea server address changes, sign out of the old Gitea account in
**Accounts**, then add an account using the new server URL. Existing cloned
repositories retain their original remote URL. In each repository, change it
with `git remote set-url origin http://NEW_IP:8008/owner/repository.git`, then
verify with `git remote -v`. A stable DNS name for Gitea avoids changing each
repository when its IP changes.

The current server URL uses HTTP. HTTP Basic authentication can expose the
username and password to anyone able to observe network traffic. Use HTTPS
when the organization's Gitea server supports it.

This is Git-over-HTTPS access. Gitea server-side pull requests, issues, and
OAuth login are not integrated yet. GitHub-specific features remain in the
upstream UI. Test against the organization server before deployment.

## Windows packages

The `Build GITeam for Windows` GitHub Actions workflow builds:

- `GITeamSetup-3.7.7-x64.exe`: per-user Squirrel installer.
- `GITeamSetup-3.7.7-x64.msi`: administrator-managed installer.
- `GITeam-portable-3.7.7-x64.zip`: unpack into a new folder and run `GITeam.exe` without installation.

The workflow checks every icon group in the portable executable, the Squirrel
updater and the setup executable before uploading the packages. The distinct
package filenames also avoid Windows Explorer reusing cached icons for old
installer files.

The portable ZIP avoids installer elevation, but the app still writes user data
to the Windows profile and uses OS credential storage. Corporate application
control may still block an unsigned executable. These packages are unsigned
until organization code signing is configured. No update server is configured
for GITeam; install a later build explicitly.
