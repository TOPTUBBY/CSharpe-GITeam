using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DqtGit.Core;

namespace DqtGit.Wpf {
 // Only the Gitea account has a persistent sign-in; GitHub push tokens are per operation.
 public sealed class AccountDialog : Window {
  readonly TextBox server=new TextBox();readonly ComboBox user=new ComboBox {IsEditable=true,IsTextSearchEnabled=true};
  readonly PasswordBox secret=new PasswordBox();readonly TextBox otp=new TextBox();
  readonly CheckBox token=new CheckBox {Content="Use an access token",IsChecked=false};
  readonly CheckBox remember=new CheckBox {Content="Remember username and password for 1 hour"};
  readonly CheckBox allowHttp=new CheckBox {Content="Allow unencrypted HTTP for this server"};
  readonly TextBlock message=new TextBlock {TextWrapping=TextWrapping.Wrap};
  readonly Button signIn=new Button {Content="Sign in",MinWidth=96};
  public SessionCredential Credential {get;private set;}
  public bool SignOutRequested {get;private set;}
  public bool Remember {get{return remember.IsChecked==true;}}
  public AccountDialog(WpfTheme theme,string defaultServer,IEnumerable<string> previousUsers=null,bool signedIn=false) {
   Title="Sign in to Gitea - GITeam";MinWidth=440;MinHeight=460;
   var area=SystemParameters.WorkArea;
   Width=area.Width>0?Math.Min(560,Math.Max(MinWidth,area.Width-24)):560;
   Height=area.Height>0?Math.Min(520,Math.Max(MinHeight,area.Height-24)):520;
   WindowStartupLocation=WindowStartupLocation.CenterOwner;Background=theme.Background;Foreground=theme.Text;
   FontFamily=new FontFamily("Segoe UI");FontSize=13;
   var root=new DockPanel {Margin=new Thickness(18)};Content=root;
   var footer=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,10,0,0)};
   DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
   var cancel=new Button {Content="Cancel",MinWidth=85,Margin=new Thickness(0,0,8,0)};
   theme.Apply(cancel,false);theme.Apply(signIn,true);footer.Children.Add(cancel);footer.Children.Add(signIn);
   if(signedIn){var signOut=new Button {Content="Sign out",MinWidth=85,Margin=new Thickness(0,0,8,0)};
    theme.Apply(signOut,false);footer.Children.Insert(0,signOut);
    signOut.Click+=(s,e)=>{SignOutRequested=true;DialogResult=true;};}
   cancel.Click+=(s,e)=>DialogResult=false;signIn.Click+=async(s,e)=>await SignInAsync();
   var form=new StackPanel();root.Children.Add(form);
   var identity=new StackPanel {Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,5)};
   identity.Children.Add(GiteaBrand.Badge(48,37,true));
   identity.Children.Add(new TextBlock {Text="Gitea account",FontWeight=FontWeights.SemiBold,FontSize=18,
    Foreground=theme.Text,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(10,0,0,0)});
   form.Children.Add(identity);
   foreach(var box in new Control[]{server,user,secret,otp}){
    theme.Apply(box);box.Background=theme.InputBackground;box.Foreground=theme.InputText;
    box.MinHeight=29;box.VerticalContentAlignment=VerticalAlignment.Center;
    box.HorizontalContentAlignment=HorizontalAlignment.Left;
   }
   theme.Apply(user);
   theme.Apply(token);theme.Apply(remember);theme.Apply(allowHttp);
   server.Text=defaultServer;
   user.ItemsSource=(previousUsers??Enumerable.Empty<string>()).Where(x=>!string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
   Add(form,"Server URL",server,theme);Add(form,"Username",user,theme);
   Add(form,"Password or access token",secret,theme);
   Add(form,"Gitea one-time password (if required)",otp,theme);
   token.Margin=new Thickness(0,7,0,0);form.Children.Add(token);
   remember.Margin=new Thickness(0,2,0,0);form.Children.Add(remember);
   allowHttp.Margin=new Thickness(0,8,0,0);allowHttp.IsChecked=server.Text.StartsWith("http://",StringComparison.OrdinalIgnoreCase);
   form.Children.Add(allowHttp);
   message.Foreground=theme.Muted;message.Margin=new Thickness(0,6,0,0);form.Children.Add(message);
   token.Checked+=(s,e)=>{message.Text="Token mode. Remember saves the token securely for up to one hour.";};
   token.Unchecked+=(s,e)=>{message.Text="Password mode. Remember securely saves this account for up to one hour.";};
   message.Text="Choose Remember to sign in automatically on this Windows account for up to one hour.";
  }
  static void Add(StackPanel panel,string title,Control field,WpfTheme theme){
   panel.Children.Add(new TextBlock {Text=title,Foreground=theme.Text,Margin=new Thickness(0,4,0,2)});
   string hint=title=="Server URL"?"http://gitea.company.local:3000/":title=="Username"?"Type or select a previous username":
    title.StartsWith("Gitea one-time")?"Enter the one-time code if requested":"Enter your password or personal access token";
   panel.Children.Add(FieldHint.Wrap(field,hint,theme.Placeholder));
  }
  async Task SignInAsync(){
   try {
    string address=GiteaClient.ValidateServer(server.Text).AbsoluteUri;
    if(address.StartsWith("http://",StringComparison.OrdinalIgnoreCase)&&allowHttp.IsChecked!=true)
     throw new ArgumentException("Choose 'Allow unencrypted HTTP' to sign in to this HTTP server.");
    if(string.IsNullOrWhiteSpace(user.Text)||string.IsNullOrWhiteSpace(secret.Password))
     throw new ArgumentException("Enter a username and password or access token.");
    var credential=new SessionCredential {ServerUrl=address,Username=user.Text.Trim(),Secret=secret.Password,IsToken=token.IsChecked==true};
    signIn.IsEnabled=false;message.Text="Checking Gitea account...";
    using(var client=new GiteaClient(credential)){client.Otp=otp.Text.Trim();await client.GetUserAsync();}
    Credential=credential;DialogResult=true;
   }catch(Exception ex){message.Text=ex.Message;signIn.IsEnabled=true;}
  }
 }

 public sealed class GitHubPushDialog : Window {
  readonly TextBox username=new TextBox();readonly PasswordBox token=new PasswordBox();
  public SessionCredential Credential {get;private set;}
  public GitHubPushDialog(WpfTheme theme){
   Title="GitHub credentials for this push - GITeam";MinWidth=430;MinHeight=300;
   var area=SystemParameters.WorkArea;
   Width=area.Width>0?Math.Min(520,Math.Max(MinWidth,area.Width-24)):520;
   Height=area.Height>0?Math.Min(330,Math.Max(MinHeight,area.Height-24)):330;
   WindowStartupLocation=WindowStartupLocation.CenterOwner;Background=theme.Background;Foreground=theme.Text;
   FontFamily=new FontFamily("Segoe UI");FontSize=13;
   var root=new DockPanel {Margin=new Thickness(18)};Content=root;
   var footer=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,9,0,0)};
   DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
   var cancel=new Button {Content="Cancel",MinWidth=82,Margin=new Thickness(0,0,8,0)};
   var accept=new Button {Content="Continue push",MinWidth=120};theme.Apply(cancel,false);theme.Apply(accept,true);
   cancel.Click+=(s,e)=>DialogResult=false;
   accept.Click+=(s,e)=>{
    if(string.IsNullOrWhiteSpace(username.Text)||string.IsNullOrWhiteSpace(token.Password)){
     warning.Text="Enter your GitHub username and personal access token.";return;
    }
    Credential=new SessionCredential {ServerUrl="https://github.com/",Username=username.Text.Trim(),Secret=token.Password,IsToken=true};
    DialogResult=true;
   };
   footer.Children.Add(cancel);footer.Children.Add(accept);
   var form=new StackPanel();root.Children.Add(form);
   var icon=new StackPanel {Orientation=Orientation.Horizontal};
   icon.Children.Add(new Border {Background=theme.Accent,Width=30,Height=30,CornerRadius=new CornerRadius(15),
    Child=new TextBlock {Text="GH",FontSize=11,FontWeight=FontWeights.Bold,Foreground=theme.OnAccent,
     HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}});
   icon.Children.Add(new TextBlock {Text="GitHub · Push only",FontSize=16,FontWeight=FontWeights.SemiBold,
    Foreground=theme.Text,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8,0,0,0)});
   form.Children.Add(icon);
   foreach(var field in new Control[]{username,token}){
    theme.Apply(field);field.Background=theme.InputBackground;field.Foreground=theme.InputText;
    field.MinHeight=28;field.VerticalContentAlignment=VerticalAlignment.Center;
   }
   form.Children.Add(new TextBlock {Text="GitHub username",Foreground=theme.Text,Margin=new Thickness(0,8,0,3)});
   form.Children.Add(FieldHint.Wrap(username,"Your GitHub username",theme.Placeholder));
   form.Children.Add(new TextBlock {Text="Personal access token (GitHub does not accept an account password for Git HTTPS)",
    Foreground=theme.Text,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,3)});
   form.Children.Add(FieldHint.Wrap(token,"Personal access token for this push",theme.Placeholder));
   warning.Foreground=theme.Muted;warning.Text="Used only for this push. The token is not saved.";
   warning.Margin=new Thickness(0,7,0,0);form.Children.Add(warning);
  }
  readonly TextBlock warning=new TextBlock {TextWrapping=TextWrapping.Wrap};
 }

 public sealed class PreferencesDialog : Window {
  readonly TextBox git=new TextBox();readonly TextBox server=new TextBox();readonly TextBox editor=new TextBox();
  readonly ComboBox themeChoice=new ComboBox {ItemsSource=new[]{"System","Light","Dark"}};
  readonly TextBlock error=new TextBlock {TextWrapping=TextWrapping.Wrap};
  public string GitPath {get{return git.Text.Trim();}}
  public string ServerUrl {get{return server.Text.Trim();}}
  public string EditorPath {get{return editor.Text.Trim();}}
  public string ThemeMode {get{return (string)themeChoice.SelectedItem;}}
  public PreferencesDialog(AppSettings settings,string currentTheme,WpfTheme theme){
   Title="Settings - GITeam";MinWidth=470;MinHeight=340;
   var area=SystemParameters.WorkArea;
   Width=area.Width>0?Math.Min(640,Math.Max(MinWidth,area.Width-24)):640;
   Height=area.Height>0?Math.Min(365,Math.Max(MinHeight,area.Height-24)):365;
   WindowStartupLocation=WindowStartupLocation.CenterOwner;Background=theme.Background;Foreground=theme.Text;
   FontFamily=new FontFamily("Segoe UI");FontSize=13;
   var root=new DockPanel {Margin=new Thickness(16,12,16,12)};Content=root;
   var footer=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
   DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
   var cancel=new Button {Content="Cancel",MinWidth=84,Margin=new Thickness(0,0,8,0)};
   var save=new Button {Content="Save",MinWidth=84};theme.Apply(cancel,false);theme.Apply(save,true);
   footer.Children.Add(cancel);footer.Children.Add(save);cancel.Click+=(s,e)=>DialogResult=false;
   save.Click+=(s,e)=>{
    try {
     if(GitPath.Length>0&&!File.Exists(GitPath))throw new FileNotFoundException("Choose an existing git.exe file.");
     if(ServerUrl.Length>0)GiteaClient.ValidateServer(ServerUrl);
     if(EditorPath.Length>0&&!File.Exists(EditorPath))throw new FileNotFoundException("Choose an existing editor executable.");
     DialogResult=true;
    }catch(Exception ex){error.Text=ex.Message;}
   };
   var form=new StackPanel();root.Children.Add(form);
   theme.Apply(themeChoice);
   foreach(var control in new Control[]{git,server,editor}){
    theme.Apply(control);control.Background=theme.InputBackground;control.Foreground=theme.InputText;
    control.MinHeight=29;control.VerticalContentAlignment=VerticalAlignment.Center;
    control.HorizontalContentAlignment=HorizontalAlignment.Left;
   }
   git.Text=settings.GitPath;server.Text=settings.ServerUrl;editor.Text=settings.EditorPath;
   themeChoice.SelectedItem=currentTheme;
   AddExecutable(form,"Git executable (leave blank to find Git automatically)",git,theme);
   Add(form,"Gitea server URL",server,theme);
   AddExecutable(form,"Editor executable (optional)",editor,theme);
   themeChoice.HorizontalAlignment=HorizontalAlignment.Stretch;
   Add(form,"Theme",themeChoice,theme);
   error.Foreground=theme.Muted;error.Margin=new Thickness(0,5,0,0);form.Children.Add(error);
  }
  static void Add(StackPanel panel,string title,Control field,WpfTheme theme){
   panel.Children.Add(new TextBlock {Text=title,Foreground=theme.Text,Margin=new Thickness(0,5,0,2)});
   panel.Children.Add(field is ComboBox?(UIElement)field:FieldHint.Wrap(field,title=="Gitea server URL"?"http://gitea.company.local:3000/":"Enter a value",theme.Placeholder));
  }
  static void AddExecutable(StackPanel panel,string title,TextBox field,WpfTheme theme){
   panel.Children.Add(new TextBlock {Text=title,Foreground=theme.Text,Margin=new Thickness(0,5,0,2)});
   var row=new DockPanel();var browse=new Button {Content="Browse",MinWidth=82,Margin=new Thickness(7,0,0,0)};
   theme.Apply(browse,false);DockPanel.SetDock(browse,Dock.Right);row.Children.Add(browse);row.Children.Add(field);
   field.ToolTip=title;row.Children.Remove(field);row.Children.Add(FieldHint.Wrap(field,
    title.StartsWith("Git executable")?"Path to git.exe (optional)":"Path to editor.exe (optional)",theme.Placeholder));
   browse.Click+=(s,e)=>{
    var picker=new Microsoft.Win32.OpenFileDialog {CheckFileExists=true,Filter="Executables (*.exe)|*.exe|All files (*.*)|*.*"};
    if(picker.ShowDialog()==true)field.Text=picker.FileName;
   };
   panel.Children.Add(row);
  }
 }
}
