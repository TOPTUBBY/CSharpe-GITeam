namespace DqtGit.App {
 partial class WorkflowDetailsDialog {
  private System.ComponentModel.IContainer components=null;
  private ThemeProvider themeProvider;
  private System.Windows.Forms.TextBox detailsBox;
  private System.Windows.Forms.Button closeButton;
  private System.Windows.Forms.TableLayoutPanel layout;
  protected override void Dispose(bool disposing){if(disposing&&components!=null)components.Dispose();base.Dispose(disposing);}
  private void InitializeComponent(){
   this.components=new System.ComponentModel.Container();this.themeProvider=new ThemeProvider(this.components);
   this.detailsBox=new System.Windows.Forms.TextBox();this.closeButton=new System.Windows.Forms.Button();this.layout=new System.Windows.Forms.TableLayoutPanel();
   this.SuspendLayout();
   this.layout.Name="layout";this.layout.Dock=System.Windows.Forms.DockStyle.Fill;this.layout.Padding=new System.Windows.Forms.Padding(14);this.layout.ColumnCount=1;this.layout.RowCount=2;
   this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent,100F));this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute,48F));
   this.detailsBox.Name="detailsBox";this.detailsBox.Dock=System.Windows.Forms.DockStyle.Fill;this.detailsBox.Multiline=true;this.detailsBox.ReadOnly=true;this.detailsBox.WordWrap=false;this.detailsBox.ScrollBars=System.Windows.Forms.ScrollBars.Both;this.detailsBox.Font=new System.Drawing.Font("Consolas",10F);
   this.closeButton.Name="closeButton";this.closeButton.Text="Close";this.closeButton.Dock=System.Windows.Forms.DockStyle.Right;this.closeButton.Width=110;this.closeButton.Height=34;this.closeButton.DialogResult=System.Windows.Forms.DialogResult.Cancel;
   this.layout.Controls.Add(this.detailsBox,0,0);this.layout.Controls.Add(this.closeButton,0,1);this.Controls.Add(this.layout);
   this.CancelButton=this.closeButton;this.Name="WorkflowDetailsDialog";this.Text="Details";this.Font=new System.Drawing.Font("Segoe UI",10F);
   this.AutoScaleDimensions=new System.Drawing.SizeF(7F,17F);this.AutoScaleMode=System.Windows.Forms.AutoScaleMode.Font;
   this.ClientSize=new System.Drawing.Size(850,600);this.MinimumSize=new System.Drawing.Size(540,360);this.StartPosition=System.Windows.Forms.FormStartPosition.CenterParent;
   this.ResumeLayout(false);
  }
 }
}
