namespace DqtGit.App {
 partial class ActionDialog {
  private System.ComponentModel.IContainer components=null;
  private ThemeProvider themeProvider;
  private System.Windows.Forms.Label operationLabel;
  private System.Windows.Forms.ComboBox operationBox;
  private System.Windows.Forms.Label targetLabel;
  private System.Windows.Forms.TextBox targetBox;
  private System.Windows.Forms.Label secondaryLabel;
  private System.Windows.Forms.TextBox secondaryBox;
  private System.Windows.Forms.TextBox helpBox;
  private System.Windows.Forms.Button runButton;
  private System.Windows.Forms.Button cancelDialogButton;
  protected override void Dispose(bool disposing){if(disposing&&components!=null)components.Dispose();base.Dispose(disposing);}
  private void InitializeComponent(){
   this.components=new System.ComponentModel.Container();
   this.themeProvider=new ThemeProvider(this.components);
   this.operationLabel=new System.Windows.Forms.Label();
   this.operationBox=new System.Windows.Forms.ComboBox();
   this.targetLabel=new System.Windows.Forms.Label();
   this.targetBox=new System.Windows.Forms.TextBox();
   this.secondaryLabel=new System.Windows.Forms.Label();
   this.secondaryBox=new System.Windows.Forms.TextBox();
   this.helpBox=new System.Windows.Forms.TextBox();
   this.runButton=new System.Windows.Forms.Button();
   this.cancelDialogButton=new System.Windows.Forms.Button();
   this.SuspendLayout();
   this.operationLabel.Name="operationLabel";this.operationLabel.Location=new System.Drawing.Point(20,26);this.operationLabel.Size=new System.Drawing.Size(160,28);this.operationLabel.Text="Action";
   this.operationBox.Name="operationBox";this.operationBox.Location=new System.Drawing.Point(190,22);this.operationBox.Size=new System.Drawing.Size(560,30);this.operationBox.DropDownStyle=System.Windows.Forms.ComboBoxStyle.DropDownList;this.operationBox.SelectedIndexChanged+=new System.EventHandler(this.Operation_Changed);
   this.targetLabel.Name="targetLabel";this.targetLabel.Location=new System.Drawing.Point(20,80);this.targetLabel.Size=new System.Drawing.Size(160,28);this.targetLabel.Text="Target / name";
   this.targetBox.Name="targetBox";this.targetBox.Location=new System.Drawing.Point(190,76);this.targetBox.Size=new System.Drawing.Size(560,30);this.targetBox.Text="";
   this.secondaryLabel.Name="secondaryLabel";this.secondaryLabel.Location=new System.Drawing.Point(20,134);this.secondaryLabel.Size=new System.Drawing.Size(160,28);this.secondaryLabel.Text="Message / second value";
   this.secondaryBox.Name="secondaryBox";this.secondaryBox.Location=new System.Drawing.Point(190,130);this.secondaryBox.Size=new System.Drawing.Size(560,82);this.secondaryBox.Text="";this.secondaryBox.Multiline=true;this.secondaryBox.ScrollBars=System.Windows.Forms.ScrollBars.Vertical;
   this.helpBox.Name="helpBox";this.helpBox.Location=new System.Drawing.Point(20,234);this.helpBox.Size=new System.Drawing.Size(730,190);this.helpBox.Text="";this.helpBox.Multiline=true;this.helpBox.ReadOnly=true;this.helpBox.ScrollBars=System.Windows.Forms.ScrollBars.Vertical;
   this.runButton.Name="runButton";this.runButton.Location=new System.Drawing.Point(500,450);this.runButton.Size=new System.Drawing.Size(120,34);this.runButton.Text="Run action";this.runButton.DialogResult=System.Windows.Forms.DialogResult.OK;this.themeProvider.SetThemeRole(this.runButton,"Primary");
   this.cancelDialogButton.Name="cancelDialogButton";this.cancelDialogButton.Location=new System.Drawing.Point(630,450);this.cancelDialogButton.Size=new System.Drawing.Size(120,34);this.cancelDialogButton.Text="Cancel";this.cancelDialogButton.DialogResult=System.Windows.Forms.DialogResult.Cancel;
   this.Controls.AddRange(new System.Windows.Forms.Control[]{this.operationLabel,this.operationBox,this.targetLabel,this.targetBox,this.secondaryLabel,this.secondaryBox,this.helpBox,this.runButton,this.cancelDialogButton});this.Text="Git actions";this.AcceptButton=this.runButton;this.CancelButton=this.cancelDialogButton;
   this.AutoScaleDimensions=new System.Drawing.SizeF(7F,17F);
   this.AutoScaleMode=System.Windows.Forms.AutoScaleMode.Font;
   this.Font=new System.Drawing.Font("Segoe UI",10F);
   this.ClientSize=new System.Drawing.Size(780,510);
   this.Name="ActionDialog";
   this.FormBorderStyle=System.Windows.Forms.FormBorderStyle.FixedDialog;this.MaximizeBox=false;
   this.StartPosition=System.Windows.Forms.FormStartPosition.CenterParent;
   this.ResumeLayout(false);this.PerformLayout();
  }
 }
}
