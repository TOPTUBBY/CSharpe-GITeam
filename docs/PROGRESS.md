# DQT Git Manager implementation ledger

## Current development status — 2026-11-23

- Branch: `develop/csharp-winforms-v1.0.0`; current development version remains `1.0.0-dev.1`.
- Windows CI baseline: **107 passed, 0 failed, 0 skipped** on both the feature commit and the resulting development branch.
- Daily Git workflow is implemented: add/create/clone, selected and partial commit, discard recovery, fetch/pull/push, branch operations, searchable history, commit comparison and Git graph.
- Git graph now shows branch/remote labels and merge parents, and compacts dense histories so commit subjects remain readable.
- Gitea organization Publish uses the required repository and organization token scopes. Automated fixtures cover remembered sign-in, password and personal access token paths, safe 401/403/409/422 errors and organization owner selection.
- Clone, Fetch, Pull and Push allow long transfers up to 30 minutes. Clone reports transfer progress and distinguishes timeout from user cancellation. The user confirmed that `https://github.com/morluto/rea` now clones successfully.
- `DqtGit.ProcessHost` monitors the owning GITeam process. If the application exits unexpectedly, its Windows Job closes the Git/helper process tree instead of leaving an orphan that locks build output.
- User-reported LAN evidence covers commit, pull and push against personal and organization repositories plus failure messages when networking is disabled. Token expiry, deliberately insufficient permissions, rejected pushes and reconnect/retry remain release checks.
- Remaining v1.0.0 work is release focused: target IT PC acceptance, DPI/keyboard/high-contrast/Designer checks, portable package qualification and safe automatic-update interruption recovery.

## Historical implementation ledger

Plan: docs/superpowers/plans/2026-11-02-dqt-git-manager.md
Spec: docs/superpowers/specs/2026-11-02-dqt-git-manager-design.md

- Approved: user approved v1.0.0 requirements including visual WinForms Designer editing and instructed implementation to start.
- Ruling: implement inline without another plan approval gate; explicit user approval/start instruction already authorizes implementation. Final independent review remains required.
- Ruling: use the fresh standalone checkout on develop/csharp-winforms-v1.0.0; no worktree is needed because workspace parent is not a Git repository and baseline has no application/user changes.
- Baseline: terminal clone fails DNS; imported original README/LICENSE/tree and signed initial commit via GitHub connector. Verified every object SHA including HEAD 7d515aa2a07cf2be1413f6b3a2b12e8e1faeb059. No shared ref changed.
- Environment: net45/net48 reference assemblies, framework csc and MSBuild available. Application source/test baseline does not exist yet.
- Pre-flight: Tasks 2/3 consume GitRunner/models from Task 1; Task 4 consumes core/services from Tasks 1–3; Task 5 packages all. Same signatures throughout; no conflicts found.
- Build ruling: framework MSBuild parallel solution build throws internal cache FormatException in this host; single-process project build succeeds. Use /m:1 /nr:false and verify the solution/test command with that setting.

- Core/account/release/UI integration: latest full suite 26 passed, 0 failed, 1 explicitly skipped transport test (host MSYS namespace denied). All eight owned forms instantiate without Git/network/configuration.
- Build: modern SDK MSBuild works offline against installed net45 refs. Legacy framework MSBuild fails when resolving project references; not a source/compiler failure. Shared compiler disabled for deterministic local builds.
- Designer48 configuration added for VS2022+ compatibility, preserving net45 Release. Neither VS2019 nor VS2022 is installed here: actual source Designer save/reopen/build round-trip remains pending on the user development machine.
- Native GUI preview process started and exposed its main window. Computer Use getApp approval timed out, so no screenshot-based visual validation is claimed; preview process was interrupted before further builds.
- Outstanding acceptance: live LAN Gitea, transport under target IT policy, real signed feed rollout, full Desktop parity inventory; development build only.

- Review correction pass: merge/sequencer guard, literal pathspecs, inspection trust boundary including local clean filters, effective push URL + base-path credential scope, owned Windows Job process host, configured Git path on Create, publish precondition.
- Updater ruling: disable automatic replacement in preview until durable interruption recovery/helper verification/compatibility acceptance. Signed notifications/snooze/skip remain implemented; no final update rollout claim.
- Final current Release suite: 33 passed / 0 failed / 1 skipped. Current Designer48 build and four UI tests passed.
- Task status: Git/Gitea/GUI development foundation implemented and reviewed; full final-v1.0 parity and target-machine gates remain open in PARITY/VALIDATION. Documentation and packaging prepared for user debugging.
