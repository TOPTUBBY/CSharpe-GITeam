using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DqtGit.Core;

namespace DqtGit.Wpf {
 // Each Add menu action opens its own focused dialog.
 public sealed class RepositoryActionDialog : Window {
  readonly string gitPath;
  readonly SessionCredential savedGitea,savedGitHub;
  readonly int mode;
  readonly TextBox cloneUrl=new TextBox();
  readonly TextBox cloneParent=new TextBox();
  readonly TextBox cloneName=new TextBox();
  readonly TextBox githubUser=new TextBox();
  readonly PasswordBox githubToken=new PasswordBox();
  readonly StackPanel githubFields=new StackPanel {Visibility=Visibility.Collapsed};
  readonly TextBox createName=new TextBox();
  readonly TextBox createParent=new TextBox();
  readonly TextBox createDescription=new TextBox();
  readonly ComboBox createIgnore=new ComboBox();
  readonly ComboBox createLicense=new ComboBox();
  readonly ComboBox createVisibility=new ComboBox();
  readonly CheckBox createReadme=new CheckBox {Content="Initialize with a README",IsChecked=true};
  readonly TextBox existingPath=new TextBox();
  readonly TextBlock message=new TextBlock {TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center,MaxHeight=50,TextTrimming=TextTrimming.CharacterEllipsis};
  readonly ProgressBar progress=new ProgressBar {Width=90,Height=8,IsIndeterminate=true,Visibility=Visibility.Collapsed,VerticalAlignment=VerticalAlignment.Center};
  readonly Button accept=new Button {MinWidth=92,Margin=new Thickness(5,0,0,0)};
  readonly Button cancel=new Button {Content="Cancel",MinWidth=80,Margin=new Thickness(5,0,0,0)};
  readonly Border formSurface=new Border();
  CancellationTokenSource cloneCancel;
  bool busy;
  public string SelectedPath {get;private set;}

  public RepositoryActionDialog(string gitPath,WpfTheme theme,int initialTab,SessionCredential gitea=null,SessionCredential github=null) {
   this.gitPath=gitPath;mode=Math.Max(0,Math.Min(2,initialTab));
   savedGitea=gitea;savedGitHub=github;
   Title=(mode==0?"Clone repository":mode==1?"Create new repository":"Add existing repository")+" - GITeam";
   var workArea=SystemParameters.WorkArea;
   MinWidth=470;Width=workArea.Width>0?Math.Min(780,Math.Max(MinWidth,workArea.Width-24)):780;
   MinHeight=mode==2?240:350;
   double available=workArea.Height;
   Height=available>0?Math.Min(mode==0?430:mode==1?410:255,Math.Max(MinHeight,available-24)):
    (mode==0?430:mode==1?410:255);
   WindowStartupLocation=WindowStartupLocation.CenterOwner;
   FontFamily=new System.Windows.Media.FontFamily("Segoe UI");FontSize=13;
   Background=theme.Background;Foreground=theme.Text;
   var root=new DockPanel {Margin=new Thickness(14),Background=theme.Background};Content=root;
   var footer=new DockPanel {Margin=new Thickness(0,12,0,0)};
   DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
   var buttons=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
   theme.Apply(accept,true);theme.Apply(cancel,false);
   buttons.Children.Add(cancel);buttons.Children.Add(accept);
   DockPanel.SetDock(buttons,Dock.Right);footer.Children.Add(buttons);
   DockPanel.SetDock(progress,Dock.Right);footer.Children.Add(progress);
   message.Foreground=theme.Text;footer.Children.Add(message);
   cancel.Click+=(s,e)=>{if(busy){if(cloneCancel!=null){cloneCancel.Cancel();message.Text="Cancelling clone...";}return;}DialogResult=false;};
   accept.Click+=async(s,e)=>await AcceptAsync();
   Closing+=(s,e)=>{if(busy){e.Cancel=true;if(cloneCancel!=null){cloneCancel.Cancel();message.Text="Cancelling clone...";}}};
   string defaultParent=Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
   cloneParent.Text=defaultParent;createParent.Text=defaultParent;
   createIgnore.ItemsSource=RepositoryTemplates.Ignores;createIgnore.SelectedIndex=0;
   createLicense.ItemsSource=RepositoryTemplates.Licenses;createLicense.SelectedIndex=0;
   createVisibility.ItemsSource=new[]{"Private","Public"};createVisibility.SelectedIndex=0;
   foreach(var box in new[]{cloneUrl,cloneParent,cloneName,githubUser,createName,createParent,createDescription,existingPath}){
    theme.Apply(box);box.MinHeight=28;box.HorizontalContentAlignment=HorizontalAlignment.Left;
    box.VerticalContentAlignment=VerticalAlignment.Center;
    box.Background=theme.InputBackground;box.Foreground=theme.InputText;
   }
   theme.Apply(githubToken);githubToken.MinHeight=28;
   githubToken.Background=theme.InputBackground;githubToken.Foreground=theme.InputText;
   foreach(var box in new[]{createIgnore,createLicense,createVisibility}){
    theme.Apply(box);box.MinHeight=28;box.HorizontalContentAlignment=HorizontalAlignment.Left;
    box.VerticalContentAlignment=VerticalAlignment.Center;
   }
   theme.Apply(createReadme);
   formSurface.Background=theme.Surface;formSurface.BorderBrush=theme.Border;
   formSurface.BorderThickness=new Thickness(1);formSurface.Padding=new Thickness(12);
   formSurface.Child=mode==0?CloneForm(theme):mode==1?CreateForm(theme):ExistingForm(theme);
   root.Children.Add(formSurface);
   cloneUrl.TextChanged+=(s,e)=>UpdateCredentialFields();
   UpdateActionLabel();
  }

  Button BrowseButton(TextBox target,WpfTheme theme) {
   var button=new Button {Content="Browse",MinWidth=80,Margin=new Thickness(6,0,0,0)};
   theme.Apply(button,false);
   button.Click+=(s,e)=>{using(var dialog=new System.Windows.Forms.FolderBrowserDialog {
     Description="Choose a local folder",ShowNewFolderButton=true
    })if(dialog.ShowDialog()==System.Windows.Forms.DialogResult.OK)target.Text=dialog.SelectedPath;};
   return button;
  }
  UIElement WithHint(Control input,string hint,WpfTheme theme) {
   var overlay=new Grid();overlay.Children.Add(input);
   var text=new TextBlock {Text=hint,Foreground=theme.Muted,Opacity=0.72,Margin=new Thickness(8,0,6,0),
    VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,IsHitTestVisible=false};
   overlay.Children.Add(text);
   var box=input as TextBox;
   if(box!=null){Action update=()=>text.Visibility=box.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
    box.TextChanged+=(s,e)=>update();update();}
   var password=input as PasswordBox;
   if(password!=null){Action update=()=>text.Visibility=password.Password.Length==0?Visibility.Visible:Visibility.Collapsed;
    password.PasswordChanged+=(s,e)=>update();update();}
   return overlay;
  }
  void AddField(Panel panel,string title,Control input,WpfTheme theme,bool withBrowse=false,string hint=null) {
   if(hint!=null)input.ToolTip=hint;
   panel.Children.Add(new TextBlock {Text=title,Foreground=theme.Text,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,5,0,2)});
   var field=hint==null?(UIElement)input:WithHint(input,hint,theme);
   if(!withBrowse){panel.Children.Add(field);return;}
   var row=new DockPanel();
   var browse=BrowseButton((TextBox)input,theme);DockPanel.SetDock(browse,Dock.Right);row.Children.Add(browse);
   row.Children.Add(field);panel.Children.Add(row);
  }
  UIElement CloneForm(WpfTheme theme) {
   var fields=new StackPanel();
   fields.Children.Add(new TextBlock {Text="Clone from an HTTPS or SSH repository URL.",Foreground=theme.Muted,TextWrapping=TextWrapping.Wrap});
   AddField(fields,"Repository URL",cloneUrl,theme,false,"https://github.com/owner/repository.git or SSH URL");
   AddField(fields,"Local parent folder",cloneParent,theme,true,"C:\\Users\\name\\Documents");
   var columns=new Grid();columns.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(1,GridUnitType.Star)});
   columns.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(1,GridUnitType.Star)});
   var left=new StackPanel {Margin=new Thickness(0,0,10,0)};
   var right=new StackPanel {Margin=new Thickness(10,0,0,0)};
   AddField(left,"Folder name (optional)",cloneName,theme,false,"Defaults to the repository name");
   AddField(githubFields,"GitHub username",githubUser,theme,false,"Your GitHub username");
   AddField(githubFields,"Personal access token",githubToken,theme,false,"GitHub personal access token");
   right.Children.Add(githubFields);
   right.Children.Add(new TextBlock {Text="Public repos: leave credentials blank. Private repos: enter username and token for this clone.",Foreground=theme.Muted,Margin=new Thickness(0,8,0,0),TextWrapping=TextWrapping.Wrap});
   Grid.SetColumn(left,0);columns.Children.Add(left);
   Grid.SetColumn(right,1);columns.Children.Add(right);
   fields.Children.Add(columns);
   return fields;
  }
  UIElement CreateForm(WpfTheme theme) {
   var fields=new StackPanel();
   AddField(fields,"Local parent folder",createParent,theme,true,"C:\\Users\\name\\Documents");
   var columns=new Grid();columns.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(1,GridUnitType.Star)});
   columns.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(1,GridUnitType.Star)});
   var left=new StackPanel {Margin=new Thickness(0,0,10,0)};
   var right=new StackPanel {Margin=new Thickness(10,0,0,0)};
   AddField(left,"Repository name",createName,theme,false,"my-new-repository");
   AddField(left,"Description",createDescription,theme,false,"What is this repository for? (optional)");
   createReadme.Margin=new Thickness(0,12,0,0);left.Children.Add(createReadme);
   AddField(right,"Git ignore template",createIgnore,theme);
   AddField(right,"License",createLicense,theme);
   AddField(right,"Visibility when published",createVisibility,theme);
   right.Children.Add(new TextBlock {Text="Created locally. Publish separately.",Foreground=theme.Muted,Margin=new Thickness(0,10,0,0),TextWrapping=TextWrapping.Wrap});
   Grid.SetColumn(left,0);columns.Children.Add(left);
   Grid.SetColumn(right,1);columns.Children.Add(right);
   fields.Children.Add(columns);return fields;
  }
  UIElement ExistingForm(WpfTheme theme) {
   var fields=new StackPanel();
   fields.Children.Add(new TextBlock {Text="Select a folder that already contains a Git repository.",Foreground=theme.Muted,TextWrapping=TextWrapping.Wrap});
   AddField(fields,"Local repository",existingPath,theme,true,"Select a folder containing a .git directory");
   return fields;
  }
  void UpdateActionLabel(){accept.Content=mode==0?"Clone":mode==1?"Create":"Add repository";message.Text="";}
  static bool IsGitHubUrl(string url) {
   Uri remote;return Uri.TryCreate(url,UriKind.Absolute,out remote)&&remote.Scheme==Uri.UriSchemeHttps&&
    string.Equals(remote.Host,"github.com",StringComparison.OrdinalIgnoreCase);
  }
  void UpdateCredentialFields() {
   bool github=IsGitHubUrl(cloneUrl.Text.Trim());
   githubFields.Visibility=github?Visibility.Visible:Visibility.Collapsed;
   if(!github){githubUser.Clear();githubToken.Clear();}
  }
  public static string NormalizeCloneUrl(string url) {
   GitRepository.ValidateRemote(url);
   if(!IsGitHubUrl(url))return url;
   var remote=new Uri(url);
   string[] segments=remote.AbsolutePath.Trim('/').Split('/');
   if(segments.Length>=3&&(segments[2]=="tree"||segments[2]=="blob")){
    if(segments.Length<4)throw new ArgumentException("Use a GitHub repository URL, not a page inside the repository.");
    return "https://github.com/"+segments[0]+"/"+segments[1]+(segments[1].EndsWith(".git",StringComparison.OrdinalIgnoreCase)?"":".git");
   }
   if(segments.Length!=2)throw new ArgumentException("Use a GitHub repository URL such as https://github.com/owner/repo.git");
   return url;
  }

  public static string CloneFolderName(string url,string overrideName) {
   GitRepository.ValidateRemote(url);
   string name=(overrideName??"").Trim();
   if(name.Length==0){
    Uri remote;
    string path=Uri.TryCreate(url,UriKind.Absolute,out remote)&&remote.IsAbsoluteUri?remote.AbsolutePath:url;
    path=path.TrimEnd('/','\\');name=path.Substring(Math.Max(path.LastIndexOf('/'),path.LastIndexOf(':'))+1);
    if(name.EndsWith(".git",StringComparison.OrdinalIgnoreCase))name=name.Substring(0,name.Length-4);
   }
   if(name.Length==0||name=="."||name==".."||name.EndsWith(".")||name.EndsWith(" ")||
    name.IndexOfAny(Path.GetInvalidFileNameChars())>=0||name.IndexOfAny(new[]{'/', '\\', ':'})>=0)
    throw new ArgumentException("Enter a valid local folder name for the clone.");
   string reserved=name.Split('.')[0].ToUpperInvariant();
   if(reserved=="CON"||reserved=="PRN"||reserved=="AUX"||reserved=="NUL"||
    System.Text.RegularExpressions.Regex.IsMatch(reserved,@"^(COM|LPT)[1-9]$"))
    throw new ArgumentException("This local folder name is reserved on Windows.");
   return name;
  }
  async Task AcceptAsync() {
   if(busy)return;
   try {
    if(mode==2) {
     if(string.IsNullOrWhiteSpace(existingPath.Text))throw new ArgumentException("Choose an existing repository folder.");
     string path=Path.GetFullPath(existingPath.Text.Trim());
     if(!Directory.Exists(path))throw new DirectoryNotFoundException("Choose an existing repository folder.");
     SelectedPath=path;DialogResult=true;return;
    }
    if(mode==1) {
     var options=new RepositoryCreationOptions {Name=createName.Text.Trim(),ParentPath=createParent.Text.Trim(),
      Description=createDescription.Text.Trim(),InitializeReadme=createReadme.IsChecked==true,
      IgnoreTemplate=Convert.ToString(createIgnore.SelectedItem),License=Convert.ToString(createLicense.SelectedItem),
      Visibility=Convert.ToString(createVisibility.SelectedItem)};
     busy=true;formSurface.IsEnabled=false;accept.IsEnabled=false;cancel.IsEnabled=false;
     message.Text="Creating repository...";progress.Visibility=Visibility.Visible;
     var repo=await Task.Run(()=>RepositoryCreation.Create(options,gitPath));
     SelectedPath=repo.DirectoryPath;busy=false;DialogResult=true;return;
    }
    string url=NormalizeCloneUrl(cloneUrl.Text.Trim()),parent=cloneParent.Text.Trim();
    string name=CloneFolderName(url,cloneName.Text);
    string username=githubUser.Text.Trim(),token=githubToken.Password;
    if(IsGitHubUrl(url)&&((username.Length==0)!=(token.Length==0)))
     throw new ArgumentException("Enter both GitHub username and personal access token, or leave both blank for a public repository.");
    SessionCredential credential=IsGitHubUrl(url)&&token.Length>0?
     new SessionCredential {ServerUrl="https://github.com/",Username=username,Secret=token,IsToken=true}:null;
    if(credential==null&&savedGitHub!=null&&CredentialBroker.IsInScope(savedGitHub.ServerUrl,url))credential=savedGitHub;
    if(credential==null&&savedGitea!=null&&CredentialBroker.IsInScope(savedGitea.ServerUrl,url))credential=savedGitea;
    if(!Directory.Exists(parent))throw new DirectoryNotFoundException("Choose an existing local parent folder.");
    string target=Path.Combine(Path.GetFullPath(parent),name);
    if(Directory.Exists(target)||File.Exists(target))throw new IOException("Destination already exists: "+target);
    cloneCancel=new CancellationTokenSource();
    busy=true;formSurface.IsEnabled=false;accept.IsEnabled=false;progress.Visibility=Visibility.Visible;
    message.Text="Cloning repository (default branch)...";
    var runner=new GitRunner(gitPath){TimeoutMilliseconds=10*60*1000};
    await Task.Run(()=>{
     using(var broker=credential==null?null:new CredentialBroker(credential,url)){
      var env=broker==null?null:broker.EnvironmentFor(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"DqtGit.AskPass.exe"));
      GitRepository.Clone(url,target,runner,env,cloneCancel.Token);
     }
    });
    SelectedPath=target;busy=false;DialogResult=true;
   }catch(Exception ex){message.Text=ex is OperationCanceledException?"Clone cancelled. Check the destination folder before retrying.":ex.Message;
    if(mode==0&&IsGitHubUrl(cloneUrl.Text.Trim())&&githubToken.Password.Length==0&&
      message.Text.IndexOf("auth",StringComparison.OrdinalIgnoreCase)>=0)
      message.Text+=" Enter your GitHub username and personal access token above to clone a private repository.";
   }
   finally {busy=false;formSurface.IsEnabled=true;accept.IsEnabled=true;cancel.IsEnabled=true;progress.Visibility=Visibility.Collapsed;
    if(cloneCancel!=null){cloneCancel.Dispose();cloneCancel=null;}}
  }
 }
}
