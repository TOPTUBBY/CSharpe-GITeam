# DQT Git Manager Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a working Windows Git/Gitea desktop client with Delta themes and editable WinForms Designer layouts against the approved v1.0.0 requirements.

**Architecture:** A net45 core library owns Git processes, Gitea API, preferences, credentials, engineering profiles and signed updates. The WinForms app owns designer-created views and asynchronous orchestration; helpers own credential prompting and transactional replacement. No runtime dependency downloads.

**Tech Stack:** C# 5, .NET Framework 4.5 reference assemblies, WinForms, HttpClient, JavaScriptSerializer, DPAPI, bundled/user-selected Git for Windows; MSBuild and a dependency-free test executable.

**Spec:** `docs/superpowers/specs/2026-11-02-dqt-git-manager-design.md` (approved, including designer requirement).

## Global Constraints

- C# WinForms, .NET Framework 4.5, bundled Portable Git through Process; no Git Bridge.
- Delta blue #008FCB / cyan #54C9D0 / lime #C7ED67; Light/Dark/System, default System.
- All owned Forms/UserControls have .cs/.Designer.cs/.resx; visual layout must survive Designer edits and application startup.
- Designer must not require network/Git/login. Theme overrides must respect UseThemeColors=false.
- Gitea credentials; no credentials in URLs, process arguments, repository config or logs. Remember sign-in defaults off.
- Startup update check is optional, background, timeout 5 seconds; signed updates, snooze/skip, rollback and manual package route.
- English UI; bilingual documentation; release verification Windows 10/11 x64 with .NET 4.8, build against net45 reference assemblies.
- Development versions 1.0.0-dev.N until parity inventory and target-machine validation pass. Do not claim mock/LAN-unverified features are complete.
- Do not push, publish or alter shared repository state without final explicit approval.

## Review Focus

1. Pre-existing staged content and partially staged files: only the selected snapshot enters the commit (Task 1).
2. Paths containing spaces, Unicode, leading hyphens and renames: never become options or shell commands (Task 1).
3. Bad credentials, redirects and offline startup: no secret leakage, preserved offline workflow (Task 2).
4. Theme application and design-time constructors: manual colors/layout survive, Designer works without services (Task 4).
5. Malicious archive entries and interrupted updates: no writes outside target, old install remains recoverable (Task 3).

---

### Task 1: Real Git workflows and safe process runner

**Files:** `src/DqtGit.Core/GitRunner.cs`, `GitRepository.cs`, `Models.cs`, `tests/DqtGit.Tests/GitTests.cs`, `build.ps1`, `DqtGitManager.sln`, project files.

**Interfaces:** Produces `GitRunner.Run(string workingDirectory, IEnumerable<string> arguments, string input, CancellationToken cancellation)` returning `GitResult`; `GitRepository.Status()`, `Diff(path, staged)`, `CommitSelected(paths, summary, body)`, `History(limit)`, `Branches()`, `Execute(args)`.

- [ ] Write executable tests with synthetic repo/bare remote for init, filename quoting, status rename, selected commit preserving index, history, branch/merge conflict/abort, stash, tags and fetch/pull/push.
- [ ] Build/run tests first; fail because Git implementation is absent/stubbed.
- [ ] Implement trusted Git path resolution, concurrent pipe draining, cancellation/timeouts, per-repo operation serialization, porcelain parsing and index-safe selected commit with alternate index and post-commit selected-path reset only.
- [ ] Add tests for partial patch selection, history rewrite recovery refs and dirty-worktree refusal; implement only safe operations with explicit UI confirmation later.
- [ ] Run full suite; commit explicit files after review.

### Task 2: Preferences, Gitea and credentials

**Files:** `SettingsStore.cs`, `GiteaClient.cs`, `CredentialStore.cs`, `CredentialBroker.cs`, `src/DqtGit.AskPass/Program.cs`, `tests/DqtGit.Tests/AccountTests.cs`.

**Interfaces:** `SettingsStore.Load()/Save(AppSettings)`, `GiteaClient.GetUserAsync()/RepositoriesAsync()/PullRequestsAsync()/CreatePullRequestAsync()/ReleasesAsync()/CreateReleaseAsync()`, DPAPI session storage keyed by origin; Git runner network credentials via current-user named-pipe askpass broker.

- [ ] Write settings/theme/snooze round-trip, credential DPAPI and local HTTP-fixture tests for base paths, pagination, 401/OTP, forbidden redirects and no authorization to other origins; run RED.
- [ ] Implement async Gitea transport with redirect disabled, explicit user/token login and optional DPAPI Remember; inspect server version/capabilities.
- [ ] Implement short-lived current-user pipe credential broker and hidden askpass.exe, no secret command line/environment/config.
- [ ] Run full suite; commit.

### Task 3: Engineering profiles and safe update delivery

**Files:** `EngineeringProfiles.cs`, `UpdateService.cs`, `PackageInstaller.cs`, `src/DqtGit.Updater/Program.cs`, `tests/DqtGit.Tests/ReleaseTests.cs`.

**Interfaces:** `EngineeringProfiles.Preview/Apply`, `UpdateService.CheckAsync/VerifyPackage`, `PackageInstaller.Install(archive, installDirectory)` with validated staged extraction, backup and rollback.

- [ ] Write RED tests for profile preview without overwrites, semantic prerelease ordering, snooze/skip, signed manifest/hash failure, archive traversal, update rollback and settings preservation.
- [ ] Implement profile templates/baseline metadata, signed manifest verifier, safe extraction and updater rollback. No feed configured means honest unconfigured status.
- [ ] Run full suite; commit.

### Task 4: Designer-editable Delta desktop and real workflows

**Files:** `src/DqtGit.App/Program.cs`, `MainForm.*`, `InputDialog.*`, `SettingsForm.*`, `LoginForm.*`, `RepositoryDialog.*`, `ActionDialog.*`, `UpdateForm.*`, `ThemeProvider.cs`, `Themes/*.json`, `tests/DqtGit.Tests/UiTests.cs`.

**Interfaces:** Views invoke core interfaces from tasks 1–3; `ThemeProvider.SetUseThemeColors(Control,bool)` and `SetThemeRole(Control,string)` expose designer properties; safe parameterless form constructors, runtime initialization after shown/load.

- [ ] Write RED tests for every owned Form construction without services, theme override preservation, theme persistence and action enablement against real temporary repositories.
- [ ] Create .Designer.cs/.resx layouts for toolbar/sidebar/Changes/History/diff/commit and every dialog; use native editable layout containers.
- [ ] Wire create/add/clone, status/diff/selected and partial commits, history, branches, sync, conflict resolver, stash/tags/history actions, PR/releases, profiles, diagnostics, settings/login and startup update dialogs through async operations.
- [ ] Verify UI instantiation, build and smoke launches, semantic UI behavior; perform visual QA when computer-use is available. Record actual Visual Studio round-trip as unverified if VS is unavailable.
- [ ] Run full suite; commit.

### Task 5: Packaging, documentation and whole-branch verification

**Files:** `README.md`, `CHANGELOG.md`, `docs/GUI-CUSTOMIZATION.md`, `docs/VALIDATION.md`, `docs/PARITY.md`, `docs/UPDATE-FEED.md`, `package.ps1`, `.github/workflows/build.yml`.

**Interfaces:** Packages the outputs from tasks 1–4, includes Git/LFS only from verified official distribution or records it missing; checks clean checkout build without relying on cached machine config.

- [ ] Build Release using net45 reference assemblies, run full test executable and inspect exit codes.
- [ ] Build portable dev package and source ZIP/bundle, validate ZIP contents and run packaged exe against synthetic repo.
- [ ] Document actual implemented/tested/gaps feature-by-feature; no v1.0.0 release claim while acceptance gaps remain.
- [ ] Fresh-context whole-branch code review; resolve important issues, rerun affected tests and full suite.
- [ ] Commit verified files; present code/package and exact status for approval before pushing to origin/develop/csharp-winforms-v1.0.0.
