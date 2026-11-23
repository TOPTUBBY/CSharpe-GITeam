using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using DqtGit.Core;
using Microsoft.Win32;

namespace DqtGit.App {
 public partial class MainForm:Form,IThemedView {
  public ThemeProvider Theme {get{return themeProvider;}}
  SettingsStore store;AppSettings settings;CredentialStore credentialStore;SessionCredential credential,githubCredential;GiteaClient api;
   GitRepository repository;CancellationTokenSource operation;bool busy,rendering,sessionReady,refreshing,historyRefreshPending,repositoryHasOrigin;volatile bool refreshNeeded;
  System.Windows.Forms.Timer watcherTimer,refreshAnimationTimer;FileSystemWatcher watcher;int historyLimit=200,diffVersion,historyVersion,refreshAngle,receiptVersion;
  List<CommitInfo> history=new List<CommitInfo>(),graphHistory=new List<CommitInfo>();readonly List<string> log=new List<string>();
  sealed class GraphRow {public string[] Before,After;public int[] BeforeColors,AfterColors;public int Column,NodeColor;public string[] Parents;}
  readonly List<GraphRow> graphRows=new List<GraphRow>();
  static readonly Color[] graphColors={Color.FromArgb(0,153,207),Color.FromArgb(225,88,154),Color.FromArgb(47,180,108),Color.FromArgb(238,158,36),Color.FromArgb(145,112,220),Color.FromArgb(72,185,185)};
  HashSet<string> recentlyDiscarded=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  readonly Dictionary<Control,bool> operationControls=new Dictionary<Control,bool>();
  long lastWatchChangeTicks,lastRepositoryRefreshTicks;
  string lastReceiptDetails,lastReceiptKind,lastCommitSha,repositoryWebUrl,historyFullText,historySha,lastPreviewFingerprint,activeGitOperation;
  public string InitialRepository {get;set;}
  public MainForm(){InitializeComponent();Icon=BrandAssets.AppIcon;ApplyBranding("System");
   InputHints.Set(repositorySearch,"e.g., filter by repository name");InputHints.Set(historySearch,"e.g., search commits by message");
   InputHints.Set(summaryBox,"e.g., Add CANoe test configuration");InputHints.Set(descriptionBox,"e.g., Explain what changed and why (optional)");
   InputHints.Set(remoteNameBox,"e.g., organization/repository");
  }
  void ApplyBranding(string mode){
   bool dark=ThemeProvider.IsDark(mode);
   brandSymbol.Image=BrandAssets.Symbol(dark);
   brandWordmark.Image=BrandAssets.Wordmark(dark);
  }
  [DllImport("user32.dll")]
  static extern IntPtr SendMessage(IntPtr handle,int message,IntPtr wparam,ref Point position);
  sealed class PreviewPosition {
   readonly RichTextBox box;readonly int start,length;readonly Point scroll;readonly bool hasHandle;
   internal PreviewPosition(RichTextBox preview){
    box=preview;start=box.SelectionStart;length=box.SelectionLength;hasHandle=box.IsHandleCreated;
    Point position=new Point();if(hasHandle)SendMessage(box.Handle,0x04DD,IntPtr.Zero,ref position);scroll=position;
   }
   internal void Restore(){
    box.Select(Math.Min(start,box.TextLength),Math.Min(length,Math.Max(0,box.TextLength-start)));
    if(hasHandle&&box.IsHandleCreated){Point position=scroll;SendMessage(box.Handle,0x04DE,IntPtr.Zero,ref position);box.Invalidate();}
   }
  }
  void ApplyThemeAndRefreshPreviews(){
   Theme.Apply(this,settings.Theme,PaletteDirectory);ApplyBranding(settings.Theme);
   var previews=new[]{diffBox,oldDiffBox,newDiffBox,historyBox};
   var positions=previews.Select(x=>new PreviewPosition(x)).ToArray();
   try{
    if(diffBox.TextLength>0)SetDiff(diffBox.Text);
    if(historyBox.TextLength>0)SetHistoryContent(historyBox.Text);
   }finally{foreach(var position in positions)position.Restore();}
   historyList.Invalidate();
  }
  public void InitializeSession(SettingsStore settingsStore){
   store=settingsStore;settings=store.Load();credentialStore=new CredentialStore(store.Root);
   try{PortableGitInstaller.Recover(store.Root);}catch(Exception ex){Log("Portable Git recovery unavailable: "+ex.Message);}
   try{credential=credentialStore.Load();if(credential!=null){api=new GiteaClient(credential);accountButton.Text=credential.Username+" / Sign out";if(settings.RememberGiteaUser(credential.ServerUrl,credential.Username))store.Save(settings);}}
   catch(Exception ex){Log("Saved sign-in unavailable: "+ex.Message);}
   ApplyThemeAndRefreshPreviews();
   watcherTimer=new System.Windows.Forms.Timer{Interval=3000};watcherTimer.Tick+=Watcher_Tick;watcherTimer.Start();
   refreshAnimationTimer=new System.Windows.Forms.Timer{Interval=90};refreshAnimationTimer.Tick+=(sender,e)=>{refreshAngle=(refreshAngle+25)%360;refreshButton.Invalidate();};
   SystemEvents.UserPreferenceChanged+=PreferenceChanged;sessionReady=true;RenderRepositoryList();
  }
  string PaletteDirectory {get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Themes");}}
  string GitPath {get{
   if(!string.IsNullOrWhiteSpace(settings.GitPath))return settings.GitPath;
   string managed=PortableGitInstaller.Executable(store.Root);
   return File.Exists(managed)?managed:null;
  }}
  void Log(string text){
   text=GitException.Redact(text);if(credential!=null&&!string.IsNullOrEmpty(credential.Secret))text=text.Replace(credential.Secret,"[redacted]");
   if(githubCredential!=null&&!string.IsNullOrEmpty(githubCredential.Secret))text=text.Replace(githubCredential.Secret,"[redacted]");
   log.Add(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+"  "+text);if(log.Count>300)log.RemoveAt(0);
  }
  void SetStatus(string text){statusLabel.Text=text;Log(text);}
  void SetReceipt(string kind,string message,string details,string sha){
   receiptVersion++;
   lastReceiptKind=kind;lastReceiptDetails=details;lastCommitSha=sha;
   string role=kind=="Error"?"Error":kind=="Warning"?"Warning":"Success";
   Theme.SetThemeRole(resultBanner,role);Theme.SetThemeRole(resultBannerLabel,role);Theme.SetThemeRole(resultDismissButton,role);
   Theme.Apply(resultBanner,settings==null?"System":settings.Theme,PaletteDirectory);
   resultBannerLabel.Text=message;resultBannerLabel.AccessibleDescription=details;resultBanner.Visible=true;
   resultDetailsButton.Text=kind=="Commit"?"View commit":"View details";
   bool showNext=kind=="Commit"||kind=="Published";
   resultNextButton.Visible=showNext;
   resultNextButton.Text=kind=="Published"||repositoryHasOrigin?"Push now":"Publish to Gitea";
   resultBanner.ColumnStyles[2].Width=showNext?150F:0F;
   SetStatus(message);
  }
  void ClearReceipt(){lastReceiptKind=null;lastReceiptDetails=null;lastCommitSha=null;resultBanner.Visible=false;}
   void DismissResult_Click(object sender,EventArgs e){ClearReceipt();}
   void ResultNext_Click(object sender,EventArgs e){if(busy||repository==null)return;if(!repositoryHasOrigin)Publish_Click(sender,e);else Push_Click(sender,e);}
  async void ReceiptDetails_Click(object sender,EventArgs e){
   if(busy)return;
   if(lastReceiptKind=="Commit"&&repository!=null&&!string.IsNullOrEmpty(lastCommitSha)){
    workspaceTabs.SelectedTab=historyTab;
    foreach(CommitInfo item in historyList.Items)if(item.Sha==lastCommitSha){historyList.SelectedItem=item;return;}
    try{SetHistoryContent(await Task.Run(()=>repository.Execute("show","--no-ext-diff","--no-textconv","--stat","--patch",lastCommitSha)));return;}
    catch(Exception ex){Error(ex);return;}
   }
   MessageBox.Show(this,lastReceiptDetails??"No operation details available.",lastReceiptKind??"Details",MessageBoxButtons.OK,MessageBoxIcon.Information);
  }
  void Guide_Click(object sender,EventArgs e){
    string guidance=lastReceiptKind=="Commit"?(repositoryHasOrigin?"Commit complete. Open View commit to review its message and changed lines, then choose Push now.":"Commit complete. Choose Publish to Gitea to create a private remote repository, then push your branch."):
    lastReceiptKind=="Push"?"Push complete. Your commit is on origin. Fetch or Pull before your next work session.":
    "Choose a repository, review changed files and their diff, check the files to include, enter a summary, then Commit selected files. Review the result in History before Push.";
   MessageBox.Show(this,guidance,"DQT Git workflow",MessageBoxButtons.OK,MessageBoxIcon.Information);
  }
  internal static string ErrorGuidance(Exception ex){
    string message=ex.Message??"";
    if(ex is PathTooLongException||message.IndexOf("filename or extension is too long",StringComparison.OrdinalIgnoreCase)>=0||message.IndexOf("filename too long",StringComparison.OrdinalIgnoreCase)>=0)
     return "The full file path is too long. Move the repository closer to the drive root (for example D:\\Git) or shorten nested folder names, then retry. On Windows, enable long paths if your PC permits it.";
    if(message.IndexOf("Could not resolve host",StringComparison.OrdinalIgnoreCase)>=0||message.IndexOf("Could not resolve proxy",StringComparison.OrdinalIgnoreCase)>=0||message.IndexOf("Name or service not known",StringComparison.OrdinalIgnoreCase)>=0)
     return "The remote host could not be reached by name. Check the network connection and remote URL, then reconnect and retry Fetch origin. Your local files and commits are unchanged.";
    if(message.IndexOf("Failed to connect",StringComparison.OrdinalIgnoreCase)>=0||message.IndexOf("Connection timed out",StringComparison.OrdinalIgnoreCase)>=0||message.IndexOf("Network is unreachable",StringComparison.OrdinalIgnoreCase)>=0)
     return "The remote server is unreachable. Check the network connection and server availability, then retry. Your local files and commits are unchanged.";
    if(message.IndexOf("No such remote 'origin'",StringComparison.OrdinalIgnoreCase)>=0)
     return "Choose File > Publish to Gitea to create a private repository, or use Git actions > Set origin URL for an existing remote, then Push.";
    if(message.IndexOf("github.com",StringComparison.OrdinalIgnoreCase)>=0&&(message.IndexOf("could not read Username",StringComparison.OrdinalIgnoreCase)>=0||message.IndexOf("Authentication failed",StringComparison.OrdinalIgnoreCase)>=0||message.IndexOf("Invalid username or token",StringComparison.OrdinalIgnoreCase)>=0||message.IndexOf("Repository not found",StringComparison.OrdinalIgnoreCase)>=0))
     return "Check your GitHub access and HTTPS origin URL. For Push, choose Git actions > Set GitHub credentials to enter or replace your username and personal access token, then retry. Gitea sign-in does not authenticate to GitHub.";
    if(message.IndexOf("output exceeded the display limit",StringComparison.OrdinalIgnoreCase)>=0)
     return "This diff is too large to display. Select a smaller file in History, or open it in your editor.";
    if(message.IndexOf("no upstream",StringComparison.OrdinalIgnoreCase)>=0||message.IndexOf("no tracking information",StringComparison.OrdinalIgnoreCase)>=0)
     return "This branch has no upstream. Publish or set its upstream branch, then retry.";
    if(message.IndexOf("conflict",StringComparison.OrdinalIgnoreCase)>=0||message.IndexOf("unmerged",StringComparison.OrdinalIgnoreCase)>=0)
     return "Resolve the conflicting files, stage them, then continue the merge or rebase.";
    if(message.IndexOf("could not read Username",StringComparison.OrdinalIgnoreCase)>=0)
     return "This remote requires credentials. Sign in to its matching Gitea server, or use GitHub username and personal access token for a private GitHub clone.";
    if(message.IndexOf("authentication",StringComparison.OrdinalIgnoreCase)>=0||message.IndexOf("401",StringComparison.OrdinalIgnoreCase)>=0||message.IndexOf("403",StringComparison.OrdinalIgnoreCase)>=0)
     return "Check your Gitea sign-in and repository permissions, then retry.";
    if(ex is FileNotFoundException)return "Check the Git path in Settings and make sure the portable Git package is complete.";
    return "Open View details for the full error. Check the selected repository and retry.";
  }
  static Exception MeaningfulError(Exception ex){var many=ex as AggregateException;return many==null?ex:many.Flatten().InnerExceptions.FirstOrDefault()??ex;}
  void Error(Exception ex){Log(ex.ToString());ex=MeaningfulError(ex);string message=GitException.Redact(ex.Message),guidance=ErrorGuidance(ex);SetReceipt("Error","Operation failed: "+message+"  |  "+guidance,message+Environment.NewLine+Environment.NewLine+"Suggested action: "+guidance,null);MessageBox.Show(this,message+Environment.NewLine+Environment.NewLine+"Suggested action: "+guidance,"GITeam - Gitea Manager",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
  bool Confirm(string text){return MessageBox.Show(this,text,"Confirm Git operation",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes;}
  void ShowOperationProgress(string label,int? completed=null,int? total=null,int maximum=1000){
   if(!busy||IsDisposed)return;
   operationLabel.Text=label;operationPanel.Visible=true;
   if(completed.HasValue&&total.HasValue&&total.Value>0){
    operationBar.Style=ProgressBarStyle.Continuous;
    operationBar.Value=Math.Max(0,Math.Min(maximum,(int)(maximum*(double)completed.Value/total.Value)));
   }else operationBar.Style=ProgressBarStyle.Marquee;
  }
  void ReportCommitProgress(CancellationTokenSource current,int completed,int total,string phase){
   if(IsDisposed||!IsHandleCreated)return;
   try{BeginInvoke((Action)(()=>{
    if(operation!=current||!busy)return;
    if(phase=="Preparing selected files")ShowOperationProgress("Commit · Preparing "+completed+"/"+total+" files ("+(100.0*completed/total).ToString("F1",System.Globalization.CultureInfo.InvariantCulture)+"%)",completed,total,900);
    else ShowOperationProgress("Commit · "+phase,phase=="Updating index"?960:920,1000);
   }));}catch(InvalidOperationException){}
  }
  void ReportTransferProgress(CancellationTokenSource current,GitTransferProgress update){
   if(IsDisposed||!IsHandleCreated)return;
   try{BeginInvoke((Action)(()=>{if(operation==current&&busy){
    if(update.Phase=="Writing objects"&&update.Completed==update.Total)ShowOperationProgress("Push origin · Sent "+update.Display+" · Waiting for server");
    else ShowOperationProgress("Push origin · "+update.Display,update.Completed,update.Total);
   }}));}
   catch(InvalidOperationException){}
  }
  DialogResult ShowView(Form form){
   var themed=form as IThemedView;if(themed!=null)themed.Theme.Apply(form,settings==null?"System":settings.Theme,PaletteDirectory);
   // Modal Designer forms retain their editable coordinates; on smaller screens
   // scrolling keeps their action buttons reachable instead of clipping them.
   var area=Screen.FromControl(this).WorkingArea;
   form.AutoScroll=true;
   form.MinimumSize=Size.Empty;
   form.Size=new Size(Math.Min(form.Width,area.Width-24),Math.Min(form.Height,area.Height-24));
   return form.ShowDialog(this);
  }
  string Prompt(string title,string prompt,string initial){
   using(var form=new InputDialog{Text=title,Prompt=prompt,Value=initial??""})return ShowView(form)==DialogResult.OK?form.Value:null;
  }
  void RequireRepository(){if(repository==null)throw new InvalidOperationException("Add or clone a repository first.");}
  void RequireAccount(){if(api==null)throw new InvalidOperationException("Sign in to Gitea first.");}
  async Task<bool> Work(string message,Func<Task> action,bool refresh,bool loadHistory=false){
   if(busy)return false;busy=true;operation=new CancellationTokenSource();
   int previousReceipt=receiptVersion;
   if(repository!=null)repository.Cancellation=operation.Token;
   SetOperationControls(false);resultDetailsButton.Enabled=false;resultBanner.Visible=false;cancelButton.Enabled=true;cancelButton.Visible=true;operationStatusLabel.Text=message+"...";operationStatusLabel.Visible=false;activityProgress.Visible=false;ShowOperationProgress(message+"...");SetStatus(message);
   bool success=false;
   try{await action();success=true;SetStatus(message+" — done");}
   catch(OperationCanceledException){SetReceipt("Warning","Operation cancelled. Refresh to inspect repository state.",message,null);}
   catch(Exception ex){Error(ex);}
   finally{
    if(repository!=null)repository.Cancellation=CancellationToken.None;
    busy=false;cancelButton.Enabled=false;cancelButton.Visible=false;activityProgress.Visible=false;operationStatusLabel.Visible=false;operationPanel.Visible=false;SetOperationControls(true);resultDetailsButton.Enabled=true;operation.Dispose();operation=null;
   }
   if(refresh&&repository!=null)try{await RefreshRepository(true,true,loadHistory||sidebarTabs.SelectedTab==sidebarHistoryTab);}catch(Exception ex){Error(ex);}
   if(success&&previousReceipt==receiptVersion)SetReceipt("Success",message+" complete",message+" completed successfully.",null);
   return success;
  }
  void SetOperationControls(bool enabled){
   Control[] controls={repositoryPicker,repositoryAddButton,branchBox,fetchButton,pullButton,pushButton,refreshButton,actionsButton,guideButton,
    addButton,newButton,cloneButton,locateButton,removeButton,selectAllButton,selectNoneButton,
    openFileButton,partialButton,stageButton,unstageButton,commitButton,discardButton,resolveButton,emptyEditorButton,emptyExplorerButton,emptyGiteaButton,
    moreHistoryButton,compareButton,historyActionButton,loadPullsButton,createPullButton,
    checkoutPullButton,openPullButton,pullDetailsButton,reviewPullButton,loadReleasesButton,createReleaseButton,openReleaseButton,releaseAssetsButton,publishReleaseButton,accountButton};
   foreach(Control control in controls){
    if(!enabled){operationControls[control]=control.Enabled;control.Enabled=false;}
    else{bool wasEnabled;if(operationControls.TryGetValue(control,out wasEnabled))control.Enabled=wasEnabled;}
   }
   if(enabled){operationControls.Clear();partialButton.Enabled=!hideWhitespaceCheck.Checked;UpdateCommitButton();UpdateConflictControls();}
   mainMenu.Enabled=enabled;
  }
  async void MainForm_Shown(object sender,EventArgs e){
   if(!sessionReady)return;
   string path=InitialRepository??settings.LastRepository;
   if(!string.IsNullOrWhiteSpace(path)&&Directory.Exists(path))await OpenRepository(path);
   else if(!string.IsNullOrWhiteSpace(path)){SetStatus("Saved repository folder is missing. Select it and use Locate... or Remove.");SelectSavedRepository(path);}
   ScanSavedRepositories();
   await CheckPortableGitUpdates();
   CheckUpdates(false);
  }
  async Task CheckPortableGitUpdates(){
   if(!string.IsNullOrWhiteSpace(settings.GitPath)||string.IsNullOrWhiteSpace(settings.GitUpdateFeed)||string.IsNullOrWhiteSpace(settings.UpdatePublicKey))return;
   try{
    activityProgress.Visible=true;statusLabel.Text="Checking portable Git updates...";
    var update=await UpdateService.CheckAsync(settings.GitUpdateFeed,settings.UpdatePublicKey);
    string current=await Task.Run(()=>{
     var runner=new GitRunner(GitPath);
     string output=runner.Run(Environment.CurrentDirectory,new[]{"--version"},null,CancellationToken.None).Output;
     var match=System.Text.RegularExpressions.Regex.Match(output,@"\d+\.\d+\.\d+");
     if(!match.Success)throw new InvalidDataException("Cannot read the installed Git version.");
     return match.Value;
    });
    if(UpdateService.CompareVersions(update.Manifest.Version,current)<=0||settings.GitSkippedVersion==update.Manifest.Version)return;
    DateTime snooze;
    if(DateTime.TryParse(settings.GitSnoozeUntilUtc,out snooze)&&snooze.ToUniversalTime()>DateTime.UtcNow)return;
    using(var dialog=new UpdateForm()){
     dialog.SetPortableGitUpdate(current,update.Manifest);
     var answer=ShowView(dialog);
     if(answer==DialogResult.No){settings.GitSnoozeUntilUtc=DateTime.UtcNow.AddHours(dialog.ReminderHours).ToString("o");store.Save(settings);}
     else if(answer==DialogResult.Ignore){settings.GitSkippedVersion=update.Manifest.Version;store.Save(settings);}
     else if(answer==DialogResult.Yes){
      string currentRepository=repository==null?null:repository.DirectoryPath;
      bool installed=await Work("Updating portable Git",async()=>{
       string folder=Path.Combine(store.Root,"updates",Guid.NewGuid().ToString("N"));
       Directory.CreateDirectory(folder);
       string archive=Path.Combine(folder,"git.zip");
       try{
        await UpdateService.DownloadAsync(update.Manifest,archive,operation.Token);
        await Task.Run(()=>PortableGitInstaller.Install(archive,store.Root,update.Manifest.Version,exe=>{
         string output=new GitRunner(exe).Run(Environment.CurrentDirectory,new[]{"--version"},null,CancellationToken.None).Output;
         return System.Text.RegularExpressions.Regex.IsMatch(output,@"\b"+System.Text.RegularExpressions.Regex.Escape(update.Manifest.Version)+@"(?:\.|\b)");
        }));
       }finally{if(File.Exists(archive))File.Delete(archive);if(Directory.Exists(folder))Directory.Delete(folder);}
      },false);
      if(installed){SetStatus("Portable Git updated to "+update.Manifest.Version);
       if(currentRepository!=null)await OpenRepository(currentRepository);
      }
     }
    }
   }catch(Exception ex){Log("Portable Git update check failed: "+ex.Message);}
   finally{if(!busy)activityProgress.Visible=false;}
  }
  void MainForm_Closing(object sender,FormClosingEventArgs e){
   if(busy){e.Cancel=true;statusLabel.Text="Cancel the current operation before closing.";return;}
   if(watcher!=null)watcher.Dispose();if(watcherTimer!=null)watcherTimer.Dispose();if(refreshAnimationTimer!=null)refreshAnimationTimer.Dispose();
   if(api!=null)api.Dispose();if(sessionReady)SystemEvents.UserPreferenceChanged-=PreferenceChanged;
   if(oldImage.Image!=null)oldImage.Image.Dispose();if(newImage.Image!=null)newImage.Image.Dispose();
  }
  void PreferenceChanged(object sender,UserPreferenceChangedEventArgs e){if(sessionReady&&settings.Theme=="System"&&IsHandleCreated&&!IsDisposed)BeginInvoke(new Action(()=>{if(!IsDisposed)ApplyThemeAndRefreshPreviews();}));}
  internal static bool AutoRefreshDue(long now,long lastChange,long lastRefresh){return now-lastChange>=TimeSpan.FromSeconds(5).Ticks&&now-lastRefresh>=TimeSpan.FromSeconds(15).Ticks;}
  async void Watcher_Tick(object sender,EventArgs e){
   if(!refreshNeeded||busy||refreshing||repository==null||!AutoRefreshDue(DateTime.UtcNow.Ticks,Interlocked.Read(ref lastWatchChangeTicks),Interlocked.Read(ref lastRepositoryRefreshTicks)))return;
   refreshNeeded=false;try{await RefreshRepository(false,false,false);}catch(Exception ex){Log(ex.Message);}
  }
  void QueueRefresh(string fullPath,string root){
   if(repository==null||!string.Equals(repository.DirectoryPath,root,StringComparison.OrdinalIgnoreCase))return;
   string git=Path.Combine(root,".git");
   if(string.Equals(fullPath,git,StringComparison.OrdinalIgnoreCase)||fullPath.StartsWith(git+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))return;
   Interlocked.Exchange(ref lastWatchChangeTicks,DateTime.UtcNow.Ticks);refreshNeeded=true;
  }
  void Watch(string path){
   if(watcher!=null)watcher.Dispose();
   refreshNeeded=false;recentlyDiscarded.Clear();
   watcher=new FileSystemWatcher(path){IncludeSubdirectories=true,NotifyFilter=NotifyFilters.LastWrite|NotifyFilters.FileName|NotifyFilters.DirectoryName};
   watcher.Changed+=(s,e)=>QueueRefresh(e.FullPath,path);watcher.Created+=(s,e)=>QueueRefresh(e.FullPath,path);watcher.Deleted+=(s,e)=>QueueRefresh(e.FullPath,path);watcher.Renamed+=(s,e)=>QueueRefresh(e.FullPath,path);
   watcher.Error+=(s,e)=>{if(repository!=null&&string.Equals(repository.DirectoryPath,path,StringComparison.OrdinalIgnoreCase)){Interlocked.Exchange(ref lastWatchChangeTicks,DateTime.UtcNow.Ticks);refreshNeeded=true;}};watcher.EnableRaisingEvents=true;
  }
  sealed class RepositoryChoice {
   public string Path;public RepositoryTracking Tracking;
   public override string ToString(){return System.IO.Path.GetFileName(Path)+(Directory.Exists(Path)?"":" (missing)")+(Tracking==null||!Tracking.HasUpstream?"":"  |  "+Tracking.Label);}
  }
  void RenderRepositoryList(){
   if(settings==null)return;rendering=true;repositoryList.Items.Clear();repositoryPicker.Items.Clear();
   foreach(string path in settings.Repositories.Where(x=>x.IndexOf(repositorySearch.Text,StringComparison.OrdinalIgnoreCase)>=0)){
    RepositoryTracking tracking;trackedRepositories.TryGetValue(path,out tracking);
    var choice=new RepositoryChoice{Path=path,Tracking=tracking};repositoryList.Items.Add(choice);repositoryPicker.Items.Add(choice);
    if(repository!=null&&string.Equals(path,repository.DirectoryPath,StringComparison.OrdinalIgnoreCase)){repositoryList.SelectedItem=choice;repositoryPicker.SelectedItem=choice;}
   }rendering=false;UpdateRepositoryDropDownWidth();
  }
  void RepositorySearch_Changed(object sender,EventArgs e){RenderRepositoryList();}
  void SelectSavedRepository(string path){
   rendering=true;
   foreach(RepositoryChoice choice in repositoryList.Items)if(string.Equals(choice.Path,path,StringComparison.OrdinalIgnoreCase)){repositoryList.SelectedItem=choice;repositoryPicker.SelectedItem=choice;break;}
   rendering=false;
  }
  async void RepositoryPicker_Changed(object sender,EventArgs e){
   if(rendering||busy)return;var choice=repositoryPicker.SelectedItem as RepositoryChoice;if(choice==null)return;
   if(!Directory.Exists(choice.Path)){SetStatus("Repository folder is missing. Use File > Locate saved repository.");return;}
   await OpenRepository(choice.Path);
  }
  async void SidebarTabs_Changed(object sender,EventArgs e){
   UpdateSidebarNav();
   if(sidebarTabs.SelectedTab==sidebarChangesTab)workspaceTabs.SelectedTab=changesTab;
   else if(sidebarTabs.SelectedTab==sidebarHistoryTab){
    workspaceTabs.SelectedTab=historyTab;
    if(repository!=null){
     if(busy||refreshing)historyRefreshPending=true;
     else try{await RefreshRepository(false,false,true);}catch(Exception ex){Error(ex);}
    }
   }
  }
  void ChangesNav_Click(object sender,EventArgs e){sidebarTabs.SelectedTab=sidebarChangesTab;workspaceTabs.SelectedTab=changesTab;UpdateSidebarNav();}
  void HistoryNav_Click(object sender,EventArgs e){sidebarTabs.SelectedTab=sidebarHistoryTab;workspaceTabs.SelectedTab=historyTab;UpdateSidebarNav();}
  void UpdateSidebarNav(){
   Theme.SetThemeRole(changesNavButton,sidebarTabs.SelectedTab==sidebarChangesTab?"Primary":"Surface");
   Theme.SetThemeRole(historyNavButton,sidebarTabs.SelectedTab==sidebarHistoryTab?"Primary":"Surface");
   Theme.Apply(sidebarNav,settings==null?"System":settings.Theme,PaletteDirectory);
  }
  void WorkspaceTabs_Changed(object sender,EventArgs e){
   if(workspaceTabs.SelectedTab==changesTab&&sidebarTabs.SelectedTab!=sidebarChangesTab)sidebarTabs.SelectedTab=sidebarChangesTab;
   else if(workspaceTabs.SelectedTab==historyTab&&sidebarTabs.SelectedTab!=sidebarHistoryTab)sidebarTabs.SelectedTab=sidebarHistoryTab;
  }
  void ShowPullRequests_Click(object sender,EventArgs e){workspaceTabs.SelectedTab=pullsTab;}
  void ShowReleases_Click(object sender,EventArgs e){workspaceTabs.SelectedTab=releasesTab;}
  async void Repository_Changed(object sender,EventArgs e){
   if(rendering||busy)return;var choice=repositoryList.SelectedItem as RepositoryChoice;
   if(choice==null)return;
   if(!Directory.Exists(choice.Path)){SetStatus("Repository folder is missing. Use Locate... to choose its new location, or Remove to forget it.");return;}
   await OpenRepository(choice.Path);
  }
  async Task<bool> OpenRepository(string path){
   return await Work("Opening repository",async()=>{
    var opened=await Task.Run(()=>{if(!Directory.Exists(path))throw new DirectoryNotFoundException("Repository folder is missing: "+path);var candidate=new GitRepository(path,GitPath);string root=candidate.Execute("rev-parse","--show-toplevel").Trim();return new GitRepository(root,GitPath);});
    if(repository==null||!string.Equals(repository.DirectoryPath,opened.DirectoryPath,StringComparison.OrdinalIgnoreCase)){
     ClearReceipt();rendering=true;try{
      fileList.Items.Clear();changesLabel.Text="Loading changes...";commitButton.Enabled=false;
   history.Clear();graphHistory.Clear();graphRows.Clear();historyList.Items.Clear();historyFilesList.Items.Clear();historyBox.Clear();historyVersion++;
      SetDiff("");lastPreviewFingerprint=null;
     }finally{rendering=false;}
    }
    repository=opened;repository.Runner.AllowExecutableExtensions=settings.TrustedRepositories.Contains(opened.DirectoryPath,StringComparer.OrdinalIgnoreCase);settings.LastRepository=opened.DirectoryPath;
    if(!settings.Repositories.Contains(opened.DirectoryPath,StringComparer.OrdinalIgnoreCase))settings.Repositories.Add(opened.DirectoryPath);
    store.Save(settings);Watch(opened.DirectoryPath);RenderRepositoryList();
   },true,sidebarTabs.SelectedTab==sidebarHistoryTab);
  }
  async void LocateRepository_Click(object sender,EventArgs e){
   var choice=repositoryPicker.SelectedItem as RepositoryChoice;
   if(choice==null){SetStatus("Select a saved repository to locate.");return;}
   string oldPath=choice.Path;
   using(var dialog=new FolderBrowserDialog{Description="Select the repository's current folder",ShowNewFolderButton=false}){
    if(dialog.ShowDialog(this)!=DialogResult.OK)return;
    if(!await OpenRepository(dialog.SelectedPath)){SelectSavedRepository(oldPath);return;}
    try{settings.ReplaceSavedRepository(oldPath,repository.DirectoryPath);store.Save(settings);RenderRepositoryList();SetStatus("Repository location updated. Previous trust was cleared.");}
    catch(Exception ex){Error(ex);}
   }
  }
  void RemoveRepository_Click(object sender,EventArgs e){
   var choice=repositoryPicker.SelectedItem as RepositoryChoice;
   if(choice==null){SetStatus("Select a saved repository to remove.");return;}
   try{
    bool active=repository!=null&&string.Equals(repository.DirectoryPath,choice.Path,StringComparison.OrdinalIgnoreCase);
    settings.RemoveSavedRepository(choice.Path);store.Save(settings);
    if(active)ClearActiveRepository();
    RenderRepositoryList();SetStatus("Removed from recent repositories. Files remain on disk.");
   }catch(Exception ex){Error(ex);}
  }
  void ClearActiveRepository(){
   if(watcher!=null){watcher.Dispose();watcher=null;}refreshNeeded=false;historyRefreshPending=false;repository=null;repositoryHasOrigin=false;repositoryWebUrl=null;lastPreviewFingerprint=null;ClearReceipt();
   UpdateActiveTracking(null);
   rendering=true;
   try{
   fileList.Items.Clear();history.Clear();graphHistory.Clear();graphRows.Clear();historyList.Items.Clear();historyBox.Clear();historyFilesList.Items.Clear();historySubjectLabel.Text="";historyMetaLabel.Text="";historyFullText=null;historySha=null;historyVersion++;
    pullList.DataSource=null;pullList.Items.Clear();releaseList.DataSource=null;releaseList.Items.Clear();
    branchBox.Items.Clear();remoteNameBox.Clear();changesLabel.Text="Working tree";commitButton.Enabled=false;UpdateEmptyState();
    SetDiff("");
    if(oldImage.Image!=null){oldImage.Image.Dispose();oldImage.Image=null;}
    if(newImage.Image!=null){newImage.Image.Dispose();newImage.Image=null;}
   }finally{rendering=false;}
  }
  internal static bool SameChangedFiles(IList<ChangedFile> previous,IList<ChangedFile> current){
   if(previous.Count!=current.Count)return false;
   for(int i=0;i<previous.Count;i++)if(previous[i].Path!=current[i].Path||previous[i].State!=current[i].State||previous[i].OriginalPath!=current[i].OriginalPath)return false;
   return true;
  }
  internal static string PreviewFingerprint(string root,string path){
   if(string.IsNullOrEmpty(root)||string.IsNullOrEmpty(path))return null;
   try{var file=new FileInfo(Path.Combine(root,path));return file.Exists?file.Length+":"+file.LastWriteTimeUtc.Ticks:"missing";}
   catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}
  }
  internal static bool ShouldReloadPreview(string previous,string current,bool explicitRefresh,string displayedFingerprint,string currentFingerprint){
   return explicitRefresh||!string.Equals(previous,current,StringComparison.Ordinal)||
    current!=null&&displayedFingerprint!=null&&currentFingerprint!=null&&!string.Equals(displayedFingerprint,currentFingerprint,StringComparison.Ordinal);
  }
  void UpdateEmptyState(){
   bool empty=repository!=null&&fileList.Items.Count==0;
   emptyState.Visible=empty;diffTabs.Visible=!empty;diffToolbar.Visible=!empty;
   emptyGiteaButton.Enabled=repositoryWebUrl!=null;
  }
  void EmptyActions_Resize(object sender,EventArgs e){
   int width=emptyActions.Controls.Cast<Control>().Sum(x=>x.Width+x.Margin.Horizontal);
   emptyActions.Padding=new Padding(Math.Max(0,(emptyActions.ClientSize.Width-width)/2),0,0,0);
  }
  void Toolbar_Resize(object sender,EventArgs e){
   if(toolbar==null||branchBox==null||repositoryPicker==null)return;
   float scale=Math.Max(1F,CurrentAutoScaleDimensions.Width/AutoScaleDimensions.Width);
   branchBox.Width=(int)Math.Round((toolbar.ClientSize.Width<1000*scale?170:220)*scale);
   int repositorySpace=toolbar.ClientSize.Width-toolbar.Padding.Horizontal-repositoryAddButton.Width-repositoryAddButton.Margin.Horizontal-repositoryPicker.Margin.Horizontal-3;
   repositoryPicker.Width=Math.Max((int)(140*scale),Math.Min((int)(320*scale),repositorySpace));
   UpdateRepositoryDropDownWidth();
   int available=Math.Max(1,toolbar.ClientSize.Width-toolbar.Padding.Horizontal-3),used=0,rows=1;
   foreach(Control control in toolbar.Controls){
    int width=control.Width+control.Margin.Horizontal;
    if(used>0&&used+width>available){rows++;used=0;}
    used+=width;
   }
   int height=toolbar.Padding.Vertical+rows*40;
   if(toolbar.Height!=height)toolbar.Height=height;
  }
  void UpdateRepositoryDropDownWidth(){
   if(repositoryPicker==null)return;
   int width=repositoryPicker.Width;
   foreach(RepositoryChoice choice in repositoryPicker.Items){
    string name=Path.GetFileName(choice.Path)+(Directory.Exists(choice.Path)?"":" (missing)");
    string badge=choice.Tracking==null?"":choice.Tracking.HasUpstream?
     (choice.Tracking.Behind>0?"↓"+choice.Tracking.Behind+"  ":"")+(choice.Tracking.Ahead>0?"↑"+choice.Tracking.Ahead:""):"Local";
    width=Math.Max(width,TextRenderer.MeasureText(name,repositoryPicker.Font).Width+
     (badge.Length==0?0:TextRenderer.MeasureText(badge,repositoryPicker.Font).Width+12)+32);
   }
   repositoryPicker.DropDownWidth=Math.Min(Math.Max(repositoryPicker.Width,width),Math.Max(repositoryPicker.Width,Screen.FromControl(repositoryPicker).WorkingArea.Width-24));
  }
  internal static string CommitActionText(int selected,string branch){
   return selected<=0?"Select files to commit":"Commit "+selected+" "+(selected==1?"file":"files")+" to "+(string.IsNullOrWhiteSpace(branch)?"current branch":branch);
  }
  void UpdateCommitButton(int? checkedCount=null){
   int count=checkedCount??fileList.CheckedItems.Count;
   commitButton.Text=CommitActionText(count,Convert.ToString(branchBox.SelectedItem));
   commitButton.Enabled=repository!=null&&count>0&&!busy;
  }
  void File_ItemCheck(object sender,ItemCheckEventArgs e){
   if(rendering)return;
   int count=fileList.CheckedItems.Count+(e.NewValue==CheckState.Checked?1:0)-(e.CurrentValue==CheckState.Checked?1:0);
   UpdateCommitButton(count);
  }
  async void DiffOptions_Changed(object sender,EventArgs e){
   if(rendering)return;
   partialButton.Enabled=!hideWhitespaceCheck.Checked&&!busy;
   try{await ShowSelectedDiff();}catch(Exception ex){Error(ex);}
  }
  void HistoryButtons_Resize(object sender,EventArgs e){
   if(historyButtons==null)return;
   int required=historyButtons.Padding.Horizontal+historyButtons.Controls.Cast<Control>().Sum(button=>button.Width+button.Margin.Horizontal);
   int height=historyButtons.ClientSize.Width<required?88:48;
   if(historyButtons.Height!=height)historyButtons.Height=height;
  }
  void WorkflowToolbar_Resize(object sender,EventArgs e){
   var bar=sender as FlowLayoutPanel;if(bar==null||bar.ClientSize.Width<100)return;
   int available=bar.ClientSize.Width-bar.Padding.Horizontal,used=0,rows=1;
   foreach(Control control in bar.Controls){int width=control.Width+control.Margin.Horizontal;if(used>0&&used+width>available){rows++;used=0;}used+=width;}
   int height=rows*42+6;if(bar.Height!=height)bar.Height=height;
  }
  void RefreshButton_Paint(object sender,PaintEventArgs e){
   e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   using(var pen=new Pen(refreshing?Color.FromArgb(0,143,203):refreshButton.ForeColor,2F))e.Graphics.DrawArc(pen,new Rectangle(11,(refreshButton.Height-17)/2,17,17),refreshAngle,290F);
  }
  void ViewOnGitea_Click(object sender,EventArgs e){if(repositoryWebUrl!=null)OpenWeb(repositoryWebUrl);}
  async Task RefreshRepository(bool includeMetadata=true,bool reloadDiff=false,bool loadHistory=true){
   if(repository==null)return;
   if(refreshing)return;
   refreshing=true;var repo=repository;
   if(refreshAnimationTimer!=null)refreshAnimationTimer.Start();refreshButton.Invalidate();
   string previousHeading=changesLabel.Text;changesLabel.Text=previousHeading+"  |  Checking changes...";
   try{
   var snapshot=await Task.Run(()=>{
    var files=repo.Status();string gitOperation=repo.OperationInProgress();string branch=includeMetadata?repo.CurrentBranch:null;var branches=includeMetadata?repo.Branches():null;var commits=loadHistory?repo.History(historyLimit):null;var graph=loadHistory?repo.GraphHistory(historyLimit,historyRemote.Checked):null;
    var tracking=includeMetadata?repo.TryExecute(new[]{"rev-list","--left-right","--count","HEAD...@{upstream}"},null,null):null;
    var remote=includeMetadata?repo.TryExecute(new[]{"remote","get-url","origin"},null,null):null;
    return new {Files=files,GitOperation=gitOperation,Branch=branch,Branches=branches,History=commits,Graph=graph,Tracking=tracking==null?null:tracking.ExitCode==0?tracking.Output.Trim():null,Origin=remote==null?null:remote.ExitCode==0?remote.Output.Trim():null};
   });
   if(repository!=repo||IsDisposed)return;
   string selected=(fileList.SelectedItem as ChangedFile)==null?null:((ChangedFile)fileList.SelectedItem).Path;
   rendering=true;try{
   if(!SameChangedFiles(fileList.Items.Cast<ChangedFile>().ToList(),snapshot.Files)){
    var chosen=fileList.CheckedItems.Cast<ChangedFile>().Select(x=>x.Path).ToList();bool hadItems=fileList.Items.Count>0;
    fileList.BeginUpdate();try{
     fileList.Items.Clear();
     foreach(var f in snapshot.Files){int index=fileList.Items.Add(f,!hadItems||chosen.Contains(f.Path));if(f.Path==selected)fileList.SelectedIndex=index;}
     fileList.HorizontalExtent=snapshot.Files.Count==0?0:snapshot.Files.Max(x=>TextRenderer.MeasureText(x.ToString(),fileList.Font).Width)+28;
    }finally{fileList.EndUpdate();}
   }
   changesLabel.Text=snapshot.Files.Count+" changed files";
   if(snapshot.Branches!=null){
    string shownBranch=snapshot.Branch==""?"(detached HEAD)":snapshot.Branch;
    if(branchBox.Items.Count!=snapshot.Branches.Count+(snapshot.Branches.Contains(shownBranch)?0:1)||!snapshot.Branches.All(x=>branchBox.Items.Contains(x))){
     branchBox.Items.Clear();foreach(string b in snapshot.Branches)branchBox.Items.Add(b);
     if(!branchBox.Items.Contains(shownBranch))branchBox.Items.Add(shownBranch);
    }
    if(!Equals(branchBox.SelectedItem,shownBranch))branchBox.SelectedItem=shownBranch;
   }
   UpdateCommitButton();
   if(snapshot.History!=null){history=snapshot.History;graphHistory=snapshot.Graph;historyRefreshPending=false;RenderHistory();}
   if(fileList.SelectedIndex<0&&fileList.Items.Count>0)fileList.SelectedIndex=0;
   }finally{rendering=false;}
   activeGitOperation=snapshot.GitOperation;UpdateConflictControls();
   if(snapshot.Branch!=null){var tracking=RepositoryTracking.Parse(snapshot.Tracking);UpdateActiveTracking(tracking);statusLabel.Text=repo.DirectoryPath+"  |  "+(snapshot.Branch==""?"detached HEAD":snapshot.Branch)+"  |  "+tracking.Label;}
   if(recentlyDiscarded.Count>0){
    int appeared=snapshot.Files.Count(x=>recentlyDiscarded.Contains(x.Path));recentlyDiscarded.Clear();
    if(appeared>0)SetStatus(appeared+" file(s) changed again after discard. Check whether CANoe or another program is writing them.");
   }
   commitButton.Enabled=snapshot.Files.Count>0&&!snapshot.Files.Any(x=>x.IsConflict);
   if(snapshot.Files.Any(x=>x.IsConflict))changesLabel.Text=snapshot.Files.Count+" changed files  |  "+snapshot.Files.Count(x=>x.IsConflict)+" conflicts: select a file and Resolve...";
    if(includeMetadata){
     repositoryHasOrigin=snapshot.Origin!=null;
     if(!repositoryHasOrigin){pushButton.Text="Publish to Gitea";pushButton.Width=160;}
     else pushButton.Width=100;
    if(snapshot.Origin!=null)remoteNameBox.Text=RemoteName(snapshot.Origin);else remoteNameBox.Clear();
    Uri web;repositoryWebUrl=null;
    if(Uri.TryCreate(snapshot.Origin,UriKind.Absolute,out web)&&(web.Scheme=="http"||web.Scheme=="https")&&web.UserInfo==""){
     var builder=new UriBuilder(web){Query="",Fragment=""};builder.Path=builder.Path.TrimEnd('/');
     if(builder.Path.EndsWith(".git",StringComparison.OrdinalIgnoreCase))builder.Path=builder.Path.Substring(0,builder.Path.Length-4);
     repositoryWebUrl=builder.Uri.AbsoluteUri.TrimEnd('/');
    }
   }
   UpdateEmptyState();
   // Background status checks leave an open preview intact. Explicit operations reload it.
   string current=SelectedFile==null?null:SelectedFile.Path;
   string fingerprint=current==null?null:PreviewFingerprint(repo.DirectoryPath,current);
   if(ShouldReloadPreview(selected,current,reloadDiff,lastPreviewFingerprint,fingerprint)){var preview=ShowSelectedDiff();}
   Interlocked.Exchange(ref lastRepositoryRefreshTicks,DateTime.UtcNow.Ticks);
   }finally{
    refreshing=false;if(refreshAnimationTimer!=null)refreshAnimationTimer.Stop();refreshButton.Invalidate();
    if(repository==repo&&changesLabel.Text.EndsWith("  |  Checking changes...",StringComparison.Ordinal))changesLabel.Text=previousHeading;
    if(historyRefreshPending&&!busy&&repository==repo&&sidebarTabs.SelectedTab==sidebarHistoryTab){
     historyRefreshPending=false;RefreshPendingHistory(repo);
    }
   }
  }
  async void RefreshPendingHistory(GitRepository repo){
   if(repository!=repo||IsDisposed)return;
   try{await RefreshRepository(false,false,true);}catch(Exception ex){Log("History refresh unavailable: "+ex.Message);}
  }
  string RemoteName(string origin){
   Uri uri;if(Uri.TryCreate(origin,UriKind.Absolute,out uri)&&(uri.Scheme=="http"||uri.Scheme=="https")){var parts=uri.AbsolutePath.Trim('/').Split('/');if(parts.Length>=2)return parts[parts.Length-2]+"/"+parts[parts.Length-1].Replace(".git","");}
   return remoteNameBox.Text;
  }
  async void Refresh_Click(object sender,EventArgs e){if(repository!=null)try{await RefreshRepository(true,true);}catch(Exception ex){Error(ex);}}
  async void Branch_Changed(object sender,EventArgs e){
   if(rendering||repository==null)return;string target=Convert.ToString(branchBox.SelectedItem);
   if(target.StartsWith("("))return;
   await Work("Switching branch",()=>Task.Run(()=>{if(repository.Status().Count>0)throw new InvalidOperationException("Commit or stash your changes before switching branches.");repository.Execute("checkout",target);}),true,true);
  }
  void UpdateConflictControls(){
   bool conflict=SelectedFile!=null&&SelectedFile.IsConflict;
   bool pending=fileList.Items.Cast<ChangedFile>().Any(x=>x.IsConflict);
   resolveButton.Visible=pending||activeGitOperation!=null;
   resolveButton.Text=pending?"Resolve...":"Continue...";
   resolveButton.Enabled=!busy&&(pending||activeGitOperation!=null);
   stageButton.Enabled=!conflict&&!busy;
   partialButton.Enabled=!conflict&&!busy&&!hideWhitespaceCheck.Checked;
  }
  async void File_Changed(object sender,EventArgs e){if(!rendering&&!busy)try{UpdateConflictControls();await ShowSelectedDiff();}catch(Exception ex){Error(ex);}}
  ChangedFile SelectedFile {get{return fileList.SelectedItem as ChangedFile;}}
  async Task ShowSelectedDiff(){
   var file=SelectedFile;var repo=repository;if(file==null||repo==null){diffVersion++;lastPreviewFingerprint=null;SetDiff("");if(oldImage.Image!=null){oldImage.Image.Dispose();oldImage.Image=null;}if(newImage.Image!=null){newImage.Image.Dispose();newImage.Image=null;}return;}
   string path=file.Path;int version=++diffVersion;lastPreviewFingerprint=PreviewFingerprint(repo.DirectoryPath,path);SetDiff("Loading diff for "+path+"...");
   try{
    await Task.Delay(120);
    if(version!=diffVersion||repository!=repo||SelectedFile==null||SelectedFile.Path!=path)return;
    bool hideWhitespace=hideWhitespaceCheck.Checked,moreContext=moreContextCheck.Checked;
    var data=await Task.Run(()=>repo.Diff(path,false,hideWhitespace,moreContext?20:3));
    if(version==diffVersion&&repository==repo&&SelectedFile!=null&&SelectedFile.Path==path){
     if(data.Contains("Binary files ")&&data.Contains(" differ"))data="Binary file: a line-by-line code comparison is unavailable. Open the file externally.\n\n"+data;
     if(file.IsConflict)data="CONFLICT: Review both sides before continuing the merge or rebase. Open the file in your editor, or choose Resolve... to keep one side. After reviewing, select Mark resolved.\n\n"+data;
     SetDiff(string.IsNullOrEmpty(data)?hideWhitespace?"No non-whitespace changes. Turn off Hide whitespace to review the full diff.":"No text diff available. This file may be changing again; refresh to inspect its current state.":data);
     await ShowImages(repo,path);
    }
   }catch(Exception ex){
    if(version==diffVersion&&repository==repo&&SelectedFile!=null&&SelectedFile.Path==path){SetDiff("Diff unavailable: "+GitException.Redact(ex.Message));Log("Diff preview: "+ex.Message);}
   }
  }
  void SetDiff(string text){
   var lines=(text??"").Replace("\r\n","\n").Split('\n');
   string display=string.Join("\n",lines.Take(1500));
   if(display.Length>256*1024)display=display.Substring(0,256*1024);
   if(lines.Length>1500||(text!=null&&display.Length<text.Length))display+="\n[Preview truncated — open this file externally.]";
   diffBox.Text=display;
   var left=new StringBuilder();var right=new StringBuilder();
   var removed=new List<Tuple<int,int>>();var added=new List<Tuple<int,int>>();
   foreach(string line in display.Split('\n')){
    if(line.StartsWith("---")||line.StartsWith("+++")){left.Append(line).Append('\n');right.Append(line).Append('\n');}
    else if(line.StartsWith("-")){int start=left.Length;left.Append(line.Substring(1)).Append('\n');right.Append('\n');if(removed.Count<300)removed.Add(Tuple.Create(start,Math.Max(1,line.Length-1)));}
    else if(line.StartsWith("+")){int start=right.Length;right.Append(line.Substring(1)).Append('\n');left.Append('\n');if(added.Count<300)added.Add(Tuple.Create(start,Math.Max(1,line.Length-1)));}
    else{left.Append(line).Append('\n');right.Append(line).Append('\n');}
   }
   oldDiffBox.Text=left.ToString();newDiffBox.Text=right.ToString();
   int offset=0;bool dark=settings!=null&&ThemeProvider.IsDark(settings.Theme);
   foreach(var change in removed){oldDiffBox.Select(change.Item1,change.Item2);oldDiffBox.SelectionBackColor=dark?Color.FromArgb(88,45,53):Color.FromArgb(255,222,224);}
   foreach(var change in added){newDiffBox.Select(change.Item1,change.Item2);newDiffBox.SelectionBackColor=dark?Color.FromArgb(37,82,62):Color.FromArgb(219,245,226);}
   oldDiffBox.Select(0,0);newDiffBox.Select(0,0);
   foreach(string line in display.Split('\n').Take(300)){
    if(line.Length>0&&(line[0]=='+'||line[0]=='-')){diffBox.Select(offset,line.Length);diffBox.SelectionColor=line[0]=='+'?(dark?Color.LightGreen:Color.DarkGreen):(dark?Color.Salmon:Color.Firebrick);}
    offset+=line.Length+1;
   }diffBox.Select(0,0);
  }
  async Task ShowImages(GitRepository repo,string path){
   if(oldImage.Image!=null){oldImage.Image.Dispose();oldImage.Image=null;}if(newImage.Image!=null){newImage.Image.Dispose();newImage.Image=null;}
   if(!new[]{".png",".jpg",".jpeg",".gif",".bmp"}.Contains(Path.GetExtension(path).ToLowerInvariant()))return;
   try{
    var images=await Task.Run(()=>{
     byte[] previous=null,current=null;var before=repo.TryExecute(new[]{"show","HEAD:"+path},null,null);if(before.ExitCode==0)previous=before.Bytes;
     string full=Path.Combine(repo.DirectoryPath,path);if(File.Exists(full)&&new FileInfo(full).Length<8*1024*1024)current=File.ReadAllBytes(full);
     return new[]{previous,current};
    });
    if(SelectedFile==null||SelectedFile.Path!=path||repository!=repo)return;
    oldImage.Image=DecodeImage(images[0]);newImage.Image=DecodeImage(images[1]);
   }catch(Exception ex){Log("Image preview: "+ex.Message);}
  }
  static Image DecodeImage(byte[] bytes){if(bytes==null)return null;using(var stream=new MemoryStream(bytes))using(var image=Image.FromStream(stream))return new Bitmap(image);}
  void SelectAll_Click(object sender,EventArgs e){for(int i=0;i<fileList.Items.Count;i++)fileList.SetItemChecked(i,true);}
  void SelectNone_Click(object sender,EventArgs e){for(int i=0;i<fileList.Items.Count;i++)fileList.SetItemChecked(i,false);}
  async void Commit_Click(object sender,EventArgs e){
   if(repository==null)return;string[] paths=fileList.CheckedItems.Cast<ChangedFile>().Select(x=>x.Path).ToArray();string summary=summaryBox.Text,body=descriptionBox.Text;
   string sha=null;var repo=repository;
   if(await Work("Committing selected files",()=>Task.Run(()=>{var current=operation;sha=repo.CommitSelected(paths,summary,body,(done,total,phase)=>ReportCommitProgress(current,done,total,phase));}),true,true)){
    summaryBox.Clear();descriptionBox.Clear();
    SetReceipt("Commit","Committed "+sha.Substring(0,7)+" - "+summary.Trim(),"Commit: "+sha+"\r\nSummary: "+summary.Trim()+"\r\nDescription: "+(string.IsNullOrWhiteSpace(body)?"(none)":body)+"\r\nFiles:\r\n"+string.Join("\r\n",paths),sha);
   }
  }
  async void Partial_Click(object sender,EventArgs e){
   try{
    if(hideWhitespaceCheck.Checked)throw new InvalidOperationException("Turn off Hide whitespace before selecting lines for a partial commit.");
    RequireRepository();var file=SelectedFile;if(file==null)throw new InvalidOperationException("Select a changed text file.");
    if(string.IsNullOrWhiteSpace(summaryBox.Text))throw new InvalidOperationException("Enter a commit summary first.");
    string path=file.Path,summary=summaryBox.Text,body=descriptionBox.Text;string patch=await Task.Run(()=>repository.Diff(path,false));
    using(var form=new PatchForm()){
     form.SetPatch(patch);if(ShowView(form)!=DialogResult.OK)return;string selection=form.SelectedPatch;
     string sha=null;var repo=repository;
     if(await Work("Committing selected hunks",()=>Task.Run(()=>{sha=repo.CommitPatch(path,selection,summary,body);}),true,true)){
      summaryBox.Clear();descriptionBox.Clear();
      SetReceipt("Commit","Committed "+sha.Substring(0,7)+" - "+summary.Trim(),"Commit: "+sha+"\r\nSummary: "+summary.Trim()+"\r\nDescription: "+(string.IsNullOrWhiteSpace(body)?"(none)":body)+"\r\nFile: "+path,sha);
     }
    }
   }catch(Exception ex){Error(ex);}
  }
  async void Stage_Click(object sender,EventArgs e){if(repository!=null&&SelectedFile!=null){string path=SelectedFile.Path;await Work("Staging file",()=>Task.Run(()=>repository.Execute("add","-A","--",path)),true);}}
  async void Unstage_Click(object sender,EventArgs e){if(repository!=null&&SelectedFile!=null){string path=SelectedFile.Path;await Work("Unstaging file",()=>Task.Run(()=>repository.HasHead?repository.Execute("reset","HEAD","--",path):repository.Execute("rm","--cached","--",path)),true);}}
  async void Resolve_Click(object sender,EventArgs e){
   if(repository==null||busy)return;
   try{
    var file=SelectedFile!=null&&SelectedFile.IsConflict?SelectedFile:fileList.Items.Cast<ChangedFile>().FirstOrDefault(x=>x.IsConflict);
    if(file==null){
     string kind=repository.OperationInProgress();if(kind==null){await RefreshRepository(false,true,false);return;}
     var menu=new ContextMenuStrip();
     foreach(var item in new[]{new[]{"Continue "+kind,"continue"},new[]{"Abort "+kind,"abort"}}){var option=new ToolStripMenuItem(item[0]){Tag=item[1]};option.Click+=ConflictOperation_Click;menu.Items.Add(option);}
     menu.Closed+=(source,args)=>BeginInvoke((Action)(()=>menu.Dispose()));menu.Show(resolveButton,new Point(0,resolveButton.Height));return;
    }
    var repo=repository;ConflictPreview preview=await Task.Run(()=>repo.PreviewConflict(file.Path));
    if(repo!=repository||busy)return;
    if(SelectedFile!=file)fileList.SelectedItem=file;
    using(var dialog=new ConflictDialog(preview,activeGitOperation)){
     if(ShowView(dialog)!=DialogResult.OK)return;
     if(repo!=repository||SelectedFile==null||SelectedFile.Path!=preview.Path)return;
     // The existing operation keeps recovery copies and requires explicit confirmation.
     ResolveChoice_Click(new ToolStripMenuItem(){Tag=dialog.Choice},EventArgs.Empty);
    }
   }catch(Exception ex){Error(ex);}
  }
  async void ConflictOperation_Click(object sender,EventArgs e){
   try{
    if(repository==null||busy)return;
    var repo=repository;string kind=repo.OperationInProgress();if(kind==null)return;
    string choice=Convert.ToString(((ToolStripItem)sender).Tag);
    if(choice=="continue"&&repo.Status().Any(x=>x.IsConflict))throw new InvalidOperationException("Resolve and stage all conflicting files before continuing.");
    if(!Confirm((choice=="abort"?"Abort ":"Continue ")+kind+"?\n\nReview the repository state after this action."))return;
    await Work((choice=="abort"?"Aborting ":"Continuing ")+kind,()=>Task.Run(()=>{
     if(choice=="abort")repo.Execute(kind,"--abort");
     else if(kind=="merge")repo.Execute("-c","core.editor=true","commit","--no-edit");
     else repo.Execute("-c","core.editor=true",kind,"--continue");
    }),true,true);
   }catch(Exception ex){Error(ex);}
  }
  async void ResolveChoice_Click(object sender,EventArgs e){
   try{
    string choice=Convert.ToString(((ToolStripItem)sender).Tag);
    if(repository==null||SelectedFile==null||!SelectedFile.IsConflict)return;
    if(choice=="open"){OpenFile_Click(sender,e);return;}
    string path=SelectedFile.Path;
    string explanation=choice=="stage"?"Mark this file resolved and stage its current contents? Review it first: Git will no longer track unresolved conflict stages after staging.":
     choice=="ours"?"Replace this file with Git's ours version (stage 2)? During a rebase, ours is the upstream side. Review the file afterward, then select Mark resolved.":
     "Replace this file with Git's theirs version (stage 3)? During a rebase, theirs is the commit being replayed. Review the file afterward, then select Mark resolved.";
    if(!Confirm(explanation+"\n\n"+path+"\n\nA recovery copy of the current file and conflict stages will be saved."))return;
    var repo=repository;
    string recovery=Path.Combine(store.Root,"recovery",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N"));
    if(await Work(choice=="stage"?"Marking conflict resolved":"Choosing conflict version",()=>Task.Run(()=>repo.ResolveConflict(path,choice,recovery)),true))
     SetReceipt("Success",choice=="stage"?"Resolved "+path+". Continue the merge or rebase when all conflicts are resolved.":"Selected version for "+path+". Review it, then mark resolved.","Recovery: "+recovery+"\r\nFile: "+path,null);
   }catch(Exception ex){Error(ex);}
  }
  async void Discard_Click(object sender,EventArgs e){
   if(repository==null)return;
   var files=fileList.CheckedItems.Cast<ChangedFile>().ToArray();
   if(files.Length==0&&SelectedFile!=null)files=new[]{SelectedFile};
   if(files.Length==0){SetStatus("Select changed files to discard.");return;}
   string[] paths=files.Select(x=>x.Path).ToArray();
   string shown=string.Join("\n",paths.Take(10).Select(x=>"• "+x));
   if(paths.Length>10)shown+="\n... and "+(paths.Length-10)+" more";
   if(!Confirm("Discard changes in "+paths.Length+" file(s)?\n\n"+shown+"\n\nRecovery copies are saved before any file is replaced or removed."))return;
   var repo=repository;DiscardResult result=null;
   bool succeeded=await Work("Discarding "+paths.Length+" file(s) with recovery",()=>Task.Run(()=>{result=repo.DiscardWithRecovery(paths,Path.Combine(store.Root,"recovery",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N")));}),false);
   if(succeeded&&result!=null){
    Log("Recovery copy: "+result.RecoveryDirectory);
    recentlyDiscarded=new HashSet<string>(paths,StringComparer.OrdinalIgnoreCase);
    // Show the operation's verified status immediately, while the full refresh runs.
    var remaining=new HashSet<string>(result.RemainingPaths,StringComparer.OrdinalIgnoreCase);
    rendering=true;
    try{
     for(int i=fileList.Items.Count-1;i>=0;i--){var changed=fileList.Items[i] as ChangedFile;if(changed!=null&&paths.Contains(changed.Path,StringComparer.OrdinalIgnoreCase)&&!remaining.Contains(changed.Path))fileList.Items.RemoveAt(i);}
     changesLabel.Text=fileList.Items.Count+" changed files";
     if(fileList.Items.Count==0){diffVersion++;SetDiff("");}
    }finally{rendering=false;}
    if(result.RemainingPaths.Count>0)SetStatus(result.RemainingPaths.Count+" file(s) remain changed after discard. Another program may be writing them; recovery: "+result.RecoveryDirectory);
    else SetStatus("Discarded "+paths.Length+" file(s). Recovery: "+result.RecoveryDirectory);
   }
   if(repository==repo)try{await RefreshRepository(false,true,false);}catch(Exception ex){Error(ex);}
  }
  void RenderHistory(){
   string selected=(historyList.SelectedItem as CommitInfo)==null?null:((CommitInfo)historyList.SelectedItem).Sha;
   bool wasRendering=rendering;rendering=true;
   try{
    historyList.BeginUpdate();try{
     historyList.Items.Clear();graphRows.Clear();var lanes=new List<string>();var laneColors=new Dictionary<string,int>();int nextColor=0;
     foreach(var item in (historyViews.SelectedTab==historyGraphPage?graphHistory:history).Where(x=>(x.Subject+" "+x.Author+" "+x.Sha+" "+string.Join(" ",x.Labels??new string[0])).IndexOf(historySearch.Text,StringComparison.OrdinalIgnoreCase)>=0)){
      int column=lanes.IndexOf(item.Sha);if(column<0){column=lanes.Count;lanes.Add(item.Sha);laneColors[item.Sha]=nextColor++;}
      var before=lanes.ToArray();var beforeColors=before.Select(x=>laneColors[x]).ToArray();int nodeColor=laneColors[item.Sha];lanes.RemoveAt(column);
      var parents=item.Parents??new string[0];int insert=column;
      for(int i=0;i<parents.Length;i++)if(!lanes.Contains(parents[i])){lanes.Insert(Math.Min(insert++,lanes.Count),parents[i]);laneColors[parents[i]]=i==0?nodeColor:nextColor++;}
      var after=lanes.ToArray();graphRows.Add(new GraphRow{Before=before,BeforeColors=beforeColors,After=after,AfterColors=after.Select(x=>laneColors[x]).ToArray(),Column=column,NodeColor=nodeColor,Parents=parents});historyList.Items.Add(item);
     }
     if(selected!=null)foreach(CommitInfo item in historyList.Items)if(item.Sha==selected){historyList.SelectedItem=item;break;}
    }finally{historyList.EndUpdate();}
    ConfigureHistoryGraphLayout();
   }finally{rendering=wasRendering;}
  }
  void HistorySearch_Changed(object sender,EventArgs e){if(!rendering)RenderHistory();}
  async void HistoryRemote_Changed(object sender,EventArgs e){if(repository!=null&&!busy)try{await RefreshRepository(false,false,true);}catch(Exception ex){Error(ex);}}
  void ConfigureHistoryGraphLayout(){
   bool full=historyViews.SelectedTab==historyGraphPage&&historyGraphAllLanes.Checked;
   historyList.HorizontalScrollbar=full;
   historyList.HorizontalExtent=full?Math.Max(historyList.ClientSize.Width,12+graphRows.Select(r=>Math.Max(r.Before.Length,r.After.Length)).DefaultIfEmpty(0).Max()*16+300):0;
  }
  void HistoryGraphAllLanes_Changed(object sender,EventArgs e){ConfigureHistoryGraphLayout();historyList.Invalidate();}
  void HistoryView_Changed(object sender,EventArgs e){
   bool graph=historyViews.SelectedTab==historyGraphPage;
   historyGraphAllLanes.Visible=graph;
   var page=graph?historyGraphPage:historyListPage;
   if(historyList.Parent!=page){historyList.Parent=page;historyList.Dock=DockStyle.Fill;}
   historyList.DrawMode=graph?DrawMode.OwnerDrawFixed:DrawMode.Normal;
   historyList.ItemHeight=graph?Math.Max(36,TextRenderer.MeasureText("Ag",historyList.Font).Height*2+7):Math.Max(16,TextRenderer.MeasureText("Ag",historyList.Font).Height);
   historyList.DrawItem-=HistoryGraph_DrawItem;if(graph)historyList.DrawItem+=HistoryGraph_DrawItem;
   RenderHistory();
   historyList.Invalidate();
  }
  static Color GraphColor(int lane){return graphColors[lane%graphColors.Length];}
  void HistoryGraph_DrawItem(object sender,DrawItemEventArgs e){
   if(e.Index<0||e.Index>=graphRows.Count)return;
   var row=graphRows[e.Index];var commit=(CommitInfo)historyList.Items[e.Index];bool selected=(e.State&DrawItemState.Selected)!=0;
   var background=selected?SystemColors.Highlight:historyList.BackColor;var foreground=selected?SystemColors.HighlightText:historyList.ForeColor;
   using(var brush=new SolidBrush(background))e.Graphics.FillRectangle(brush,e.Bounds);
   bool full=historyGraphAllLanes.Checked;int step=16,left=e.Bounds.Left+12,mid=e.Bounds.Top+e.Bounds.Height/2;
   int graphWidth=Math.Min(150,Math.Max(84,e.Bounds.Width/3));
   var graphState=e.Graphics.Save();
   if(!full)e.Graphics.SetClip(new Rectangle(e.Bounds.Left,e.Bounds.Top,graphWidth,e.Bounds.Height));
   Func<int,int> x=column=>left+column*step;
   foreach(string lane in row.Before){int from=Array.IndexOf(row.Before,lane);int to=Array.IndexOf(row.After,lane);
    using(var pen=new Pen(GraphColor(row.BeforeColors[from]),2)){
     e.Graphics.DrawLine(pen,x(from),e.Bounds.Top,x(from),mid);
     if(to>=0)e.Graphics.DrawLine(pen,x(from),mid,x(to),e.Bounds.Bottom);
    }
   }
   foreach(string parent in row.Parents){int to=Array.IndexOf(row.After,parent);if(to<0)continue;
    using(var pen=new Pen(GraphColor(row.AfterColors[to]),2))e.Graphics.DrawLine(pen,x(row.Column),mid,x(to),e.Bounds.Bottom);
   }
   using(var brush=new SolidBrush(GraphColor(row.NodeColor)))e.Graphics.FillEllipse(brush,x(row.Column)-5,mid-5,10,10);
   if(row.Parents.Length>1)using(var pen=new Pen(foreground,1.5f))e.Graphics.DrawEllipse(pen,x(row.Column)-6,mid-6,12,12);
   e.Graphics.Restore(graphState);
   if(!full){
    int hidden=Math.Max(0,Math.Max(row.Before.Length,row.After.Length)-(graphWidth-12)/step);
    if(hidden>0){
     var badge=new Rectangle(e.Bounds.Left+graphWidth-36,e.Bounds.Top+2,34,17);
     using(var brush=new SolidBrush(background))e.Graphics.FillRectangle(brush,badge);
     TextRenderer.DrawText(e.Graphics,"+"+hidden,historyList.Font,badge,foreground,TextFormatFlags.Right|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
    }
   }
   int labelX=full?left+Math.Max(4,Math.Max(row.Before.Length,row.After.Length))*step+8:e.Bounds.Left+graphWidth+8;
   string labels=commit.Labels==null?"":string.Join("  ",commit.Labels);
   int right=full?Math.Max(e.Bounds.Right,e.Bounds.Left+historyList.HorizontalExtent):e.Bounds.Right;
   int width=Math.Max(0,right-labelX-4);
   if(labels.Length>0)TextRenderer.DrawText(e.Graphics,labels,historyList.Font,new Rectangle(labelX,e.Bounds.Top+1,width,e.Bounds.Height/2),selected?foreground:GraphColor(row.NodeColor),TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine);
   string title=commit.Subject+"  "+commit.Sha.Substring(0,7);
   TextRenderer.DrawText(e.Graphics,title,historyList.Font,new Rectangle(labelX,labels.Length>0?mid:e.Bounds.Top+2,width,labels.Length>0?e.Bounds.Height/2:e.Bounds.Height-4),foreground,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine);
   e.DrawFocusRectangle();
  }
  void SetHistoryContent(string text){
   string normalized=(text??"").Replace("\r\n","\n");if(normalized.Length>256*1024)normalized=normalized.Substring(0,256*1024)+"\n[Preview truncated.]";
   historyBox.Text=normalized;
   bool dark=historyBox.BackColor.GetBrightness()<0.5f;int offset=0;
   foreach(string line in normalized.Split('\n').Take(600)){
    if(line.Length>0&&(line[0]=='+'||line[0]=='-')&&!line.StartsWith("+++",StringComparison.Ordinal)&&!line.StartsWith("---",StringComparison.Ordinal)){
     historyBox.Select(offset,Math.Min(line.Length,historyBox.TextLength-offset));
     historyBox.SelectionBackColor=line[0]=='+'?(dark?Color.FromArgb(31,76,53):Color.FromArgb(219,245,226)):(dark?Color.FromArgb(91,42,50):Color.FromArgb(255,222,224));
    }
    offset+=line.Length+1;
   }
   historyBox.Select(0,0);
  }
  async void History_Changed(object sender,EventArgs e){
   if(rendering||busy||repository==null||historyList.SelectedItem==null)return;var commit=(CommitInfo)historyList.SelectedItem;var repo=repository;int version=++historyVersion;
   historySubjectLabel.Text=commit.Subject;historyMetaLabel.Text=commit.Author+"  |  "+commit.Date+"  |  "+commit.Sha;
   try{
     var detail=await Task.Run(()=>repo.LoadHistoryDetail(commit.Sha));
    if(version!=historyVersion||repository!=repo||IsDisposed)return;
     historySha=commit.Sha;historyFullText=detail.Text+"\r\n"+detail.Files.Length+" changed file(s). Select a file on the left to view its diff."+(detail.Files.Length>500?"\r\nShowing the first 500 files.":"");rendering=true;
     try{historyFilesList.Items.Clear();historyFilesList.Items.Add("Commit details");foreach(string path in detail.Files.Take(500))historyFilesList.Items.Add(path);historyFilesList.SelectedIndex=0;}
    finally{rendering=false;}
     SetHistoryContent(historyFullText);
   }catch(Exception ex){if(version==historyVersion)Error(ex);}
  }
  async void HistoryFiles_Changed(object sender,EventArgs e){
   if(rendering||repository==null||historyFilesList.SelectedIndex<0||historySha==null)return;
   if(historyFilesList.SelectedIndex==0){historyVersion++;SetHistoryContent(historyFullText);return;}
   string path=Convert.ToString(historyFilesList.SelectedItem),sha=historySha;var repo=repository;int version=++historyVersion;
    try{string text=await Task.Run(()=>repo.Execute("show","--no-ext-diff","--no-textconv","--format=","--patch",sha,"--",repo.ValidatePath(path)));if(version==historyVersion&&repo==repository)SetHistoryContent(text);}
    catch(Exception ex){if(version==historyVersion){ex=MeaningfulError(ex);if(ex.Message.IndexOf("output exceeded the display limit",StringComparison.OrdinalIgnoreCase)>=0){SetHistoryContent("This file's diff exceeds the display limit. Open it in your editor to inspect its contents.");Log(ex.Message);}else Error(ex);}}
  }
  async void MoreHistory_Click(object sender,EventArgs e){historyLimit=Math.Min(2000,historyLimit+200);await Work("Loading history",()=>Task.FromResult(0),true,true);}
  async void Compare_Click(object sender,EventArgs e){
   try{RequireRepository();var selected=historyList.SelectedItems.Cast<CommitInfo>().ToArray();if(selected.Length!=2)throw new InvalidOperationException("Select two commits using Ctrl, then Compare.");string a=selected[1].Sha,b=selected[0].Sha;await Work("Comparing commits",async()=>{SetHistoryContent(await Task.Run(()=>repository.Execute("diff","--no-ext-diff","--no-textconv",a,b,"--")));},false);}catch(Exception ex){Error(ex);}
  }
  async void AddRepository_Click(object sender,EventArgs e){using(var dialog=new RepositoryDialog()){if(ShowView(dialog)==DialogResult.OK)await OpenRepository(dialog.TargetPath);}}
  async void NewRepository_Click(object sender,EventArgs e){using(var dialog=new CreateRepositoryDialog()){
   if(ShowView(dialog)!=DialogResult.OK)return;var options=dialog.Options;
   if(await Work("Creating repository",()=>Task.Run(()=>RepositoryCreation.Create(options,GitPath)),false))await OpenRepository(Path.Combine(options.ParentPath,options.Name));
  }}
  async void CloneRepository_Click(object sender,EventArgs e){using(var dialog=new CloneRepositoryDialog()){
   if(api!=null)dialog.LoadRepositories=()=>api.RepositoriesAsync();
   if(ShowView(dialog)!=DialogResult.OK)return;string path=dialog.TargetPath,url=dialog.RemoteUrl;
   if(dialog.GitHubToken.Length>0)githubCredential=new SessionCredential{ServerUrl="https://github.com/",Username=dialog.GitHubUsername,Secret=dialog.GitHubToken,IsToken=true};
   if(await Work("Cloning repository",()=>Task.Run(()=>{using(var broker=CreateBroker(url)){
    var env=broker==null?null:broker.EnvironmentFor(AskPassPath);var current=operation;string lastPhase=null;int lastPercent=-1;
    GitRepository.Clone(url,path,new GitRunner(GitPath),env,current.Token,line=>{
     GitTransferProgress progress;if(!GitTransferProgress.TryParse(line,out progress))return;
     int percent=(int)progress.Percent;if(progress.Phase==lastPhase&&percent==lastPercent)return;
     lastPhase=progress.Phase;lastPercent=percent;ReportTransferProgress(current,progress);
    });
   }}),false))await OpenRepository(path);
  }}
  string AskPassPath {get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"DqtGit.AskPass.exe");}}
  bool SetGitHubCredentials(){
   using(var dialog=new GitHubCredentialDialog{Username=githubCredential==null?"":githubCredential.Username}){
    if(ShowView(dialog)!=DialogResult.OK)return false;
    githubCredential=new SessionCredential{ServerUrl="https://github.com/",Username=dialog.Username,Secret=dialog.Token,IsToken=true};
    SetStatus("GitHub credentials available for this session. Retry Push.");return true;
   }
  }
  CredentialBroker CreateBroker(string url){
   Uri uri;
   if(Uri.TryCreate(url,UriKind.Absolute,out uri)&&(uri.Scheme=="http"||uri.Scheme=="https")){
    if(credential!=null&&CredentialBroker.IsInScope(credential.ServerUrl,url))return new CredentialBroker(credential,url);
    if(githubCredential!=null&&CloneRepositoryDialog.IsGitHubUrl(url))return new CredentialBroker(githubCredential,url);
   }
   return null;
  }
  async Task<bool> NetworkOperation(string name,string[] args,string successMessage=null){
   if(repository==null)return false;
   string output=null;var repo=repository;
   if(args.Length>0&&args[0]=="push"&&githubCredential==null){
    var pushRemote=repo.TryExecute(new[]{"remote","get-url","--push","origin"},null,null);
    if(pushRemote.ExitCode==0&&CloneRepositoryDialog.IsGitHubUrl(pushRemote.Output.Trim())&&!SetGitHubCredentials())return false;
   }
   bool success=await Work(name,()=>Task.Run(()=>{
    string url=(args.Length>0&&args[0]=="push"?repository.Execute("remote","get-url","--push","origin"):repository.Execute("remote","get-url","origin")).Trim();GitRepository.ValidateRemote(url);
    using(var broker=CreateBroker(url)){
     repository.NetworkEnvironment=broker==null?null:broker.EnvironmentFor(AskPassPath);
     try{
      if(args.Length>0&&args[0]=="push"){
       var current=operation;string lastPhase=null;int lastPercent=-1;
       output=repo.NetworkWithProgress(new[]{"push","--progress"}.Concat(args.Skip(1)),line=>{
        GitTransferProgress progress;if(!GitTransferProgress.TryParse(line,out progress))return;
        int percent=(int)progress.Percent;
        if(progress.Phase==lastPhase&&percent==lastPercent)return;
        lastPhase=progress.Phase;lastPercent=percent;ReportTransferProgress(current,progress);
       });
      }else output=repo.Network(args);
      Log(output);
     }finally{repo.NetworkEnvironment=null;}
    }
   }),true,args.Length>0&&args[0]=="pull");
   if(success&&repository==repo){
    string kind=args.Length>0&&args[0]=="push"?"Push":name;
    string message=successMessage??name+" completed";
    if(kind=="Push"&&output!=null&&output.IndexOf("Everything up-to-date",StringComparison.OrdinalIgnoreCase)>=0)message="Origin is already up to date";
    SetReceipt(kind,message,(successMessage??name)+"\r\n\r\n"+(string.IsNullOrWhiteSpace(output)?"Git reported success with no additional output.":output),null);
   }
   return success;
  }
  async void Fetch_Click(object sender,EventArgs e){await NetworkOperation("Fetching",new[]{"fetch","--prune","origin"});}
  async void Pull_Click(object sender,EventArgs e){await NetworkOperation("Pulling (fast-forward only)",new[]{"pull","--ff-only","origin"});}
  async void Push_Click(object sender,EventArgs e){
   if(repository==null)return;
    if(!repositoryHasOrigin){Publish_Click(sender,e);return;}
   string branch=repository.CurrentBranch;
   if(branch==""){MessageBox.Show(this,"Create or switch to a branch before pushing.");return;}
   if((branch=="main"||branch=="master")&&!Confirm("Push directly to "+branch+" on origin?\nYour server's branch protection still applies."))return;
   string shortSha=await Task.Run(()=>repository.Execute("rev-parse","--short","HEAD").Trim());
   await NetworkOperation("Pushing",new[]{"push","--set-upstream","origin","HEAD"},"Pushed "+branch+" ("+shortSha+") to origin");
  }
  async void Publish_Click(object sender,EventArgs e){
   try{
    RequireRepository();
    await Task.Run(()=>repository.ValidatePublishReady());
    RequireAccount();
    GiteaOrganization[] organizations;bool organizationsUnavailable=false;
    try{organizations=await api.CreatableOrganizationsAsync();}
    catch(Exception ex){Log("Could not verify organization permissions: "+ex.Message);organizations=new GiteaOrganization[0];organizationsUnavailable=true;}
    string name,owner;bool isPrivate;
    var visibilityResult=repository.TryExecute(new[]{"config","--local","--get","giteam.publishVisibility"},null,null);
    string preferredVisibility=visibilityResult.ExitCode==0&&visibilityResult.Output.Trim()=="Public"?"Public":"Private";
    using(var dialog=new PublishRepositoryDialog()){
     dialog.Configure(credential.Username,Path.GetFileName(repository.DirectoryPath),organizations,preferredVisibility);
     if(organizationsUnavailable)dialog.SetOrganizationError();
     Theme.Apply(dialog,settings.Theme,PaletteDirectory);
     if(dialog.ShowDialog(this)!=DialogResult.OK)return;
     name=dialog.RepositoryName;owner=dialog.Organization;isPrivate=dialog.IsPrivate;
    }
    string visibility=isPrivate?"private":"PUBLIC";
    if(!Confirm("Create a "+visibility+" Gitea repository at "+(owner??credential.Username)+"/"+name+" and set this repository's origin to it?"+(isPrivate?"":"\n\nPublic repositories can be viewed by anyone who can access this Gitea server.")))return;
     var repo=repository;GiteaRepository created=null;
     if(await Work("Creating remote repository",async()=>{await Task.Run(()=>repo.ValidatePublishReady());created=owner==null?await api.CreateRepositoryAsync(name,isPrivate):await api.CreateOrganizationRepositoryAsync(owner,name,isPrivate);GitRepository.ValidateRemote(created.clone_url);await Task.Run(()=>repo.Execute("remote","add","origin",created.clone_url));},true)&&repo==repository){
      repositoryHasOrigin=true;pushButton.Text="Push";pushButton.Width=100;
      SetReceipt("Published",(isPrivate?"Private":"Public")+" Gitea repository created: "+created.full_name+"  |  Push your branch next.","Gitea repository: "+created.html_url+"\r\nVisibility: "+(isPrivate?"Private":"Public")+"\r\nOrigin: "+created.clone_url+"\r\nNext: Push your current branch.",null);
     }
   }catch(Exception ex){Error(ex);}
  }
  void Account_Click(object sender,EventArgs e){
   if(credential!=null){
    if(!Confirm("Sign out of "+credential.Username+" on this computer?\nAn issued token remains valid on Gitea until revoked in Gitea Settings > Applications."))return;
    credentialStore.Clear();credential=null;if(api!=null)api.Dispose();api=null;accountButton.Text="Sign in to Gitea";return;
   }
   using(var dialog=new LoginForm{ServerUrl=settings.ServerUrl}){
    dialog.SetRememberedUsers(settings.RememberedGiteaUsers);
    if(ShowView(dialog)!=DialogResult.OK)return;credential=dialog.Credential;api=new GiteaClient(credential);settings.ServerUrl=credential.ServerUrl;settings.RememberGiteaUser(credential.ServerUrl,credential.Username);store.Save(settings);
    if(dialog.Remember)credentialStore.Save(credential);accountButton.Text=credential.Username+" / Sign out";SetStatus("Signed in to Gitea as "+credential.Username);
   }
  }
  void Settings_Click(object sender,EventArgs e){
   using(var dialog=new SettingsForm()){dialog.SetSettings(settings);if(ShowView(dialog)!=DialogResult.OK)return;settings=dialog.Value;store.Save(settings);ApplyThemeAndRefreshPreviews();}
  }
  async void Actions_Click(object sender,EventArgs e){
   try{
    RequireRepository();
    using(var dialog=new ActionDialog()){
     var selected=historyList.SelectedItem as CommitInfo;dialog.Target=workspaceTabs.SelectedTab==historyTab&&selected!=null?selected.Sha:"";
     if(ShowView(dialog)!=DialogResult.OK)return;
     string action=dialog.Operation,target=dialog.Target,extra=dialog.Extra;
     if(action=="Trust repository extensions"||action=="Disable repository extensions"){
      bool trust=action=="Trust repository extensions";
      if(trust&&!Confirm("Allow Git hooks and locally configured filters in this repository to execute external programs?\nReview configuration and hooks before trusting it.\n\n"+repository.DirectoryPath))return;
      settings.TrustedRepositories.RemoveAll(x=>string.Equals(x,repository.DirectoryPath,StringComparison.OrdinalIgnoreCase));if(trust)settings.TrustedRepositories.Add(repository.DirectoryPath);
      repository.Runner.AllowExecutableExtensions=trust;store.Save(settings);SetStatus(trust?"Repository extensions explicitly trusted.":"Repository hooks and local filters disabled.");return;
     }
     if(action=="Push tags"){await NetworkOperation("Pushing tags",new[]{"push","origin","--tags"});return;}
     if(action=="Set GitHub credentials"){
      string url=repository.Execute("remote","get-url","--push","origin").Trim();
      if(!CloneRepositoryDialog.IsGitHubUrl(url))throw new InvalidOperationException("This repository does not push to a GitHub HTTPS URL.");
      SetGitHubCredentials();return;
     }
     if(action=="Clear GitHub credentials"){githubCredential=null;SetStatus("GitHub credentials cleared from this session.");return;}
     if(action=="Delete remote tag"){
      var tag=GitRepository.ValidateTagName(target);repository.Execute("check-ref-format","refs/tags/"+tag);
      if(!Confirm("Delete remote tag '"+tag+"' from origin? This changes the remote and cannot be undone by this action."))return;
      await NetworkOperation("Deleting remote tag "+tag,new[]{"push","origin","--delete","refs/tags/"+tag});return;
     }
     if(action=="Track LFS pattern"){
      if(!Confirm("Track '"+target+"' with Git LFS in this repository? Review and commit .gitattributes afterward."))return;
      var repo=repository;string output=null;
      if(await Work("Tracking LFS pattern",()=>Task.Run(()=>{output=repo.TrackLfs(target);}),true))using(var details=new WorkflowDetailsDialog("LFS tracking",output))ShowView(details);
      return;
     }
     if(action=="Open shell"){Process.Start(new ProcessStartInfo("cmd.exe"){WorkingDirectory=repository.DirectoryPath,UseShellExecute=true});return;}
     if(action=="Engineering profile"){string profile=Prompt("Engineering profile","Enter one profile exactly:\n"+string.Join("\n",EngineeringProfiles.Names),"CANoe / vTESTstudio");if(profile==null)return;string preview=EngineeringProfiles.Preview(profile.Trim());if(Confirm("Create engineering metadata and .gitignore?\n\n"+preview))await Work("Applying engineering profile",()=>Task.Run(()=>EngineeringProfiles.Apply(repository.DirectoryPath,profile.Trim())),true);return;}
     if(action=="Edit ignore rules"){
      string path=Path.Combine(repository.DirectoryPath,".gitignore"),current=File.Exists(path)?File.ReadAllText(path):"";
      string updated=Prompt("Edit .gitignore","Review rules before saving. Source/config files should remain visible.",current);
      if(updated!=null)await Work("Saving ignore rules",()=>Task.Run(()=>SettingsStore.WriteAtomic(path,updated)),true);return;
     }
     if(!Confirm("Run '"+action+"'?\nTarget: "+target+"\nInspect the resulting changes before pushing."))return;
     await Work(action,async()=>{string output=await Task.Run(()=>RunAction(action,target,extra));if(!string.IsNullOrWhiteSpace(output)){historyBox.Text=output;workspaceTabs.SelectedTab=historyTab;}},true);
    }
   }catch(Exception ex){Error(ex);}
  }
  string RunAction(string action,string target,string extra){
   switch(action){
    case "Create branch":repository.Execute("check-ref-format","--branch",target);return repository.Execute("checkout","-b",target);
    case "Rename current branch":repository.Execute("check-ref-format","--branch",target);return repository.Execute("branch","-m",target);
    case "Delete local branch":return repository.Execute("branch","-d","--",target);
    case "Merge branch":return repository.SafeHistory("merge",target);
    case "Rebase onto branch":return repository.SafeHistory("rebase",target);
    case "Continue merge":return repository.Execute("-c","core.editor=true","commit","--no-edit");
    case "Abort merge":return repository.Execute("merge","--abort");
    case "Continue rebase":return repository.Execute("-c","core.editor=true","rebase","--continue");
    case "Abort rebase":return repository.Execute("rebase","--abort");
    case "Cherry-pick commit":return repository.SafeHistory("cherry-pick",target);
    case "Continue cherry-pick":return repository.Execute("-c","core.editor=true","cherry-pick","--continue");
    case "Abort cherry-pick":return repository.Execute("cherry-pick","--abort");
    case "Revert commit":return repository.SafeHistory("revert",target);
    case "Undo last commit":return repository.SafeHistory("reset","HEAD^");
    case "Reset to commit (mixed)":return repository.SafeHistory("reset",target);
    case "Amend last message":
     if(string.IsNullOrWhiteSpace(extra))throw new InvalidOperationException("Enter the amended commit message in the second value.");
     if(repository.Status().Count>0)throw new InvalidOperationException("Commit or stash changes before amending.");
     return repository.Execute("commit","--amend","--only","-m",extra);
    case "Save stash":return repository.Execute("stash","push","--include-untracked","-m",string.IsNullOrWhiteSpace(extra)?"DQT work in progress":extra);
    case "Apply stash":return repository.Execute("stash","apply",repository.ValidStash(target));
    case "Apply stash with staged state":return repository.ApplyStashWithIndex(target);
    case "Show stash details":return repository.StashPreview(target);
    case "Pop stash":return repository.Execute("stash","pop",repository.ValidStash(target));
    case "Drop stash":return repository.Execute("stash","drop",repository.ValidStash(target));
    case "Create tag":return repository.Execute("tag","-a",target,"-m",string.IsNullOrWhiteSpace(extra)?target:extra);
    case "Delete local tag":return repository.Execute("tag","-d","--",target);
     case "Set origin URL":GitRepository.ValidateRemote(target);return repository.TryExecute(new[]{"remote","get-url","origin"},null,null).ExitCode==0?repository.Execute("remote","set-url","origin",target):repository.Execute("remote","add","origin",target);
    case "Set Git identity":if(string.IsNullOrWhiteSpace(target)||string.IsNullOrWhiteSpace(extra))throw new InvalidOperationException("Target=name; second value=email.");repository.Execute("config","user.name",target);return repository.Execute("config","user.email",extra.Trim());
    case "Show stashes":return repository.Execute("stash","list");
    case "Show tags":return repository.Execute("tag","--list","-n");
    case "Show remotes":return repository.Execute("remote","-v");
    case "File history":return repository.Execute("log","--follow","--stat","--",repository.ValidatePath(target));
    case "Check out commit":if(repository.Status().Count>0)throw new InvalidOperationException("Commit or stash first.");return repository.Execute("checkout","--detach",repository.Execute("rev-parse","--verify","--end-of-options",target+"^{commit}").Trim());
    case "Show LFS status":return repository.Execute("lfs","status");
    case "Show LFS tracked patterns":return repository.Execute("lfs","track");
    case "Initialize LFS for this repository":return repository.Execute("lfs","install","--local");
    case "Update submodules":return repository.Network("submodule","update","--init","--recursive");
    default:throw new InvalidOperationException("Action is unavailable.");
   }
  }
  async void LoadPulls_Click(object sender,EventArgs e){try{RequireAccount();string name=remoteNameBox.Text.Trim();await Work("Loading pull requests",async()=>{pullList.DataSource=await api.PullRequestsAsync(name);},false);}catch(Exception ex){Error(ex);}}
  async void CreatePull_Click(object sender,EventArgs e){
   try{RequireRepository();RequireAccount();string name=remoteNameBox.Text.Trim(),head=repository.CurrentBranch;string target=Prompt("Pull request","Target branch:","main");if(string.IsNullOrWhiteSpace(target))return;string title=Prompt("Pull request","Pull request title:","");if(string.IsNullOrWhiteSpace(title))return;string body=Prompt("Pull request","Description:","");if(body==null)return;
    await Work("Creating pull request",async()=>{var pr=await api.CreatePullRequestAsync(name,head,target.Trim(),title.Trim(),body);SetStatus("Created pull request #"+pr.number);},false);
   }catch(Exception ex){Error(ex);}
  }
  async void CheckoutPull_Click(object sender,EventArgs e){
   try{RequireRepository();var pr=pullList.SelectedItem as GiteaPullRequest;if(pr==null)return;if(repository.Status().Count>0)throw new InvalidOperationException("Commit or stash before checking out a pull request.");string branch="pr-"+pr.number;
    if(await NetworkOperation("Fetching pull request",new[]{"fetch","origin","refs/pull/"+pr.number+"/head:refs/heads/"+branch}))
     await Work("Checking out pull request",()=>Task.Run(()=>repository.Execute("checkout",branch)),true);
   }catch(Exception ex){Error(ex);}
  }
  void OpenPull_Click(object sender,EventArgs e){var pr=pullList.SelectedItem as GiteaPullRequest;if(pr!=null)OpenWeb(pr.html_url);}
  async void PullDetails_Click(object sender,EventArgs e){
   try{
    RequireAccount();var selected=pullList.SelectedItem as GiteaPullRequest;if(selected==null)throw new InvalidOperationException("Select a pull request first.");
    string repoName=remoteNameBox.Text.Trim();GiteaPullRequest pull=null;GiteaPullFile[] files=null;GiteaPullReview[] reviews=null;GiteaCombinedStatus checks=null;string unavailable=null;
    if(!await Work("Loading pull request details",async()=>{
     pull=await api.PullRequestAsync(repoName,selected.number);files=await api.PullFilesAsync(repoName,selected.number);reviews=await api.PullReviewsAsync(repoName,selected.number);
     if(pull.head!=null&&!string.IsNullOrWhiteSpace(pull.head.sha))try{checks=await api.PullChecksAsync(repoName,pull.head.sha);}catch(InvalidOperationException ex){unavailable=ex.Message;}
    },false))return;
    var report=new StringBuilder("#"+pull.number+"  "+pull.title+"\r\nState: "+pull.state+"\r\nHead: "+(pull.head==null?"(unavailable)":pull.head.sha)+"\r\n\r\n"+(pull.body??"")+"\r\n\r\nChanged files ("+files.Length+"):\r\n");
    foreach(var file in files.Take(100))report.AppendLine("  "+file.status+"  +"+file.additions+" -"+file.deletions+"  "+file.filename);
    if(files.Length>100)report.AppendLine("  ... open this PR on Gitea to see the rest");
    report.AppendLine("\r\nReviews ("+reviews.Length+"):");foreach(var review in reviews.Take(40))report.AppendLine("  "+(review.user==null?"(unknown)":review.user.login)+"  "+review.state+"  "+review.body);
    report.AppendLine("\r\nChecks: "+(checks==null?(unavailable??"No head commit is available."):checks.state));
    if(checks!=null&&checks.statuses!=null)foreach(var item in checks.statuses.Take(40))report.AppendLine("  "+item.context+"  "+item.state+"  "+item.description);
    using(var dialog=new WorkflowDetailsDialog("Pull request #"+pull.number,report.ToString()))ShowView(dialog);
   }catch(Exception ex){Error(ex);}
  }
  void ReviewPull_Click(object sender,EventArgs e){
   try{RequireAccount();if(!(pullList.SelectedItem is GiteaPullRequest))throw new InvalidOperationException("Select a pull request first.");
    var menu=new ContextMenuStrip();foreach(var entry in new[]{new[]{"Comment","COMMENT"},new[]{"Approve","APPROVED"},new[]{"Request changes","REQUEST_CHANGES"}}){var item=new ToolStripMenuItem(entry[0]){Tag=entry[1]};item.Click+=SubmitReview_Click;menu.Items.Add(item);}
    menu.Closed+=(source,args)=>BeginInvoke((Action)(()=>menu.Dispose()));menu.Show(reviewPullButton,new Point(0,reviewPullButton.Height));
   }catch(Exception ex){Error(ex);}
  }
  async void SubmitReview_Click(object sender,EventArgs e){
   try{
    RequireAccount();var selected=pullList.SelectedItem as GiteaPullRequest;if(selected==null)return;
    string eventName=Convert.ToString(((ToolStripItem)sender).Tag);
    string body=Prompt("Review pull request #"+selected.number,"Review comment (required for comment or request changes):","");if(body==null)return;
    if(string.IsNullOrWhiteSpace(body)&&eventName!="APPROVED")throw new InvalidOperationException("Enter a review comment.");
    if(!Confirm("Submit '"+eventName+"' review for PR #"+selected.number+"? Review the complete changes before submitting."))return;
    string repoName=remoteNameBox.Text.Trim();await Work("Submitting PR review",async()=>{await api.SubmitPullReviewAsync(repoName,selected.number,eventName,body);},false);
   }catch(Exception ex){Error(ex);}
  }
  async void LoadReleases_Click(object sender,EventArgs e){try{RequireAccount();string name=remoteNameBox.Text.Trim();await Work("Loading releases",async()=>{releaseList.DataSource=await api.ReleasesAsync(name);},false);}catch(Exception ex){Error(ex);}}
  async void CreateRelease_Click(object sender,EventArgs e){
   try{RequireAccount();string name=remoteNameBox.Text.Trim();string tag=Prompt("Draft release","Tag to release (push the tag first):","v1.0.0");if(string.IsNullOrWhiteSpace(tag))return;string title=Prompt("Draft release","Release title:",tag.Trim());if(title==null)return;string notes=Prompt("Draft release","Release notes:","");if(notes==null)return;await Work("Creating draft release",async()=>{await api.CreateReleaseAsync(name,tag.Trim(),title,notes,true);},false);}catch(Exception ex){Error(ex);}
  }
  void OpenRelease_Click(object sender,EventArgs e){var release=releaseList.SelectedItem as GiteaRelease;if(release!=null)OpenWeb(release.html_url);}
  void ReleaseAssets_Click(object sender,EventArgs e){
   try{
    RequireAccount();var release=releaseList.SelectedItem as GiteaRelease;if(release==null)throw new InvalidOperationException("Select a release first.");
    var menu=new ContextMenuStrip();foreach(var entry in new[]{new[]{"View assets","list"},new[]{"Upload asset...","upload"}}){var item=new ToolStripMenuItem(entry[0]){Tag=entry[1]};item.Click+=ReleaseAssetChoice_Click;menu.Items.Add(item);}
    menu.Closed+=(source,args)=>BeginInvoke((Action)(()=>menu.Dispose()));menu.Show(releaseAssetsButton,new Point(0,releaseAssetsButton.Height));
   }catch(Exception ex){Error(ex);}
  }
  async void ReleaseAssetChoice_Click(object sender,EventArgs e){
   try{
    RequireAccount();var release=releaseList.SelectedItem as GiteaRelease;if(release==null)return;
    string repoName=remoteNameBox.Text.Trim(),choice=Convert.ToString(((ToolStripItem)sender).Tag);
    if(choice=="list"){
     GiteaReleaseAsset[] assets=null;if(!await Work("Loading release assets",async()=>{assets=await api.ReleaseAssetsAsync(repoName,release.id);},false))return;
     string text=release.tag_name+"  "+release.name+"\r\n\r\n"+(release.body??"")+"\r\n\r\nAssets ("+assets.Length+"):\r\n"+string.Join("\r\n",assets.Select(a=>"  "+a.name+"  ("+a.size+" bytes)"));
     using(var dialog=new WorkflowDetailsDialog("Release "+release.tag_name,text))ShowView(dialog);return;
    }
    using(var picker=new OpenFileDialog{Title="Choose a release asset"}){
     if(picker.ShowDialog(this)!=DialogResult.OK)return;
     string filename=picker.FileName;if(!Confirm("Upload '"+Path.GetFileName(filename)+"' to release "+release.tag_name+" on Gitea?"))return;
     await Work("Uploading release asset",async()=>{await api.UploadReleaseAssetAsync(repoName,release.id,filename);},false);
    }
   }catch(Exception ex){Error(ex);}
  }
  async void PublishRelease_Click(object sender,EventArgs e){
   try{
    RequireAccount();var release=releaseList.SelectedItem as GiteaRelease;if(release==null||!release.draft)throw new InvalidOperationException("Select a draft release first.");
    if(!Confirm("Publish draft release '"+release.tag_name+"' on Gitea? This makes it visible according to repository permissions."))return;
    string repoName=remoteNameBox.Text.Trim();if(await Work("Publishing release",async()=>{await api.PublishReleaseAsync(repoName,release);},false))LoadReleases_Click(sender,e);
   }catch(Exception ex){Error(ex);}
  }
  void OpenWeb(string url){try{var uri=new Uri(url);if((uri.Scheme!="http"&&uri.Scheme!="https")||uri.UserInfo!="")throw new InvalidOperationException("Invalid web URL.");Process.Start(new ProcessStartInfo(uri.AbsoluteUri){UseShellExecute=true});}catch(Exception ex){Error(ex);}}
  void OpenFolder_Click(object sender,EventArgs e){try{RequireRepository();Process.Start(new ProcessStartInfo("explorer.exe",GitRunner.Quote(repository.DirectoryPath)){UseShellExecute=true});}catch(Exception ex){Error(ex);}}
  void OpenEditor_Click(object sender,EventArgs e){try{RequireRepository();OpenEditor(repository.DirectoryPath);}catch(Exception ex){Error(ex);}}
  void OpenFile_Click(object sender,EventArgs e){try{RequireRepository();if(SelectedFile!=null)OpenEditor(Path.Combine(repository.DirectoryPath,repository.ValidatePath(SelectedFile.Path)));}catch(Exception ex){Error(ex);}}
  void OpenEditor(string path){
   if(string.IsNullOrWhiteSpace(settings.EditorPath)){Process.Start(new ProcessStartInfo(path){UseShellExecute=true});return;}
   Process.Start(new ProcessStartInfo(settings.EditorPath,GitRunner.Quote(path)){UseShellExecute=false,WorkingDirectory=repository.DirectoryPath});
  }
  void Diagnostics_Click(object sender,EventArgs e){
   using(var dialog=new SaveFileDialog{Filter="Diagnostic report (*.txt)|*.txt",FileName="DQTGit-diagnostics-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".txt"}){
    if(dialog.ShowDialog(this)!=DialogResult.OK)return;
     var report=new StringBuilder("GITeam - Gitea Manager "+UpdateService.CurrentVersion+"\r\nOS: "+Environment.OSVersion+"\r\nCLR: "+Environment.Version+"\r\n");
    try{report.AppendLine("Git: "+new GitRunner(GitPath).Run(Environment.CurrentDirectory,new[]{"--version"},null,CancellationToken.None).Output.Trim());}catch(Exception ex){report.AppendLine(ex.Message);}
    report.AppendLine("Account session: "+(credential==null?"signed out":"present; secret excluded"));report.AppendLine(string.Join("\r\n",log));string text=report.ToString();if(credential!=null)text=text.Replace(credential.Secret,"[redacted]");File.WriteAllText(dialog.FileName,GitException.Redact(text),new UTF8Encoding(false));SetStatus("Diagnostic report saved.");
   }
  }
  void CheckUpdates_Click(object sender,EventArgs e){CheckUpdates(true);}
  async void CheckUpdates(bool manual){
   try{
    if(!sessionReady||busy)return;
    if(string.IsNullOrWhiteSpace(settings.UpdateFeed)||string.IsNullOrWhiteSpace(settings.UpdatePublicKey)){if(manual)MessageBox.Show(this,"Update feed is not configured. Set a signed feed URL and trusted public key in Settings, or use a manual package.","Updates");return;}
    activityProgress.Visible=true;statusLabel.Text="Checking for updates...";
    var update=await UpdateService.CheckAsync(settings.UpdateFeed,settings.UpdatePublicKey);
    if(UpdateService.CompareVersions(update.Manifest.Version,UpdateService.CurrentVersion)<=0){if(manual)MessageBox.Show(this,"You have the current configured version.");return;}
    if(!manual&&!UpdateService.ShouldNotify(settings,update.Manifest.Version,DateTime.UtcNow))return;
    if(!manual&&!UpdateService.CurrentVersion.Contains("-")&&update.Manifest.Version.Contains("-"))return;
    using(var dialog=new UpdateForm()){
     dialog.SetUpdate(update.Manifest);DialogResult answer=ShowView(dialog);
     if(answer==DialogResult.No){settings.SnoozeUntilUtc=DateTime.UtcNow.AddHours(dialog.ReminderHours).ToString("o");store.Save(settings);}
     else if(answer==DialogResult.Ignore){settings.SkippedVersion=update.Manifest.Version;store.Save(settings);}
     else if(answer==DialogResult.Yes)await InstallUpdate(update);
    }
   }catch(Exception ex){Log("Update check failed: "+ex.Message);if(manual)Error(ex);}
   finally{if(!busy)activityProgress.Visible=false;}
  }
  async Task InstallUpdate(UpdateCheck update){
   if(!UpdateService.AutomaticInstallationEnabled)throw new InvalidOperationException("Automatic installation is disabled in this preview. Use the manual package.");
   if(repository!=null&&repository.Status().Count>0){MessageBox.Show(this,"Commit or stash changes before updating. Your working files have not been modified.");return;}
   bool ready=await Work("Downloading verified update",async()=>{
    string root=Path.Combine(store.Root,"updates",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
    string archive=Path.Combine(root,"package.zip"),manifest=Path.Combine(root,"manifest.json"),key=Path.Combine(root,"public-key.xml");
    await UpdateService.DownloadAsync(update.Manifest,archive,operation.Token);
    File.WriteAllText(manifest,update.Envelope);File.WriteAllText(key,settings.UpdatePublicKey);
    string source=AppDomain.CurrentDomain.BaseDirectory;string updater=Path.Combine(root,"DqtGit.Updater.exe");
    File.Copy(Path.Combine(source,"DqtGit.Updater.exe"),updater);File.Copy(Path.Combine(source,"DqtGit.Core.dll"),Path.Combine(root,"DqtGit.Core.dll"));
    string arguments=string.Join(" ",new[]{archive,manifest,key,source,Process.GetCurrentProcess().Id.ToString(),store.Root}.Select(GitRunner.Quote));
    Process.Start(new ProcessStartInfo(updater,arguments){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=root});
   },false);
   if(ready)Close();
  }
  void Cancel_Click(object sender,EventArgs e){if(operation!=null)operation.Cancel();}
  void Exit_Click(object sender,EventArgs e){Close();}
 }
}
