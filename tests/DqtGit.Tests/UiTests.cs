using System;
using System.Drawing;
using System.Windows.Forms;
using DqtGit.App;
namespace DqtGit.Tests {
 internal static class UiTests {
  public static void Run(){
   Program.Test("preview cannot start automatic replacement before crash recovery is accepted",()=>{using(var form=new UpdateForm()){form.SetUpdate(new DqtGit.Core.UpdateManifest{Version="1.1.0",PackageUrl="https://updates.example.invalid/app.zip",Size=1});Program.True(!form.Controls.Find("updateButton",true)[0].Enabled,"Unsafe preview installer remains enabled");}});
   Program.Test("all owned forms construct without server or configuration",()=>{foreach(Type type in new[]{typeof(MainForm),typeof(InputDialog),typeof(LoginForm),typeof(SettingsForm),typeof(RepositoryDialog),typeof(ActionDialog),typeof(UpdateForm),typeof(PatchForm)})using(var form=(Form)Activator.CreateInstance(type)){Program.True(form.Controls.Count>0,"Empty designer surface: "+type.Name);}});
   Program.Test("theme respects designer color override and never moves controls",()=>{using(var form=new Form())using(var themed=new Panel())using(var manual=new Button()){form.Controls.Add(themed);form.Controls.Add(manual);manual.BackColor=Color.Magenta;manual.ForeColor=Color.Yellow;manual.Location=new Point(31,47);manual.Size=new Size(123,41);var provider=new ThemeProvider();provider.SetUseThemeColors(manual,false);provider.Apply(form,"Dark",null);Program.Equal(Color.Magenta,manual.BackColor);Program.Equal(Color.Yellow,manual.ForeColor);Program.Equal(new Point(31,47),manual.Location);Program.Equal(new Size(123,41),manual.Size);Program.True(themed.BackColor.GetBrightness()<0.3,"Dark theme not applied");provider.Apply(form,"Light",null);Program.True(themed.BackColor.GetBrightness()>0.8,"Light theme not applied");Program.Equal(Color.Magenta,manual.BackColor);}});
   Program.Test("main form design-time constructor needs no Git or network",()=>{using(var form=new MainForm()){Program.True(form.Controls.Count>0,"Designer did not create a usable form");}});
   Program.Test("main layout exposes repository search and operation progress",()=>{using(var form=new MainForm()){
    var search=form.Controls.Find("repositorySearch",true)[0] as TextBox;
    var label=form.Controls.Find("repositorySearchLabel",true)[0] as Label;
    Program.True(search!=null&&label!=null&&label.Text.Contains("Search"),"Repository filter has no visible label");
    var status=form.Controls.Find("statusStrip",true)[0] as StatusStrip;
    var progress=status.Items["activityProgress"] as ToolStripProgressBar;
    Program.True(progress!=null&&progress.Style==ProgressBarStyle.Marquee&&!progress.Visible,"Activity indicator must begin hidden");
    Program.True(form.MinimumSize.Width<1024,"Window cannot fit a 1024 pixel wide screen");
    var buttons=form.Controls.Find("diffToolbar",true)[0] as FlowLayoutPanel;
    foreach(Control button in buttons.Controls)Program.True(button.Height>=32,"Diff action is clipped vertically: "+button.Name);
   }});
   Program.Test("split diff marks removed and added lines and keeps a result receipt",()=>{using(var form=new MainForm()){
    var setDiff=typeof(MainForm).GetMethod("SetDiff",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
    setDiff.Invoke(form,new object[]{"diff --git a/a b/a\n@@ -1 +1 @@\n-old line\n+new line\n"});
    var left=form.Controls.Find("oldDiffBox",true)[0] as RichTextBox;
    var right=form.Controls.Find("newDiffBox",true)[0] as RichTextBox;
    left.Select(left.Text.IndexOf("old line",StringComparison.Ordinal),3);right.Select(right.Text.IndexOf("new line",StringComparison.Ordinal),3);
    Program.True(left.SelectionBackColor!=left.BackColor,"Removed line has no split highlight");
    Program.True(right.SelectionBackColor!=right.BackColor,"Added line has no split highlight: "+right.SelectionBackColor+" / "+right.BackColor+" at "+right.SelectionStart+" in "+right.Text);
    Program.True(left.SelectionBackColor!=right.SelectionBackColor,"Split changes have indistinguishable colors");
    var setReceipt=typeof(MainForm).GetMethod("SetReceipt",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
    setReceipt.Invoke(form,new object[]{"Commit","Committed abc1234 - example","Commit details","abc1234"});
    var status=form.Controls.Find("statusStrip",true)[0] as StatusStrip;
    Program.True(status.Items["receiptLabel"].Available&&status.Items["receiptDetailsButton"].Available,"Successful operation receipt is not available");
    Program.True(form.Controls.Find("guideButton",true).Length==1,"Workflow guide is missing");
   }});
  }
 }
}
