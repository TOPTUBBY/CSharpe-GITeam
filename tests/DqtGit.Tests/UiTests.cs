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
   Program.Test("desktop layout separates repository controls, preview and operation progress",()=>{using(var form=new MainForm()){
    var picker=form.Controls.Find("repositoryPicker",true)[0] as ComboBox;
    var sidebar=form.Controls.Find("sidebarTabs",true)[0] as TabControl;
    var empty=form.Controls.Find("emptyState",true)[0] as TableLayoutPanel;
    Program.True(picker!=null&&sidebar!=null&&sidebar.TabPages.Count==2&&empty!=null,"Desktop layout is incomplete");
    Program.True(empty.Controls.Find("emptyExplorerButton",true).Length==1&&empty.Controls.Find("emptyGiteaButton",true).Length==1,"Clean repository actions are missing");
    var status=form.Controls.Find("statusStrip",true)[0] as StatusStrip;
    var progress=status.Items["activityProgress"] as ToolStripProgressBar;
    Program.True(progress!=null&&progress.Style==ProgressBarStyle.Marquee&&!progress.Visible,"Activity indicator must begin hidden");
    Program.True(status.Items["operationStatusLabel"]!=null,"Operation progress has no label");
    Program.True(status.Items["receiptLabel"]==null,"Result must not be tucked into the progress strip");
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
    var banner=form.Controls.Find("resultBanner",true)[0] as TableLayoutPanel;
    var message=form.Controls.Find("resultBannerLabel",true)[0] as Label;
    Program.True(banner!=null&&message.Text.Contains("abc1234")&&banner.Controls.Find("resultDetailsButton",true).Length==1,"Successful operation banner is not available");
    Program.True(form.Controls.Find("guideButton",true).Length==1,"Workflow guide is missing");
   }});
   Program.Test("auto refresh waits for quiet and does not redraw unchanged file list",()=>{
    long now=DateTime.UtcNow.Ticks;
    var due=typeof(MainForm).GetMethod("AutoRefreshDue",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
    Program.True(!(bool)due.Invoke(null,new object[]{now,now-TimeSpan.FromSeconds(4).Ticks,now-TimeSpan.FromSeconds(30).Ticks}),"Watcher refresh ran during file writes");
    Program.True(!(bool)due.Invoke(null,new object[]{now,now-TimeSpan.FromSeconds(10).Ticks,now-TimeSpan.FromSeconds(10).Ticks}),"Watcher refresh ran too often");
    Program.True((bool)due.Invoke(null,new object[]{now,now-TimeSpan.FromSeconds(6).Ticks,now-TimeSpan.FromSeconds(16).Ticks}),"Watcher refresh never runs");
    var a=new[]{new DqtGit.Core.ChangedFile{Path="Config/CSV.can",State=" M"}};
    var b=new[]{new DqtGit.Core.ChangedFile{Path="Config/CSV.can",State=" M"}};
    var same=typeof(MainForm).GetMethod("SameChangedFiles",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
    Program.True((bool)same.Invoke(null,new object[]{a,b}),"Identical status redraws file list");
    b[0].State="M ";Program.True(!(bool)same.Invoke(null,new object[]{a,b}),"Status change was ignored");
    var preview=typeof(MainForm).GetMethod("ShouldReloadPreview",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
    Program.True(!(bool)preview.Invoke(null,new object[]{"Configuration/CAPL/CSV.can","Configuration/CAPL/CSV.can",false}),"Background refresh restarts selected diff");
    Program.True((bool)preview.Invoke(null,new object[]{"Configuration/CAPL/CSV.can","Configuration/CAPL/CSV.can",true}),"Manual refresh does not update diff");
   });
   Program.Test("history shows commit metadata, files and colored patch",()=>{using(var form=new MainForm()){
    var sidebar=form.Controls.Find("sidebarHistoryTab",true)[0] as TabPage;
    var detail=form.Controls.Find("historyDetailSplit",true)[0] as SplitContainer;
    Program.True(sidebar.Controls.Find("historyList",true).Length==1&&detail.Panel1.Controls.Find("historyFilesList",true).Length==1,"History navigation or changed-file list is missing");
    var set=typeof(MainForm).GetMethod("SetHistoryContent",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
    set.Invoke(form,new object[]{"commit abc\n@@ -1 +1 @@\n-old\n+new\n"});
    var box=form.Controls.Find("historyBox",true)[0] as RichTextBox;
    box.Select(box.Text.IndexOf("+new",StringComparison.Ordinal),3);
    Program.True(box.SelectionBackColor!=box.BackColor,"History patch has no added-line highlight");
   }});
   Program.Test("secondary controls retain contrast in Delta themes",()=>{using(var form=new Form())using(var button=new Button()){
    form.Controls.Add(button);var theme=new ThemeProvider();
    theme.Apply(form,"Light",null);Program.True(button.BackColor!=form.BackColor&&button.FlatAppearance.BorderSize>0,"Light button blends into surface");
    theme.Apply(form,"Dark",null);Program.True(button.BackColor!=form.BackColor&&button.FlatAppearance.BorderSize>0,"Dark button blends into surface");
   }});
  }
 }
}
