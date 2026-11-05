using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using DqtGit.Core;
namespace DqtGit.App {
 public partial class CloneRepositoryDialog:Form,IThemedView {
  GiteaRepository[] repositories=new GiteaRepository[0];
  public ThemeProvider Theme {get{return themeProvider;}}
  public Func<Task<GiteaRepository[]>> LoadRepositories {get;set;}
  public string RemoteUrl {get{return urlBox.Text.Trim();}}
  public string TargetPath {get{return Path.Combine(pathBox.Text.Trim(),RemoteFolderName(RemoteUrl));}}
  public string GitHubUsername {get{return IsGitHubUrl(RemoteUrl)?githubUserBox.Text.Trim():"";}}
  public string GitHubToken {get{return IsGitHubUrl(RemoteUrl)?githubTokenBox.Text.Trim():"";}}
  public static bool IsGitHubUrl(string url){Uri uri;return Uri.TryCreate(url,UriKind.Absolute,out uri)&&uri.Scheme==Uri.UriSchemeHttps&&string.Equals(uri.Host,"github.com",StringComparison.OrdinalIgnoreCase);}
  public CloneRepositoryDialog(){InitializeComponent();Icon=BrandAssets.AppIcon;
   InputHints.Set(urlBox,"e.g., https://github.com/team/project.git");
   InputHints.Set(githubUserBox,"e.g., TOPTUBBY");
   InputHints.Set(githubTokenBox,"e.g., github_pat_... (paste your token)");
   InputHints.Set(filterBox,"Search your Gitea repositories...");
   InputHints.Set(pathBox,@"e.g., D:\Projects (parent folder)");
   UpdateGitHubFields();UrlTab_Resize(this,EventArgs.Empty);
  }
  void UrlTab_Resize(object sender,EventArgs e){
   int width=Math.Max(120,urlTab.ClientSize.Width-32);
   foreach(Control control in new Control[]{urlLabel,urlBox,githubLabel,githubUserLabel,githubUserBox,githubTokenLabel,githubTokenBox,githubHint})control.Width=width;
  }
  void UpdateGitHubFields(){
   bool visible=IsGitHubUrl(RemoteUrl);
   githubLabel.Visible=visible;githubUserLabel.Visible=visible;githubUserBox.Visible=visible;githubTokenLabel.Visible=visible;githubTokenBox.Visible=visible;githubHint.Visible=visible;
   if(!visible){githubUserBox.Clear();githubTokenBox.Clear();}
  }
  public static string RemoteFolderName(string url){
   GitRepository.ValidateRemote(url);Uri uri;
   string value=Uri.TryCreate(url,UriKind.Absolute,out uri)&&(uri.Scheme=="http"||uri.Scheme=="https")?uri.AbsolutePath:url;
   value=value.TrimEnd('/','\\');string name=value.Substring(Math.Max(value.LastIndexOf('/'),value.LastIndexOf(':'))+1);
   if(name.EndsWith(".git",StringComparison.OrdinalIgnoreCase))name=name.Substring(0,name.Length-4);
   if(name.Length==0||name=="."||name==".."||name.EndsWith(".")||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0||name.IndexOfAny(new[]{'/', '\\', ':'})>=0)throw new ArgumentException("Remote URL has no valid repository name.");
   return name;
  }
  void Browse_Click(object sender,EventArgs e){using(var folder=new FolderBrowserDialog{Description="Choose the parent folder for the clone",ShowNewFolderButton=true})if(folder.ShowDialog(this)==DialogResult.OK)pathBox.Text=folder.SelectedPath;}
  async void Load_Click(object sender,EventArgs e){
   if(LoadRepositories==null){MessageBox.Show(this,"Sign in to Gitea first, or enter a URL.","Clone",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
   try{loadButton.Enabled=false;repositories=await LoadRepositories();Filter_Changed(sender,e);}catch(Exception ex){MessageBox.Show(this,ex.Message,"Gitea",MessageBoxButtons.OK,MessageBoxIcon.Warning);}finally{loadButton.Enabled=true;}
  }
  void Filter_Changed(object sender,EventArgs e){string filter=filterBox.Text.Trim();remoteList.BeginUpdate();try{remoteList.Items.Clear();foreach(var r in repositories.Where(x=>(x.full_name??"").IndexOf(filter,StringComparison.OrdinalIgnoreCase)>=0))remoteList.Items.Add(r);}finally{remoteList.EndUpdate();}}
  void Remote_Changed(object sender,EventArgs e){var selected=remoteList.SelectedItem as GiteaRepository;if(selected!=null)urlBox.Text=selected.clone_url;}
  void Url_Changed(object sender,EventArgs e){UpdateGitHubFields();try{targetLabel.Text="Will create: "+TargetPath;}catch{targetLabel.Text="Enter a remote URL and local parent folder.";}}
  void Ok_Click(object sender,EventArgs e){try{string path=TargetPath;if(!Directory.Exists(pathBox.Text.Trim()))throw new DirectoryNotFoundException("Choose an existing local parent folder.");if(Directory.Exists(path)||File.Exists(path))throw new IOException("Destination already exists: "+path);if(IsGitHubUrl(RemoteUrl)&&((GitHubUsername.Length==0)!=(GitHubToken.Length==0)))throw new InvalidOperationException("Enter both GitHub username and personal access token, or leave both blank for a public repository.");DialogResult=DialogResult.OK;Close();}catch(Exception ex){MessageBox.Show(this,ex.Message,"Clone",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
 }
}
