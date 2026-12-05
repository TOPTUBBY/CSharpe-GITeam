# WPF migration (`develop/csharp-wpf-v1.0.0`)

The existing WinForms application remains the production UI. `DqtGit.Wpf` is a separate native WPF executable targeting the same .NET Framework configurations and referencing the existing `DqtGit.Core` assembly. This branch is an incremental migration, not a replacement release.

## First usable slice

The WPF application opens the last available repository from the existing GITeam settings, or lets you choose a saved repository, type a local path, or browse for a folder. Its Add menu offers Clone URL, Create new, and Add existing. Clone accepts a remote URL, local parent and optional folder name, has a ten-minute operation timeout and a Cancel action. GitHub HTTPS clones expose optional username and personal access token fields; a per-operation credential broker passes secrets to Git without including them in the URL or log. A pasted GitHub /tree/branch URL is converted to the repository root and clones its default branch. Create uses the existing GITeam README, ignore, license and visibility templates; creating a repository does not publish it. Successfully opened repositories join the recent list. Selecting a saved repository opens it immediately; Refresh also opens the selected path if it differs from the current repository. `--repository <directory>` takes precedence; `--data-dir <directory>` selects a different settings folder. Until a repository is opened, the workspace gives a clear prompt instead of an empty diff panel. It can inspect changed files, show colored working-tree diffs, browse commit history as either a readable commit list or a Git graph with branch/merge topology and optional remote branches, inspect colored file diffs in a commit, and load more history. Changes supports staging or unstaging the selected file and committing checked files with a summary and optional description. The commit editor stays open and provides more space for the description. When there are no local changes, the Changes tab shows actions to open the editor or Explorer and, for an HTTP(S) origin, open the repository on Gitea or GitHub. The existing Git core commits selected work without including unrelated staged files. Conflict files require a separate resolution flow. Unstage preserves worktree edits, and staging a rename also includes its original path. A branch selector lists local branches and checks the working tree before checkout; commit or stash changes before switching. The colored operation banner displays loading and result states for repository, history, graph and diff requests. Long diff previews are limited to 4,000 lines. Git work runs off the UI thread. The full solution builds both front ends; the existing `DqtGit.App` remains unchanged. UI colors, layout and desktop acceptance checks are documented in [WPF-UI-DESIGN.md](WPF-UI-DESIGN.md).

Run the preview after building:

```powershell
.\build.ps1 -Configuration Designer48 -Test
.\src\DqtGit.Wpf\bin\Designer48\DqtGit.Wpf.exe --repository "C:\path\to\repository"
```

## Network and account preview

The WPF toolbar puts Fetch origin (`--prune`), Pull (`--ff-only`), Push (`--set-upstream origin HEAD`), animated Refresh and Git actions after the branch selector on wide displays, and wraps on smaller displays. Git actions exposes editor, Explorer, remote website, open and browse. A persistent bottom banner follows the per-monitor Windows work area with a small edge allowance, shows Git transfer percentages, offers Cancel while running, and refreshes repository state after a successful operation. Pull refuses uncommitted changes; pushing `main` or `master` asks for confirmation. Git operations use a ten-minute timeout and run off the UI thread. The Sign in button opens the Gitea dialog directly and shows the supplied transparent Gitea mark. The dialog explicitly permits HTTP only when its HTTP option is selected; the top File and Repository menus provide the same entry points as the toolbar. Gitea accepts a username with a password or access token and an optional one-time password; password mode is the default. Remembering username and password or access token stores the credential in the WPF-specific Windows user-scoped protected storage for one hour; afterwards signing in again is required. Without Remember, the password or token stays only in memory for one hour. Prior usernames are suggested for the selected Gitea server. Sign-out removes the saved local credential; token revocation remains a server-side action. Gitea sign-in checks the Gitea user endpoint and applies a signed-in credential to operations against the same server. GitHub has no persistent account sign-in: HTTPS Push asks for a GitHub username and personal access token for that push only, retrying once on authentication failure without saving the token. GitHub HTTPS does not accept an account password for Git operations. SSH remotes rely on the user's configured SSH authentication. Clone retains optional per-operation GitHub HTTPS credentials.

An optional `DqtGit.Wpf.exe --network-self-test` creates a disposable local bare repository and exercises Push, Clone, Fetch and fast-forward Pull with the bundled process host. Exit code 0 means success; code 27 writes a diagnostic to `%TEMP%\GITeam-wpf-network-test.log`. Run it on the target PC before testing a remote with real credentials. The restricted build workspace can compile the app and run its UI health check but cannot complete owned Git process operations.

Settings now covers the Git executable, Gitea server, editor, and appearance. Settings share the existing WinForms configuration, while expiring WPF Gitea credentials use a separate protected file so the WinForms sign-in remains unchanged. Saving reloads the latest settings before changing these fields so recently added repositories remain intact. This is the first network/account slice; publishing, account onboarding, and complete GitHub Desktop parity still need work and real server validation.

## Remaining parity work

| Area | Next migration step |
| --- | --- |
| Changes | Partial commit, conflict resolution, discard and recovery, rich diff and image preview |
| History | Compare, history actions, and validation of the graph with very large repositories |
| Repository | Remote repository list, create/delete branches, stash, tags, LFS |
| Network | End-to-end private GitHub/Gitea acceptance, tracked upstream indicator, richer transfer receipts and network edge cases |
| Gitea | Organization publishing, collaboration, advanced settings and account onboarding |
| Desktop | DPI and accessibility verification, updater and installer, full UI acceptance tests |

Before switching the default executable, test every flow above against the same repository and Gitea/GitHub accounts used to validate WinForms. Keep credentials in Windows user-scoped protected storage; avoid putting tokens in logs. Discuss Rust only after WPF reaches functional parity.
