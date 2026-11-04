# ปรับ GUI ด้วย Visual Studio Designer

หน้าจอของโปรแกรมอยู่ใน WinForms Designer: เปิด `.sln` → เลือก configuration ที่เหมาะสม → เปิด `src/DqtGit.App` → คลิกขวา Form → **View Designer**

## เลือก configuration

| Configuration | Target | เครื่องมือพัฒนา |
|---|---|---|
| Debug / Release | .NET Framework 4.5 | Visual Studio 2019 หรือต่ำกว่า พร้อม 4.5 targeting pack |
| Designer48 | .NET Framework 4.8 | สำหรับใช้กับ Visual Studio รุ่นใหม่ พร้อม .NET desktop development และ 4.8 targeting pack |

Microsoft ระบุว่า Visual Studio 2022+ ไม่รองรับ target .NET Framework 4.0–4.5.1 ดู [เอกสาร Microsoft](https://learn.microsoft.com/en-us/dotnet/framework/install/versions-and-dependencies)

ทั้ง Release/net45 และ Designer48/net48 build และทดสอบการสร้าง Forms ได้ในเครื่องพัฒนาอัตโนมัติ แต่ **ยังไม่ได้ยืนยันการ save/reopen source ด้วย Visual Studio Designer จริง** เพราะไม่มี IDE ติดตั้งในเครื่องนี้ หาก IDE ขอ reload project หลังเปลี่ยน configuration ให้ reload ก่อน View Designer

## ไฟล์ที่คุณจะแก้

| ไฟล์ | หน้าที่ |
|---|---|
| `MainForm.cs` | Event handlers และการเรียก service |
| `MainForm.Designer.cs` | Controls/layout ที่ Designer จัดการให้ |
| `MainForm.resx` | Resources ของหน้า |
| `ThemeProvider.cs` | ลงสีตาม theme โดยไม่เปลี่ยนตำแหน่ง/ขนาด/font |
| `Themes/Light.json`, `Themes/Dark.json` | สีส่วนกลางของโปรแกรม |

Forms อื่นใช้รูปแบบไฟล์สามตัวเดียวกัน: LoginForm, SettingsForm, RepositoryDialog, ActionDialog, UpdateForm, PatchForm และ InputDialog

## ลองแก้และ debug

1. เปิด MainForm ใน Designer แล้วคลิกปุ่ม Fetch หรือ Commit
2. ใน Properties เปลี่ยน `Text`, `Font`, `Size`, `Margin` หรือ `Padding`
3. ย้าย control ภายใน container ของมัน หาก Dock เป็น Fill จะขยายตาม container: เปลี่ยน Dock/Anchor หรือแก้แถว/คอลัมน์ของ TableLayoutPanel ตาม layout ที่ต้องการ
4. Sidebar ใช้ SplitContainer: เปลี่ยน SplitterDistance หรือ Panel1MinSize เพื่อเปลี่ยนสัดส่วน พื้นที่ Changes/History มี SplitContainer ของตัวเอง
5. บันทึก ปิด Designer แล้วเปิดอีกครั้ง ก่อน Build และ Run
6. ตรวจทั้ง Light/Dark/System และ DPI ของเครื่องคุณ

ไม่ต้องแก้พิกัดใน event handler หรือสร้างปุ่มใน runtime เอง ตัวโค้ด C# ใน `.Designer.cs` เป็นสิ่งที่ Designer สร้างตามปกติ

## เปลี่ยนสี

สำหรับสีเฉพาะ control ให้ตั้ง **UseThemeColors = False** ในหมวด GITeam Theme แล้วแก้ BackColor/ForeColor ผ่าน Properties ระบบ theme จะเก็บสีนี้ไว้เมื่อเปิด app และสลับธีม

สำหรับสีที่ตาม Light/Dark ให้ตั้ง UseThemeColors=True แล้วเลือก ThemeRole: Surface, Canvas, Primary, Muted หรือ Success จากนั้นเปลี่ยนค่าในไฟล์ palette เพื่อแก้พร้อมกันทั้งโปรแกรม

ToolStrip menu items ใช้สีจากแถบแม่; RichTextBox diff มีสีเน้นบรรทัดเพิ่ม/ลบแยกตามหน้าที่ ส่วน selection/scrollbar ของ native Windows controls ยังขึ้นกับ Windows renderer ไม่ควรสรุปว่า BackColor เปลี่ยนได้ทุกส่วนของ control

## เมื่อคุณส่งงานกลับมา

Commit ไฟล์ `.cs`, `.Designer.cs`, `.resx` และ palette ที่เปลี่ยนผ่าน branch สำหรับ debug ของคุณได้ตามปกติ ไม่ส่ง `bin/`, `obj/`, `.vs/`, credentials หรือ settings ส่วนบุคคล การเปลี่ยนแค่ GUI ควรเก็บเป็น commit แยกเพื่อดู diff และรวมงานง่าย

หาก Designer เปิดไม่ได้ ให้บันทึก error เต็ม พร้อม Visual Studio version, configuration, targeting pack และ Form ที่เกิดปัญหา ไม่ต้องใส่ password/token
