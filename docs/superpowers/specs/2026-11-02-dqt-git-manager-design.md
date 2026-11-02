# DQT Git Manager v1.0.0 — แบบและรายการตรวจรับ

วันที่: 2 พฤศจิกายน 2026 (Asia/Bangkok)

สถานะ: **เสนอให้ตรวจแบบก่อนเริ่มเขียนโปรแกรม — ยังไม่มี executable**

Repository: https://github.com/TOPTUBBY/CSharpe-DQTGitManager

## 1. เป้าหมายและข้อมูลที่ตรวจแล้ว

สร้าง Windows desktop application สำหรับทีม DQT ให้จัดการ source/configuration ด้วย Git ผ่าน GUI และ Gitea ภายใน LAN โดยใช้บัญชี Gitea เดิม ผู้ใช้ควรทำงานประจำและงาน Git ขั้นสูงได้โดยไม่ต้องพิมพ์คำสั่ง และเห็นผลกระทบก่อนเปลี่ยนประวัติหรือทิ้งงาน

ความต้องการจากผู้ใช้ครั้งนี้: สีอ้างอิง Delta จากภาพ, Light/Dark/System, Gitea login, ตรวจอัปเดตเมื่อเปิดพร้อม Update/Remind later, ฟีเจอร์หลักเทียบ GitHub Desktop และเพิ่มฟีเจอร์ที่เสนอในแชตเดิม

ข้อกำหนดสำคัญที่ผู้ใช้เพิ่ม: ผู้ใช้เป็นผู้ debug และทดลองโปรแกรม จึงต้องเปิดแก้ GUI ด้วย visual drag-and-drop designer ได้ ทั้งตำแหน่ง ขนาด layout และสี ไม่สร้างหน้าจอทั้งหมดจาก handwritten runtime code

บริบทเดิมที่ค้นคืนได้: C# WinForms, .NET Framework 4.5, bundled Portable Git ผ่าน Process, เชื่อม Gitea โดยตรง, ไม่มี Git Bridge ในระยะแรก, รองรับงาน CANoe/vTESTstudio, tags/releases, ignore/LFS, ตรวจ conflict และป้องกัน main การพัฒนาใช้ GitHub เป็นจุดแลก source; โปรแกรมที่นำไปใช้เชื่อม Gitea ของทีม

ตรวจ GitHub ผ่าน connector แล้ว: repository เป็น private, main อยู่ที่ `7d515aa2a07cf2be1413f6b3a2b12e8e1faeb059` และมีเพียง README.md กับ LICENSE ยังไม่มี application source หรือ AGENTS.md ณ เวลาตรวจ ไม่ได้ว่างทั้งหมดตาม metadata size ที่รายงานตอนแรก

ข้อจำกัดของหลักฐาน: เปิด shared-chat URL โดยตรงไม่ได้ รายการจากแชตเดิมจึงได้จากบริบทที่ค้นคืน ไม่รับรองว่าได้ทุกข้อความ; การ clone ผ่าน terminal ล้มเหลวที่ DNS (`getaddrinfo() thread failed to start`) และยังไม่ได้เปลี่ยน repository บน GitHub

## 2. แนวทางที่เลือกและเหตุผล

| แนวทาง | ข้อแลกเปลี่ยน | ข้อเสนอ |
|---|---|---|
| C# WinForms + .NET Framework 4.5 + Portable Git | สอดคล้องข้อตกลงเดิมและเครื่องเดิม; ต้องทำ theme/diff controls และกระบวนการ Git อย่างระมัดระวัง | ใช้แนวทางเดิม |
| WPF + .NET Framework | จัดธีมและ layout ยืดหยุ่น แต่เปลี่ยนโครง UI และการ debug จากแนวทางเดิม | ไม่เปลี่ยน stack ในรอบนี้ |
| Electron + web UI | ทำ UI ซับซ้อนได้เร็ว แต่แพ็กเกจและ runtime ใหญ่ขึ้น | ไม่เลือกสำหรับข้อจำกัดการแจกโปรแกรมของทีม |

Framework 4.5 เป็น target compatibility ตามบริบทเดิม ไม่ใช่การรับรอง legacy Windows ทุกเวอร์ชัน ข้อเสนอของผู้ออกแบบคือทดสอบ release บน Windows 10/11 x64 ที่มี .NET Framework 4.8 และทดสอบ build กับ reference assemblies ของ 4.5 จริง Framework 4.5 หมด support แล้ว และ Portable Git รุ่นปัจจุบันมีข้อกำหนด OS ของตัวเอง ต้องปักหมุดรุ่น Git/LFS ตามผลทดสอบ ห้ามสรุปว่า target net45 ทำให้ Git รุ่นใหม่ใช้บน Windows เก่าได้

โปรแกรมหลักและ updater เปิดเป็น .exe โดยไม่ใช้ .bat launcher; Git บาง operation ยังพึ่ง helper/shell ภายใน Portable Git ต้องทดสอบกับ policy ของเครื่อง IT จริง การแจก portable ไม่ได้ข้าม application allowlist

## 3. หน้าจอและธีม

สีจากภาพเป็นค่าออกแบบโดยประมาณ ไม่ใช่ official brand specification:

| หน้าที่ | สี |
|---|---|
| Primary / selected action | Delta blue `#008FCB` |
| Secondary accent | Cyan `#54C9D0` |
| Highlight / completed badge | Lime `#C7ED67` พร้อมตัวอักษรสีเข้ม |
| Light canvas / surface | `#F4F8FB` / `#FFFFFF` |
| Dark canvas / surface | `#101923` / `#182532` |

Theme setting มี Light, Dark, System; ค่าเริ่มต้น System, จำค่าข้ามการเปิด และเปลี่ยนตาม Windows ขณะเปิดโปรแกรมเมื่อเลือก System คงความอ่านง่ายทั้ง selection, disabled controls, dialogs และ diff ไม่ใช้สีอย่างเดียวบอก error/conflict รองรับ DPI 100/125/150/200%, keyboard navigation และ high contrast จาก OS

โครงหน้า: toolbar เลือก repository/branch และ Fetch/Pull/Push; ด้านซ้ายรายการ repo และช่องค้นหา; พื้นที่ Changes/History; รายการไฟล์พร้อม checkbox; diff แบบ Unified/Split; Summary/Description และ Commit; status แสดง Gitea connection, ahead/behind, operation และ conflict

หน้าเสริม: Login, Clone/Create repository, Branches, Conflict resolution, Stashes, Pull requests, Releases, Settings, Update, Diagnostics ทุกปุ่มต้องมี action จริงและข้อความเมื่อทำไม่ได้

English UI เป็นข้อเสนอเริ่มต้นของผู้ออกแบบ พร้อมโครง resource เพื่อเพิ่มภาษาไทย; README และคู่มือใช้งานสองภาษา ไม่ถือว่าผู้ใช้ได้เลือกภาษา UI แล้ว

### 3.1 GUI ที่แก้ไขด้วย Visual Studio Designer ได้ — ข้อกำหนดหลัก

ใช้ Windows Forms Designer ใน Visual Studio เป็นเครื่องมือแก้หน้าจอระหว่างพัฒนา ผู้ใช้เปิด solution แล้วเลือก View Designer เพื่อ drag-and-drop controls, ย้ายตำแหน่ง, ปรับขนาด และแก้ Properties เช่น Text, Font, BackColor, ForeColor, Dock และ Anchor ได้ ข้อนี้หมายถึงการแก้ source ด้วย Designer แล้ว build ใหม่ ไม่ได้เพิ่มระบบลากย้ายปุ่มระหว่างใช้งาน executable

ทุก Form และ UserControl ที่เราเป็นเจ้าของต้องมีไฟล์คู่ `Name.cs`, `Name.Designer.cs` และ `Name.resx` ตามรูปแบบที่ Designer รองรับ ส่วน layout/control declarations/InitializeComponent ให้ Designer ดูแล ส่วน event handler และ logic อยู่ใน code-behind หรือ service/presenter ไม่เขียน Git, network, login, update หรืออ่าน runtime-only files ในเส้นทางสร้าง control ที่ Designer ต้องเรียก

controls และ containers ของหน้าจอหลักต้องมองเห็นและเลือกได้ใน Designer รวม toolbar, sidebar, tabs, diff host และ commit area ใช้ TableLayoutPanel, FlowLayoutPanel, SplitContainer, Dock/Anchor เท่าที่เหมาะสม ผู้ใช้ยังเปลี่ยนตำแหน่ง/สัดส่วนผ่าน container ได้ ไม่วางโครงหน้าจอใหม่ทั้งหมดด้วย `new Control`/`Controls.Add` ใน runtime code และไม่เขียนพิกัดทับ layout ที่ผู้ใช้แก้หลัง InitializeComponent

อนุญาต runtime code สำหรับข้อมูลที่เปลี่ยนตาม repo เช่น rows, commits, branches และ diff rendering แต่ต้องมี designer-editable host และ design-time preview ที่ไม่ต้องมี Git/Gitea login ถ้าต้องใช้ custom control ต้องใส่ Toolbox ได้ มี parameterless constructor ที่ปลอดภัยตอน design time และเปิด appearance properties ที่จำเป็น ห้ามเลือก library ที่ทำให้ Form หลักเปิด Designer ไม่ได้

โค้ด `.Designer.cs` เป็นโค้ดที่ Designer สร้างโดยธรรมชาติของ WinForms จึงยังมี C# ในไฟล์นี้ แต่ไม่ใช่การบังคับให้ผู้ใช้แก้ layout ด้วยมือทุกครั้ง การตรวจรับต้องพิสูจน์การเปิด/แก้/บันทึกด้วย Designer จริง ไม่ใช่เพียงมีชื่อไฟล์ตรงตามรูปแบบ

### 3.2 เปลี่ยนสีได้โดยไม่ถูกระบบธีมเขียนทับ

แยก palette ของ Light/Dark ออกจาก business logic และไม่กระจายค่า RGB ไปตาม event handlers มีไฟล์ theme ที่อ่านง่ายและแก้ได้ เช่น `Themes/Light.json` และ `Themes/Dark.json` ซึ่งระบุ semantic roles เช่น Primary, Background, Surface และ Text ไฟล์ที่แจกไม่มี credential และอ่านได้โดยไม่ต้องเชื่อม server

controls ทั่วไปที่รองรับการลงธีม ให้ตั้งผ่าน designer-visible metadata เช่น ThemeRole และ UseThemeColors โดยใช้ designer-compatible extender component หรือ equivalent ที่แก้ใน Properties ได้: UseThemeColors=true ใช้ palette ปัจจุบัน; false รักษา BackColor/ForeColor ที่ผู้ใช้ตั้งใน Designer ไม่ถูก ThemeManager ทับเมื่อเปิดหรือเปลี่ยนธีม UseThemeColors มีผลกับสี ไม่ปิด layout/text/font properties ที่แก้ใน Designer รายละเอียดการรองรับ selection/state ของ complex controls ต้องระบุในคู่มือ

Designer ใช้ default preview palette ได้แม้ไม่มีไฟล์ theme ขณะออกแบบ ไม่เรียก API/credential store ใน design time ผู้ใช้ปรับสีทั้งโปรแกรมผ่าน palette หรือเลือกแก้สีเฉพาะ control ผ่าน Properties ได้ พร้อมคำอธิบายความต่างของสองทางนี้

ส่งคู่มือ GUI customization พร้อมตัวอย่างย้ายปุ่ม เปลี่ยนขนาด sidebar เปลี่ยนข้อความ เปลี่ยน font เปลี่ยนสีราย control และปรับ palette สามธีม ต้องระบุ Visual Studio รุ่น/workload/targeting pack ที่ใช้ทดสอบจริงและขั้นตอน View Designer → Save → Build → Run

## 4. ขอบเขตเทียบ GitHub Desktop

ตารางนี้เป็นรายการตรวจรับที่เสนอ ไม่ใช่คำกล่าวว่าโปรแกรมทำได้แล้ว ระหว่างพัฒนาต้องทำ parity inventory เทียบ GitHub Desktop รุ่นที่ปักหมุด พร้อมสถานะ Implemented/Tested/Service-dependent/Open gap แยกกัน ห้ามประกาศครบทุกประการจากรายการนี้เพียงอย่างเดียว

| กลุ่ม | งานที่ต้องรองรับในขอบเขต v1.0.0 ที่เสนอ | วิธีตรวจรับหลัก |
|---|---|---|
| Repository | Create local, add existing, clone URL/list จาก Gitea, publish, remove from list, missing-path recovery | repo ใหม่/เดิม/private, empty repo, path มีช่องว่างและภาษาไทย |
| Changes | Watch/refresh, file selection, stage/unstage, partial hunk/line commit, ignore, discard/recover | index เดิมไม่ถูกกวาดเข้า commit, CRLF/UTF-8/rename/delete/untracked |
| Diff | Unified/Split, whitespace toggle, context expansion, text/image/binary state | large diff จำกัดขนาดโดยยังเปิดภายนอกได้, binary ไม่แสดงเป็นข้อความเสีย |
| Commit | Summary/body, author identity, co-author, amend, undo latest unpublished commit | commit มีเฉพาะสิ่งที่เลือก; shared history ต้องมี preview/confirmation |
| History | Search/pagination, commit details, multi-commit comparison, file history, checkout previous commit | แสดง SHA/author/date และสถานะ detached HEAD |
| Synchronize | Fetch, pull, push, publish branch, ahead/behind, remote configuration | auth denied, timeout, offline, non-fast-forward, remote เปลี่ยนระหว่างทำงาน |
| Branches | Create/switch/rename/delete, compare, merge, rebase | dirty worktree/stash choice, protected branch, conflict, continue/abort |
| Advanced history | Revert, cherry-pick, squash, reorder, reset | preview commit range, local recovery ref; ไม่มี automatic force push |
| Stash | Save/view/apply/pop/drop, carry changes across branch | staged/unstaged/untracked state, apply conflict และไม่ลบ stash เมื่อไม่สำเร็จ |
| Tags | Create/view/push/delete ตามสิทธิ์, tag ที่ผูก release | local/remote ต่างกันและ protected tag |
| Collaboration | List/preview/create/check out Gitea PR, status/checks และเปิด review บน Gitea | fork PR, permission denied, server ปิด feature; ระบุชัดเมื่อเปิด browser |
| Integrations | Open folder/editor/shell/server, repository/Git settings, keyboard shortcuts | path/arguments ไม่กลายเป็น shell injection |
| Git extensions | LFS tracked files, pointer/missing object feedback, submodule status/update | server ไม่มี LFS, fetch ล้มเหลว, nested repo; ห้ามแก้ config ผู้ใช้เงียบ ๆ |
| Account/UI | Gitea account/session, connection feedback, theme, diff preferences, help, startup updates | settings คงอยู่, logout, session expiry, disconnected startup |

บริการที่ผูกกับ GitHub เช่น GitHub account, GitHub-hosted checks หรือ Copilot ใช้ Gitea credential แทนตรง ๆ ไม่ได้ ข้อเสนอคือให้เทียบ workflow ด้วย Gitea PR/checks และลงทุกช่องว่างใน parity inventory หากต้องการ GitHub/Copilot ด้วยต้องเป็น provider เพิ่มพร้อมบัญชี/สิทธิ์ที่เกี่ยวข้อง ห้ามติดป้ายว่าเทียบเท่าบริการเหล่านี้แล้วหรือเพิ่มค่าใช้จ่าย/API เงียบ ๆ ขอบเขตบริการนี้ต้องได้รับการยืนยันพร้อมแบบ

## 5. ฟีเจอร์ DQT เพิ่มเติม

- Engineering project wizard: profile สำหรับ CANoe/vTESTstudio, C#, Python; preview .gitignore/.gitattributes และ LFS ก่อนใช้ ไม่ ignore ไฟล์จากนามสกุลกว้าง ๆ จนซ่อน source/config ที่จำเป็น
- Engineering baseline: project/version, target CANoe/vTESTstudio version, test setup note และ changelog; จัดเก็บ metadata แบบอ่านได้และติดตามด้วย Git เมื่อผู้ใช้เลือกใช้
- Release center: เลือก tag, release notes, draft/publish และแนบ package บน Gitea ตามสิทธิ์; SHA-256 และ file list ช่วยตรวจ package ไม่ถือว่า hash อย่างเดียวพิสูจน์ผู้เผยแพร่
- Team guidance: แสดง current branch/remote ชัด, เตือน push ไป main ตาม policy และใช้ server protection เป็นตัวตัดสินจริง; preview งานค้างก่อน switch/pull/update
- Preflight: conflict, divergence, disk space, oversized files, suspicious secret filenames; ตรวจในเครื่องและไม่ upload ไฟล์ที่ผู้ใช้ยังไม่เลือก
- Diagnostics: export รายงานแบบลบ credential/header/query secret พร้อม app/Git/server version, failed operation และ exit code; ไม่มี password/token ใน log
- Offline work: diff/commit/history/branch ใน repo ที่มีอยู่ทำงานต่อได้โดยไม่บังคับ login; งานที่ต้องใช้ server แสดง retry ได้ ไม่แสดงว่าถูก push แล้ว

## 6. Gitea login และข้อมูลบัญชี

Login ขอ Server URL, Username, Password และ OTP เฉพาะเมื่อ server ต้องการ ใช้บัญชี Gitea เดิม ไม่มี user database อีกชุด Server URL ตั้งค่าได้ รองรับ base path ตัวอย่างใน LAN เดิมคือ `http://10.216.159.44:8008/`; ไม่ฝังค่านี้เป็น server สำหรับทุกคน

ตรวจ version/capabilities และ authenticated user ผ่าน API จริง รองรับ Basic authentication ตาม policy ของ server และ token สำหรับ session; ถ้าต้องออก device token ให้ทำใน login flow โดยบอกการใช้งานและขอ scopes เท่าที่จำเป็น เช่น read:user/read:organization/write:repository/write:issue ตาม feature ไม่มี admin scope

Remember sign-in เป็นตัวเลือกปิดโดยค่าเริ่มต้น หากเลือก เก็บ token ด้วย Windows DPAPI CurrentUser; ไม่บันทึก password หรือ OTP ใน settings ไม่มี credential ใน URL, process command line, environment dump, Git config หรือ log Git network operations ใช้ credential helper แบบจำกัด server/path และส่งผ่าน protocol/stdin หรือ IPC ที่ควบคุมสิทธิ์ ไม่ใช้ credential helper แบบ plaintext

Logout ล้าง session และ token ที่เก็บในเครื่อง แยกคำสั่ง revoke device token ของโปรแกรม; ถ้า offline การล้างในเครื่องทำได้ แต่แสดงว่า revocation บน server ยังไม่ยืนยัน ห้าม revoke token ของโปรแกรมอื่น

ไม่ส่ง credential ไป redirect ต่าง origin และไม่ปิด TLS certificate validation สำหรับ server HTTP ใน LAN ให้แสดงว่า connection ไม่เข้ารหัสก่อนการส่ง credential ครั้งแรก แล้วจำการเลือกเฉพาะ host นั้น ไม่ส่งข้อมูลออกนอก Gitea ที่ผู้ใช้ตั้งค่า

SSO-only server อาจไม่รับ username/password ผ่าน API: แสดงเหตุผลและมี token/browser-auth ตาม capability ไม่ใช้การ scrape login form เป็นทางหลัก การรองรับจริงยืนยันกับ server รุ่นที่ทีมใช้อยู่

## 7. ตรวจอัปเดตและติดตั้ง

เมื่อเปิด app ให้แสดง UI ก่อน แล้วตรวจ feed แบบ background พร้อม timeout 5 วินาที ไม่บล็อก login/offline work Feed แยกจาก source-development remote: ค่าใช้งานภายในชี้ Gitea/LAN ที่ตั้งค่า; ไม่พึ่ง private GitHub release หรือ embedded GitHub token บนเครื่องทีม

Dialog แสดง installed/latest version, release notes, ขนาด download และสามทางเลือก: Update now, Remind me later, Skip this version Remind later เสนอ 1 ชั่วโมง/พรุ่งนี้/7 วัน และจำต่อ user; การตรวจอัตโนมัติเคารพเวลา snooze แม้เปิดโปรแกรมใหม่ ส่วน Check now เรียกดูได้เอง ไม่ downgrade และไม่เสนอ prerelease ให้ stable channel โดยอัตโนมัติ

Downloaded ไม่เท่ากับ Installed: download ไป temp, ตรวจ signed manifest และ SHA-256 ของ package ด้วย public key ที่ pin ใน app; manifest ระบุ version, channel, architecture, minimum runtime, size/hash และรายการไฟล์ ใช้ RSA-SHA256 ที่เข้ากันได้กับ target runtime; private signing key อยู่นอก repo และนอกแจกโปรแกรม

compiled updater.exe ต้องได้รับการตรวจความถูกต้องก่อน launch ใช้ allowlist paths, กัน Zip Slip, รอ operation Git จบและ app ออกก่อน replace เก็บ backup ของ version เดิมและ rollback หากเปลี่ยนไฟล์/health check ไม่สำเร็จ ไม่แก้ working repositories หรือ credential ระหว่าง update

ไม่ต้องใช้ admin สำหรับ per-user writable install หากโฟลเดอร์เขียนไม่ได้ ให้แจ้งเลือกโฟลเดอร์ที่เขียนได้หรือวิธี manual package ไม่ขอ elevation อัตโนมัติ การเผยแพร่ต้องมี signing key และ feed จริงที่ทีมกำหนด หากยังไม่มีให้แสดง Update not configured และใช้ manual package ไม่แสดงว่าอัปเดตได้แล้ว

## 8. โครงสร้างและความถูกต้องของ Git

แยก WinForms UI, application use cases, Git process adapter, Gitea HTTP client, settings/credential store และ updater เป็นส่วนที่ทดสอบได้ มี service interfaces สำหรับ fake server และ synthetic repositories

Git runner ใช้ trusted absolute git.exe, working directory ที่ตรวจแล้ว, Windows argument quoting สำหรับ net45, `--` ก่อน filename และ NUL-delimited machine output เมื่อเหมาะสม อ่าน stdout/stderr พร้อมกันแบบ asynchronous, cancellation/timeout, จำกัดงานเขียนหนึ่งงานต่อ repo ไม่รันผ่าน cmd.exe เพื่อประกอบคำสั่ง

รักษา staged state เดิม ใช้ index/patch strategy ที่ทดสอบกรณี partial commit ไม่ stage ทั้ง repo เพื่อความสะดวก จัดการ empty repo, detached HEAD, worktree, rename, non-UTF8 filename, symlink, submodule และ binary แบบชัดเจน

Repo content เป็นข้อมูลที่ไม่เชื่อถือ Git operations อาจเรียก hooks/filters/submodule URLs: ไม่รัน hooks/filters ใหม่ที่โปรแกรมติดตั้งให้โดยไม่มีการเลือกของผู้ใช้ และแสดงเมื่อ operation ที่ร้องขออาจเรียก tool ภายนอก การจัดการ trust ต้องไม่เปลี่ยน global safe.directory เป็น wildcard

การ discard/reset/history rewrite ต้องแสดงรายการผลกระทบและมี recovery เมื่อทำได้ ใช้ reflog/local backup refs สำหรับประวัติที่ยังอยู่ใน Git; untracked discard ต้องเก็บใน local recovery area ก่อน ไม่อ้างว่า reflog กู้ untracked file ได้

## 9. ลำดับส่งมอบและเกณฑ์ v1.0.0

1. Build/dependency/target-machine check, theme และ shell ที่รันได้, Gitea connection/login จริง, Git runner และ synthetic integration tests
2. Daily workflow: repo/changes/diff/commit/fetch/pull/push/history/branches/stash/conflict ด้วย permissions/error handling
3. Advanced history/partial commit/image diff/LFS/submodule/PR และรายการ parity ที่ยังขาด
4. DQT wizard/baseline/releases, signed updater และ deployment package; ทดสอบ end-to-end บน LAN/IT target

ระหว่างทางใช้ `1.0.0-dev.N` พร้อมตาราง Implemented/Tested/Open gap ไม่ใช้คำว่า v1.0.0 complete กับ mock data หรือ shell ที่ปุ่มยังไม่ทำงาน

เกณฑ์ตรวจรับ:

- โปรแกรมเปิดจาก package บนเครื่องทดสอบโดยไม่ต้อง first install/dependency download และไม่ใช้ .bat launcher
- Clone → edit → partial commit → branch → push → conflict → resolve/abort → PR → tag/release ผ่านการทดสอบจริง; งานล้มเหลวไม่สูญเสียสิ่งที่ไม่ได้เลือก
- ระบบ login ทดสอบ success/401/403/OTP/expiry/offline และ server permissions ไม่ใช่เพียงทดสอบหน้า login
- ทั้งสามธีมผ่าน DPI/keyboard/readability check และ settings จำค่าข้ามการเปิด
- Designer round-trip: เปิดทุก Form/UserControl ที่เราเป็นเจ้าของใน Visual Studio โดยไม่มีบัญชี Gitea/การเชื่อม LAN และไม่มี design-time exception; ย้ายปุ่ม ปรับขนาด เปลี่ยน Text/Font/สี และ Dock/Anchor ผ่าน Properties แล้ว Save/ปิด/เปิด Designer ใหม่ได้ Build และ Run แล้วยังได้ layout ที่แก้ไว้
- Theme customization: เปลี่ยน palette แล้วตรวจ Light/Dark/System; control ที่ UseThemeColors=false ต้องคงสีที่ตั้งใน Designer หลังเปิดโปรแกรมและสลับธีม มี appearance properties และข้อจำกัดของ complex controls ในคู่มือ ไม่อ้างว่า native controls ทุกชนิดรองรับทุก property เท่ากัน
- Update now, snooze/restart, skip, bad signature/hash, cancelled download, unwritable install, interrupted replacement และ rollback ผ่าน fixture test ก่อน feed จริง
- Git integration tests ใช้ temporary repos และ bare remotes รวม staged content ที่มีอยู่ก่อน, CRLF, Unicode/space, conflict, history rewrite recovery และ failures
- UX ไม่ค้างระหว่าง Git/network; render diff/log แบบมีขนาดจำกัดและแจ้งเมื่อถูกตัด; ไม่กล่าวว่า scalable โดยไม่มีผลวัด
- ไม่มี credential ใน source/package/log/command line; เอกสาร third-party license สำหรับ Git/LFS พร้อม version/hash และที่มา
- ข้อมูลจาก LAN และเครื่อง IT ที่ไม่ได้เข้าถึงต้องระบุ Not yet verified จนมีผลทดสอบจริง ห้ามปิดช่องว่างด้วยผล mock
- Full parity claim ต้องผ่าน inventory ของ desktop รุ่นที่เลือกและได้รับการยืนยันเรื่อง service-dependent gaps ก่อนออก release

สิ่งส่งมอบ: source ที่ build ได้, solution/project, automated checks, portable release folder/ZIP พร้อม dependencies, updater, README TH/EN, changelog, user guide, diagnostics guide, parity/validation report และวิธีตั้ง update feed ไม่มีการ push หรือ publish release ในขั้นตรวจแบบนี้

สิ่งส่งมอบด้าน GUI เพิ่มเติม: designer-compatible Forms/UserControls พร้อม .Designer.cs/.resx, theme palette files, design-time preview และคู่มือ GUI customization พร้อมผล Designer round-trip ของ Visual Studio รุ่นที่ใช้ตรวจจริง

## 10. สิ่งที่รอยืนยันจากเจ้าของงาน

ขอการตัดสินใจรวมครั้งเดียวต่อแบบนี้: ใช้แนวทาง WinForms/Framework ตามเดิม, palette และ workflow ตามตาราง, เตรียม Windows 10/11 x64 เป็น release test target และใช้ Gitea equivalents สำหรับฟีเจอร์ที่ผูกกับบริการ GitHub การรองรับ OS เก่าหรือ GitHub/Copilot เพิ่มเป็นขอบเขตที่ต้องระบุให้ตรงก่อนเขียน implementation plan

Builder มีอิสระเลือกโครง class, diff rendering library ที่ license/target-compatible, unit-test framework, cache strategy, ชื่อเมนู และ package tooling ภายในข้อกำหนดนี้ Gitea version/OTP policy, app-writable install path และ signing/feed configuration เก็บผ่าน Settings/deployment guide แล้วตรวจจริงบนเครื่องทีม ไม่ขอ password/token ในแชต

หลังแบบได้รับอนุมัติ จึงเขียน implementation plan และเริ่ม code การอนุมัติแบบไม่ใช่การอนุมัติ push หรือ publish release

## แหล่งข้อมูล

- GitHub Desktop: https://docs.github.com/en/desktop
- Commit operations: https://docs.github.com/en/desktop/managing-commits
- Partial commits/diff: https://docs.github.com/en/desktop/making-changes-in-a-branch/committing-and-reviewing-changes-to-your-project-in-github-desktop
- Gitea API authentication/scopes/OTP: https://docs.gitea.com/1.26/development/api-usage/
- Git for Windows requirements: https://gitforwindows.org/requirements.html
- .NET Framework support: https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-framework
- Windows Forms Designer: https://learn.microsoft.com/en-us/visualstudio/designers/windows-forms-designer-overview

เอกสารออนไลน์เป็นข้อมูลประกอบ ไม่ยืนยันรุ่นซอฟต์แวร์บน server ของทีม ต้องเทียบ swagger/capabilities ของ server จริงก่อนลงรายละเอียด endpoints
