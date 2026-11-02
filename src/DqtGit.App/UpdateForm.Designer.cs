namespace DqtGit.App {
 partial class UpdateForm {
  private System.ComponentModel.IContainer components=null;
  private ThemeProvider themeProvider;
  private System.Windows.Forms.Label versionLabel;
  private System.Windows.Forms.TextBox notesBox;
  private System.Windows.Forms.Label remindLabel;
  private System.Windows.Forms.ComboBox remindBox;
  private System.Windows.Forms.Button updateButton;
  private System.Windows.Forms.Button laterButton;
  private System.Windows.Forms.Button skipButton;
  protected override void Dispose(bool disposing){if(disposing&&components!=null)components.Dispose();base.Dispose(disposing);}
  private void InitializeComponent(){
   this.components=new System.ComponentModel.Container();
   this.themeProvider=new ThemeProvider(this.components);
   this.versionLabel=new System.Windows.Forms.Label();
   this.notesBox=new System.Windows.Forms.TextBox();
   this.remindLabel=new System.Windows.Forms.Label();
   this.remindBox=new System.Windows.Forms.ComboBox();
   this.updateButton=new System.Windows.Forms.Button();
   this.laterButton=new System.Windows.Forms.Button();
   this.skipButton=new System.Windows.Forms.Button();
   this.SuspendLayout();
   this.versionLabel.Name="versionLabel";this.versionLabel.Location=new System.Drawing.Point(20,20);this.versionLabel.Size=new System.Drawing.Size(720,70);this.versionLabel.Text="Update available";
   this.notesBox.Name="notesBox";this.notesBox.Location=new System.Drawing.Point(20,100);this.notesBox.Size=new System.Drawing.Size(720,260);this.notesBox.Text="";this.notesBox.Multiline=true;this.notesBox.ReadOnly=true;this.notesBox.ScrollBars=System.Windows.Forms.ScrollBars.Vertical;
   this.remindLabel.Name="remindLabel";this.remindLabel.Location=new System.Drawing.Point(20,384);this.remindLabel.Size=new System.Drawing.Size(180,28);this.remindLabel.Text="Remind me in";
   this.remindBox.Name="remindBox";this.remindBox.Location=new System.Drawing.Point(210,380);this.remindBox.Size=new System.Drawing.Size(220,30);this.remindBox.DropDownStyle=System.Windows.Forms.ComboBoxStyle.DropDownList;this.remindBox.Items.AddRange(new object[]{"1 hour","Tomorrow","7 days"});
   this.updateButton.Name="updateButton";this.updateButton.Location=new System.Drawing.Point(280,438);this.updateButton.Size=new System.Drawing.Size(150,36);this.updateButton.Text="Update now";this.updateButton.DialogResult=System.Windows.Forms.DialogResult.Yes;this.themeProvider.SetThemeRole(this.updateButton,"Primary");
   this.laterButton.Name="laterButton";this.laterButton.Location=new System.Drawing.Point(440,438);this.laterButton.Size=new System.Drawing.Size(140,36);this.laterButton.Text="Remind later";this.laterButton.DialogResult=System.Windows.Forms.DialogResult.No;
   this.skipButton.Name="skipButton";this.skipButton.Location=new System.Drawing.Point(590,438);this.skipButton.Size=new System.Drawing.Size(150,36);this.skipButton.Text="Skip this version";this.skipButton.DialogResult=System.Windows.Forms.DialogResult.Ignore;
   this.Controls.AddRange(new System.Windows.Forms.Control[]{this.versionLabel,this.notesBox,this.remindLabel,this.remindBox,this.updateButton,this.laterButton,this.skipButton});this.Text="DQT update";
   this.AutoScaleDimensions=new System.Drawing.SizeF(7F,17F);
   this.AutoScaleMode=System.Windows.Forms.AutoScaleMode.Font;
   this.Font=new System.Drawing.Font("Segoe UI",10F);
   this.ClientSize=new System.Drawing.Size(770,500);
   this.Name="UpdateForm";
   this.FormBorderStyle=System.Windows.Forms.FormBorderStyle.FixedDialog;this.MaximizeBox=false;
   this.StartPosition=System.Windows.Forms.FormStartPosition.CenterParent;
   this.ResumeLayout(false);this.PerformLayout();
  }
 }
}
