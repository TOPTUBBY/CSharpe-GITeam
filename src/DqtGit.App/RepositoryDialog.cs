using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using DqtGit.Core;
namespace DqtGit.App {
 public partial class RepositoryDialog:Form,IThemedView {
  public ThemeProvider Theme {get{return themeProvider;}}
  public Func<Task<GiteaRepository[]>> LoadRepositories {get;set;}
  public int Mode {get{return modeBox.SelectedIndex;}set{modeBox.SelectedIndex=value;}}
  public string TargetPath {get{return pathBox.Text.Trim();}set{pathBox.Text=value;}}
  public string RemoteUrl {get{return urlBox.Text.Trim();}}
  public string Profile {get{return profileCheck.Checked&&Mode==1?Convert.ToString(profileBox.SelectedItem):null;}}
  public RepositoryDialog(){InitializeComponent();modeBox.SelectedIndex=0;profileBox.SelectedIndex=0;}
  void Browse_Click(object sender,EventArgs e){using(var folder=new FolderBrowserDialog{Description="Select the local repository folder",ShowNewFolderButton=true})if(folder.ShowDialog(this)==DialogResult.OK)pathBox.Text=folder.SelectedPath;}
  async void Load_Click(object sender,EventArgs e){
   try{if(LoadRepositories==null)throw new InvalidOperationException("Sign in to Gitea first.");loadButton.Enabled=false;remoteList.DataSource=await LoadRepositories();modeBox.SelectedIndex=3;}
   catch(Exception ex){MessageBox.Show(this,ex.Message,"Gitea",MessageBoxButtons.OK,MessageBoxIcon.Warning);}finally{loadButton.Enabled=true;}
  }
  void Remote_Changed(object sender,EventArgs e){var repo=remoteList.SelectedItem as GiteaRepository;if(repo!=null)urlBox.Text=repo.clone_url;}
  void Ok_Click(object sender,EventArgs e){
   try{if(string.IsNullOrWhiteSpace(TargetPath))throw new InvalidOperationException("Choose a local folder.");Path.GetFullPath(TargetPath);if(Mode>=2)GitRepository.ValidateRemote(RemoteUrl);DialogResult=DialogResult.OK;Close();}
   catch(Exception ex){MessageBox.Show(this,ex.Message,"Repository",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
  }
 }
}
