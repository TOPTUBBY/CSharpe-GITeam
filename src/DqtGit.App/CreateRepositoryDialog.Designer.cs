namespace DqtGit.App {
 partial class CreateRepositoryDialog {
  private System.ComponentModel.IContainer components=null;private ThemeProvider themeProvider;
  private System.Windows.Forms.Label nameLabel,pathLabel,descriptionLabel,visibilityLabel,visibilityHint,ignoreLabel,licenseLabel;
  private System.Windows.Forms.TextBox nameBox,pathBox,descriptionBox;
  private System.Windows.Forms.CheckBox readmeCheck;
  private System.Windows.Forms.ComboBox visibilityBox,ignoreBox,licenseBox;
  private System.Windows.Forms.Button browseButton,okButton,cancelDialogButton;
  protected override void Dispose(bool disposing){if(disposing&&components!=null)components.Dispose();base.Dispose(disposing);}
  private void InitializeComponent(){
   this.components=new System.ComponentModel.Container();this.themeProvider=new ThemeProvider(this.components);
   this.nameLabel=new System.Windows.Forms.Label();this.pathLabel=new System.Windows.Forms.Label();this.descriptionLabel=new System.Windows.Forms.Label();this.visibilityLabel=new System.Windows.Forms.Label();this.visibilityHint=new System.Windows.Forms.Label();this.ignoreLabel=new System.Windows.Forms.Label();this.licenseLabel=new System.Windows.Forms.Label();
   this.nameBox=new System.Windows.Forms.TextBox();this.pathBox=new System.Windows.Forms.TextBox();this.descriptionBox=new System.Windows.Forms.TextBox();this.readmeCheck=new System.Windows.Forms.CheckBox();this.visibilityBox=new System.Windows.Forms.ComboBox();this.ignoreBox=new System.Windows.Forms.ComboBox();this.licenseBox=new System.Windows.Forms.ComboBox();this.browseButton=new System.Windows.Forms.Button();this.okButton=new System.Windows.Forms.Button();this.cancelDialogButton=new System.Windows.Forms.Button();this.SuspendLayout();
   this.nameLabel.Name="nameLabel";this.nameLabel.Text="Name";this.nameLabel.SetBounds(24,16,400,24);
   this.nameBox.Name="nameBox";this.nameBox.SetBounds(24,43,401,26);this.nameBox.Anchor=System.Windows.Forms.AnchorStyles.Left|System.Windows.Forms.AnchorStyles.Top|System.Windows.Forms.AnchorStyles.Right;
   this.pathLabel.Name="pathLabel";this.pathLabel.Text="Local path (parent folder)";this.pathLabel.SetBounds(24,78,400,24);
   this.pathBox.Name="pathBox";this.pathBox.SetBounds(24,105,292,26);this.pathBox.Anchor=System.Windows.Forms.AnchorStyles.Left|System.Windows.Forms.AnchorStyles.Top|System.Windows.Forms.AnchorStyles.Right;
   this.browseButton.Name="browseButton";this.browseButton.Text="Choose...";this.browseButton.SetBounds(324,103,101,32);this.browseButton.Anchor=System.Windows.Forms.AnchorStyles.Top|System.Windows.Forms.AnchorStyles.Right;this.browseButton.Click+=new System.EventHandler(this.Browse_Click);
   this.descriptionLabel.Name="descriptionLabel";this.descriptionLabel.Text="Description (optional)";this.descriptionLabel.SetBounds(24,145,400,24);
   this.descriptionBox.Name="descriptionBox";this.descriptionBox.SetBounds(24,172,401,26);this.descriptionBox.Anchor=System.Windows.Forms.AnchorStyles.Top|System.Windows.Forms.AnchorStyles.Left|System.Windows.Forms.AnchorStyles.Right;
   this.visibilityLabel.Name="visibilityLabel";this.visibilityLabel.Text="Visibility on Gitea";this.visibilityLabel.SetBounds(24,207,400,24);
   this.visibilityBox.Name="visibilityBox";this.visibilityBox.SetBounds(24,234,401,28);this.visibilityBox.Anchor=System.Windows.Forms.AnchorStyles.Top|System.Windows.Forms.AnchorStyles.Left|System.Windows.Forms.AnchorStyles.Right;this.visibilityBox.DropDownStyle=System.Windows.Forms.ComboBoxStyle.DropDownList;this.visibilityBox.Items.AddRange(new object[]{"Private","Public"});this.visibilityBox.SelectedIndexChanged+=new System.EventHandler(this.Visibility_Changed);
   this.visibilityHint.Name="visibilityHint";this.visibilityHint.Text="Applied when published to Gitea; this step creates local files.";this.visibilityHint.SetBounds(24,268,401,32);this.themeProvider.SetThemeRole(this.visibilityHint,"Muted");
   this.readmeCheck.Name="readmeCheck";this.readmeCheck.Text="Initialize this repository with a README";this.readmeCheck.SetBounds(24,302,400,30);
   this.ignoreLabel.Name="ignoreLabel";this.ignoreLabel.Text="Git ignore";this.ignoreLabel.SetBounds(24,342,400,24);
   this.ignoreBox.Name="ignoreBox";this.ignoreBox.SetBounds(24,369,401,28);this.ignoreBox.Anchor=System.Windows.Forms.AnchorStyles.Top|System.Windows.Forms.AnchorStyles.Left|System.Windows.Forms.AnchorStyles.Right;this.ignoreBox.DropDownStyle=System.Windows.Forms.ComboBoxStyle.DropDownList;
   this.licenseLabel.Name="licenseLabel";this.licenseLabel.Text="License (some types use Git user.name)";this.licenseLabel.SetBounds(24,408,400,24);
   this.licenseBox.Name="licenseBox";this.licenseBox.SetBounds(24,435,401,28);this.licenseBox.Anchor=System.Windows.Forms.AnchorStyles.Top|System.Windows.Forms.AnchorStyles.Left|System.Windows.Forms.AnchorStyles.Right;this.licenseBox.DropDownStyle=System.Windows.Forms.ComboBoxStyle.DropDownList;this.licenseBox.MaxDropDownItems=12;
   this.okButton.Name="okButton";this.okButton.Text="Create repository";this.okButton.SetBounds(165,488,130,34);this.okButton.Anchor=System.Windows.Forms.AnchorStyles.Bottom|System.Windows.Forms.AnchorStyles.Right;this.okButton.Click+=new System.EventHandler(this.Ok_Click);this.themeProvider.SetThemeRole(this.okButton,"Primary");
   this.cancelDialogButton.Name="cancelDialogButton";this.cancelDialogButton.Text="Cancel";this.cancelDialogButton.SetBounds(305,488,120,34);this.cancelDialogButton.Anchor=System.Windows.Forms.AnchorStyles.Bottom|System.Windows.Forms.AnchorStyles.Right;this.cancelDialogButton.DialogResult=System.Windows.Forms.DialogResult.Cancel;
   this.Controls.AddRange(new System.Windows.Forms.Control[]{this.nameLabel,this.nameBox,this.pathLabel,this.pathBox,this.browseButton,this.descriptionLabel,this.descriptionBox,this.visibilityLabel,this.visibilityBox,this.visibilityHint,this.readmeCheck,this.ignoreLabel,this.ignoreBox,this.licenseLabel,this.licenseBox,this.okButton,this.cancelDialogButton});this.AcceptButton=this.okButton;this.CancelButton=this.cancelDialogButton;this.Text="Create a new repository";
   this.AutoScaleDimensions=new System.Drawing.SizeF(7F,17F);this.AutoScaleMode=System.Windows.Forms.AutoScaleMode.Font;this.Font=new System.Drawing.Font("Segoe UI",10F);this.ClientSize=new System.Drawing.Size(449,545);this.MinimumSize=new System.Drawing.Size(445,575);this.Name="CreateRepositoryDialog";this.StartPosition=System.Windows.Forms.FormStartPosition.CenterParent;this.ResumeLayout(false);this.PerformLayout();
  }
 }
}
