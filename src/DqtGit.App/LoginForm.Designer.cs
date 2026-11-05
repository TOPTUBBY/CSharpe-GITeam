namespace DqtGit.App {
 partial class LoginForm {
  private System.ComponentModel.IContainer components=null;
  private ThemeProvider themeProvider;
  private System.Windows.Forms.Label serverLabel;
  private System.Windows.Forms.TextBox serverBox;
  private System.Windows.Forms.Label usernameLabel;
  private System.Windows.Forms.ComboBox usernameBox;
  private System.Windows.Forms.Label secretLabel;
  private System.Windows.Forms.TextBox secretBox;
  private System.Windows.Forms.Label otpLabel;
  private System.Windows.Forms.TextBox otpBox;
  private System.Windows.Forms.CheckBox tokenCheck;
  private System.Windows.Forms.CheckBox rememberCheck;
  private System.Windows.Forms.CheckBox httpCheck;
  private System.Windows.Forms.Label loginStatus;
  private System.Windows.Forms.Button signInButton;
  private System.Windows.Forms.Button cancelDialogButton;
  protected override void Dispose(bool disposing){if(disposing&&components!=null)components.Dispose();base.Dispose(disposing);}
  private void InitializeComponent(){
   this.components=new System.ComponentModel.Container();
   this.themeProvider=new ThemeProvider(this.components);
   this.serverLabel=new System.Windows.Forms.Label();
   this.serverBox=new System.Windows.Forms.TextBox();
   this.usernameLabel=new System.Windows.Forms.Label();
   this.usernameBox=new System.Windows.Forms.ComboBox();
   this.secretLabel=new System.Windows.Forms.Label();
   this.secretBox=new System.Windows.Forms.TextBox();
   this.otpLabel=new System.Windows.Forms.Label();
   this.otpBox=new System.Windows.Forms.TextBox();
   this.tokenCheck=new System.Windows.Forms.CheckBox();
   this.rememberCheck=new System.Windows.Forms.CheckBox();
   this.httpCheck=new System.Windows.Forms.CheckBox();
   this.loginStatus=new System.Windows.Forms.Label();
   this.signInButton=new System.Windows.Forms.Button();
   this.cancelDialogButton=new System.Windows.Forms.Button();
   this.SuspendLayout();
   this.serverLabel.Name="serverLabel";this.serverLabel.Location=new System.Drawing.Point(20,26);this.serverLabel.Size=new System.Drawing.Size(170,28);this.serverLabel.Text="Gitea server URL";
   this.serverBox.Name="serverBox";this.serverBox.Location=new System.Drawing.Point(210,24);this.serverBox.Size=new System.Drawing.Size(440,30);this.serverBox.Text="";this.serverBox.Anchor=System.Windows.Forms.AnchorStyles.Top|System.Windows.Forms.AnchorStyles.Left|System.Windows.Forms.AnchorStyles.Right;
   this.usernameLabel.Name="usernameLabel";this.usernameLabel.Location=new System.Drawing.Point(20,76);this.usernameLabel.Size=new System.Drawing.Size(170,28);this.usernameLabel.Text="Username";
   this.usernameBox.Name="usernameBox";this.usernameBox.Location=new System.Drawing.Point(210,74);this.usernameBox.Size=new System.Drawing.Size(440,30);this.usernameBox.Text="";this.usernameBox.DropDownStyle=System.Windows.Forms.ComboBoxStyle.DropDown;this.usernameBox.AutoCompleteMode=System.Windows.Forms.AutoCompleteMode.Suggest;this.usernameBox.AutoCompleteSource=System.Windows.Forms.AutoCompleteSource.ListItems;this.usernameBox.Anchor=System.Windows.Forms.AnchorStyles.Top|System.Windows.Forms.AnchorStyles.Left|System.Windows.Forms.AnchorStyles.Right;
   this.secretLabel.Name="secretLabel";this.secretLabel.Location=new System.Drawing.Point(20,126);this.secretLabel.Size=new System.Drawing.Size(170,28);this.secretLabel.Text="Password / token";
   this.secretBox.Name="secretBox";this.secretBox.Location=new System.Drawing.Point(210,124);this.secretBox.Size=new System.Drawing.Size(440,30);this.secretBox.Text="";this.secretBox.UseSystemPasswordChar=true;
   this.otpLabel.Name="otpLabel";this.otpLabel.Location=new System.Drawing.Point(20,176);this.otpLabel.Size=new System.Drawing.Size(170,28);this.otpLabel.Text="OTP (when required)";
   this.otpBox.Name="otpBox";this.otpBox.Location=new System.Drawing.Point(210,174);this.otpBox.Size=new System.Drawing.Size(200,30);this.otpBox.Text="";
   this.tokenCheck.Name="tokenCheck";this.tokenCheck.Location=new System.Drawing.Point(210,220);this.tokenCheck.Size=new System.Drawing.Size(440,30);this.tokenCheck.Text="Use an access token";
   this.rememberCheck.Name="rememberCheck";this.rememberCheck.Location=new System.Drawing.Point(210,256);this.rememberCheck.Size=new System.Drawing.Size(440,30);this.rememberCheck.Text="Remember sign-in on this Windows account";
   this.httpCheck.Name="httpCheck";this.httpCheck.Location=new System.Drawing.Point(20,302);this.httpCheck.Size=new System.Drawing.Size(630,40);this.httpCheck.Text="Allow unencrypted HTTP for this server";this.httpCheck.Checked=true;
   this.loginStatus.Name="loginStatus";this.loginStatus.Location=new System.Drawing.Point(20,354);this.loginStatus.Size=new System.Drawing.Size(630,60);this.loginStatus.Text="Passwords are used for this session only. Remember sign-in stores an encrypted device token.";
   this.signInButton.Name="signInButton";this.signInButton.Location=new System.Drawing.Point(400,432);this.signInButton.Size=new System.Drawing.Size(120,34);this.signInButton.Text="Sign in";this.signInButton.Click+=new System.EventHandler(this.SignIn_Click);this.themeProvider.SetThemeRole(this.signInButton,"Primary");
   this.cancelDialogButton.Name="cancelDialogButton";this.cancelDialogButton.Location=new System.Drawing.Point(530,432);this.cancelDialogButton.Size=new System.Drawing.Size(120,34);this.cancelDialogButton.Text="Cancel";this.cancelDialogButton.DialogResult=System.Windows.Forms.DialogResult.Cancel;
   this.Controls.AddRange(new System.Windows.Forms.Control[]{this.serverLabel,this.serverBox,this.usernameLabel,this.usernameBox,this.secretLabel,this.secretBox,this.otpLabel,this.otpBox,this.tokenCheck,this.rememberCheck,this.httpCheck,this.loginStatus,this.signInButton,this.cancelDialogButton});this.AcceptButton=this.signInButton;this.CancelButton=this.cancelDialogButton;this.Text="Sign in to Gitea";
   this.AutoScaleDimensions=new System.Drawing.SizeF(7F,17F);
   this.AutoScaleMode=System.Windows.Forms.AutoScaleMode.Font;
   this.Font=new System.Drawing.Font("Segoe UI",10F);
   this.ClientSize=new System.Drawing.Size(680,490);
   this.Name="LoginForm";
   this.FormBorderStyle=System.Windows.Forms.FormBorderStyle.FixedDialog;this.MaximizeBox=false;this.MinimizeBox=false;
   this.StartPosition=System.Windows.Forms.FormStartPosition.CenterParent;
   this.ResumeLayout(false);this.PerformLayout();
  }
 }
}
