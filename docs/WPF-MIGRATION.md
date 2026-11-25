# WPF migration (`migration/wpf`)

The existing WinForms application remains the production UI. `DqtGit.Wpf` is a separate native WPF executable targeting the same .NET Framework configurations and referencing the existing `DqtGit.Core` assembly. This branch is an incremental migration, not a replacement release.

## First usable slice

The WPF application opens the last available repository from the existing GITeam settings, or lets you choose a saved repository, type a local path, or browse for a folder. Its Add menu offers Clone URL, Create new, and Add existing. Clone accepts a remote URL, local parent and optional folder name, has a ten-minute operation timeout and a Cancel action. GitHub HTTPS clones expose optional username and personal access token fields; a per-operation credential broker passes secrets to Git without including them in the URL or log. A pasted GitHub /tree/branch URL is converted to the repository root and clones its default branch. Gitea credential entry remains future work. Create uses the existing GITeam README, ignore, license and visibility templates; creating a repository does not publish it. Successfully opened repositories join the recent list. Selecting a saved repository opens it immediately; Refresh also opens the selected path if it differs from the current repository. `--repository <directory>` takes precedence; `--data-dir <directory>` selects a different settings folder. Until a repository is opened, the workspace gives a clear prompt instead of an empty diff panel. It can inspect changed files, show colored working-tree diffs, browse commit history as either a readable commit list or a Git graph with branch/merge topology and optional remote branches, inspect colored file diffs in a commit, and load more history. Changes supports staging or unstaging the selected file and committing checked files with a summary and optional description. The commit editor is collapsed until opened. The existing Git core commits selected work without including unrelated staged files. Conflict files require a separate resolution flow. Unstage preserves worktree edits, and staging a rename also includes its original path. A branch selector lists local branches and checks the working tree before checkout; commit or stash changes before switching. The colored operation banner displays loading and result states for repository, history, graph and diff requests. Long diff previews are limited to 4,000 lines. Git work runs off the UI thread. The full solution builds both front ends; the existing `DqtGit.App` remains unchanged. UI colors, layout and desktop acceptance checks are documented in [WPF-UI-DESIGN.md](WPF-UI-DESIGN.md).

Run the preview after building:

```powershell
.\build.ps1 -Configuration Designer48 -Test
.\src\DqtGit.Wpf\bin\Designer48\DqtGit.Wpf.exe --repository "C:\path\to\repository"
```

## Remaining parity work

| Area | Next migration step |
| --- | --- |
| Changes | Partial commit, conflict resolution, discard and recovery, rich diff and image preview |
| History | Compare, history actions, and validation of the graph with very large repositories |
| Repository | Remote repository list, create/delete branches, stash, tags, LFS |
| Network | Fetch, pull, push, progress, cancellation, Gitea credential prompts and persistent GitHub sign-in |
| Gitea | Login, remember sign-in, organization publishing, collaboration and settings |
| Desktop | DPI and accessibility verification, updater and installer, full UI acceptance tests |

Before switching the default executable, test every flow above against the same repository and Gitea/GitHub accounts used to validate WinForms. Keep credentials in the existing secure storage; avoid putting tokens in WPF view models or logs. Discuss Rust only after WPF reaches functional parity.
