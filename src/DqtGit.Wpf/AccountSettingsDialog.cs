using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DqtGit.Core;

namespace DqtGit.Wpf {
 // The Gitea and GitHub sessions are separate; never put secrets in settings.json.
 public sealed class AccountDialog : Window {
  readonly ComboBox provider=new ComboBox {ItemsSource=new[]{"Gitea","GitHub"},SelectedIndex=0};
  readonly TextBox server=new TextBox();readonly TextBox user=new TextBox();
  readonly PasswordBox secret=new PasswordBox();readonly TextBox otp=new TextBox();
  readonly StackPanel otpField=new StackPanel();
  readonly CheckBox token=new CheckBox {Content="Use an access token",IsChecked=true};
  readonly CheckBox remember=new CheckBox {Content="Remember token on this Windows account"};
  readonly TextBlock message=new TextBlock {TextWrapping=TextWrapping.Wrap};
  readonly Button signIn=new Button {Content="Sign in",MinWidth=96};
  public SessionCredential Credential {get;private set;}
  public bool Remember {get{return remember.IsChecked==true;}}
  public AccountDialog(WpfTheme theme,string defaultServer,bool github) {
   Title="Sign in - GITeam";MinWidth=420;MinHeight=320;
   var area=SystemParameters.WorkArea;
   Width=area.Width>0?Math.Min(570,Math.Max(MinWidth,area.Width-24)):570;
   Height=area.Height>0?Math.Min(360,Math.Max(MinHeight,area.Height-24)):360;
   WindowStartupLocation=WindowStartupLocation.CenterOwner;Background=theme.Background;Foreground=theme.Text;
   FontFamily=new FontFamily("Segoe UI");FontSize=13;
   var root=new DockPanel {Margin=new Thickness(18)};Content=root;
   var footer=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,10,0,0)};
   DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
   var cancel=new Button {Content="Cancel",MinWidth=85,Margin=new Thickness(0,0,8,0)};
   theme.Apply(cancel,false);theme.Apply(signIn,true);footer.Children.Add(cancel);footer.Children.Add(signIn);
   cancel.Click+=(s,e)=>DialogResult=false;signIn.Click+=async(s,e)=>await SignInAsync();
   var form=new StackPanel();root.Children.Add(form);
   theme.Apply(provider);
   foreach(var box in new Control[]{server,user,secret,otp}){
    theme.Apply(box);box.Background=theme.InputBackground;box.Foreground=theme.InputText;
    box.MinHeight=29;box.VerticalContentAlignment=VerticalAlignment.Center;
    box.HorizontalContentAlignment=HorizontalAlignment.Left;
   }
   theme.Apply(token);theme.Apply(remember);
   var columns=new Grid();columns.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(1,GridUnitType.Star)});
   columns.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(1,GridUnitType.Star)});
   var left=new StackPanel {Margin=new Thickness(0,0,9,0)};
   var right=new StackPanel {Margin=new Thickness(9,0,0,0)};
   Add(left,"Account",provider,theme);Add(left,"Username",user,theme);
   Add(right,"Server URL",server,theme);Add(right,"Password / access token",secret,theme);
   Grid.SetColumn(left,0);columns.Children.Add(left);Grid.SetColumn(right,1);columns.Children.Add(right);
   form.Children.Add(columns);
   Add(otpField,"Gitea one-time password (if required)",otp,theme);form.Children.Add(otpField);
   token.Margin=new Thickness(0,9,0,0);form.Children.Add(token);
   remember.Margin=new Thickness(0,5,0,0);form.Children.Add(remember);
   message.Foreground=theme.Muted;message.Margin=new Thickness(0,10,0,0);form.Children.Add(message);
   provider.SelectionChanged+=(s,e)=>UpdateProvider(defaultServer);
   token.Checked+=(s,e)=>remember.IsEnabled=true;
   token.Unchecked+=(s,e)=>{remember.IsChecked=false;remember.IsEnabled=false;};
   if(github)provider.SelectedIndex=1;else UpdateProvider(defaultServer);
  }
  static void Add(StackPanel panel,string title,Control field,WpfTheme theme){
   panel.Children.Add(new TextBlock {Text=title,Foreground=theme.Text,Margin=new Thickness(0,6,0,3)});
   panel.Children.Add(field);
  }
  void UpdateProvider(string defaultServer){
   bool github=provider.SelectedIndex==1;
   server.Text=github?"https://github.com/":defaultServer;
   server.IsReadOnly=github;token.IsChecked=true;token.IsEnabled=!github;
   otpField.Visibility=github?Visibility.Collapsed:Visibility.Visible;remember.IsEnabled=true;
   message.Text=github?"GitHub requires a personal access token for private HTTPS repositories.":
    "Gitea accepts a password or token. Only tokens can be remembered.";
  }
  async Task SignInAsync(){
   try {
    bool github=provider.SelectedIndex==1;
    string address=github?"https://github.com/":GiteaClient.ValidateServer(server.Text).AbsoluteUri;
    if(string.IsNullOrWhiteSpace(user.Text)||string.IsNullOrWhiteSpace(secret.Password))
     throw new ArgumentException("Enter a username and password or access token.");
    var credential=new SessionCredential {ServerUrl=address,Username=user.Text.Trim(),Secret=secret.Password,IsToken=github||token.IsChecked==true};
    signIn.IsEnabled=false;provider.IsEnabled=false;message.Text="Checking account...";
    if(github){
     using(var client=new HttpClient(new HttpClientHandler {AllowAutoRedirect=false}) {Timeout=TimeSpan.FromSeconds(25)}){
      client.DefaultRequestHeaders.UserAgent.ParseAdd("GITeam-WPF/1.0");
      client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",credential.Secret);
      using(var response=await client.GetAsync("https://api.github.com/user")){
       if(response.StatusCode!=HttpStatusCode.OK)throw new InvalidOperationException("GitHub sign-in failed (HTTP "+(int)response.StatusCode+"). Check your token and its permissions.");
      }
     }
    }else using(var client=new GiteaClient(credential)){client.Otp=otp.Text.Trim();await client.GetUserAsync();}
    Credential=credential;DialogResult=true;
   }catch(Exception ex){message.Text=ex.Message;signIn.IsEnabled=true;provider.IsEnabled=true;}
  }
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
   Title="Settings - GITeam";MinWidth=470;MinHeight=310;
   var area=SystemParameters.WorkArea;
   Width=area.Width>0?Math.Min(680,Math.Max(MinWidth,area.Width-24)):680;
   Height=area.Height>0?Math.Min(340,Math.Max(MinHeight,area.Height-24)):340;
   WindowStartupLocation=WindowStartupLocation.CenterOwner;Background=theme.Background;Foreground=theme.Text;
   FontFamily=new FontFamily("Segoe UI");FontSize=13;
   var root=new DockPanel {Margin=new Thickness(18)};Content=root;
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
   Add(form,"Appearance",themeChoice,theme);
   error.Foreground=theme.Muted;error.Margin=new Thickness(0,10,0,0);form.Children.Add(error);
  }
  static void Add(StackPanel panel,string title,Control field,WpfTheme theme){
   panel.Children.Add(new TextBlock {Text=title,Foreground=theme.Text,Margin=new Thickness(0,8,0,3)});panel.Children.Add(field);
  }
  static void AddExecutable(StackPanel panel,string title,TextBox field,WpfTheme theme){
   panel.Children.Add(new TextBlock {Text=title,Foreground=theme.Text,Margin=new Thickness(0,8,0,3)});
   var row=new DockPanel();var browse=new Button {Content="Browse",MinWidth=82,Margin=new Thickness(7,0,0,0)};
   theme.Apply(browse,false);DockPanel.SetDock(browse,Dock.Right);row.Children.Add(browse);row.Children.Add(field);
   browse.Click+=(s,e)=>{
    var picker=new Microsoft.Win32.OpenFileDialog {CheckFileExists=true,Filter="Executables (*.exe)|*.exe|All files (*.*)|*.*"};
    if(picker.ShowDialog()==true)field.Text=picker.FileName;
   };
   panel.Children.Add(row);
  }
 }
}
