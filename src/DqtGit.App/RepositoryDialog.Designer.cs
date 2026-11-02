namespace DqtGit.App {
 partial class RepositoryDialog {
  private System.ComponentModel.IContainer components=null;
  private ThemeProvider themeProvider;
  private System.Windows.Forms.Label modeLabel;
  private System.Windows.Forms.ComboBox modeBox;
  private System.Windows.Forms.Label urlLabel;
  private System.Windows.Forms.TextBox urlBox;
  private System.Windows.Forms.Label pathLabel;
  private System.Windows.Forms.TextBox pathBox;
  private System.Windows.Forms.Button browseButton;
  private System.Windows.Forms.Button loadButton;
  private System.Windows.Forms.ListBox remoteList;
  private System.Windows.Forms.CheckBox profileCheck;
  private System.Windows.Forms.ComboBox profileBox;
  private System.Windows.Forms.Button okButton;
  private System.Windows.Forms.Button cancelDialogButton;
  protected override void Dispose(bool disposing){if(disposing&&components!=null)components.Dispose();base.Dispose(disposing);}
  private void InitializeComponent(){
   this.components=new System.ComponentModel.Container();
   this.themeProvider=new ThemeProvider(this.components);
   this.modeLabel=new System.Windows.Forms.Label();
   this.modeBox=new System.Windows.Forms.ComboBox();
   this.urlLabel=new System.Windows.Forms.Label();
   this.urlBox=new System.Windows.Forms.TextBox();
   this.pathLabel=new System.Windows.Forms.Label();
   this.pathBox=new System.Windows.Forms.TextBox();
   this.browseButton=new System.Windows.Forms.Button();
   this.loadButton=new System.Windows.Forms.Button();
   this.remoteList=new System.Windows.Forms.ListBox();
   this.profileCheck=new System.Windows.Forms.CheckBox();
   this.profileBox=new System.Windows.Forms.ComboBox();
   this.okButton=new System.Windows.Forms.Button();
   this.cancelDialogButton=new System.Windows.Forms.Button();
   this.SuspendLayout();
   this.modeLabel.Name="modeLabel";this.modeLabel.Location=new System.Drawing.Point(20,24);this.modeLabel.Size=new System.Drawing.Size(140,28);this.modeLabel.Text="Operation";
   this.modeBox.Name="modeBox";this.modeBox.Location=new System.Drawing.Point(170,20);this.modeBox.Size=new System.Drawing.Size(540,30);this.modeBox.DropDownStyle=System.Windows.Forms.ComboBoxStyle.DropDownList;this.modeBox.Items.AddRange(new object[]{"Add existing","New local","Clone URL","Clone from Gitea"});
   this.urlLabel.Name="urlLabel";this.urlLabel.Location=new System.Drawing.Point(20,74);this.urlLabel.Size=new System.Drawing.Size(140,28);this.urlLabel.Text="Remote URL";
   this.urlBox.Name="urlBox";this.urlBox.Location=new System.Drawing.Point(170,70);this.urlBox.Size=new System.Drawing.Size(540,30);this.urlBox.Text="";
   this.pathLabel.Name="pathLabel";this.pathLabel.Location=new System.Drawing.Point(20,124);this.pathLabel.Size=new System.Drawing.Size(140,28);this.pathLabel.Text="Local folder";
   this.pathBox.Name="pathBox";this.pathBox.Location=new System.Drawing.Point(170,120);this.pathBox.Size=new System.Drawing.Size(440,30);this.pathBox.Text="";
   this.browseButton.Name="browseButton";this.browseButton.Location=new System.Drawing.Point(620,119);this.browseButton.Size=new System.Drawing.Size(90,32);this.browseButton.Text="Browse...";this.browseButton.Click+=new System.EventHandler(this.Browse_Click);
   this.loadButton.Name="loadButton";this.loadButton.Location=new System.Drawing.Point(170,166);this.loadButton.Size=new System.Drawing.Size(220,32);this.loadButton.Text="Load Gitea repositories";this.loadButton.Click+=new System.EventHandler(this.Load_Click);
   this.remoteList.Name="remoteList";this.remoteList.Location=new System.Drawing.Point(170,208);this.remoteList.Size=new System.Drawing.Size(540,150);this.remoteList.IntegralHeight=false;this.remoteList.SelectedIndexChanged+=new System.EventHandler(this.Remote_Changed);
   this.profileCheck.Name="profileCheck";this.profileCheck.Location=new System.Drawing.Point(170,372);this.profileCheck.Size=new System.Drawing.Size(540,30);this.profileCheck.Text="Apply engineering ignore profile (new repositories only)";
   this.profileBox.Name="profileBox";this.profileBox.Location=new System.Drawing.Point(170,410);this.profileBox.Size=new System.Drawing.Size(540,30);this.profileBox.DropDownStyle=System.Windows.Forms.ComboBoxStyle.DropDownList;this.profileBox.Items.AddRange(new object[]{"CANoe / vTESTstudio","C# / .NET","Python"});
   this.okButton.Name="okButton";this.okButton.Location=new System.Drawing.Point(460,466);this.okButton.Size=new System.Drawing.Size(120,34);this.okButton.Text="Continue";this.okButton.Click+=new System.EventHandler(this.Ok_Click);this.themeProvider.SetThemeRole(this.okButton,"Primary");
   this.cancelDialogButton.Name="cancelDialogButton";this.cancelDialogButton.Location=new System.Drawing.Point(590,466);this.cancelDialogButton.Size=new System.Drawing.Size(120,34);this.cancelDialogButton.Text="Cancel";this.cancelDialogButton.DialogResult=System.Windows.Forms.DialogResult.Cancel;
   this.Controls.AddRange(new System.Windows.Forms.Control[]{this.modeLabel,this.modeBox,this.urlLabel,this.urlBox,this.pathLabel,this.pathBox,this.browseButton,this.loadButton,this.remoteList,this.profileCheck,this.profileBox,this.okButton,this.cancelDialogButton});this.Text="Add / create / clone repository";this.AcceptButton=this.okButton;this.CancelButton=this.cancelDialogButton;
   this.AutoScaleDimensions=new System.Drawing.SizeF(7F,17F);
   this.AutoScaleMode=System.Windows.Forms.AutoScaleMode.Font;
   this.Font=new System.Drawing.Font("Segoe UI",10F);
   this.ClientSize=new System.Drawing.Size(740,530);
   this.Name="RepositoryDialog";
   this.FormBorderStyle=System.Windows.Forms.FormBorderStyle.FixedDialog;this.MaximizeBox=false;
   this.StartPosition=System.Windows.Forms.FormStartPosition.CenterParent;
   this.ResumeLayout(false);this.PerformLayout();
  }
 }
}
