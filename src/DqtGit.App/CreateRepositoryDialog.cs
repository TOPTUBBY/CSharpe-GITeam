using System;
using System.IO;
using System.Windows.Forms;
using DqtGit.Core;
namespace DqtGit.App {
 public partial class CreateRepositoryDialog:Form,IThemedView {
  public ThemeProvider Theme {get{return themeProvider;}}
  public RepositoryCreationOptions Options {get{return new RepositoryCreationOptions{Name=nameBox.Text.Trim(),ParentPath=pathBox.Text.Trim(),Description=descriptionBox.Text.Trim(),InitializeReadme=readmeCheck.Checked,IgnoreTemplate=Convert.ToString(ignoreBox.SelectedItem),License=Convert.ToString(licenseBox.SelectedItem),Visibility=Convert.ToString(visibilityBox.SelectedItem)};}}
  public CreateRepositoryDialog(){InitializeComponent();Icon=BrandAssets.AppIcon;ignoreBox.Items.AddRange(RepositoryTemplates.Ignores);licenseBox.Items.AddRange(RepositoryTemplates.Licenses);ignoreBox.SelectedIndex=0;licenseBox.SelectedIndex=0;visibilityBox.SelectedIndex=0;
   InputHints.Set(nameBox,"e.g., CANoe-Equipment-Tests");InputHints.Set(pathBox,@"e.g., D:\Projects (parent folder)");InputHints.Set(descriptionBox,"e.g., CANoe test configurations");
  }
  void Visibility_Changed(object sender,EventArgs e){visibilityHint.Text=visibilityBox.SelectedIndex==1?"Public when published to Gitea; no upload happens here.":"Private when published to Gitea; no upload happens here.";}
  void Browse_Click(object sender,EventArgs e){using(var folder=new FolderBrowserDialog{Description="Choose the parent folder for the new repository",ShowNewFolderButton=true})if(folder.ShowDialog(this)==DialogResult.OK)pathBox.Text=folder.SelectedPath;}
  void Ok_Click(object sender,EventArgs e){var x=Options;try{
   if(x.Name.Length==0||x.Name=="."||x.Name==".."||x.Name.EndsWith(".")||x.Name.EndsWith(" ")||x.Name.IndexOfAny(Path.GetInvalidFileNameChars())>=0||x.Name.IndexOfAny(new[]{'/', '\\', ':'})>=0)throw new ArgumentException("Enter a valid repository name.");
   if(!Directory.Exists(x.ParentPath))throw new DirectoryNotFoundException("Choose an existing local parent folder.");
   if(Directory.Exists(Path.Combine(x.ParentPath,x.Name))||File.Exists(Path.Combine(x.ParentPath,x.Name)))throw new IOException("A folder or file with this name already exists.");
   DialogResult=DialogResult.OK;Close();
  }catch(Exception ex){MessageBox.Show(this,ex.Message,"Create repository",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
 }
}
