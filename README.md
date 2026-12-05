# GITeam Electron — Gitea Manager

<div align="center">

**Desktop Git client for an internal Gitea service**<br>
**โปรแกรม Git แบบเดสก์ท็อปสำหรับ Internal Gitea**

[![Windows build](https://github.com/TOPTUBBY/CSharpe-GITeam/actions/workflows/giteam-windows.yml/badge.svg?branch=develop%2Felectron-v1.0.0)](https://github.com/TOPTUBBY/CSharpe-GITeam/actions/workflows/giteam-windows.yml?query=branch%3Adevelop%2Felectron-v1.0.0)
![Version](https://img.shields.io/badge/version-1.0.0--dev.9-0A7FDB)
![UI](https://img.shields.io/badge/UI-Electron-47848F)
![Platform](https://img.shields.io/badge/platform-Windows_x64-0078D4)
![Status](https://img.shields.io/badge/status-development-orange)
[![License](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

[ภาษาไทย](#ภาษาไทย) · [English](#english) ·
[Releases](https://github.com/TOPTUBBY/CSharpe-GITeam/releases) ·
[Project index](https://github.com/TOPTUBBY/CSharpe-GITeam/tree/main) ·
[WinForms](https://github.com/TOPTUBBY/CSharpe-GITeam/tree/develop/csharp-winforms-v1.0.0) ·
[WPF](https://github.com/TOPTUBBY/CSharpe-GITeam/tree/develop/csharp-wpf-v1.0.0)

</div>

Current version: **1.0.0-dev.9**<br>
Branch: `develop/electron-v1.0.0`

## ภาษาไทย

### ภาพรวม

GITeam Electron เป็นโปรแกรมเดสก์ท็อปสำหรับใช้งาน Git และ Gitea
ภายในองค์กรผ่าน UI โดยผู้ใช้ไม่จำเป็นต้องเขียนคำสั่ง Git สำหรับงานประจำ เช่น
login, clone, commit, fetch, pull, push และ publish repository

โครงการนี้พัฒนาต่อยอดจากซอร์ส GitHub Desktop 3.7.0 โดยคง MIT License
และประกาศโอเพนซอร์สที่เกี่ยวข้องไว้ใน repository แต่ UI และ network flow หลัก
ของ development edition ถูกปรับให้ใช้งานกับ Internal Gitea

### ฟังก์ชันหลัก

- เข้าสู่ระบบ Gitea ด้วย username/password, access token และ 2FA code
- แสดงและค้นหา repository ที่ account เข้าถึงได้
- Clone repository จาก Gitea หรือ URL ที่อยู่บน server ที่ login ไว้
- Publish repository ไปยัง Personal account หรือ Organization
- Commit, fetch, pull และ push ผ่าน UI
- จัดกลุ่ม repository ตาม owner ของ Gitea remote
- sync Git author และแสดง Gitea profile avatar เมื่ออีเมลตรงกับ commit author
- รองรับ HTTPS ที่ใช้ CA จาก Windows certificate store
- ตั้งค่า CRLF/LF สำหรับ repository ที่ clone หรือสร้างใหม่
- สร้าง `.gitattributes` แบบ Preserve bytes หรือ Normalize to LF
- ป้องกัน secret รั่วใน diagnostic logs และตรวจสอบ Gitea publishing inputs
- แสดง opening animation หนึ่งรอบเมื่อเปิด packaged Windows application

### ดาวน์โหลดและติดตั้ง

ดาวน์โหลดจากหน้า [GITeam Releases](https://github.com/TOPTUBBY/CSharpe-GITeam/releases)
โดยเลือกไฟล์ให้เหมาะกับการใช้งาน:

| ไฟล์ | เหมาะสำหรับ | วิธีใช้งาน |
| --- | --- | --- |
| `GITeamSetup-<version>-x64.exe` | ผู้ใช้ทั่วไป ติดตั้งเฉพาะ user | ปิด GITeam รุ่นเดิม แล้วเปิด Setup EXE |
| `GITeamSetup-<version>-x64.msi` | IT/Admin deployment | ติดตั้งหรือแจกจ่ายด้วยระบบจัดการ Windows |
| `GITeam-portable-<version>-x64.zip` | ทดลองใช้งานหรือเครื่องที่ไม่ต้องการติดตั้ง | แตก ZIP ไปยังโฟลเดอร์ใหม่ แล้วเปิด `GITeam.exe` |

Release ล่าสุดของ development branch คือ
[v1.0.0-dev.9](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/v1.0.0-dev.9)
แพ็กเกจปัจจุบันเป็น Windows x64 และยังไม่ได้ทำ code signing
จึงอาจถูกระบบ application control หรือ SmartScreen แจ้งเตือน

แต่ละไฟล์ติดตั้งมีไฟล์ checksum ชื่อเดียวกันต่อท้ายด้วย `.sha256`
ให้ดาวน์โหลดทั้งสองไฟล์ไว้ในโฟลเดอร์เดียวกัน แล้วตรวจสอบด้วย PowerShell:

```powershell
$File = 'GITeamSetup-1.0.0-dev.9-x64.exe'
$Expected = (Get-Content "$File.sha256" -Raw).Split()[0]
$Actual = (Get-FileHash $File -Algorithm SHA256).Hash.ToLowerInvariant()
$Actual -eq $Expected
```

ผลลัพธ์ต้องเป็น `True` ก่อนเปิดไฟล์ หากเป็น `False` ห้ามเปิดไฟล์
ให้ดาวน์โหลดใหม่และแจ้งผู้ดูแลระบบ

### ประวัติเวอร์ชัน

| Version | การเปลี่ยนแปลงหลัก |
| --- | --- |
| [v1.0.0-dev.9](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/v1.0.0-dev.9) | เปิดใช้งาน opening animation แบบ one-shot พร้อม fail-safe และ regression tests |
| [v1.0.0-dev.8](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/v1.0.0-dev.8) | ปรับ installer branding, Git config spacing และเพิ่ม animation assets |
| [v1.0.0-dev.7](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/v1.0.0-dev.7) | ปิดบัง secret ใน log และตรวจสอบ publish identifiers/clone URL |
| [v1.0.0-dev.6](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/v1.0.0-dev.6) | เพิ่ม HTTP acknowledgement, external URL policy และ immutable installer assets |
| [v1.0.0-dev.5](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/v1.0.0-dev.5) | กำหนด `.gitattributes` และ line-ending policy ตอนสร้าง repository |
| [v1.0.0-dev.4](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/v1.0.0-dev.4) | เพิ่ม UI ควบคุม `core.autocrlf` ก่อน clone และราย repository |
| [v1.0.0-dev.3](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/v1.0.0-dev.3) | รองรับ Windows system CA และ Gitea commit avatar |
| [v1.0.0-dev.2](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/v1.0.0-dev.2) | แก้ startup crash หลังนำ GitHub menu ออก และเพิ่ม menu tests |
| [v1.0.0-dev.0](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/v1.0.0-dev.0) | เริ่ม Gitea-only development edition และแก้ installer version normalization |
| [v3.7.7](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/v3.7.7) | Gitea login, clone, publish, Organization, author sync และ Windows integration รุ่นแรก |
| [Legacy build](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/legacy-2026-11-26) | baseline และ Windows packaging รุ่นเริ่มต้น |

ไม่มี artifact ของ dev.1 ที่เก็บไว้ รายละเอียดภาษาไทยและภาษาอังกฤษของแต่ละรุ่น
อยู่ในหน้า Release ที่เชื่อมไว้ในตาราง

### การใช้งาน Gitea

1. เปิด **File > Options > Accounts > Add Gitea account**
2. ใส่ URL ของ Gitea server, username และ password หรือ access token
3. สำหรับ HTTP ต้องยืนยันว่ารับทราบความเสี่ยงก่อน login ควรใช้ HTTPS
   เมื่อ server รองรับ
4. Clone ผ่าน **File > Clone repository > Gitea**
5. Repository ใหม่สามารถ publish ไปยัง Personal account หรือ Organization
   ที่ account มีสิทธิ์

Credential ถูกเก็บใน OS credential storage สำหรับ Gitea HTTPS บน Windows
โปรแกรมใช้ Windows certificate store ร่วมกับ CA มาตรฐานของ Node
โดยยังคงเปิด certificate verification ไว้ ชื่อ host และ certificate chain
ของ server ต้องถูกต้อง

### การตั้งค่า Line Endings

- **Options > Git > Line endings** กำหนดค่าเริ่มต้นสำหรับ repository ที่จะ clone ใหม่
- **Repository settings > Git config > Line endings** กำหนดค่าเฉพาะ repository
- หน้าสร้าง repository มีตัวเลือก **Preserve original file bytes** และ
  **Normalize text files to LF**

การเปลี่ยน `core.autocrlf` ไม่ rewrite ไฟล์ที่อยู่บน disk แล้ว และกฎใน
`.gitattributes` มีสิทธิ์ override การตั้งค่า Git ผู้ใช้ควรกำหนดนโยบายใน
`.gitattributes` ของ repository เพื่อให้ทุกเครื่องใช้กฎเดียวกัน

### การพัฒนาและทดสอบ

ต้องใช้ Node.js 22.12.0 ขึ้นไป และ npm 11.17.0 ขึ้นไป ใช้เวอร์ชัน Node
ที่ระบุใน `.nvmrc` สำหรับการพัฒนา

```sh
npm ci
npm start
```

คำสั่งตรวจสอบหลัก:

```sh
npm test
npm run lint
npm run compile:script
npm run build:prod
```

Windows Actions workflow จะสร้าง Setup EXE, MSI และ Portable ZIP พร้อมตรวจ
Gitea security tests, Windows system CA, installer icons และ opening animation

### ข้อจำกัดและความปลอดภัย

- แพ็กเกจยังไม่ได้ code signing
- ยังไม่มี GITeam auto-update server ต้องติดตั้งรุ่นใหม่ด้วยตนเอง
- HTTP ไม่เข้ารหัส credential หรือข้อมูล Git ควรใช้ HTTPS ใน production
- Git hooks, external editors และ Git configuration ที่ผู้ใช้แก้เอง
  สามารถทำงานนอกข้อจำกัด network flow ของ UI ได้
- ทดสอบกับ Gitea server และนโยบาย Windows ขององค์กรก่อน rollout

ดูรายละเอียดเพิ่มเติมได้ที่ [GITeam status and usage](docs/giteam/README.md)
และดูวิธี build จากซอร์สที่
[development setup](docs/contributing/setup.md)

## English

### Overview

GITeam Electron is a desktop application for using Git and an internal
Gitea service through a graphical interface. Users can perform routine work,
including sign-in, clone, commit, fetch, pull, push, and repository publishing,
without entering Git commands.

The project is derived from the GitHub Desktop 3.7.0 source tree. Its MIT
License and required open-source notices remain in this repository. The primary
UI and network flows in this development edition are adapted for Internal
Gitea.

### Key Features

- Sign in to Gitea with a username/password, access token, and 2FA code
- Browse and filter repositories accessible to the signed-in account
- Clone from Gitea or a URL hosted by the signed-in server
- Publish repositories to a personal account or an organization
- Commit, fetch, pull, and push through the desktop UI
- Group repositories by the owner in the Gitea remote
- Synchronize the Git author and show the matching Gitea profile avatar
- Trust the Windows certificate store for HTTPS Gitea API connections
- Configure CRLF/LF behavior for new clones and individual repositories
- Create `.gitattributes` rules that preserve bytes or normalize text to LF
- Redact secrets from diagnostics and validate Gitea publishing inputs
- Play the packaged Windows opening animation once during application startup

### Download and Installation

Download a build from [GITeam Releases](https://github.com/TOPTUBBY/CSharpe-GITeam/releases)
and select the package appropriate for your deployment:

| File | Intended use | Instructions |
| --- | --- | --- |
| `GITeamSetup-<version>-x64.exe` | Per-user installation | Close an older GITeam instance and run the Setup EXE |
| `GITeamSetup-<version>-x64.msi` | IT-managed deployment | Install or distribute with Windows management tooling |
| `GITeam-portable-<version>-x64.zip` | Evaluation or installation-free use | Extract into a new directory and run `GITeam.exe` |

The current development release is
[v1.0.0-dev.9](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/v1.0.0-dev.9).
Current packages target Windows x64 and are not code-signed. Windows
application-control software or SmartScreen may therefore display a warning.

Each installer has a matching sidecar with `.sha256` appended to its file name.
Download both files into the same directory and verify them in PowerShell:

```powershell
$File = 'GITeamSetup-1.0.0-dev.9-x64.exe'
$Expected = (Get-Content "$File.sha256" -Raw).Split()[0]
$Actual = (Get-FileHash $File -Algorithm SHA256).Hash.ToLowerInvariant()
$Actual -eq $Expected
```

The command must return `True` before the installer is opened. If it returns
`False`, do not run the file; download it again and notify the administrator.

### Version History

| Version | Main changes |
| --- | --- |
| [v1.0.0-dev.9](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/v1.0.0-dev.9) | Enabled one-shot opening animation with fail-safe behavior and regression tests |
| [v1.0.0-dev.8](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/v1.0.0-dev.8) | Polished installer branding and Git config spacing; added animation assets |
| [v1.0.0-dev.7](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/v1.0.0-dev.7) | Redacted secrets in logs and validated publishing identifiers and clone URLs |
| [v1.0.0-dev.6](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/v1.0.0-dev.6) | Added HTTP acknowledgement, external URL policy, and immutable installer assets |
| [v1.0.0-dev.5](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/v1.0.0-dev.5) | Added `.gitattributes` and line-ending policy during repository creation |
| [v1.0.0-dev.4](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/v1.0.0-dev.4) | Added UI control of `core.autocrlf` before clone and per repository |
| [v1.0.0-dev.3](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/v1.0.0-dev.3) | Added Windows system CA support and matching Gitea commit avatars |
| [v1.0.0-dev.2](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/v1.0.0-dev.2) | Fixed startup after GitHub menu removal and added menu regression tests |
| [v1.0.0-dev.0](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/v1.0.0-dev.0) | Started the Gitea-only development edition and normalized installer versions |
| [v3.7.7](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/v3.7.7) | First integrated Gitea login, clone, publish, organization, author, and Windows features |
| [Legacy build](https://github.com/TOPTUBBY/CSharpe-GITeam/releases/tag/legacy-2026-11-26) | Initial baseline and Windows packaging build |

No retained artifact exists for dev.1. Each linked Release contains detailed
Thai and English notes.

### Using Gitea

1. Open **File > Options > Accounts > Add Gitea account**.
2. Enter the Gitea server URL, username, and password or access token.
3. HTTP servers require explicit acknowledgement before sign-in. Use HTTPS when
   supported by the server.
4. Clone through **File > Clone repository > Gitea**.
5. Publish a new local repository to the personal account or an organization
   accessible to the signed-in user.

Credentials are stored in the operating system credential store. For HTTPS
Gitea API connections on Windows, GITeam uses the Windows certificate store in
addition to Node's standard CAs without disabling certificate verification.
The server must still provide a valid certificate chain and matching host name.

### Line-Ending Configuration

- **Options > Git > Line endings** controls the default for new clones.
- **Repository settings > Git config > Line endings** controls one repository.
- Repository creation offers **Preserve original file bytes** and
  **Normalize text files to LF**.

Changing `core.autocrlf` does not rewrite files already present on disk.
Repository `.gitattributes` rules override Git configuration. Commit an
appropriate `.gitattributes` policy so every workstation uses the same rules.

### Development and Verification

Development requires Node.js 22.12.0 or later and npm 11.17.0 or later. Use the
Node version specified in `.nvmrc`.

```sh
npm ci
npm start
```

Primary verification commands:

```sh
npm test
npm run lint
npm run compile:script
npm run build:prod
```

The Windows Actions workflow creates the Setup EXE, MSI, and Portable ZIP and
checks the Gitea security tests, Windows system CAs, installer icons, and
opening animation.

### Security and Current Limitations

- Packages are not currently code-signed.
- GITeam has no configured auto-update server; install newer builds manually.
- HTTP does not protect credentials or Git traffic. Use HTTPS in production.
- Git hooks, external editors, and user-modified Git configuration can operate
  outside the network restrictions enforced by the UI flow.
- Validate the build against the organization's Gitea server and Windows
  policies before rollout.

For additional details, see [GITeam status and usage](docs/giteam/README.md).
For source build instructions, see
[development setup](docs/contributing/setup.md).

## License and Attribution

This repository retains the upstream MIT license and required third-party
notices. See [LICENSE](LICENSE) and
[ORIGINAL-REPOSITORY-LICENSE](docs/giteam/ORIGINAL-REPOSITORY-LICENSE).
