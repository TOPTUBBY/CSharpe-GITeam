namespace DqtGit.App {
 partial class PatchForm {
  private System.ComponentModel.IContainer components=null;
  private ThemeProvider themeProvider;
  private System.Windows.Forms.Label instructions;
  private System.Windows.Forms.SplitContainer patchSplit;
  private System.Windows.Forms.CheckedListBox hunkList;
  private System.Windows.Forms.CheckedListBox lineList;
  private System.Windows.Forms.TextBox patchBox;
  private System.Windows.Forms.FlowLayoutPanel buttonPanel;
  private System.Windows.Forms.Button commitPatchButton;
  private System.Windows.Forms.Button cancelDialogButton;
  protected override void Dispose(bool disposing){if(disposing&&components!=null)components.Dispose();base.Dispose(disposing);}
  private void InitializeComponent(){
   this.components=new System.ComponentModel.Container();
   this.themeProvider=new ThemeProvider(this.components);
   this.instructions=new System.Windows.Forms.Label();
   this.patchSplit=new System.Windows.Forms.SplitContainer();
   this.hunkList=new System.Windows.Forms.CheckedListBox();
   this.lineList=new System.Windows.Forms.CheckedListBox();this.lineList.Name="lineList";
   this.patchBox=new System.Windows.Forms.TextBox();
   this.buttonPanel=new System.Windows.Forms.FlowLayoutPanel();
   this.commitPatchButton=new System.Windows.Forms.Button();
   this.cancelDialogButton=new System.Windows.Forms.Button();
   this.SuspendLayout();
   this.instructions.Text="Select hunks, then check changed lines below. Review the patch before committing; unchecked edits stay in your working tree.";this.instructions.Padding=new System.Windows.Forms.Padding(12);this.instructions.Dock=System.Windows.Forms.DockStyle.Top;this.instructions.Height=56;
   this.patchSplit.Size=new System.Drawing.Size(1000,580);this.patchSplit.Dock=System.Windows.Forms.DockStyle.Fill;this.patchSplit.SplitterDistance=280;
   this.hunkList.Dock=System.Windows.Forms.DockStyle.Top;this.hunkList.Height=180;this.hunkList.CheckOnClick=true;this.hunkList.ItemCheck+=new System.Windows.Forms.ItemCheckEventHandler(this.Hunk_Checked);this.hunkList.SelectedIndexChanged+=new System.EventHandler(this.Hunk_Selected);
   this.lineList.Dock=System.Windows.Forms.DockStyle.Fill;this.lineList.CheckOnClick=true;this.lineList.HorizontalScrollbar=true;this.lineList.Font=new System.Drawing.Font("Consolas",9F);this.lineList.ItemCheck+=new System.Windows.Forms.ItemCheckEventHandler(this.Line_Checked);
   this.patchBox.Multiline=true;this.patchBox.WordWrap=false;this.patchBox.AcceptsReturn=true;this.patchBox.AcceptsTab=true;this.patchBox.ScrollBars=System.Windows.Forms.ScrollBars.Both;this.patchBox.Dock=System.Windows.Forms.DockStyle.Fill;this.patchBox.Font=new System.Drawing.Font("Consolas",10F);
   this.patchSplit.Panel1.Controls.Add(this.lineList);this.patchSplit.Panel1.Controls.Add(this.hunkList);this.patchSplit.Panel2.Controls.Add(this.patchBox);
   this.buttonPanel.Dock=System.Windows.Forms.DockStyle.Bottom;this.buttonPanel.Height=52;this.buttonPanel.FlowDirection=System.Windows.Forms.FlowDirection.RightToLeft;this.buttonPanel.Padding=new System.Windows.Forms.Padding(8);
   this.commitPatchButton.Text="Commit selected patch";this.commitPatchButton.Width=210;this.commitPatchButton.Height=32;this.commitPatchButton.DialogResult=System.Windows.Forms.DialogResult.OK;this.themeProvider.SetThemeRole(this.commitPatchButton,"Primary");
   this.cancelDialogButton.Text="Cancel";this.cancelDialogButton.Width=110;this.cancelDialogButton.Height=32;this.cancelDialogButton.DialogResult=System.Windows.Forms.DialogResult.Cancel;this.buttonPanel.Controls.AddRange(new System.Windows.Forms.Control[]{this.commitPatchButton,this.cancelDialogButton});
   this.Controls.Add(this.patchSplit);this.Controls.Add(this.instructions);this.Controls.Add(this.buttonPanel);this.Text="Partial commit";this.AcceptButton=this.commitPatchButton;this.CancelButton=this.cancelDialogButton;
   this.AutoScaleDimensions=new System.Drawing.SizeF(7F,17F);
   this.AutoScaleMode=System.Windows.Forms.AutoScaleMode.Font;
   this.Font=new System.Drawing.Font("Segoe UI",10F);
   this.ClientSize=new System.Drawing.Size(1020,700);
   this.Name="PatchForm";

   this.StartPosition=System.Windows.Forms.FormStartPosition.CenterParent;
   this.ResumeLayout(false);this.PerformLayout();
  }
 }
}
