using System;
using System.IO;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using DqtGit.Core;
namespace DqtGit.App {
 public partial class SettingsForm:Form,IThemedView {
  public ThemeProvider Theme {get{return themeProvider;}}
  public AppSettings Value {get;private set;}
  public SettingsForm(){InitializeComponent();Icon=BrandAssets.AppIcon;themeBox.SelectedIndex=0;
   InputHints.Set(serverBox,"e.g., https://gitea.example.com");InputHints.Set(gitBox,@"e.g., C:\PortableGit\bin\git.exe (optional)");
   InputHints.Set(gitFeedBox,"e.g., https://updates.example.com/git-feed.json");InputHints.Set(editorBox,@"e.g., C:\Program Files\VS Code\Code.exe");
   InputHints.Set(feedBox,"e.g., https://updates.example.com/app-feed.json");InputHints.Set(keyBox,"Paste your trusted RSA public key here...");
  }
  public void SetSettings(AppSettings settings){
   Value=new JavaScriptSerializer().Deserialize<AppSettings>(new JavaScriptSerializer().Serialize(settings));
   themeBox.SelectedItem=Value.Theme;serverBox.Text=Value.ServerUrl;gitBox.Text=Value.GitPath;gitFeedBox.Text=Value.GitUpdateFeed;editorBox.Text=Value.EditorPath;feedBox.Text=Value.UpdateFeed;keyBox.Text=Value.UpdatePublicKey;
  }
  void Browse(TextBox target){using(var dialog=new OpenFileDialog{Filter="Executable (*.exe)|*.exe"})if(dialog.ShowDialog(this)==DialogResult.OK)target.Text=dialog.FileName;}
  void GitBrowse_Click(object sender,EventArgs e){Browse(gitBox);}
  void EditorBrowse_Click(object sender,EventArgs e){Browse(editorBox);}
  void Save_Click(object sender,EventArgs e){
   try{
    if(!string.IsNullOrWhiteSpace(serverBox.Text))GiteaClient.ValidateServer(serverBox.Text);
    if(!string.IsNullOrWhiteSpace(gitBox.Text)&&!File.Exists(gitBox.Text))throw new InvalidOperationException("Git executable does not exist.");
    Value=Value??new AppSettings();Value.Theme=Convert.ToString(themeBox.SelectedItem);Value.ServerUrl=serverBox.Text.Trim();Value.GitPath=gitBox.Text.Trim();Value.GitUpdateFeed=gitFeedBox.Text.Trim();Value.EditorPath=editorBox.Text.Trim();Value.UpdateFeed=feedBox.Text.Trim();Value.UpdatePublicKey=keyBox.Text.Trim();
    DialogResult=DialogResult.OK;Close();
   }catch(Exception ex){MessageBox.Show(this,ex.Message,"Settings",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
  }
 }
}
