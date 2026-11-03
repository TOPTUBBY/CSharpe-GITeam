namespace DqtGit.App {
 partial class CloneRepositoryDialog {
  private System.ComponentModel.IContainer components=null;private ThemeProvider themeProvider;
  private System.Windows.Forms.TabControl sourceTabs;private System.Windows.Forms.TabPage urlTab,giteaTab;
  private System.Windows.Forms.Label urlLabel,pathLabel,targetLabel,giteaLabel;
  private System.Windows.Forms.TextBox urlBox,pathBox,filterBox;private System.Windows.Forms.ListBox remoteList;
  private System.Windows.Forms.Button browseButton,loadButton,okButton,cancelDialogButton;
  protected override void Dispose(bool disposing){if(disposing&&components!=null)components.Dispose();base.Dispose(disposing);}
  private void InitializeComponent(){
   this.components=new System.ComponentModel.Container();this.themeProvider=new ThemeProvider(this.components);
   this.sourceTabs=new System.Windows.Forms.TabControl();this.urlTab=new System.Windows.Forms.TabPage();this.giteaTab=new System.Windows.Forms.TabPage();this.urlLabel=new System.Windows.Forms.Label();this.pathLabel=new System.Windows.Forms.Label();this.targetLabel=new System.Windows.Forms.Label();this.giteaLabel=new System.Windows.Forms.Label();
   this.urlBox=new System.Windows.Forms.TextBox();this.pathBox=new System.Windows.Forms.TextBox();this.filterBox=new System.Windows.Forms.TextBox();this.remoteList=new System.Windows.Forms.ListBox();this.browseButton=new System.Windows.Forms.Button();this.loadButton=new System.Windows.Forms.Button();this.okButton=new System.Windows.Forms.Button();this.cancelDialogButton=new System.Windows.Forms.Button();this.SuspendLayout();
   this.sourceTabs.Name="sourceTabs";this.sourceTabs.SetBounds(18,14,490,224);this.sourceTabs.Anchor=System.Windows.Forms.AnchorStyles.Top|System.Windows.Forms.AnchorStyles.Left|System.Windows.Forms.AnchorStyles.Right;
   this.urlTab.Name="urlTab";this.urlTab.Text="URL";this.giteaTab.Name="giteaTab";this.giteaTab.Text="Gitea";this.sourceTabs.Controls.AddRange(new System.Windows.Forms.Control[]{this.urlTab,this.giteaTab});
   this.urlLabel.Name="urlLabel";this.urlLabel.Text="Remote URL";this.urlLabel.SetBounds(14,20,400,24);
   this.urlBox.Name="urlBox";this.urlBox.SetBounds(14,52,443,26);this.urlBox.Anchor=System.Windows.Forms.AnchorStyles.Top|System.Windows.Forms.AnchorStyles.Left|System.Windows.Forms.AnchorStyles.Right;this.urlBox.TextChanged+=new System.EventHandler(this.Url_Changed);this.urlTab.Controls.AddRange(new System.Windows.Forms.Control[]{this.urlLabel,this.urlBox});
   this.filterBox.Name="filterBox";this.filterBox.SetBounds(14,14,322,26);this.filterBox.Anchor=System.Windows.Forms.AnchorStyles.Top|System.Windows.Forms.AnchorStyles.Left|System.Windows.Forms.AnchorStyles.Right;this.filterBox.TextChanged+=new System.EventHandler(this.Filter_Changed);
   this.loadButton.Name="loadButton";this.loadButton.Text="Refresh";this.loadButton.SetBounds(346,12,111,32);this.loadButton.Anchor=System.Windows.Forms.AnchorStyles.Top|System.Windows.Forms.AnchorStyles.Right;this.loadButton.Click+=new System.EventHandler(this.Load_Click);
   this.remoteList.Name="remoteList";this.remoteList.SetBounds(14,51,443,117);this.remoteList.Anchor=System.Windows.Forms.AnchorStyles.Top|System.Windows.Forms.AnchorStyles.Left|System.Windows.Forms.AnchorStyles.Right;this.remoteList.IntegralHeight=false;this.remoteList.SelectedIndexChanged+=new System.EventHandler(this.Remote_Changed);
   this.giteaLabel.Name="giteaLabel";this.giteaLabel.Text="Choose a repository to fill its clone URL.";this.giteaLabel.SetBounds(14,173,442,25);this.giteaTab.Controls.AddRange(new System.Windows.Forms.Control[]{this.filterBox,this.loadButton,this.remoteList,this.giteaLabel});
   this.pathLabel.Name="pathLabel";this.pathLabel.Text="Local path (parent folder)";this.pathLabel.SetBounds(24,249,460,24);
   this.pathBox.Name="pathBox";this.pathBox.SetBounds(24,279,372,26);this.pathBox.Anchor=System.Windows.Forms.AnchorStyles.Top|System.Windows.Forms.AnchorStyles.Left|System.Windows.Forms.AnchorStyles.Right;this.pathBox.TextChanged+=new System.EventHandler(this.Url_Changed);
   this.browseButton.Name="browseButton";this.browseButton.Text="Choose...";this.browseButton.SetBounds(406,277,102,32);this.browseButton.Anchor=System.Windows.Forms.AnchorStyles.Top|System.Windows.Forms.AnchorStyles.Right;this.browseButton.Click+=new System.EventHandler(this.Browse_Click);
   this.targetLabel.Name="targetLabel";this.targetLabel.Text="Enter a remote URL and local parent folder.";this.targetLabel.SetBounds(24,319,484,35);this.targetLabel.Anchor=System.Windows.Forms.AnchorStyles.Top|System.Windows.Forms.AnchorStyles.Left|System.Windows.Forms.AnchorStyles.Right;this.themeProvider.SetThemeRole(this.targetLabel,"Muted");
   this.okButton.Name="okButton";this.okButton.Text="Clone";this.okButton.SetBounds(256,373,120,34);this.okButton.Anchor=System.Windows.Forms.AnchorStyles.Bottom|System.Windows.Forms.AnchorStyles.Right;this.okButton.Click+=new System.EventHandler(this.Ok_Click);this.themeProvider.SetThemeRole(this.okButton,"Primary");
   this.cancelDialogButton.Name="cancelDialogButton";this.cancelDialogButton.Text="Cancel";this.cancelDialogButton.SetBounds(388,373,120,34);this.cancelDialogButton.Anchor=System.Windows.Forms.AnchorStyles.Bottom|System.Windows.Forms.AnchorStyles.Right;this.cancelDialogButton.DialogResult=System.Windows.Forms.DialogResult.Cancel;
   this.Controls.AddRange(new System.Windows.Forms.Control[]{this.sourceTabs,this.pathLabel,this.pathBox,this.browseButton,this.targetLabel,this.okButton,this.cancelDialogButton});this.AcceptButton=this.okButton;this.CancelButton=this.cancelDialogButton;this.Text="Clone a repository";
   this.AutoScaleDimensions=new System.Drawing.SizeF(7F,17F);this.AutoScaleMode=System.Windows.Forms.AutoScaleMode.Font;this.Font=new System.Drawing.Font("Segoe UI",10F);this.ClientSize=new System.Drawing.Size(532,431);this.MinimumSize=new System.Drawing.Size(510,460);this.Name="CloneRepositoryDialog";this.StartPosition=System.Windows.Forms.FormStartPosition.CenterParent;this.ResumeLayout(false);this.PerformLayout();
  }
 }
}
