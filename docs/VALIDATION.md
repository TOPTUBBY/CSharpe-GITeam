# Validation record

## Current verified baseline — 2026-11-23

- GitHub Actions run [45135949239](https://github.com/TOPTUBBY/CSharpe-DQTGitManager/actions/runs/45135949239) on Windows completed with **107 passed, 0 failed, 0 skipped**.
- The process-owner regression starts a real owned child tree, terminates the GITeam owner process and verifies that the helper child cannot survive.
- Cancellation and timeout regressions verify that user cancellation, process timeout and descendant-process cleanup remain separate behaviors.
- Git graph fixtures cover branch labels, remote labels, merge parents and dense-lane compaction. UI fixtures cover switching between Commit list and Git graph without losing commit selection.
- The user confirmed successful cloning of [morluto/rea](https://github.com/morluto/rea) after the long-operation timeout and Clone progress changes.
- User-reported Gitea LAN checks cover commit, pull and push with personal and organization repositories and visible failures when networking is disabled.
- No claim is made yet for token expiry, deliberately insufficient permissions, rejected-push recovery, reconnect/retry, full DPI/accessibility acceptance or automatic-update interruption recovery.

Earlier entries below are retained as historical evidence and may contain older test totals.

## PR, release, stash, tag and LFS acceptance on the IT PC

Automated HTTP fixtures verify Gitea request methods, paths, token headers, review payload, draft PATCH and byte-exact release asset upload. Git fixtures cover stash preview/index restore, remote-tag deletion and LFS `.gitattributes` tracking. These fixtures do not contact the user's Gitea LAN. On a disposable Gitea v1.27.3 repository, create a PR with a build status and review, confirm the in-app details match Gitea, submit a test review, upload a small draft-release attachment and publish the draft. In a separate disposable local repository, stage one file, modify another, stash and apply with staged state; inspect that the index and working tree match. Push a temporary tag, delete it remotely from Git actions, check the local tag remains; track `*.bin` with LFS and review `.gitattributes` before committing. Check toolbar rows and Light/Dark theme on the IT PC. No live LAN acceptance is claimed until those checks are completed.

Build date: 2026-11-02, Asia/Bangkok. Development preview, not final qualification.

## Commands

```powershell
.\build.ps1 -Test
.\build.ps1 -Configuration Designer48
.\tests\DqtGit.Tests\bin\Designer48\DqtGit.Tests.exe ui
```

The build uses installed .NET Framework reference assemblies and does not restore NuGet packages. Modern SDK MSBuild succeeded with net45 and net48 targets. Legacy framework MSBuild on this host failed internally when resolving project references; the build script chooses modern VS Build Tools or SDK MSBuild.

## Evidence

- Git fixtures cover empty repo, Unicode/spaces/leading hyphens, selected commit preserving unrelated staged and partially staged snapshots, rename, merge conflict/abort, partial patch, stash, tags, local history recovery, and input rejection.
- Account fixtures exercise real settings/DPAPI persistence and the Gitea client boundary with controlled HTTP responses. They are not a live Gitea authentication result.
- Update fixtures exercise semantic version ordering, snooze/skip, RSA signature tampering, size/hash rejection, archive traversal, successful installation and rollback after a caught health failure.
- Every owned Form constructs without network/config/Git; theme tests prove opt-out colors and layout are preserved. Both target configurations built.
- Native main process opened and was visible in Windows window inventory. Interactive capture approval timed out; no screenshot/layout inspection is claimed.
- A test using a local bare remote was explicitly skipped only when this host denied the MSYS shared namespace (`NtCreateDirectoryObject`). It must pass on the target machine before release.

Final counts and reviewer fixes are appended after the last full test run; interim counts are recorded in PROGRESS.md.

## Pending target-machine evidence

- 2026-11-10 local verification: Designer48 and Release builds succeeded; controlled Account tests 18/18, UI 35/35, Release tests 9/9 passed on Release. The full Git fixture suite could not pass in this sandbox: starting an owned Git process timed out (`conflict choices preserve both sides...`). This is a local environment limitation, not a claim of LAN or complete integration success. Re-run the full suite on the IT PC and inspect GitHub CI before rollout.
- Gitea v1.27.3 organization Publish regression (2026-11-10): user reports HTTP 403 with Remember sign-in enabled and successful Publish after signing out and back in without Remember. Gitea v1.27.3 applies organization write scope on `/orgs/{org}` and repository write scope on `POST /orgs/{org}/repos`; previous GITeam device tokens omit `write:organization`. Automated mocks validate the corrected request and safe errors, not live LAN behavior. On an IT PC use a disposable test repository in `DQT-EVSBG_Porsche-IPB`: sign in with password and Remember OFF, Publish; repeat with Remember ON using a separate local repository; restart and repeat using the saved session. For an existing old token, explicitly sign out and sign back in with Remember ON; the previous token stays valid server-side until revoked by the user in Gitea Settings > Applications. Verify 403 detail when using an intentionally restricted token, and keep the repository origin and files intact if Publish fails.
- Repository selector width and dropdown have automated UI checks at normal and narrow widths. Confirm no clipping/overlap in Light and Dark themes at 100%, 125%, 150% and 200% DPI on the actual IT PC; no live visual acceptance has been performed here.
- User-reported IT PC/LAN checks (2026-11-05): commit, pull and push against a real Gitea server, including personal and organization repositories, worked. Keep the exact client/server versions and dedicated test-repo steps for final acceptance.
- User-reported network interruption: disabling networking during Fetch origin produced `Could not resolve host: github.com` for a GitHub remote and `Failed to connect to 10.216.159.44:8008 ... Could not connect to server` for a real Gitea LAN remote. Both display a failure; the current build uses generic retry guidance. Verify the new network-specific message in the next build and retry after reconnecting on a dedicated Gitea test repository.
- Token expiration and insufficient repository/organization permissions have not yet been tested on the IT PC.
- Win10/11 x64 package run under actual IT policies, including Git helpers and LFS.
- Gitea version, user/OTP/SSO/token scopes, private clone/fetch, protected branches, PR refs/releases and permissions; obtain reproducible test-repo records for user-reported successful Gitea operations.
- Visual Studio Designer: open, drag, change properties/theme overrides, save, close/reopen, build and run on the user's IDE.
- DPI 100/125/150/200, keyboard navigation, high contrast and image/diff visual readability.
- Signed feed delivery and complete update interruption/recovery testing before enabling automatic replacement.

## Last verification after review fixes

- Release/net45: **33 passed, 0 failed, 1 explicitly skipped** (MSYS local transport restriction).
- Designer48/net48: current build succeeded; UI group **4 passed, 0 failed**.
- Process-tree cancellation regression passed with a real child process.
- Markdown local links checked and valid.
- These local results preceded the first GitHub Actions run; see the CI investigation below.

## First GitHub Actions run and stdin investigation

- Run [41440959105](https://github.com/TOPTUBBY/CSharpe-DQTGitManager/actions/runs/41440959105), commit `1a7b292`, on `windows-2022`: all projects compiled; tests finished with **33 passed, 1 failed, 0 skipped**.
- The failure was `empty repository and unicode/option-looking filenames`: subject `Initial` unexpectedly started with U+FEFF. The local bare-remote transport test passed on this runner.
- .NET Framework creates redirected stdin as a `StreamWriter` using `Console.InputEncoding`, then enables `AutoFlush`. With a BOM-bearing console encoding this emits a preamble even when the caller writes directly to `BaseStream`.
- The candidate correction passes a private byte pipe through the owned helper to Git, avoiding text writers in both processes and exposing no inheritable input handle in the GUI process. The new echo fixture checks exact byte values and EOF, including preserving an intentional BOM in the supplied text.
- A Mono C# 5 compilation check of all six source projects passed on Linux. This is not a Windows MSBuild, Designer, resource-build or runtime result.
- Additional regression cases cover a 64 KiB transfer and bounded cancellation while supplying 1 MiB to a child that does not read stdin. The child-ready marker proves startup; it does not independently prove the writer had blocked before cancellation.
- The correction requires a new Windows CI run before it can be reported as passing. The current Linux checkout cannot execute the Windows Job Object helper or the WinForms test suite.

## Portable package verification

- Packaged application health check: exit code 0.
- Packaged Git 2.54.0.windows.1 and Git LFS 3.7.1 start successfully.
- Git integration group using the packaged executable: 16 passed, 0 failed, 1 MSYS-restricted transport skip.
- Full archive CRC/content-hash verification recorded in the final artifact report.
