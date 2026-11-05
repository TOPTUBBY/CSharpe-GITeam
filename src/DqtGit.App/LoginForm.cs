using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using DqtGit.Core;
namespace DqtGit.App {
 public partial class LoginForm:Form,IThemedView {
  public ThemeProvider Theme {get{return themeProvider;}}
  public SessionCredential Credential {get;private set;}
  public GiteaUser User {get;private set;}
  public bool Remember {get{return rememberCheck.Checked;}}
  public string ServerUrl {get{return serverBox.Text;}set{serverBox.Text=value;}}
  List<RememberedGiteaUser> rememberedUsers=new List<RememberedGiteaUser>();
  public LoginForm(){InitializeComponent();Icon=BrandAssets.AppIcon;
   InputHints.Set(serverBox,"e.g., https://gitea.example.com");usernameBox.AccessibleDescription="Type your Gitea username; matching saved usernames appear below the field";
   InputHints.Set(secretBox,"Enter your password or access token");InputHints.Set(otpBox,"e.g., 123456 (if requested)");
   serverBox.TextChanged+=(sender,e)=>RefreshKnownUsers();
  }
  public void SetRememberedUsers(IEnumerable<RememberedGiteaUser> users){rememberedUsers=users==null?new List<RememberedGiteaUser>():users.Where(x=>x!=null).ToList();RefreshKnownUsers();}
  void RefreshKnownUsers(){
   Uri server=null;try{server=GiteaClient.ValidateServer(serverBox.Text);}catch{}
   string typed=usernameBox.Text;int cursor=usernameBox.SelectionStart;
   usernameBox.BeginUpdate();try{
    usernameBox.Items.Clear();
    if(server!=null)foreach(var user in rememberedUsers.Where(x=>x!=null&&!string.IsNullOrWhiteSpace(x.Username)&&string.Equals(x.ServerUrl,server.AbsoluteUri,StringComparison.OrdinalIgnoreCase)).Select(x=>x.Username).Distinct(StringComparer.OrdinalIgnoreCase))usernameBox.Items.Add(user);
   }finally{usernameBox.EndUpdate();}
   usernameBox.Text=typed;usernameBox.SelectionStart=Math.Min(cursor,typed.Length);
  }
  async void SignIn_Click(object sender,EventArgs e){
   try{
    var server=GiteaClient.ValidateServer(serverBox.Text);
    if(server.Scheme=="http"&&!httpCheck.Checked)throw new InvalidOperationException("This server uses HTTP. Select the HTTP option if this is the intended LAN server before signing in.");
    if(string.IsNullOrWhiteSpace(usernameBox.Text)||string.IsNullOrEmpty(secretBox.Text))throw new InvalidOperationException("Enter username and password or token.");
    if(usernameBox.Text.Contains(":"))throw new InvalidOperationException("Username must not contain ':'.");
    signInButton.Enabled=false;loginStatus.Text="Signing in...";
    var credential=new SessionCredential{ServerUrl=server.AbsoluteUri,Username=usernameBox.Text.Trim(),Secret=secretBox.Text,IsToken=tokenCheck.Checked};
    using(var client=new GiteaClient(credential)){
     client.Otp=otpBox.Text.Trim();var user=await client.GetUserAsync();credential.Username=user.login;
     if(rememberCheck.Checked&&!credential.IsToken){
      var token=await client.CreateDeviceTokenAsync();
      if(token==null||string.IsNullOrWhiteSpace(token.sha1))throw new InvalidOperationException("Server did not return a device token. Sign in without Remember, or use an existing access token.");
      credential.Secret=token.sha1;credential.IsToken=true;
     }
     Credential=credential;User=user;
    }
    secretBox.Clear();otpBox.Clear();DialogResult=DialogResult.OK;Close();
   }catch(Exception ex){loginStatus.Text=ex.Message;}
   finally{signInButton.Enabled=true;}
  }
 }
}
