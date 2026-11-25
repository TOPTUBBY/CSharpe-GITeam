using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using DqtGit.Core;

namespace DqtGit.Wpf {
 // Repository entry points share a single dialog, like the Add menu in Desktop.
 public sealed class RepositoryActionDialog : Window {
  readonly string gitPath;
  readonly TabControl tabs=new TabControl();
  readonly TextBox cloneUrl=new TextBox();
  readonly TextBox cloneParent=new TextBox();
  readonly TextBox cloneName=new TextBox();
  readonly TextBox createName=new TextBox();
  readonly TextBox createParent=new TextBox();
  readonly TextBox createDescription=new TextBox();
  readonly ComboBox createIgnore=new ComboBox();
  readonly ComboBox createLicense=new ComboBox();
  readonly ComboBox createVisibility=new ComboBox();
  readonly CheckBox createReadme=new CheckBox {Content="Initialize with a README",IsChecked=true};
  readonly TextBox existingPath=new TextBox();
  readonly TextBlock message=new TextBlock {TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
  readonly ProgressBar progress=new ProgressBar {Width=90,Height=8,IsIndeterminate=true,Visibility=Visibility.Collapsed,VerticalAlignment=VerticalAlignment.Center};
  readonly Button accept=new Button {MinWidth=92,Margin=new Thickness(5,0,0,0)};
  readonly Button cancel=new Button {Content="Cancel",MinWidth=80,Margin=new Thickness(5,0,0,0)};
  CancellationTokenSource cloneCancel;
  bool busy;
  public string SelectedPath {get;private set;}

  public RepositoryActionDialog(string gitPath,WpfTheme theme,int initialTab) {
   this.gitPath=gitPath;
   Title="Add repository - GITeam";Width=590;Height=490;MinWidth=470;MinHeight=340;
   WindowStartupLocation=WindowStartupLocation.CenterOwner;
   FontFamily=new System.Windows.Media.FontFamily("Segoe UI");FontSize=13;
   Background=theme.Background;Foreground=theme.Text;
   var root=new DockPanel {Margin=new Thickness(14)};Content=root;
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
   tabs.ItemContainerStyle=theme.TabStyle();root.Children.Add(tabs);
   string defaultParent=Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
   cloneParent.Text=defaultParent;createParent.Text=defaultParent;
   createIgnore.ItemsSource=RepositoryTemplates.Ignores;createIgnore.SelectedIndex=0;
   createLicense.ItemsSource=RepositoryTemplates.Licenses;createLicense.SelectedIndex=0;
   createVisibility.ItemsSource=new[]{"Private","Public"};createVisibility.SelectedIndex=0;
   foreach(var box in new[]{cloneUrl,cloneParent,cloneName,createName,createParent,createDescription,existingPath})theme.Apply(box);
   foreach(var box in new[]{createIgnore,createLicense,createVisibility})theme.Apply(box);
   theme.Apply(createReadme);
   tabs.Items.Add(new TabItem {Header="Clone URL",Content=CloneForm(theme)});
   tabs.Items.Add(new TabItem {Header="Create new",Content=CreateForm(theme)});
   tabs.Items.Add(new TabItem {Header="Add existing",Content=ExistingForm(theme)});
   tabs.SelectedIndex=Math.Max(0,Math.Min(2,initialTab));
   tabs.SelectionChanged+=(s,e)=>{if(e.Source==tabs)UpdateActionLabel();};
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
  void AddField(Panel panel,string title,Control input,WpfTheme theme,bool withBrowse=false) {
   panel.Children.Add(new TextBlock {Text=title,Foreground=theme.Text,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,9,0,4)});
   if(!withBrowse){panel.Children.Add(input);return;}
   var row=new DockPanel();DockPanel.SetDock(row, Dock.Top);
   var browse=BrowseButton((TextBox)input,theme);DockPanel.SetDock(browse,Dock.Right);row.Children.Add(browse);
   row.Children.Add(input);panel.Children.Add(row);
  }
  ScrollViewer Form(Panel content){return new ScrollViewer {Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Padding=new Thickness(8,8,8,0)};}
  UIElement CloneForm(WpfTheme theme) {
   var fields=new StackPanel();
   fields.Children.Add(new TextBlock {Text="Clone a repository from its HTTPS or SSH URL.",Foreground=theme.Muted,TextWrapping=TextWrapping.Wrap});
   AddField(fields,"Repository URL",cloneUrl,theme);
   AddField(fields,"Local parent folder",cloneParent,theme,true);
   AddField(fields,"Folder name (optional; inferred from URL)",cloneName,theme);
   fields.Children.Add(new TextBlock {Text="Private remotes that require a credential prompt are not connected in this preview yet.",Foreground=theme.Muted,Margin=new Thickness(0,14,0,0),TextWrapping=TextWrapping.Wrap});
   return Form(fields);
  }
  UIElement CreateForm(WpfTheme theme) {
   var fields=new StackPanel();
   AddField(fields,"Repository name",createName,theme);
   AddField(fields,"Local parent folder",createParent,theme,true);
   AddField(fields,"Description",createDescription,theme);
   fields.Children.Add(createReadme);
   AddField(fields,"Git ignore template",createIgnore,theme);
   AddField(fields,"License",createLicense,theme);
   AddField(fields,"Visibility when published",createVisibility,theme);
   fields.Children.Add(new TextBlock {Text="Create is local; publishing happens separately.",Foreground=theme.Muted,Margin=new Thickness(0,8,0,0)});
   return Form(fields);
  }
  UIElement ExistingForm(WpfTheme theme) {
   var fields=new StackPanel();
   fields.Children.Add(new TextBlock {Text="Select a folder that already contains a Git repository.",Foreground=theme.Muted,TextWrapping=TextWrapping.Wrap});
   AddField(fields,"Local repository",existingPath,theme,true);
   return Form(fields);
  }
  void UpdateActionLabel(){accept.Content=tabs.SelectedIndex==0?"Clone":tabs.SelectedIndex==1?"Create":"Add repository";message.Text="";}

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
    if(tabs.SelectedIndex==2) {
     if(string.IsNullOrWhiteSpace(existingPath.Text))throw new ArgumentException("Choose an existing repository folder.");
     string path=Path.GetFullPath(existingPath.Text.Trim());
     if(!Directory.Exists(path))throw new DirectoryNotFoundException("Choose an existing repository folder.");
     SelectedPath=path;DialogResult=true;return;
    }
    if(tabs.SelectedIndex==1) {
     var options=new RepositoryCreationOptions {Name=createName.Text.Trim(),ParentPath=createParent.Text.Trim(),
      Description=createDescription.Text.Trim(),InitializeReadme=createReadme.IsChecked==true,
      IgnoreTemplate=Convert.ToString(createIgnore.SelectedItem),License=Convert.ToString(createLicense.SelectedItem),
      Visibility=Convert.ToString(createVisibility.SelectedItem)};
     busy=true;tabs.IsEnabled=false;accept.IsEnabled=false;message.Text="Creating repository...";progress.Visibility=Visibility.Visible;
     var repo=await Task.Run(()=>RepositoryCreation.Create(options,gitPath));
     SelectedPath=repo.DirectoryPath;busy=false;DialogResult=true;return;
    }
    string url=cloneUrl.Text.Trim(),parent=cloneParent.Text.Trim();
    string name=CloneFolderName(url,cloneName.Text);
    if(!Directory.Exists(parent))throw new DirectoryNotFoundException("Choose an existing local parent folder.");
    string target=Path.Combine(Path.GetFullPath(parent),name);
    if(Directory.Exists(target)||File.Exists(target))throw new IOException("Destination already exists: "+target);
    cloneCancel=new CancellationTokenSource();
    busy=true;tabs.IsEnabled=false;accept.IsEnabled=false;progress.Visibility=Visibility.Visible;
    message.Text="Cloning repository...";
    var runner=new GitRunner(gitPath){TimeoutMilliseconds=10*60*1000};
    await Task.Run(()=>GitRepository.Clone(url,target,runner,null,cloneCancel.Token));
    SelectedPath=target;busy=false;DialogResult=true;
   }catch(Exception ex){message.Text=ex is OperationCanceledException?"Clone cancelled. Check the destination folder before retrying.":ex.Message;}
   finally {busy=false;tabs.IsEnabled=true;accept.IsEnabled=true;progress.Visibility=Visibility.Collapsed;
    if(cloneCancel!=null){cloneCancel.Dispose();cloneCancel=null;}}
  }
 }
}
