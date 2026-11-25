using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DqtGit.Core;

namespace DqtGit.Wpf {
 public sealed partial class MainWindow {
  readonly Button accountButton=new Button {MinWidth=120,Margin=new Thickness(8,0,0,0)};
  readonly Button preferencesButton=new Button {Content="Settings",MinWidth=84,Margin=new Thickness(8,0,0,0)};
  readonly Button fetchButton=new Button {Content="Fetch origin",MinWidth=105};
  readonly Button pullButton=new Button {Content="Pull",MinWidth=80,Margin=new Thickness(7,0,0,0)};
  readonly Button pushButton=new Button {Content="Push",MinWidth=80,Margin=new Thickness(7,0,0,0)};
  readonly Button stopNetworkButton=new Button {Content="Cancel",MinWidth=80,Margin=new Thickness(7,0,0,0),Visibility=Visibility.Collapsed};
  readonly Border networkBar=new Border {Padding=new Thickness(12,5,12,5),Margin=new Thickness(10,0,10,7),CornerRadius=new CornerRadius(4)};
  SessionCredential giteaSession,githubSession;
  CancellationTokenSource networkCancel;
  bool networkBusy;

  void InitializeAccountControls(DockPanel header){
   try{giteaSession=new CredentialStore(settingsRoot).Load();}catch(Exception ex){ShowNotice("Saved Gitea sign-in unavailable: "+ex.Message,true);}
   try{githubSession=new CredentialStore(Path.Combine(settingsRoot,"github")).Load();}catch(Exception ex){ShowNotice("Saved GitHub sign-in unavailable: "+ex.Message,true);}
   accountButton.Content=AccountLabel();
   accountButton.Click+=(s,e)=>ShowAccountMenu();
   preferencesButton.Click+=(s,e)=>OpenPreferences();
   DockPanel.SetDock(preferencesButton,Dock.Right);header.Children.Add(preferencesButton);
   DockPanel.SetDock(accountButton,Dock.Right);header.Children.Add(accountButton);
  }
  string AccountLabel(){return giteaSession!=null?giteaSession.Username+" / Accounts":githubSession!=null?githubSession.Username+" / Accounts":"Sign in";}
  void ShowAccountMenu(){
   var menu=new ContextMenu {PlacementTarget=accountButton,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom,
    Background=palette.Surface,Foreground=palette.Text};
   var gitea=new MenuItem {Header=giteaSession==null?"Sign in to Gitea":"Gitea: "+giteaSession.Username+" (switch account)"};
   var github=new MenuItem {Header=githubSession==null?"Sign in to GitHub":"GitHub: "+githubSession.Username+" (switch account)"};
   gitea.Click+=async(s,e)=>await SignInAsync(false,null);github.Click+=async(s,e)=>await SignInAsync(true,null);
   menu.Items.Add(gitea);menu.Items.Add(github);
   if(giteaSession!=null){var outItem=new MenuItem {Header="Sign out of Gitea"};outItem.Click+=(s,e)=>{
    try{new CredentialStore(settingsRoot).Clear();giteaSession=null;accountButton.Content=AccountLabel();ShowNotice("Signed out of Gitea.");}
    catch(Exception ex){ShowNotice("Sign-out failed: "+ex.Message,true);}};menu.Items.Add(outItem);}
   if(githubSession!=null){var outItem=new MenuItem {Header="Sign out of GitHub"};outItem.Click+=(s,e)=>{
    try{new CredentialStore(Path.Combine(settingsRoot,"github")).Clear();githubSession=null;accountButton.Content=AccountLabel();ShowNotice("Signed out of GitHub.");}
    catch(Exception ex){ShowNotice("Sign-out failed: "+ex.Message,true);}};menu.Items.Add(outItem);}
   var menuStyle=((MenuItem)addRepositoryButton.ContextMenu.Items[0]).Style;
   foreach(MenuItem item in menu.Items)item.Style=menuStyle;
   accountButton.ContextMenu=menu;menu.IsOpen=true;
  }
  async Task<bool> SignInAsync(bool github,string remote){
   var dialog=new AccountDialog(palette,settings.ServerUrl,github) {Owner=this};
   if(dialog.ShowDialog()!=true)return false;
   try {
    if(remote!=null&&!CredentialBroker.IsInScope(dialog.Credential.ServerUrl,remote))
     throw new InvalidOperationException("This account does not match the origin URL. Sign in to the correct server.");
    if(dialog.Remember)new CredentialStore(github?Path.Combine(settingsRoot,"github"):settingsRoot).Save(dialog.Credential);
    else new CredentialStore(github?Path.Combine(settingsRoot,"github"):settingsRoot).Clear();
    if(github)githubSession=dialog.Credential;
    else {giteaSession=dialog.Credential;
     var store=new SettingsStore(settingsRoot);var saved=store.Load();
     saved.ServerUrl=dialog.Credential.ServerUrl;
     saved.RememberGiteaUser(saved.ServerUrl,dialog.Credential.Username);store.Save(saved);
     settings.ServerUrl=saved.ServerUrl;}
    accountButton.Content=AccountLabel();ShowNotice("Signed in to "+(github?"GitHub":"Gitea")+" as "+dialog.Credential.Username);
    await Task.Delay(0);return true;
   }catch(Exception ex){ShowNotice("Sign-in settings could not be saved: "+ex.Message,true);return false;}
  }
  void OpenPreferences(){
   if(networkBusy)return;
   var dialog=new PreferencesDialog(settings,currentThemeMode,palette) {Owner=this};
   if(dialog.ShowDialog()!=true)return;
   try {
    var store=new SettingsStore(settingsRoot);var saved=store.Load();
    saved.GitPath=dialog.GitPath;saved.ServerUrl=dialog.ServerUrl;
    saved.EditorPath=dialog.EditorPath;saved.Theme=dialog.ThemeMode;
    store.Save(saved);
    settings.GitPath=saved.GitPath;settings.ServerUrl=saved.ServerUrl;
    settings.EditorPath=saved.EditorPath;settings.Theme=saved.Theme;
    currentThemeMode=settings.Theme;ApplyTheme();ShowNotice("Settings saved. Reopen the repository if you changed Git executable.");
   }catch(Exception ex){ShowNotice("Settings could not be saved: "+ex.Message,true);}
  }
  void InitializeNetworkControls(DockPanel layout){
   var buttons=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
   buttons.Children.Add(fetchButton);buttons.Children.Add(pullButton);buttons.Children.Add(pushButton);buttons.Children.Add(stopNetworkButton);
   networkBar.Child=buttons;DockPanel.SetDock(networkBar,Dock.Top);layout.Children.Add(networkBar);
   fetchButton.Click+=async(s,e)=>await NetworkAsync("Fetch",new[]{"fetch","--progress","--prune","origin"});
   pullButton.Click+=async(s,e)=>await NetworkAsync("Pull",new[]{"pull","--progress","--ff-only","origin"});
   pushButton.Click+=async(s,e)=>await NetworkAsync("Push",new[]{"push","--progress","--set-upstream","origin","HEAD"});
   stopNetworkButton.Click+=(s,e)=>{if(networkCancel!=null){stopNetworkButton.IsEnabled=false;networkCancel.Cancel();}};
   UpdateNetworkActions();
  }
  void ApplyAccountAndNetworkTheme(){
   if(networkBar==null)return;
   networkBar.Background=palette.Surface;networkBar.BorderBrush=palette.Border;networkBar.BorderThickness=new Thickness(1);
   foreach(var button in new[]{accountButton,preferencesButton,fetchButton,pullButton,pushButton,stopNetworkButton})palette.Apply(button,button==pushButton);
  }
  void UpdateNetworkActions(){
   bool enabled=repository!=null&&!networkBusy;
   fetchButton.IsEnabled=enabled;pullButton.IsEnabled=enabled;pushButton.IsEnabled=enabled;
   stopNetworkButton.Visibility=networkBusy?Visibility.Visible:Visibility.Collapsed;
   stopNetworkButton.IsEnabled=networkBusy;
  }
  static bool AuthenticationFailed(Exception ex){
   string value=ex.Message.ToLowerInvariant();return value.Contains("authentication failed")||value.Contains("could not read username")||
    value.Contains("invalid username or password")||value.Contains("invalid username or token")||value.Contains("http basic: access denied")||
    value.Contains("access denied")||value.Contains("403")||value.Contains("401");
  }
  async Task NetworkAsync(string action,string[] args){
   if(networkBusy||repository==null)return;
   var source=repository;string gitPath=source.Runner.ExecutablePath;
   networkBusy=true;networkCancel=new CancellationTokenSource();
   UpdateNetworkActions();branchPicker.IsEnabled=false;repositoryPath.IsEnabled=false;
   foreach(var button in toolbarActions)button.IsEnabled=false;
   addRepositoryButton.IsEnabled=false;preferencesButton.IsEnabled=false;accountButton.IsEnabled=false;
   StartOperation(action+" origin...");
   try {
    string branch=await Task.Run(()=>source.CurrentBranch);
    if(action!="Fetch"){
     if(string.IsNullOrEmpty(branch))throw new InvalidOperationException("Switch to a local branch before "+action.ToLowerInvariant()+".");
     if(action=="Pull"&&await Task.Run(()=>source.Status().Count)>0)
      throw new InvalidOperationException("Commit or stash local changes before pulling.");
     if(action=="Push"&&(branch=="main"||branch=="master")&&
       MessageBox.Show(this,"Push directly to "+branch+" on origin?", "Confirm push",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes){
      EndOperation("Push cancelled.");return;
     }
    }
    string remote=await Task.Run(()=>action=="Push"?source.Execute("remote","get-url","--push","origin").Trim():
     source.Execute("remote","get-url","origin").Trim());
    GitRepository.ValidateRemote(remote);
    Uri uri;bool https=Uri.TryCreate(remote,UriKind.Absolute,out uri)&&uri.Scheme==Uri.UriSchemeHttps;
    if(https&&!string.Equals(uri.Host,"github.com",StringComparison.OrdinalIgnoreCase)&&
       (giteaSession==null||!CredentialBroker.IsInScope(giteaSession.ServerUrl,remote))&&settings.ServerUrl.Length>0&&
       CredentialBroker.IsInScope(settings.ServerUrl,remote)){
     if(!await SignInAsync(false,remote)){EndOperation(action+" cancelled: sign-in required.");return;}
    }
    Exception failure=null;
    for(int attempt=0;attempt<2;attempt++){
     var selected=https&&string.Equals(uri.Host,"github.com",StringComparison.OrdinalIgnoreCase)?githubSession:giteaSession;
     if(selected!=null&&!CredentialBroker.IsInScope(selected.ServerUrl,remote))selected=null;
     try{
      var credential=selected;
      var cancellation=networkCancel.Token;
      await Task.Run(()=>{
       using(var broker=credential==null?null:new CredentialBroker(credential,remote)){
        var worker=new GitRepository(source.DirectoryPath,gitPath){Cancellation=cancellation,NetworkEnvironment=broker==null?null:broker.EnvironmentFor(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"DqtGit.AskPass.exe"))};
        worker.Runner.TimeoutMilliseconds=10*60*1000;
        worker.NetworkWithProgress(args,line=>{
         GitTransferProgress update;
         if(!GitTransferProgress.TryParse(line,out update))return;
         Dispatcher.BeginInvoke(new Action(()=>{
          if(!networkBusy||networkCancel==null||networkCancel.IsCancellationRequested)return;
          operationText.Text=action+" origin: "+update.Display;
          operationProgress.IsIndeterminate=false;operationProgress.Minimum=0;operationProgress.Maximum=100;operationProgress.Value=update.Percent;
         }));
        });
       }
      },cancellation);
      failure=null;break;
     }catch(Exception ex){failure=ex;}
     if(failure==null||attempt!=0||!https||!AuthenticationFailed(failure)||networkCancel.IsCancellationRequested)break;
     if(!await SignInAsync(string.Equals(uri.Host,"github.com",StringComparison.OrdinalIgnoreCase),remote))break;
     operationKind="busy";operationText.Text=action+" origin after sign-in...";
     operationProgress.IsIndeterminate=true;operationProgress.Visibility=Visibility.Visible;ColorOperation();
    }
    if(failure!=null)throw failure;
    if(source==repository){bool loaded=await LoadAsync();EndOperation(loaded?action+" origin completed.":action+" completed; refresh failed.",!loaded);}
    else EndOperation(action+" completed for previous repository.");
   }catch(OperationCanceledException){EndOperation(action+" cancelled.");}
   catch(Exception ex){EndOperation(action+" failed: "+ex.Message,true);}
   finally{
    networkCancel.Dispose();networkCancel=null;networkBusy=false;operationProgress.IsIndeterminate=true;operationProgress.Value=0;
    UpdateNetworkActions();branchPicker.IsEnabled=repository!=null;repositoryPath.IsEnabled=true;
    foreach(var button in toolbarActions)button.IsEnabled=true;
    addRepositoryButton.IsEnabled=true;preferencesButton.IsEnabled=true;accountButton.IsEnabled=true;
   }
  }
 }
}
