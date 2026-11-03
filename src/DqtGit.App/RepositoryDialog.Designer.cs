namespace DqtGit.App {
 partial class RepositoryDialog {
  private System.ComponentModel.IContainer components=null;
  private ThemeProvider themeProvider;
  private System.Windows.Forms.Label pathLabel;
  private System.Windows.Forms.TextBox pathBox;
  private System.Windows.Forms.Button browseButton,okButton,cancelDialogButton;
  protected override void Dispose(bool disposing){if(disposing&&components!=null)components.Dispose();base.Dispose(disposing);}
  private void InitializeComponent(){
   this.components=new System.ComponentModel.Container();this.themeProvider=new ThemeProvider(this.components);
   this.pathLabel=new System.Windows.Forms.Label();this.pathBox=new System.Windows.Forms.TextBox();this.browseButton=new System.Windows.Forms.Button();this.okButton=new System.Windows.Forms.Button();this.cancelDialogButton=new System.Windows.Forms.Button();this.SuspendLayout();
   this.pathLabel.Name="pathLabel";this.pathLabel.Text="Local path";this.pathLabel.SetBounds(24,25,400,25);
   this.pathBox.Name="pathBox";this.pathBox.SetBounds(24,58,325,25);this.pathBox.Anchor=System.Windows.Forms.AnchorStyles.Left|System.Windows.Forms.AnchorStyles.Top|System.Windows.Forms.AnchorStyles.Right;
   this.browseButton.Name="browseButton";this.browseButton.Text="Choose...";this.browseButton.SetBounds(357,56,96,32);this.browseButton.Anchor=System.Windows.Forms.AnchorStyles.Right|System.Windows.Forms.AnchorStyles.Top;this.browseButton.Click+=new System.EventHandler(this.Browse_Click);
   this.okButton.Name="okButton";this.okButton.Text="Add repository";this.okButton.SetBounds(195,125,130,34);this.okButton.Anchor=System.Windows.Forms.AnchorStyles.Right|System.Windows.Forms.AnchorStyles.Bottom;this.okButton.Click+=new System.EventHandler(this.Ok_Click);this.themeProvider.SetThemeRole(this.okButton,"Primary");
   this.cancelDialogButton.Name="cancelDialogButton";this.cancelDialogButton.Text="Cancel";this.cancelDialogButton.SetBounds(333,125,120,34);this.cancelDialogButton.Anchor=System.Windows.Forms.AnchorStyles.Right|System.Windows.Forms.AnchorStyles.Bottom;this.cancelDialogButton.DialogResult=System.Windows.Forms.DialogResult.Cancel;
   this.Controls.AddRange(new System.Windows.Forms.Control[]{this.pathLabel,this.pathBox,this.browseButton,this.okButton,this.cancelDialogButton});this.AcceptButton=this.okButton;this.CancelButton=this.cancelDialogButton;this.Text="Add local repository";
   this.AutoScaleDimensions=new System.Drawing.SizeF(7F,17F);this.AutoScaleMode=System.Windows.Forms.AutoScaleMode.Font;this.Font=new System.Drawing.Font("Segoe UI",10F);this.ClientSize=new System.Drawing.Size(477,184);this.MinimumSize=new System.Drawing.Size(430,215);this.Name="RepositoryDialog";this.StartPosition=System.Windows.Forms.FormStartPosition.CenterParent;this.ResumeLayout(false);this.PerformLayout();
  }
 }
}
