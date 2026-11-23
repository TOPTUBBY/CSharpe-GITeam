using System;
using System.Drawing;
using System.Windows.Forms;

namespace DqtGit.App {
 // Credentials are deliberately held in the calling MainForm for this session only.
 public sealed class GitHubCredentialDialog:Form,IThemedView {
  readonly ThemeProvider themeProvider=new ThemeProvider();
  readonly TextBox usernameBox=new TextBox(),tokenBox=new TextBox();
  public ThemeProvider Theme {get{return themeProvider;}}
  public string Username {get{return usernameBox.Text.Trim();}set{usernameBox.Text=value??"";}}
  public string Token {get{return tokenBox.Text.Trim();}}
  public GitHubCredentialDialog(){
   Text="GitHub credentials";Icon=BrandAssets.AppIcon;StartPosition=FormStartPosition.CenterParent;
   FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;
   ClientSize=new Size(465,260);
   var explanation=new Label{Text="Use your GitHub username and a personal access token with permission to push to this repository. Stored in memory until you close GITeam.",Location=new Point(18,14),Size=new Size(425,51)};
   var usernameLabel=new Label{Text="GitHub username",Location=new Point(18,75),Size=new Size(425,20)};
   usernameBox.SetBounds(18,98,425,26);
   var tokenLabel=new Label{Text="Personal access token",Location=new Point(18,137),Size=new Size(425,20)};
   tokenBox.SetBounds(18,160,425,26);tokenBox.Name="tokenBox";tokenBox.UseSystemPasswordChar=true;
   var ok=new Button{Text="Use for this session",Location=new Point(258,209),Size=new Size(185,34)};
   var cancel=new Button{Text="Cancel",Location=new Point(137,209),Size=new Size(112,34),DialogResult=DialogResult.Cancel};
   ok.Click+=(sender,args)=>{
    if(Username.Length==0||Token.Length==0){MessageBox.Show(this,"Enter both your GitHub username and personal access token.","GitHub credentials",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}
    DialogResult=DialogResult.OK;Close();
   };
   Controls.AddRange(new Control[]{explanation,usernameLabel,usernameBox,tokenLabel,tokenBox,ok,cancel});
   AcceptButton=ok;CancelButton=cancel;
  }
 }
}

