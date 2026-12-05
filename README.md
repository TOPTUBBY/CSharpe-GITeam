<div align="center">

# GITeam - Gitea Manager

**Engineering Git workflows for Windows and Gitea**<br>
**จัดการ source/config พร้อม GUI ที่แก้ด้วย Visual Studio Designer**

![C#](https://img.shields.io/badge/C%23-5-008FCB)
![WinForms](https://img.shields.io/badge/UI-WinForms-54C9D0)
![Framework](https://img.shields.io/badge/.NET_Framework-4.5_%2F_4.8-008FCB)
![Version](https://img.shields.io/badge/version-1.0.0--dev.1-C7ED67)
![License](https://img.shields.io/badge/license-MIT-blue)

[GUI Designer](docs/GUI-CUSTOMIZATION.md) · [User guide](docs/USER-GUIDE.md) · [Validation](docs/VALIDATION.md) · [Changelog](CHANGELOG.md)

</div>

## English

Native Windows Git/Gitea client for engineering repositories, with Delta-inspired appearance, real Git operations and editable WinForms Designer screens. This is **1.0.0-dev.1**, a development preview; final v1.0.0 and complete GitHub Desktop parity are still pending. [PARITY.md](docs/PARITY.md) records the remaining work.

## ภาษาไทย

โปรแกรมสำหรับทีมวิศวกรรมที่ต้องการจัดการ source/config ผ่าน Git และ Gitea ด้วย GUI ผู้ debug สามารถลาก controls ปรับขนาด ข้อความ และสีผ่าน Visual Studio Designer ได้ รุ่นนี้เป็น dev.1 สำหรับเริ่มทดลองกับ repo ทดลอง พร้อม source และชุดทดสอบจริง ยังไม่ใช่ final v1.0.0

## Features / ฟังก์ชัน

| Feature | Current behavior / สิ่งที่ทำได้ |
|---|---|
| Appearance | Delta blue/cyan/lime, Light/Dark/System, editable palette |
| GUI editing | Eight owned Forms with .cs/.Designer.cs/.resx and color opt-out |
| Git work | Add/create/clone, changes, selected/partial commits, searchable history with Git graph, branches, merge/rebase actions, stash and tags |
| Preserve work | Unrelated staged snapshots retained; selected commits reject in-progress merge/rebase |
| Gitea | Password/token/OTP flow, optional encrypted token, repo/PR/draft release actions |
| Offline | Local diff/commit/history without mandatory login |
| Engineering | CANoe/vTESTstudio, C# and Python ignore profiles; baseline metadata |
| Updates | Signed startup checking, snooze/skip; automatic replacement gated in preview |
| Diagnostics | Operation/version export with current credentials redacted |

## Quick start / เริ่มใช้งาน

1. Extract the complete portable ZIP. Keep DLLs, helpers, Themes and tools with the main exe.
2. Open **DqtGit.App.exe**. No .bat launcher or runtime dependency download.
3. File → Settings: enter the team's Gitea URL and choose appearance.
4. Sign in, then Add/New/Clone a repository.
5. Set local author name/email using Git actions → Set Git identity before the first commit.
6. Select files, enter a summary, commit and inspect before pushing.

The development GitHub repository is separate from the Gitea server used by the app. A complete package includes Git/LFS; an application-only package requires an installed Git or a Git path selected in Settings. Optional managed Git updates require a signed Git feed configured by the release maintainer. A custom Git path takes precedence and disables managed Git update prompts. Portable packaging does not bypass IT software policy.

## Build and Designer

| Configuration | Target | Development route |
|---|---|---|
| Debug / Release | .NET Framework 4.5 | VS2019 or earlier + net45 targeting pack, or compatible MSBuild/ref assemblies |
| Designer48 | .NET Framework 4.8 | Modern Visual Studio + desktop .NET workload and net48 targeting pack |

Microsoft documents that VS2022+ cannot target Framework 4.0–4.5.1. Use **Designer48** for the modern route. Both targets build on Windows CI. The latest `develop/csharp-winforms-v1.0.0` verification completed **107 tests with 0 failures and 0 skips**; actual Visual Studio Designer save/reopen acceptance remains pending on the user's IDE.

~~~powershell
.\build.ps1 -Test
.\build.ps1 -Configuration Designer48 -Test
.\package.ps1 -GitRoot "C:\Tools\PortableGit"
~~~

There are no NuGet dependencies. Development requires compatible build tools/reference assemblies; these are not downloaded by the application.

Open the solution, select a configuration, right-click a Form → View Designer. Change Text/Font/Size/Dock/Anchor in Properties. For a manual control color set **UseThemeColors=False**; for global colors edit Themes/Light.json and Dark.json. See [GUI-CUSTOMIZATION.md](docs/GUI-CUSTOMIZATION.md).

## Configuration and data

| Location | Purpose |
|---|---|
| %LOCALAPPDATA%\DQT\GitManager\settings.json | Server, recent repositories, theme, update feed, trust choices |
| session.dat | Optional DPAPI-protected token; password is never persisted |
| recovery/ | Supported discard recovery copies |
| Themes/ | Editable palettes |
| tools/git/ | Packaged Git/LFS distribution |
| tools/git/ under the data folder | Independently updated per-user Git, if accepted |

A custom settings folder can be selected with --data-dir followed by an absolute folder path. Do not put credentials in remote/feed URLs, source, process arguments or Git configuration. HTTP sign-in requires explicit acknowledgement for that server; HTTPS certificate validation remains enabled.

Fsmonitor is disabled on inspection. Repository hooks/local executable filters stay disabled until **Trust repository extensions** is explicitly selected in Git actions; **Disable repository extensions** revokes that choice. Review configuration/hooks before trusting them.

## Project map

| Path | Responsibility |
|---|---|
| src/DqtGit.Core | Git/Gitea, credentials, profiles, signed update primitives |
| src/DqtGit.App | Designer views, themes and async orchestration |
| src/DqtGit.AskPass | Scoped credential pipe client |
| src/DqtGit.ProcessHost | Owned Git/helper process tree and cancellation |
| src/DqtGit.Updater | Replacement worker, launch gated in preview |
| tests/DqtGit.Tests | Executable integration checks |
| docs/ | GUI/user guides, design, plan, validation and parity |

## Verification and troubleshooting

- Run build.ps1 -Test; inspect the final passed/failed/skipped counts. The current Windows CI baseline is **107 passed, 0 failed, 0 skipped**.
- A skipped MSYS namespace test means a host restriction, not transport success. Rerun on the target machine.
- Missing helper: extract the entire package instead of copying only DqtGit.App.exe.
- Designer error: check configuration/workload/targeting pack and record the full IDE error/version.
- Gitea 401: check credentials/OTP/token policy; 403 requires the corresponding server permission.
- Automatic replacement remains disabled until interruption recovery/deployment acceptance; use a maintainer's manual package.
- Exclude bin/, obj/, .vs/, settings, tokens, logs and real engineering data from commits.

[VALIDATION.md](docs/VALIDATION.md) and [PARITY.md](docs/PARITY.md) distinguish actual checks from pending release acceptance.

## Version and maintainer

[CHANGELOG.md](CHANGELOG.md). Owner: **TOPTUBBY / Patiphan Phakdeeburi**. Application source uses the existing [MIT license](LICENSE). Bundled Git/LFS/dependencies retain their licenses; see [third-party notices](third_party/NOTICE.md).

<div align="center">GITeam - Gitea Manager · Engineering source control · Designer-editable Windows UI</div>

### GitHub HTTPS repositories

To Push an existing GitHub repository, GITeam requests your GitHub username and a personal access token with write access. Use **Git actions > Set GitHub credentials** to replace an expired token, or **Clear GitHub credentials** to remove it from this session. The token stays in memory and is not written to project settings. Gitea sign-in is separate from GitHub authentication.
