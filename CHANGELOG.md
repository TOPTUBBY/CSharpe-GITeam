# Changelog

## Unreleased

- Stop the owned Git process tree when the GITeam application process exits unexpectedly, preventing orphaned ProcessHost instances and locked build output.

- Allow long-running Clone, Fetch, Pull and Push operations up to 30 minutes, show Clone transfer progress, and distinguish a network timeout from user cancellation.

- Keep Git graph commit subjects readable when many merge lanes are active; compact view shows a lane count and an optional horizontally scrollable full graph.

- Add a Git graph tab beside the existing History commit list. Keep lane colors stable across commits, draw connected branch and merge lines, and show branch, tag and optional remote labels above commit subjects; preserve the History detail pane when switching tabs.

- Hide metadata-only working-tree entries when Git's clean conversion confirms there is no committable content; preserve staged, untracked, renamed, deleted and conflicted states.
- Add in-app Gitea PR details (changed files, reviews, head commit checks) and review submission; list/upload release assets and publish an existing draft. Add stash patch inspection, staged-state restore, remote tag deletion and Git LFS tracking controls.
- Guide merge/rebase/cherry-pick conflict resolution with side-by-side previews of both index versions and the working file; keep recovery copies and explicit staging, then provide Continue/Abort actions when all conflicts are resolved.
- Fix Gitea v1.27.3 organization Publish for newly remembered sign-ins by requesting `write:organization` with repository write scope; show API operation, status, safe Gitea error detail and recovery steps for old tokens. Expand the repository selector and its dropdown without resizing the window.
- Explain offline DNS/connection failures during Fetch as network problems with a safe retry step instead of generic guidance.
- Recolor the currently open History and Changes diffs immediately when switching Light/Dark/System theme while preserving selected text and scroll position.
- Suggest remembered Gitea usernames for the selected server beneath the login field without inserting completions; restore the saved-session account label, preselect the HTTP allowance, and add the engineering tagline next to the logo.
- Bundle 13 offline repository licenses and more `.gitignore` templates; choose Public or Private on Create, review or change visibility on Publish, and default to Private.
- Load owned and accessible organization repositories when opening the Clone Gitea tab, keep search separate from Refresh, and show clear empty/loading/sign-in states. Replace personal and token-prefix placeholders with generic examples.
- Fit the GitHub credentials inside the Clone tab at narrow window sizes, label username and token separately, and show faded examples in editable fields across repository, account, settings, action and commit forms without submitting examples as values.
- Allow private GitHub HTTPS clones with an optional username and personal access token entered in Clone; keep the token in memory for this app session, scope credentials to GitHub, and explain GitHub authentication failures.
- Give every standalone GITeam dialog the same embedded window icon as the main application, including Add, Create, Clone, Publish, sign-in, settings, update, patch, and Git actions.
- Guide conflict resolution from Changes: open the file, choose a branch version without staging it automatically, or mark a manually reviewed file resolved; save worktree and index-stage recovery copies first.
- Add the supplied GITeam light and dark artwork to the application header, switch it with the selected theme, and use the standalone symbol as the embedded Windows program icon.
- Show the selected file count and current branch on Commit, allow checking individual changed lines in Partial commit, and keep unselected edits in the working tree.
- Add Hide whitespace and More context diff display options; keep partial commit selection on the original full diff.
- Wrap the repository toolbar without its scrollbar at narrow window widths and align the Branch picker with the repository picker.
- Rename visible desktop branding to GITeam - Gitea Manager while preserving existing settings, saved sign-ins and the app executable name for upgrades.
- Verify the current repository has a commit, is on a local branch and has no origin before offering Publish or creating a remote; give actionable errors for duplicate or invalid repository names.
- Display a dedicated colored operation strip while committing and pushing: count files after verified staging batches, then label the atomic commit/index steps; during Push show Git's real object or delta counts and the percentage for that transfer stage.
- Keep the Select all and Clear buttons fully inside their row, including WinForms control margins.
- Allow publishing a private repository either under the signed-in account or an organization where Gitea confirms repository creation permission; keep the new remote at `origin` and let the user push their existing branch afterward.
- Keep result-banner actions together when the next-step button is hidden; widen Close and selection buttons and give small repository actions enough height to avoid clipped borders.
- Separate Add existing, Create new, and Clone into Designer-editable Delta dialogs with relevant inputs; new repositories support README, optional engineering ignore rules, description, and MIT license.
- Show per-repository Pull/Push counts in the repository picker and on the current repository toolbar using locally cached tracking refs; inspect other saved repositories in the background without running Git status or automatic network fetches.
- Restore .NET Framework 4.5 build compatibility for portable Git ZIP inspection and keep Unix symlink rejection on both targets.
- Reshape the Delta desktop around a repository and branch toolbar, Changes/History sidebar, commit history detail with per-file colored patches, and a no-local-changes page with editor, Explorer and Gitea actions.
- Give Fetch origin its own action and animate only the circular repository refresh while scanning; reserve the operation progress bar for Git commands and show their outcomes in a persistent colored banner.
- Limit file-watcher status checks and preserve the selected diff during background refresh so active file reviews stay readable.
- Highlight removed and added lines in Split diff, separate Git operation progress from diff preview, and debounce watcher refresh while editors keep writing.
- Keep a visible Commit/Push result with View commit/details and add a What next? workflow guide.
- Refresh the changed-file list from the verified discard result immediately; show operation activity while keeping the workspace readable.
- Label repository search, allow compact/scrollable views on smaller screens, enlarge action buttons, and soften dark theme button borders.
- Add optional independently signed portable Git updates with per-user installation and rollback; a custom Git path always takes precedence.
- Discard now applies to checked files together, saves worktree/index recovery copies before changing them, and reports files that change again; staged additions and empty repositories are handled.
- Avoid repeated history loading on filesystem watcher refresh, bound diff rendering, and enlarge the toolbar/sidebar controls for readable layout.
- Replace console-encoded stdin writers with a private byte pipe so Git input is not prefixed with a BOM on UTF-8 Windows systems.
- Add byte-exact process-input regression cases for EOF, empty input, ASCII, Thai, an intentional leading BOM, 64 KiB input and cancellation with a nonreading child.

## 1.0.0-dev.1 — 2026-11-02

- First development implementation against the approved v1.0.0 design.
- Eight editable WinForms layouts, Delta Light/Dark/System, Designer color opt-out and net45/Designer48 configurations.
- Real selected/partial commits, history, branches, stash/tags, Gitea session/PR/draft release actions and diagnostics.
- Engineering profiles and signed update checking/snooze/skip. Automatic replacement gated pending interruption recovery.
- Regression checks for merge state, literal wildcard filenames, fsmonitor, credential base path and process-tree cancellation.
- Not final v1.0.0; see docs/PARITY.md and docs/VALIDATION.md.
