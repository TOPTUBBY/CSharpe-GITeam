using System;
using System.Drawing;
using System.Windows.Forms;
namespace DqtGit.App {
 internal static class InputHints {
  internal static readonly object Marker=new object();
  internal static void Set(TextBox box,string hint){
   var label=new Label{Text=hint,Tag=Marker,AutoSize=false,Location=new Point(5,box.Multiline?5:3),ForeColor=SystemColors.GrayText,BackColor=Color.Transparent,Cursor=Cursors.IBeam};
   box.Controls.Add(label);
   Action update=()=>{label.Size=new Size(Math.Max(0,box.ClientSize.Width-20),box.Multiline?Math.Min(36,box.ClientSize.Height-8):box.Font.Height+3);label.Visible=box.TextLength==0&&!box.Focused;};
   label.Click+=(sender,e)=>box.Focus();box.TextChanged+=(sender,e)=>update();box.GotFocus+=(sender,e)=>update();box.LostFocus+=(sender,e)=>update();box.Resize+=(sender,e)=>update();update();
   box.AccessibleDescription=hint;
  }
 }
}
