using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using DqtGit.Core;

namespace DqtGit.Wpf {
 public sealed partial class MainWindow {
  readonly Button accountButton=new Button {MinWidth=105,Margin=new Thickness(6,0,0,0),Padding=new Thickness(8,3,8,3)};
  readonly Button preferencesButton=new Button {Content="Settings",MinWidth=76,Margin=new Thickness(6,0,0,0),Padding=new Thickness(8,3,8,3)};
  readonly Button fetchButton=new Button {Content="Fetch origin",MinWidth=105,Margin=new Thickness(5,0,0,0)};
  readonly Button pullButton=new Button {Content="Pull",MinWidth=80,Margin=new Thickness(7,0,0,0)};
  readonly Button pushButton=new Button {Content="Push",MinWidth=80,Margin=new Thickness(7,0,0,0)};
  readonly Button stopNetworkButton=new Button {Content="Cancel",MinWidth=80,Margin=new Thickness(7,0,0,0),Visibility=Visibility.Collapsed};
  SessionCredential giteaSession;
  DateTime giteaExpiresUtc;
  CancellationTokenSource networkCancel;
  bool networkBusy;

  void InitializeAccountControls(DockPanel header){
   try{giteaSession=new WpfAccountStore(settingsRoot).Load(out giteaExpiresUtc);}
   catch(Exception ex){ShowNotice("Saved Gitea sign-in unavailable: "+ex.Message,true);}
   accountButton.Content=AccountLabel();
   accountButton.Click+=async(s,e)=>await SignInAsync(null);
   var expiryTimer=new DispatcherTimer {Interval=TimeSpan.FromMinutes(1)};
   expiryTimer.Tick+=(s,e)=>CurrentGiteaSession();expiryTimer.Start();
   Closed+=(s,e)=>expiryTimer.Stop();
   if(giteaSession!=null)Loaded+=async(s,e)=>await VerifySavedGiteaAsync();
   preferencesButton.Click+=(s,e)=>OpenPreferences();
   DockPanel.SetDock(preferencesButton,Dock.Right);header.Children.Add(preferencesButton);
   DockPanel.SetDock(accountButton,Dock.Right);header.Children.Add(accountButton);
  }
  string AccountLabel(){return giteaSession!=null?giteaSession.Username+" / Gitea":"Sign in to Gitea";}
  SessionCredential CurrentGiteaSession(){
   if(giteaSession!=null&&DateTime.UtcNow>=giteaExpiresUtc){
    giteaSession=null;giteaExpiresUtc=DateTime.MinValue;
    try{new WpfAccountStore(settingsRoot).Clear();}catch(Exception ex){ShowNotice("Could not clear expired sign-in: "+ex.Message,true);}
    accountButton.Content=AccountLabel();ShowNotice("Gitea sign-in expired after one hour. Please sign in again.");
   }
   return giteaSession;
  }
  async Task VerifySavedGiteaAsync(){
   var saved=CurrentGiteaSession();if(saved==null)return;
   try{using(var client=new GiteaClient(saved))await client.GetUserAsync();
    if(giteaSession==saved)ShowNotice("Signed in to Gitea as "+saved.Username);}
   catch(Exception ex){if(giteaSession!=saved)return;
    if(AuthenticationFailed(ex)){
     giteaSession=null;giteaExpiresUtc=DateTime.MinValue;
     try{new WpfAccountStore(settingsRoot).Clear();}catch(Exception){}
     accountButton.Content=AccountLabel();
    }
    ShowNotice("Gitea automatic sign-in failed: "+ex.Message,true);}
  }
  async Task<bool> SignInAsync(string remote){
   if(networkBusy&&remote==null){ShowNotice("Finish the current Git operation before changing Gitea accounts.");return false;}
   try {
   var names=(settings.RememberedGiteaUsers??new System.Collections.Generic.List<RememberedGiteaUser>())
    .Where(x=>x!=null&&string.Equals(x.ServerUrl,settings.ServerUrl,StringComparison.OrdinalIgnoreCase))
    .Select(x=>x.Username);
   var dialog=new AccountDialog(palette,settings.ServerUrl,names,CurrentGiteaSession()!=null) {Owner=this};
   if(dialog.ShowDialog()!=true)return false;
   try {
    if(dialog.SignOutRequested){new WpfAccountStore(settingsRoot).Clear();giteaSession=null;
     giteaExpiresUtc=DateTime.MinValue;accountButton.Content=AccountLabel();ShowNotice("Signed out of Gitea.");return false;}
    if(remote!=null&&!CredentialBroker.IsInScope(dialog.Credential.ServerUrl,remote))
     throw new InvalidOperationException("This account does not match the origin URL. Sign in to the correct server.");
    var expiry=DateTime.UtcNow.AddHours(1);
    if(dialog.Remember)new WpfAccountStore(settingsRoot).Save(dialog.Credential,expiry);
    else new WpfAccountStore(settingsRoot).Clear();
    {giteaSession=dialog.Credential;giteaExpiresUtc=expiry;
     var store=new SettingsStore(settingsRoot);var saved=store.Load();
     saved.ServerUrl=dialog.Credential.ServerUrl;
     saved.RememberGiteaUser(saved.ServerUrl,dialog.Credential.Username);store.Save(saved);
     settings.ServerUrl=saved.ServerUrl;}
    accountButton.Content=AccountLabel();ShowNotice("Signed in to Gitea as "+dialog.Credential.Username);
    await Task.Delay(0);return true;
   }catch(Exception ex){ShowNotice("Sign-in settings could not be saved: "+ex.Message,true);return false;}
   }catch(Exception ex){ShowNotice("Could not open Gitea sign-in: "+ex.Message,true);return false;}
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
  void InitializeNetworkControls(Grid toolbar){
   foreach(var pair in new[]{new {Button=fetchButton,Column=8},new {Button=pullButton,Column=9},
    new {Button=pushButton,Column=10},new {Button=stopNetworkButton,Column=11}}){
    Grid.SetColumn(pair.Button,pair.Column);toolbar.Children.Add(pair.Button);
   }
   fetchButton.Click+=async(s,e)=>await NetworkAsync("Fetch",new[]{"fetch","--progress","--prune","origin"});
   pullButton.Click+=async(s,e)=>await NetworkAsync("Pull",new[]{"pull","--progress","--ff-only","origin"});
   pushButton.Click+=async(s,e)=>await NetworkAsync("Push",new[]{"push","--progress","--set-upstream","origin","HEAD"});
   stopNetworkButton.Click+=(s,e)=>{if(networkCancel!=null){stopNetworkButton.IsEnabled=false;networkCancel.Cancel();}};
   UpdateNetworkActions();
  }
  void ApplyAccountAndNetworkTheme(){
   foreach(var button in new[]{accountButton,preferencesButton,fetchButton,pullButton,pushButton,stopNetworkButton})
    palette.Apply(button,button==pushButton||button==accountButton||button==preferencesButton);
   accountButton.FontWeight=FontWeights.SemiBold;preferencesButton.FontWeight=FontWeights.SemiBold;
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
   SessionCredential githubPushCredential=null;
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
    bool isGitHub=https&&string.Equals(uri.Host,"github.com",StringComparison.OrdinalIgnoreCase);
    if(isGitHub&&action=="Push"){
     var prompt=new GitHubPushDialog(palette) {Owner=this};
     if(prompt.ShowDialog()!=true){EndOperation("Push cancelled.");return;}
     githubPushCredential=prompt.Credential;
    }
    if(https&&!isGitHub&&
       (CurrentGiteaSession()==null||!CredentialBroker.IsInScope(giteaSession.ServerUrl,remote))&&settings.ServerUrl.Length>0&&
       CredentialBroker.IsInScope(settings.ServerUrl,remote)){
     if(!await SignInAsync(remote)){EndOperation(action+" cancelled: sign-in required.");return;}
    }
    Exception failure=null;
    for(int attempt=0;attempt<2;attempt++){
     var selected=isGitHub?githubPushCredential:CurrentGiteaSession();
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
     if(isGitHub){
      if(action!="Push")break;
      var prompt=new GitHubPushDialog(palette) {Owner=this};
      if(prompt.ShowDialog()!=true)break;
      githubPushCredential=prompt.Credential;
     }else if(!await SignInAsync(remote))break;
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
