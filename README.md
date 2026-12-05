# GITeam C# WinForms — Gitea Manager

<!-- markdownlint-disable MD060 -->

<div align="center">

**Designer-editable native Windows Git client for engineering teams**<br>
**โปรแกรม Git บน Windows ที่แก้ UI ผ่าน Visual Studio Designer ได้**

[![Build](https://github.com/TOPTUBBY/CSharpe-GITeam/actions/workflows/build.yml/badge.svg?branch=develop%2Fcsharp-winforms-v1.0.0)](https://github.com/TOPTUBBY/CSharpe-GITeam/actions/workflows/build.yml?query=branch%3Adevelop%2Fcsharp-winforms-v1.0.0)
![Version](https://img.shields.io/badge/version-1.0.0--dev.1-0A7FDB)
![Language](https://img.shields.io/badge/C%23-5-512BD4)
![UI](https://img.shields.io/badge/UI-WinForms-54C9D0)
![Framework](https://img.shields.io/badge/.NET_Framework-4.5_%2F_4.8-512BD4)
![Status](https://img.shields.io/badge/status-development_preview-orange)
[![License](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

[ภาษาไทย](#ภาษาไทย) · [English](#english) · [User guide](docs/USER-GUIDE.md) ·
[GUI Designer](docs/GUI-CUSTOMIZATION.md) · [Validation](docs/VALIDATION.md) ·
[Changelog](CHANGELOG.md) ·
[Project index](https://github.com/TOPTUBBY/CSharpe-GITeam/tree/main)

</div>

Current version: **1.0.0-dev.1**<br> Branch: `develop/csharp-winforms-v1.0.0`

## ภาษาไทย

### ภาพรวม

GITeam C# WinForms เป็น native Windows client สำหรับจัดการ Git และ Gitea
ในทีมวิศวกรรม หน้าจอหลักสร้างด้วย WinForms และแยกไฟล์ `.Designer.cs`/`.resx`
เพื่อให้ผู้พัฒนาปรับ layout, ข้อความ และ properties ผ่าน Visual Studio Designer
ได้ รุ่นนี้เป็น development preview ยังไม่ใช่ final `v1.0.0`

### ฟังก์ชันหลัก

- Add, Create และ Clone repository พร้อม engineering `.gitignore` templates
- แสดง Changes, diff, commit history, Git graph, branches, tags และ stash
- Commit เฉพาะไฟล์หรือบรรทัดที่เลือกโดยรักษา staged work อื่นไว้
- Fetch, Pull, Push, merge, rebase และ conflict continuation ผ่าน UI
- Sign in และทำงานกับ Gitea repository, organization, PR และ draft release
- Light, Dark และ System theme พร้อม palette ที่แก้ไขได้
- เก็บ token แบบเลือกได้ด้วย Windows DPAPI; ไม่บันทึก password ลง settings
- รองรับ Git/LFS ที่ bundle มากับแพ็กเกจหรือ Git path ที่ผู้ใช้กำหนด
- มี recovery copies ก่อน discard และ diagnostics ที่ปิดบัง credential

สายงานนี้ยังมี GitHub HTTPS แบบ per-session สำหรับ repository ที่จำเป็น โดย
GitHub token แยกจาก Gitea sign-in และไม่ถูกเขียนลง project settings

### เริ่มใช้งาน

1. Build หรือแตก portable package ทั้งชุด ห้ามคัดลอกเฉพาะ `DqtGit.App.exe`
2. เปิด `DqtGit.App.exe`
3. เข้า **File > Settings** แล้วกำหนด Gitea URL, Git path และ theme
4. Sign in แล้วเลือก Add, Create หรือ Clone repository
5. ตั้ง Git author name/email ก่อน commit ครั้งแรก
6. ตรวจ Changes และ diff ก่อน Commit หรือ Push

### Build และ Visual Studio Designer

| Configuration       | Target             | เครื่องมือที่เหมาะสม                                                       |
| ------------------- | ------------------ | -------------------------------------------------------------------------- |
| `Debug` / `Release` | .NET Framework 4.5 | VS2019 หรือต่ำกว่าพร้อม net45 targeting pack หรือ compatible MSBuild       |
| `Designer48`        | .NET Framework 4.8 | Visual Studio รุ่นใหม่พร้อม Desktop .NET workload และ net48 targeting pack |

```powershell
./build.ps1 -Test
./build.ps1 -Configuration Designer48 -Test
./package.ps1 -GitRoot 'C:\Tools\PortableGit'
```

โครงการไม่มี NuGet dependency ตัว application จะไม่ดาวน์โหลด build tools หรือ
reference assemblies ให้อัตโนมัติ สำหรับแก้ UI ให้เปิด `DqtGitManager.sln`,
เลือก configuration แล้วใช้ **View Designer** กับ Form ที่ต้องการ
รายละเอียดอยู่ใน [GUI customization](docs/GUI-CUSTOMIZATION.md)

### ข้อมูลและโครงสร้าง

| ตำแหน่ง                  | หน้าที่                                                |
| ------------------------ | ------------------------------------------------------ |
| `src/DqtGit.Core`        | Git/Gitea, credentials, profiles และ update primitives |
| `src/DqtGit.App`         | WinForms UI, themes และ application orchestration      |
| `src/DqtGit.AskPass`     | credential pipe client แบบจำกัดขอบเขต                  |
| `src/DqtGit.ProcessHost` | ควบคุม process tree และ cancellation                   |
| `src/DqtGit.Updater`     | replacement worker ซึ่งยังไม่เปิด auto replacement     |
| `tests/DqtGit.Tests`     | executable integration และ regression checks           |

Settings ปกติอยู่ที่ `%LOCALAPPDATA%\DQT\GitManager\settings.json` ส่วน token
ที่เลือกให้จำใช้ Windows user-scoped protection ห้ามนำ settings, token, logs
หรือ engineering repository จริงเข้า source control

### สถานะการตรวจสอบ

Windows CI baseline ที่บันทึกไว้ใน `docs/VALIDATION.md` คือ **107 passed, 0
failed, 0 skipped** เมื่อวันที่ 23 พฤศจิกายน 2026 ผลนี้ใช้กับ WinForms baseline
ที่ระบุเท่านั้น การยอมรับผ่าน Visual Studio Designer, DPI/accessibility, token
expiry, restricted permissions และ update interruption บน IT PC ยังต้องทดสอบ

### ข้อจำกัดและความปลอดภัย

- รุ่นนี้เป็น preview และยังไม่มี installer/release package ในหน้า Releases
  ปัจจุบัน
- ใช้ HTTPS สำหรับ Gitea production; HTTP ต้องยืนยันความเสี่ยงเป็นราย server
- Repository hooks และ executable filters ถูกปิดจนกว่าผู้ใช้จะ trust repository
- Automatic replacement ยังปิดไว้จนกว่าจะผ่าน deployment/recovery acceptance
- ตรวจ Git/LFS, Windows policy และ Gitea permissions บนเครื่องเป้าหมายก่อน
  rollout

## English

### Overview

GITeam C# WinForms is a native Windows client for engineering Git and Gitea
workflows. Its WinForms screens retain `.Designer.cs` and `.resx` files so
developers can edit layout, text, and control properties with Visual Studio
Designer. This version is a development preview, not final `v1.0.0`.

### Key Features

- Add, create, and clone repositories with engineering `.gitignore` templates
- Browse changes, diffs, commit history, Git graphs, branches, tags, and stashes
- Commit selected files or lines while preserving unrelated staged work
- Fetch, pull, push, merge, rebase, and continue conflict operations through UI
- Use Gitea repositories, organizations, pull requests, and draft releases
- Select Light, Dark, or System theme and edit the shared palettes
- Optionally protect a remembered token with Windows DPAPI; passwords are not
  written to settings
- Use packaged Git/LFS or a user-selected Git installation
- Create recovery copies before discard and redact credentials from diagnostics

This branch also retains per-session GitHub HTTPS support for repositories that
need it. GitHub credentials are separate from Gitea sign-in and are not written
to project settings.

### Quick Start

1. Build or extract the complete portable package; do not copy only
   `DqtGit.App.exe`.
2. Start `DqtGit.App.exe`.
3. Open **File > Settings** and configure the Gitea URL, Git path, and theme.
4. Sign in and add, create, or clone a repository.
5. Configure the Git author name and email before the first commit.
6. Review Changes and the diff before committing or pushing.

### Build and Visual Studio Designer

| Configuration       | Target             | Recommended development route                                                |
| ------------------- | ------------------ | ---------------------------------------------------------------------------- |
| `Debug` / `Release` | .NET Framework 4.5 | VS2019 or earlier with the net45 targeting pack, or compatible MSBuild       |
| `Designer48`        | .NET Framework 4.8 | Modern Visual Studio with the Desktop .NET workload and net48 targeting pack |

```powershell
./build.ps1 -Test
./build.ps1 -Configuration Designer48 -Test
./package.ps1 -GitRoot 'C:\Tools\PortableGit'
```

The solution has no NuGet dependency. The application does not download build
tools or reference assemblies. Open `DqtGitManager.sln`, choose a configuration,
and use **View Designer** on an owned Form. See
[GUI customization](docs/GUI-CUSTOMIZATION.md).

### Data and Project Structure

| Path                     | Responsibility                                          |
| ------------------------ | ------------------------------------------------------- |
| `src/DqtGit.Core`        | Git/Gitea, credentials, profiles, and update primitives |
| `src/DqtGit.App`         | WinForms UI, themes, and application orchestration      |
| `src/DqtGit.AskPass`     | Scoped credential pipe client                           |
| `src/DqtGit.ProcessHost` | Owned process tree and cancellation                     |
| `src/DqtGit.Updater`     | Replacement worker; automatic replacement remains gated |
| `tests/DqtGit.Tests`     | Executable integration and regression checks            |

Settings normally live at `%LOCALAPPDATA%\DQT\GitManager\settings.json`.
Remembered tokens use Windows user-scoped protection. Never commit settings,
tokens, logs, or real engineering repository data.

### Verification Status

The Windows CI baseline recorded in `docs/VALIDATION.md` is **107 passed, 0
failed, 0 skipped** on November 23, 2026. That result applies only to the
identified WinForms baseline. Visual Studio Designer acceptance, DPI and
accessibility, token expiry, restricted permissions, and update interruption
still require validation on the target IT PC.

### Limitations and Security

- This branch is a preview and currently has no installer package on Releases.
- Use HTTPS for production Gitea; HTTP requires explicit per-server
  acknowledgement.
- Repository hooks and executable filters remain disabled until explicitly
  trusted.
- Automatic replacement is disabled pending deployment and recovery acceptance.
- Validate Git/LFS, Windows policy, and Gitea permissions before rollout.

## Version, License, and Ownership

Version metadata is defined by `AssemblyInformationalVersion` and
`DqtGit.Core.UpdateService.CurrentVersion`. See [CHANGELOG.md](CHANGELOG.md).
The application source uses the [MIT license](LICENSE); bundled components
retain their own licenses in [third-party notices](third_party/NOTICE.md).

<!-- markdownlint-enable MD060 -->
