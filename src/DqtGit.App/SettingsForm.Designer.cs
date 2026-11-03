namespace DqtGit.App {
 partial class SettingsForm {
  private System.ComponentModel.IContainer components=null;
  private ThemeProvider themeProvider;
  private System.Windows.Forms.Label themeLabel;
  private System.Windows.Forms.ComboBox themeBox;
  private System.Windows.Forms.Label serverLabel;
  private System.Windows.Forms.TextBox serverBox;
  private System.Windows.Forms.Label gitLabel;
  private System.Windows.Forms.TextBox gitBox;
  private System.Windows.Forms.Button gitBrowse;
  private System.Windows.Forms.Label gitFeedLabel;
  private System.Windows.Forms.TextBox gitFeedBox;
  private System.Windows.Forms.Label editorLabel;
  private System.Windows.Forms.TextBox editorBox;
  private System.Windows.Forms.Button editorBrowse;
  private System.Windows.Forms.Label feedLabel;
  private System.Windows.Forms.TextBox feedBox;
  private System.Windows.Forms.Label keyLabel;
  private System.Windows.Forms.TextBox keyBox;
  private System.Windows.Forms.Label settingsNote;
  private System.Windows.Forms.Button saveButton;
  private System.Windows.Forms.Button cancelDialogButton;
  protected override void Dispose(bool disposing){if(disposing&&components!=null)components.Dispose();base.Dispose(disposing);}
  private void InitializeComponent(){
   this.components=new System.ComponentModel.Container();
   this.themeProvider=new ThemeProvider(this.components);
   this.themeLabel=new System.Windows.Forms.Label();
   this.themeBox=new System.Windows.Forms.ComboBox();
   this.serverLabel=new System.Windows.Forms.Label();
   this.serverBox=new System.Windows.Forms.TextBox();
   this.gitLabel=new System.Windows.Forms.Label();
   this.gitBox=new System.Windows.Forms.TextBox();
   this.gitBrowse=new System.Windows.Forms.Button();
   this.gitFeedLabel=new System.Windows.Forms.Label();
   this.gitFeedBox=new System.Windows.Forms.TextBox();
   this.editorLabel=new System.Windows.Forms.Label();
   this.editorBox=new System.Windows.Forms.TextBox();
   this.editorBrowse=new System.Windows.Forms.Button();
   this.feedLabel=new System.Windows.Forms.Label();
   this.feedBox=new System.Windows.Forms.TextBox();
   this.keyLabel=new System.Windows.Forms.Label();
   this.keyBox=new System.Windows.Forms.TextBox();
   this.settingsNote=new System.Windows.Forms.Label();
   this.saveButton=new System.Windows.Forms.Button();
   this.cancelDialogButton=new System.Windows.Forms.Button();
   this.SuspendLayout();
   this.themeLabel.Name="themeLabel";this.themeLabel.Location=new System.Drawing.Point(20,28);this.themeLabel.Size=new System.Drawing.Size(180,28);this.themeLabel.Text="Appearance";
   this.themeBox.Name="themeBox";this.themeBox.Location=new System.Drawing.Point(210,24);this.themeBox.Size=new System.Drawing.Size(260,30);this.themeBox.DropDownStyle=System.Windows.Forms.ComboBoxStyle.DropDownList;this.themeBox.Items.AddRange(new object[]{"System","Light","Dark"});
   this.serverLabel.Name="serverLabel";this.serverLabel.Location=new System.Drawing.Point(20,78);this.serverLabel.Size=new System.Drawing.Size(180,28);this.serverLabel.Text="Gitea server";
   this.serverBox.Name="serverBox";this.serverBox.Location=new System.Drawing.Point(210,74);this.serverBox.Size=new System.Drawing.Size(650,30);this.serverBox.Text="";
   this.gitLabel.Name="gitLabel";this.gitLabel.Location=new System.Drawing.Point(20,128);this.gitLabel.Size=new System.Drawing.Size(180,28);this.gitLabel.Text="Git executable";
   this.gitBox.Name="gitBox";this.gitBox.Location=new System.Drawing.Point(210,124);this.gitBox.Size=new System.Drawing.Size(550,30);this.gitBox.Text="";
   this.gitBrowse.Name="gitBrowse";this.gitBrowse.Location=new System.Drawing.Point(770,123);this.gitBrowse.Size=new System.Drawing.Size(90,32);this.gitBrowse.Text="Browse...";this.gitBrowse.Click+=new System.EventHandler(this.GitBrowse_Click);
   this.gitFeedLabel.Name="gitFeedLabel";this.gitFeedLabel.Location=new System.Drawing.Point(20,178);this.gitFeedLabel.Size=new System.Drawing.Size(180,28);this.gitFeedLabel.Text="Signed Git update feed";
   this.gitFeedBox.Name="gitFeedBox";this.gitFeedBox.Location=new System.Drawing.Point(210,174);this.gitFeedBox.Size=new System.Drawing.Size(650,30);
   this.editorLabel.Name="editorLabel";this.editorLabel.Location=new System.Drawing.Point(20,228);this.editorLabel.Size=new System.Drawing.Size(180,28);this.editorLabel.Text="External editor";
   this.editorBox.Name="editorBox";this.editorBox.Location=new System.Drawing.Point(210,224);this.editorBox.Size=new System.Drawing.Size(550,30);this.editorBox.Text="";
   this.editorBrowse.Name="editorBrowse";this.editorBrowse.Location=new System.Drawing.Point(770,223);this.editorBrowse.Size=new System.Drawing.Size(90,32);this.editorBrowse.Text="Browse...";this.editorBrowse.Click+=new System.EventHandler(this.EditorBrowse_Click);
   this.feedLabel.Name="feedLabel";this.feedLabel.Location=new System.Drawing.Point(20,278);this.feedLabel.Size=new System.Drawing.Size(180,28);this.feedLabel.Text="Signed app update feed";
   this.feedBox.Name="feedBox";this.feedBox.Location=new System.Drawing.Point(210,274);this.feedBox.Size=new System.Drawing.Size(650,30);this.feedBox.Text="";
   this.keyLabel.Name="keyLabel";this.keyLabel.Location=new System.Drawing.Point(20,328);this.keyLabel.Size=new System.Drawing.Size(180,28);this.keyLabel.Text="Trusted RSA public key";
   this.keyBox.Name="keyBox";this.keyBox.Location=new System.Drawing.Point(210,324);this.keyBox.Size=new System.Drawing.Size(650,180);this.keyBox.Text="";this.keyBox.Multiline=true;this.keyBox.ScrollBars=System.Windows.Forms.ScrollBars.Vertical;this.keyBox.Font=new System.Drawing.Font("Consolas",9F);
   this.settingsNote.Name="settingsNote";this.settingsNote.Location=new System.Drawing.Point(20,520);this.settingsNote.Size=new System.Drawing.Size(840,56);this.settingsNote.Text="Leave Git blank to use bundled Git. A custom Git path disables managed Git updates. Both feeds require the trusted release key.";
   this.saveButton.Name="saveButton";this.saveButton.Location=new System.Drawing.Point(610,592);this.saveButton.Size=new System.Drawing.Size(120,38);this.saveButton.Text="Save";this.saveButton.Click+=new System.EventHandler(this.Save_Click);this.themeProvider.SetThemeRole(this.saveButton,"Primary");
   this.cancelDialogButton.Name="cancelDialogButton";this.cancelDialogButton.Location=new System.Drawing.Point(740,592);this.cancelDialogButton.Size=new System.Drawing.Size(120,38);this.cancelDialogButton.Text="Cancel";this.cancelDialogButton.DialogResult=System.Windows.Forms.DialogResult.Cancel;
   this.Controls.AddRange(new System.Windows.Forms.Control[]{this.themeLabel,this.themeBox,this.serverLabel,this.serverBox,this.gitLabel,this.gitBox,this.gitBrowse,this.gitFeedLabel,this.gitFeedBox,this.editorLabel,this.editorBox,this.editorBrowse,this.feedLabel,this.feedBox,this.keyLabel,this.keyBox,this.settingsNote,this.saveButton,this.cancelDialogButton});this.AcceptButton=this.saveButton;this.CancelButton=this.cancelDialogButton;this.Text="DQT Settings";
   this.AutoScaleDimensions=new System.Drawing.SizeF(7F,17F);
   this.AutoScaleMode=System.Windows.Forms.AutoScaleMode.Font;
   this.Font=new System.Drawing.Font("Segoe UI",10F);
   this.ClientSize=new System.Drawing.Size(890,650);
   this.Name="SettingsForm";
   this.FormBorderStyle=System.Windows.Forms.FormBorderStyle.FixedDialog;this.MaximizeBox=false;
   this.StartPosition=System.Windows.Forms.FormStartPosition.CenterParent;
   this.ResumeLayout(false);this.PerformLayout();
  }
 }
}
