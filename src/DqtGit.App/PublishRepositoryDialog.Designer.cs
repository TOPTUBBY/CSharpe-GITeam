namespace DqtGit.App {
 partial class PublishRepositoryDialog {
  private System.ComponentModel.IContainer components=null;
  private ThemeProvider themeProvider;
  private System.Windows.Forms.Label nameLabel,ownerLabel,organizationHint;
  private System.Windows.Forms.TextBox nameBox;
  private System.Windows.Forms.RadioButton accountRadio,organizationRadio;
  private System.Windows.Forms.ComboBox organizationBox;
  private System.Windows.Forms.Button publishButton,cancelDialogButton;
  protected override void Dispose(bool disposing){if(disposing&&components!=null)components.Dispose();base.Dispose(disposing);}
  private void InitializeComponent(){
   this.components=new System.ComponentModel.Container();this.themeProvider=new ThemeProvider(this.components);
   this.nameLabel=new System.Windows.Forms.Label();this.nameBox=new System.Windows.Forms.TextBox();
   this.ownerLabel=new System.Windows.Forms.Label();this.accountRadio=new System.Windows.Forms.RadioButton();this.organizationRadio=new System.Windows.Forms.RadioButton();
   this.organizationBox=new System.Windows.Forms.ComboBox();this.organizationHint=new System.Windows.Forms.Label();
   this.publishButton=new System.Windows.Forms.Button();this.cancelDialogButton=new System.Windows.Forms.Button();
   this.SuspendLayout();
   this.nameLabel.Name="nameLabel";this.nameLabel.Text="Repository name";this.nameLabel.SetBounds(20,18,430,25);
   this.nameBox.Name="nameBox";this.nameBox.SetBounds(20,48,440,28);this.nameBox.Anchor=System.Windows.Forms.AnchorStyles.Top|System.Windows.Forms.AnchorStyles.Left|System.Windows.Forms.AnchorStyles.Right;
   this.ownerLabel.Name="ownerLabel";this.ownerLabel.Text="Owner (private repository)";this.ownerLabel.SetBounds(20,91,430,26);
   this.accountRadio.Name="accountRadio";this.accountRadio.Text="My account";this.accountRadio.Checked=true;this.accountRadio.SetBounds(24,123,430,30);this.accountRadio.CheckedChanged+=new System.EventHandler(this.Owner_Changed);
   this.organizationRadio.Name="organizationRadio";this.organizationRadio.Text="Organization";this.organizationRadio.SetBounds(24,163,430,30);this.organizationRadio.CheckedChanged+=new System.EventHandler(this.Owner_Changed);
   this.organizationBox.Name="organizationBox";this.organizationBox.DropDownStyle=System.Windows.Forms.ComboBoxStyle.DropDownList;this.organizationBox.SetBounds(44,202,416,28);this.organizationBox.Anchor=System.Windows.Forms.AnchorStyles.Top|System.Windows.Forms.AnchorStyles.Left|System.Windows.Forms.AnchorStyles.Right;
   this.organizationHint.Name="organizationHint";this.organizationHint.Text="Only organizations where you can create repositories are listed.";this.organizationHint.SetBounds(44,238,416,48);this.organizationHint.Anchor=System.Windows.Forms.AnchorStyles.Top|System.Windows.Forms.AnchorStyles.Left|System.Windows.Forms.AnchorStyles.Right;this.themeProvider.SetThemeRole(this.organizationHint,"Muted");
   this.publishButton.Name="publishButton";this.publishButton.Text="Create private repository";this.publishButton.SetBounds(135,302,190,38);this.publishButton.Anchor=System.Windows.Forms.AnchorStyles.Bottom|System.Windows.Forms.AnchorStyles.Right;this.publishButton.Click+=new System.EventHandler(this.Publish_Click);this.themeProvider.SetThemeRole(this.publishButton,"Primary");
   this.cancelDialogButton.Name="cancelDialogButton";this.cancelDialogButton.Text="Cancel";this.cancelDialogButton.SetBounds(337,302,123,38);this.cancelDialogButton.Anchor=System.Windows.Forms.AnchorStyles.Bottom|System.Windows.Forms.AnchorStyles.Right;this.cancelDialogButton.DialogResult=System.Windows.Forms.DialogResult.Cancel;
   this.Controls.AddRange(new System.Windows.Forms.Control[]{this.nameLabel,this.nameBox,this.ownerLabel,this.accountRadio,this.organizationRadio,this.organizationBox,this.organizationHint,this.publishButton,this.cancelDialogButton});
   this.AcceptButton=this.publishButton;this.CancelButton=this.cancelDialogButton;this.Text="Publish to Gitea";
   this.AutoScaleDimensions=new System.Drawing.SizeF(7F,17F);this.AutoScaleMode=System.Windows.Forms.AutoScaleMode.Font;this.Font=new System.Drawing.Font("Segoe UI",10F);this.ClientSize=new System.Drawing.Size(480,365);this.MinimumSize=new System.Drawing.Size(480,395);this.Name="PublishRepositoryDialog";this.StartPosition=System.Windows.Forms.FormStartPosition.CenterParent;
   this.ResumeLayout(false);this.PerformLayout();
  }
 }
}
