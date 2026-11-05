# GITeam - Gitea Manager — คู่มือทดลอง dev.1

1. แตก ZIP ทั้งโฟลเดอร์และเปิด `DqtGit.App.exe` เก็บ DLL, helpers, Themes และ tools ไว้ด้วยกัน
2. File → Settings เลือก System / Light / Dark และตั้ง Gitea server URL ของทีม
3. Sign in to Gitea ด้วยบัญชีเดิม กรณี OTP ใส่รหัสปัจจุบัน ช่อง Remember sign-in ไม่เลือกโดยค่าเริ่มต้น; เมื่อเลือกกับ password โปรแกรมจะขอ device token ตามสิทธิ์ที่จำเป็นแล้วเก็บ token แบบ DPAPI แทน password
4. Add เปิด repository ที่มีอยู่, New สร้าง local repository, Clone ใช้ URL หรือโหลด repo จาก Gitea
   หากย้ายโฟลเดอร์ repository แล้ว รายการจะแสดง (missing) ให้เลือกรายการแล้วกด Locate... เพื่อชี้ไปยังโฟลเดอร์ใหม่ เมื่อเลือกโฟลเดอร์ที่เป็น Git repository ได้สำเร็จ ระบบจึงแทน path เดิม กด Remove เพื่อลบเฉพาะรายการที่จำไว้โดยไม่ลบไฟล์บนดิสก์; trust ของ path เดิมจะถูกล้าง
5. ก่อน commit ครั้งแรก ใช้ Git actions → Set Git identity: Target=name, Second value=email ค่านี้เป็น local repository config
6. Changes แสดงไฟล์ที่เปลี่ยน เลือก checkbox ที่ต้องการ ใส่ summary แล้ว Commit selected files ไฟล์ที่ไม่ได้เลือกและมี staged content อยู่ก่อนยังคงเดิม
   หลัง Commit สำเร็จ แถบล่างแสดง SHA และ summary ให้กด **View commit** เพื่อดู description รายชื่อไฟล์ และ diff ใน History เมื่อ Push สำเร็จจะแสดงผลลัพธ์และปุ่ม **View details**; กด **What next?** บน toolbar เพื่อดูขั้นตอนที่ควรทำต่อ
   Discard... ใช้กับไฟล์ที่ติ๊ก checkbox ทั้งหมด หากไม่มีไฟล์ที่ติ๊กจะใช้ไฟล์ที่ไฮไลต์เพียงไฟล์เดียว โปรดอ่านจำนวนไฟล์ในหน้าต่างยืนยัน โปรแกรมเก็บสำเนาที่แก้ไขและ staged snapshot ในโฟลเดอร์ recovery ก่อนคืนค่า หากไฟล์กลับมาเปลี่ยนอีกหลัง discard ให้ปิด CANoe หรือโปรแกรมอื่นที่กำลังสร้างไฟล์แล้วลอง Refresh
7. Partial commit ใช้กับไฟล์ข้อความที่มี commit เดิมแล้ว เลือก hunks ที่ต้องการ หากไฟล์นั้นมี staged snapshot อยู่ โปรแกรมจะขอให้ unstage ก่อนเพื่อเก็บข้อมูลเดิมให้ชัดเจน
8. Fetch อ่าน remote, Pull ใช้ fast-forward only, Push ส่ง branch ปัจจุบัน ไม่มี automatic force push การ push main/master ต้องยืนยันและยังอยู่ภายใต้ server protection
9. หาก merge/rebase/cherry-pick conflict ให้แก้ไฟล์ด้วย editor แล้ว Stage ไฟล์ที่แก้ จากนั้นใช้ Git actions → Continue operation หรือ Abort operation ที่ตรงกัน อย่าใช้ selected/partial commit เพื่อจบ operation พิเศษ
10. History ค้นหา author/summary/SHA ได้ เลือกสอง commits ด้วย Ctrl แล้ว Compare; Git actions มี branch/stash/tag/history commands
11. Pull requests/Releases ใช้ owner/repository ในช่องด้านบนของแท็บ Pull requests แล้วโหลดจาก Gitea ปุ่ม Open review/Open release เปิดเว็บของ server สำหรับงาน review/publish/attachments ที่ยังไม่ได้ทำเป็น native UI
12. Repository → Save diagnostic report เก็บผลสำหรับ debug โดยลบ credential ที่โปรแกรมรู้จักออกแล้ว

หาก repo มี hooks หรือกำหนด external filters/merge drivers/transport commands ใน config โปรแกรมจะปิดส่วนขยายเหล่านี้หรือขอให้ตรวจและเลือก Git actions → Trust repository extensions ก่อน การตรวจสถานะจะไม่เรียก fsmonitor ที่ repo กำหนดเอง เลือก Disable repository extensions เพื่อยกเลิก trust ได้

## Settings และ offline

Local diff/commit/history/branch ไม่ต้อง sign in หรือมี internet ส่วน Gitea/sync ต้องเข้าถึง LAN server ได้ การ host source บน GitHub แยกจาก server ที่โปรแกรมเชื่อมต่อ

ข้อมูลส่วนบุคคลอยู่ที่ `%LOCALAPPDATA%\DQT\GitManager` โดย default หรือระบุ `--data-dir <absolute-folder>` เมื่อเปิด exe ไม่ใส่ credentials ใน repository, URL หรือ command line

แพ็กเกจแบบเต็มมี Git Portable อยู่แล้ว ช่อง **Git executable** เว้นว่างเพื่อใช้ Git ที่แนบมา หากผู้ดูแลกำหนด **Signed Git update feed** และ public key โปรแกรมจะตรวจเวอร์ชัน Git ตอนเปิด และให้เลือก Update, Remind later หรือ Skip ก่อนติดตั้ง Git ใหม่ในโฟลเดอร์ข้อมูลผู้ใช้ หากระบุ path ของ Git เอง โปรแกรมจะใช้ path นั้นและไม่แจ้งอัปเดต Git ที่จัดการโดยโปรแกรม

Sign out ล้าง session/token ที่บันทึกในเครื่อง หากต้องการ revoke token บน server ให้เข้า Gitea Settings → Applications แล้วลบ token ของ DQT device นั้น (native revoke UI ยังอยู่ในรายการพัฒนาต่อ)

## GUI สำหรับผู้ debug

ดู [GUI-CUSTOMIZATION.md](GUI-CUSTOMIZATION.md) สำหรับ Designer และการเปลี่ยนสีเฉพาะ control โดยไม่ถูก theme ทับ

## ขอบเขต dev.1

เริ่มทดลองกับ repo สำเนาหรือ repo ทดลองก่อน ดูรายการที่ทดสอบและยังไม่ทดสอบใน [VALIDATION.md](VALIDATION.md) และฟีเจอร์ที่ยังไม่ครบใน [PARITY.md](PARITY.md) รุ่นนี้ยังไม่ใช่ final v1.0.0

# Operation progress

## Cloning from GitHub

The **Gitea** tab loads repositories owned by your signed-in account and repositories visible to your organizations when you open it. Use its search field to filter the loaded list; **Refresh** reloads the list. If you are signed out, sign in from the main window and reopen Clone. If an organization repository does not appear after Refresh, check that your Gitea account can access it or paste its clone URL into the **URL** tab.

In **Clone > URL**, paste the GitHub HTTPS clone URL and choose an existing local parent folder. Public repositories need no GitHub credentials. For a private repository, enter your GitHub username and a personal access token with read access to that repository in the two optional GitHub fields. GitHub account passwords and your Gitea sign-in cannot authenticate this clone. The token is passed to Git through the app's temporary credential broker and is retained only in memory for this app session, so a later app launch will require credentials again for private GitHub Fetch or Push. If clone reports `could not read Username` or `Repository not found`, verify the exact repository URL and your account access, then retry with the token. An unsuccessful clone does not add a repository to your list.

Commit shows how many selected files Git has prepared in its temporary index. The commit is complete only after Git creates the commit and the success banner displays its hash. Push shows Git's current transfer step and object/delta counts when Git reports them; Git does not send a reliable per-file count during Push. The percentage applies to the named transfer step. If Git is waiting for authentication or the server response, the activity bar remains animated and the final success or failure appears in the result banner.

## Resolving a merge conflict

Select a conflicted file in **Changes**, then choose **Resolve...**. **Open in editor** lets you merge manually. **Use Git ours (stage 2)** or **Use Git theirs (stage 3)** replaces only that file's working copy; review the result before choosing **Mark resolved after review** to stage it. During rebase, ours is the upstream side and theirs is the commit being replayed. The app saves the previous working file and available Git conflict stages in its recovery folder before replacing or staging the file. When all files are resolved, choose the matching **Continue merge/rebase/cherry-pick** action in Git actions. To abandon an operation, use its **Abort** action. If one side was deleted, choosing that side may be unavailable; resolve the file manually.
