namespace DqtGit.App {
 partial class InputDialog {
  private System.ComponentModel.IContainer components=null;
  private ThemeProvider themeProvider;
  private System.Windows.Forms.Label promptLabel;
  private System.Windows.Forms.TextBox inputBox;
  private System.Windows.Forms.FlowLayoutPanel buttonPanel;
  private System.Windows.Forms.Button okButton;
  private System.Windows.Forms.Button cancelDialogButton;
  protected override void Dispose(bool disposing){if(disposing&&components!=null)components.Dispose();base.Dispose(disposing);}
  private void InitializeComponent(){
   this.components=new System.ComponentModel.Container();
   this.themeProvider=new ThemeProvider(this.components);
   this.promptLabel=new System.Windows.Forms.Label();
   this.inputBox=new System.Windows.Forms.TextBox();
   this.buttonPanel=new System.Windows.Forms.FlowLayoutPanel();
   this.okButton=new System.Windows.Forms.Button();
   this.cancelDialogButton=new System.Windows.Forms.Button();
   this.SuspendLayout();
   this.promptLabel.Dock=System.Windows.Forms.DockStyle.Top;this.promptLabel.Height=64;this.promptLabel.Padding=new System.Windows.Forms.Padding(12);this.promptLabel.Text="Enter a value";
   this.inputBox.Multiline=true;this.inputBox.AcceptsReturn=true;this.inputBox.AcceptsTab=true;this.inputBox.ScrollBars=System.Windows.Forms.ScrollBars.Both;this.inputBox.Dock=System.Windows.Forms.DockStyle.Fill;this.inputBox.Font=new System.Drawing.Font("Consolas",10F);
   this.buttonPanel.Dock=System.Windows.Forms.DockStyle.Bottom;this.buttonPanel.Height=52;this.buttonPanel.FlowDirection=System.Windows.Forms.FlowDirection.RightToLeft;this.buttonPanel.Padding=new System.Windows.Forms.Padding(8);
   this.okButton.Text="OK";this.okButton.Width=110;this.okButton.Height=32;this.okButton.DialogResult=System.Windows.Forms.DialogResult.OK;this.themeProvider.SetThemeRole(this.okButton,"Primary");
   this.cancelDialogButton.Text="Cancel";this.cancelDialogButton.Width=110;this.cancelDialogButton.Height=32;this.cancelDialogButton.DialogResult=System.Windows.Forms.DialogResult.Cancel;
   this.buttonPanel.Controls.AddRange(new System.Windows.Forms.Control[]{this.okButton,this.cancelDialogButton});
   this.Controls.Add(this.inputBox);this.Controls.Add(this.promptLabel);this.Controls.Add(this.buttonPanel);
   this.AcceptButton=this.okButton;this.CancelButton=this.cancelDialogButton;this.Text="GITeam input";this.MinimumSize=new System.Drawing.Size(620,400);
   this.AutoScaleDimensions=new System.Drawing.SizeF(7F,17F);
   this.AutoScaleMode=System.Windows.Forms.AutoScaleMode.Font;
   this.Font=new System.Drawing.Font("Segoe UI",10F);
   this.ClientSize=new System.Drawing.Size(760,540);
   this.Name="InputDialog";

   this.StartPosition=System.Windows.Forms.FormStartPosition.CenterParent;
   this.ResumeLayout(false);this.PerformLayout();
  }
 }
}
