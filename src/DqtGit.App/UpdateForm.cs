using System;
using System.Windows.Forms;
using DqtGit.Core;
namespace DqtGit.App {
 public partial class UpdateForm:Form,IThemedView {
  public ThemeProvider Theme {get{return themeProvider;}}
  public UpdateForm(){InitializeComponent();Icon=BrandAssets.AppIcon;remindBox.SelectedIndex=0;}
  public int ReminderHours {get{return remindBox.SelectedIndex==0?1:remindBox.SelectedIndex==1?24:168;}}
  public void SetUpdate(UpdateManifest manifest){versionLabel.Text="Installed: "+UpdateService.CurrentVersion+"\r\nAvailable: "+manifest.Version+"  |  "+(manifest.Size/1024/1024)+" MB";updateButton.Enabled=UpdateService.AutomaticInstallationEnabled;notesBox.Text="A package signed by your configured release key is available.\r\n\r\n"+manifest.PackageUrl+"\r\n\r\nAutomatic replacement is disabled in this development preview until interruption recovery is complete. Use the maintainer's manual package. Startup checking, Remind later and Skip are available.";}
  public void SetPortableGitUpdate(string installed,UpdateManifest manifest){versionLabel.Text="Bundled Git: "+installed+"\r\nAvailable: "+manifest.Version+"  |  "+(manifest.Size/1024/1024)+" MB";updateButton.Enabled=true;notesBox.Text="This signed Git package will install under your local DQT data folder. The previous managed Git is restored if validation fails. Your own Git path in Settings is never changed.\r\n\r\n"+manifest.PackageUrl;}
 }
}
