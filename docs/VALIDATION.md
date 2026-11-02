# Validation record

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

- Win10/11 x64 package run under actual IT policies, including Git helpers and LFS.
- Gitea version, user/OTP/SSO/token scopes, private clone/fetch/push, protected branches, PR refs/releases and permissions.
- Visual Studio Designer: open, drag, change properties/theme overrides, save, close/reopen, build and run on the user's IDE.
- DPI 100/125/150/200, keyboard navigation, high contrast and image/diff visual readability.
- Signed feed delivery and complete update interruption/recovery testing before enabling automatic replacement.

## Last verification after review fixes

- Release/net45: **33 passed, 0 failed, 1 explicitly skipped** (MSYS local transport restriction).
- Designer48/net48: current build succeeded; UI group **4 passed, 0 failed**.
- Process-tree cancellation regression passed with a real child process.
- Markdown local links checked and valid.
- GitHub Actions workflow supplied but not run; no push or shared ref change performed.

## Portable package verification

- Packaged application health check: exit code 0.
- Packaged Git 2.54.0.windows.1 and Git LFS 3.7.1 start successfully.
- Git integration group using the packaged executable: 16 passed, 0 failed, 1 MSYS-restricted transport skip.
- Full archive CRC/content-hash verification recorded in the final artifact report.
