# GITeam C# WPF — Gitea Manager

<!-- markdownlint-disable MD060 -->

<div align="center">

**Incremental WPF migration of the native GITeam client**<br> **สายทดลองย้าย
GITeam native client จาก WinForms ไป WPF แบบเป็นขั้นตอน**

[![Build](https://github.com/TOPTUBBY/CSharpe-GITeam/actions/workflows/build.yml/badge.svg?branch=develop%2Fcsharp-wpf-v1.0.0)](https://github.com/TOPTUBBY/CSharpe-GITeam/actions/workflows/build.yml?query=branch%3Adevelop%2Fcsharp-wpf-v1.0.0)
![Version](https://img.shields.io/badge/version-1.0.0--dev.1-0A7FDB)
![Language](https://img.shields.io/badge/C%23-5-512BD4)
![UI](https://img.shields.io/badge/UI-WPF-68217A)
![Framework](https://img.shields.io/badge/.NET_Framework-4.5_%2F_4.8-512BD4)
![Status](https://img.shields.io/badge/status-migration_preview-orange)
[![License](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

[ภาษาไทย](#ภาษาไทย) · [English](#english) ·
[Migration status](docs/WPF-MIGRATION.md) · [UI design](docs/WPF-UI-DESIGN.md) ·
[Validation](docs/VALIDATION.md) · [Changelog](CHANGELOG.md) ·
[Project index](https://github.com/TOPTUBBY/CSharpe-GITeam/tree/main)

</div>

Current version: **1.0.0-dev.1**<br> Branch: `develop/csharp-wpf-v1.0.0`

## ภาษาไทย

### ภาพรวม

GITeam C# WPF เป็น migration preview ที่เพิ่ม executable `DqtGit.Wpf.exe` โดยใช้
Git core และ process helpers ร่วมกับสาย WinForms เดิม เป้าหมายคือย้าย UI
ทีละส่วนโดยไม่เปลี่ยน WinForms executable ในทันที รุ่นนี้ยังไม่ครบ feature
parity, ไม่มี installer สำหรับผู้ใช้ทั่วไป และไม่ควรถือเป็น replacement release

### ฟังก์ชันที่มีแล้ว

- เปิด recent repository, เลือก path หรือรับ `--repository <directory>`
- Add existing, Create new และ Clone URL พร้อม timeout/cancel
- แสดง changed files และ colored working-tree diff
- Stage/Unstage ไฟล์ที่เลือก และ commit checked files พร้อม description
- Commit list และ Git graph ที่แสดง branch/merge topology
- ตรวจ commit files/diff และโหลด history เพิ่มได้
- Branch selector พร้อมตรวจ working tree ก่อน checkout
- Fetch, Pull แบบ `--ff-only`, Push และ Refresh นอก UI thread
- Gitea sign-in ด้วย password/token/OTP และ Windows user-scoped protected
  storage
- Light/Dark theme, responsive toolbar และ Windows High Contrast fallback
- Local network self-test สำหรับ Push, Clone, Fetch และ fast-forward Pull

GitHub HTTPS ใช้ username/token แบบต่อ operation และไม่บันทึก token ส่วน SSH ใช้
configuration ของผู้ใช้ การรองรับนี้แยกจาก Gitea account

### ฟังก์ชันที่ยังไม่ครบ

| พื้นที่    | งานที่ยังต้องพัฒนา/ตรวจสอบ                                             |
| ---------- | ---------------------------------------------------------------------- |
| Changes    | Partial commit, conflict resolution, discard/recovery และ rich preview |
| History    | Compare/actions และ validation กับ repository ขนาดใหญ่มาก              |
| Repository | Remote repository list, branch management, stash, tags และ LFS         |
| Gitea      | Organization publish, collaboration และ account onboarding             |
| Delivery   | Installer, updater, DPI/accessibility และ full UI acceptance           |

ดูรายการล่าสุดที่ [WPF migration status](docs/WPF-MIGRATION.md)

### Build และทดลองใช้งาน

| Configuration | Target             | เหมาะสำหรับ                                 |
| ------------- | ------------------ | ------------------------------------------- |
| `Release`     | .NET Framework 4.5 | เครื่องเป้าหมายที่รองรับเพียง net45         |
| `Designer48`  | .NET Framework 4.8 | Visual Studio รุ่นใหม่และเครื่องที่มี net48 |

```powershell
./build.ps1 -Configuration Designer48 -Test
./src/DqtGit.Wpf/bin/Designer48/DqtGit.Wpf.exe --repository 'C:\path\to\repository'
```

Network self-test ใช้ disposable local bare repository และไม่ต้องใช้ credential
จริง:

```powershell
./src/DqtGit.Wpf/bin/Designer48/DqtGit.Wpf.exe --network-self-test
```

Exit code `0` หมายถึงผ่าน ส่วน code `27` จะเขียน diagnostic ที่
`%TEMP%\GITeam-wpf-network-test.log` ผล local self-test ไม่แทนการทดสอบกับ Gitea
server และ Windows policy จริง

### โครงสร้าง

| Path                     | หน้าที่                                                   |
| ------------------------ | --------------------------------------------------------- |
| `src/DqtGit.Wpf`         | WPF window, dialogs, themes, diff และ Git graph           |
| `src/DqtGit.Core`        | Git/Gitea และ shared domain logic                         |
| `src/DqtGit.ProcessHost` | ควบคุม Git/helper process tree                            |
| `src/DqtGit.AskPass`     | credential broker สำหรับ Git operation                    |
| `src/DqtGit.App`         | WinForms baseline ที่ยังอยู่ใน solution เพื่อเทียบ parity |
| `tests/DqtGit.Tests`     | shared integration และ regression checks                  |

WPF อ่าน settings หลักร่วมกับ WinForms แต่เก็บ remembered Gitea credential ใน
protected file ของ WPF แยกต่างหาก การเปลี่ยน theme ใน WPF preview ไม่แก้
WinForms theme preference

### การตรวจสอบและข้อจำกัด

- `build.yml` build solution และรัน shared tests บน `windows-2022`
- Test totals ใน `docs/VALIDATION.md` เป็น baseline ของ shared/WinForms code
  ไม่ใช่หลักฐานว่า WPF UI ผ่าน acceptance ครบทุก flow
- ต้องทดสอบ 100/125/150/200% DPI, High Contrast, keyboard focus และหลาย monitor
- ต้องส่งทั้ง output folder รวม DLL/helpers และ Git executable ที่เข้าถึงได้
- ห้ามใช้ credential จริงใน URL, logs, process arguments หรือ source control

## English

### Overview

GITeam C# WPF is a migration preview that adds a separate `DqtGit.Wpf.exe` while
reusing the established Git core and process helpers from the WinForms line. UI
capabilities are migrated incrementally without immediately replacing the
WinForms executable. This branch does not yet have feature parity, a general
installer, or replacement-release status.

### Implemented Capabilities

- Open a recent repository, choose a path, or accept `--repository <directory>`
- Add existing, create new, and clone by URL with timeout and cancellation
- Display changed files and colored working-tree diffs
- Stage or unstage a selected file and commit checked files with a description
- Browse a commit list or Git graph with branch and merge topology
- Inspect commit files and diffs and load additional history
- Check the working tree before branch checkout
- Run fetch, fast-forward-only pull, push, and refresh off the UI thread
- Sign in to Gitea with password/token/OTP and Windows user-scoped protection
- Use Light/Dark themes, a responsive toolbar, and High Contrast fallback
- Run a local Push/Clone/Fetch/fast-forward Pull network self-test

GitHub HTTPS uses per-operation username/token prompts without persistence. SSH
remotes rely on user configuration. These paths are separate from Gitea account
sign-in.

### Remaining Work

| Area       | Work still required                                                     |
| ---------- | ----------------------------------------------------------------------- |
| Changes    | Partial commit, conflict resolution, discard/recovery, and rich preview |
| History    | Compare/actions and validation with very large repositories             |
| Repository | Remote repository list, branch management, stash, tags, and LFS         |
| Gitea      | Organization publishing, collaboration, and account onboarding          |
| Delivery   | Installer, updater, DPI/accessibility, and full UI acceptance           |

See [WPF migration status](docs/WPF-MIGRATION.md) for the detailed inventory.

### Build and Run the Preview

| Configuration | Target             | Intended environment               |
| ------------- | ------------------ | ---------------------------------- |
| `Release`     | .NET Framework 4.5 | Target PCs limited to net45        |
| `Designer48`  | .NET Framework 4.8 | Modern Visual Studio and net48 PCs |

```powershell
./build.ps1 -Configuration Designer48 -Test
./src/DqtGit.Wpf/bin/Designer48/DqtGit.Wpf.exe --repository 'C:\path\to\repository'
```

The network self-test uses a disposable local bare repository and no real
credential:

```powershell
./src/DqtGit.Wpf/bin/Designer48/DqtGit.Wpf.exe --network-self-test
```

Exit code `0` indicates success. Code `27` writes a diagnostic to
`%TEMP%\GITeam-wpf-network-test.log`. A local self-test does not replace
validation against the real Gitea server and Windows policy.

### Architecture

| Path                     | Responsibility                                    |
| ------------------------ | ------------------------------------------------- |
| `src/DqtGit.Wpf`         | WPF windows, dialogs, themes, diff, and Git graph |
| `src/DqtGit.Core`        | Shared Git/Gitea and domain logic                 |
| `src/DqtGit.ProcessHost` | Owned Git/helper process tree                     |
| `src/DqtGit.AskPass`     | Credential broker for Git operations              |
| `src/DqtGit.App`         | WinForms baseline retained for parity comparison  |
| `tests/DqtGit.Tests`     | Shared integration and regression checks          |

WPF reads the main settings shared with WinForms but stores remembered Gitea
credentials in a separate WPF protected file. Changing the preview theme does
not modify the WinForms theme preference.

### Verification and Limitations

- `build.yml` builds the solution and runs shared tests on `windows-2022`.
- Totals in `docs/VALIDATION.md` are a shared/WinForms baseline, not evidence
  that every WPF UI flow has completed acceptance.
- Test 100/125/150/200% DPI, High Contrast, keyboard focus, and multiple
  monitors.
- Deliver the complete output folder with DLLs/helpers and a reachable Git
  executable.
- Never place real credentials in URLs, logs, process arguments, or source
  control.

## Version, License, and Ownership

The preview currently shares version `1.0.0-dev.1` with the native solution. See
[CHANGELOG.md](CHANGELOG.md). Source uses the [MIT license](LICENSE), and
bundled components retain their licenses in
[third-party notices](third_party/NOTICE.md).

<!-- markdownlint-enable MD060 -->
