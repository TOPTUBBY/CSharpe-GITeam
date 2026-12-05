# GITeam — Gitea Manager Family

<!-- markdownlint-disable MD060 -->

<div align="center">

**Three Windows desktop clients for engineering Git and Gitea workflows**<br>
**ชุดโปรแกรม Windows 3 สายงานสำหรับ Git และ Gitea ในงานวิศวกรรม**

[![Release checksums](https://github.com/TOPTUBBY/CSharpe-GITeam/actions/workflows/release-checksums.yml/badge.svg?branch=main)](https://github.com/TOPTUBBY/CSharpe-GITeam/actions/workflows/release-checksums.yml)
![Projects](https://img.shields.io/badge/projects-3-0A7FDB)
![Electron](https://img.shields.io/badge/Electron-1.0.0--dev.9-47848F)
![Repository](https://img.shields.io/badge/repository-public-2DA44E)
[![License](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

[ภาษาไทย](#ภาษาไทย) · [English](#english) ·
[Releases](https://github.com/TOPTUBBY/CSharpe-GITeam/releases)

</div>

## ภาษาไทย

### ภาพรวม

Repository นี้รวม GITeam สามสายงานที่ใช้ Git และ Gitea ผ่าน Windows GUI
แต่ละสายงานมี source, architecture และรอบพัฒนาแยกกัน ส่วน branch `main`
ทำหน้าที่เป็นดัชนีโครงการและเก็บ workflow ระดับ repository ไม่ใช่ source ของ
executable ตัวใดตัวหนึ่ง

### เลือกสายงาน

| งาน                                                                                                  | Branch                           | เทคโนโลยี                              | Version       | สถานะและการใช้งาน                                               |
| ---------------------------------------------------------------------------------------------------- | -------------------------------- | -------------------------------------- | ------------- | --------------------------------------------------------------- |
| [GITeam Electron](https://github.com/TOPTUBBY/CSharpe-GITeam/tree/develop/electron-v1.0.0)           | `develop/electron-v1.0.0`        | Electron, TypeScript, React            | `1.0.0-dev.9` | สายพัฒนาหลัก มี EXE, MSI และ Portable ZIP                       |
| [GITeam C# WinForms](https://github.com/TOPTUBBY/CSharpe-GITeam/tree/develop/csharp-winforms-v1.0.0) | `develop/csharp-winforms-v1.0.0` | C# 5, WinForms, .NET Framework 4.5/4.8 | `1.0.0-dev.1` | Development preview ที่แก้หน้าจอด้วย Visual Studio Designer ได้ |
| [GITeam C# WPF](https://github.com/TOPTUBBY/CSharpe-GITeam/tree/develop/csharp-wpf-v1.0.0)           | `develop/csharp-wpf-v1.0.0`      | C# 5, WPF, .NET Framework 4.5/4.8      | `1.0.0-dev.1` | Migration preview ยังไม่ครบ feature parity กับ WinForms         |

สำหรับการทดลองใช้งานทั่วไป ให้เริ่มจาก **GITeam Electron** ส่วน WinForms และ WPF
เป็นสายพัฒนาแยกที่ต้อง build จาก source และทดสอบบน Windows เป้าหมาย
ก่อนนำไปใช้งานจริง

### ดาวน์โหลดและตรวจสอบไฟล์

หน้า [Releases](https://github.com/TOPTUBBY/CSharpe-GITeam/releases)
ปัจจุบันเก็บแพ็กเกจของ **Electron edition** ได้แก่ Setup EXE, MSI และ Portable
ZIP สำหรับ Windows x64 แต่ละไฟล์มี `.sha256` คู่กัน

```powershell
$File = 'GITeamSetup-1.0.0-dev.9-x64.exe'
$Expected = (Get-Content "$File.sha256" -Raw).Split()[0]
$Actual = (Get-FileHash $File -Algorithm SHA256).Hash.ToLowerInvariant()
$Actual -eq $Expected
```

ผลต้องเป็น `True` ก่อนเปิดไฟล์ แพ็กเกจยังไม่ได้ code signing และไม่มี
auto-update server จึงควรตรวจตามนโยบาย IT ขององค์กรก่อนติดตั้ง

### การจัดการ Branch และ Version

- `main` — project index และ repository-level workflows
- `develop/electron-v1.0.0` — Electron development
- `develop/csharp-winforms-v1.0.0` — C# WinForms development
- `develop/csharp-wpf-v1.0.0` — C# WPF migration development
- Release tags `v1.0.0-dev.*` ที่มีอยู่ในปัจจุบันเป็นประวัติของ Electron edition

แต่ละ branch ต้องอัปเดต README, version metadata, tests และ workflow ของตัวเอง
ก่อนสร้าง release ห้ามนำผลทดสอบของสายงานหนึ่งไปอ้างว่าอีกสายงานผ่านแล้ว

### ความปลอดภัย

- ใช้ HTTPS สำหรับ Gitea production และ certificate chain ต้องถูกต้อง
- ห้าม commit password, access token, private key หรือข้อมูล repository ภายใน
- ตรวจ `.sha256` ของแพ็กเกจก่อนใช้งาน
- ทดสอบ authentication, permissions, protected branches และ network failure กับ
  Gitea test repository ก่อน rollout

## English

### Overview

This repository contains three GITeam implementations for Windows-based Git and
Gitea workflows. Each implementation has its own source tree, architecture, and
development lifecycle. The `main` branch is a project index and home for
repository-level workflows; it is not the source branch of an executable.

### Choose an Implementation

| Project                                                                                              | Branch                           | Technology                             | Version       | Status and use                                                    |
| ---------------------------------------------------------------------------------------------------- | -------------------------------- | -------------------------------------- | ------------- | ----------------------------------------------------------------- |
| [GITeam Electron](https://github.com/TOPTUBBY/CSharpe-GITeam/tree/develop/electron-v1.0.0)           | `develop/electron-v1.0.0`        | Electron, TypeScript, React            | `1.0.0-dev.9` | Primary development line with EXE, MSI, and Portable ZIP packages |
| [GITeam C# WinForms](https://github.com/TOPTUBBY/CSharpe-GITeam/tree/develop/csharp-winforms-v1.0.0) | `develop/csharp-winforms-v1.0.0` | C# 5, WinForms, .NET Framework 4.5/4.8 | `1.0.0-dev.1` | Development preview with Visual Studio Designer-editable screens  |
| [GITeam C# WPF](https://github.com/TOPTUBBY/CSharpe-GITeam/tree/develop/csharp-wpf-v1.0.0)           | `develop/csharp-wpf-v1.0.0`      | C# 5, WPF, .NET Framework 4.5/4.8      | `1.0.0-dev.1` | Migration preview without complete WinForms feature parity        |

Start with **GITeam Electron** for general evaluation. WinForms and WPF are
separate development lines that must be built from source and validated on the
target Windows environment before deployment.

### Downloads and Integrity Verification

The [Releases](https://github.com/TOPTUBBY/CSharpe-GITeam/releases) page
currently contains packages for the **Electron edition**: Setup EXE, MSI, and
Portable ZIP for Windows x64. Every package has a matching `.sha256` sidecar.

```powershell
$File = 'GITeamSetup-1.0.0-dev.9-x64.exe'
$Expected = (Get-Content "$File.sha256" -Raw).Split()[0]
$Actual = (Get-FileHash $File -Algorithm SHA256).Hash.ToLowerInvariant()
$Actual -eq $Expected
```

The result must be `True` before the file is opened. Packages are not currently
code-signed and no auto-update server is configured, so evaluate them under the
organization's IT policy before installation.

### Branch and Version Policy

- `main` — project index and repository-level workflows
- `develop/electron-v1.0.0` — Electron development
- `develop/csharp-winforms-v1.0.0` — C# WinForms development
- `develop/csharp-wpf-v1.0.0` — C# WPF migration development
- Existing `v1.0.0-dev.*` release tags record the Electron edition history

Each branch must maintain its own README, version metadata, tests, and workflow
before release. Verification results from one implementation must not be
presented as evidence that another implementation passed.

### Security

- Use HTTPS for production Gitea and require a valid certificate chain.
- Never commit passwords, access tokens, private keys, or internal repository
  data.
- Verify package `.sha256` files before execution.
- Test authentication, permissions, protected branches, and network failures
  against a disposable Gitea repository before rollout.

## License and Attribution

Each implementation retains its applicable MIT license and third-party notices.
Review the `LICENSE` and notice files in the selected branch before
redistribution.

<!-- markdownlint-enable MD060 -->
