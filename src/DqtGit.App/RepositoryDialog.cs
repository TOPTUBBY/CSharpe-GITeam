using System;
using System.IO;
using System.Windows.Forms;
namespace DqtGit.App {
 public partial class RepositoryDialog:Form,IThemedView {
  public ThemeProvider Theme {get{return themeProvider;}}
  public string TargetPath {get{return pathBox.Text.Trim();}}
  public RepositoryDialog(){InitializeComponent();Icon=BrandAssets.AppIcon;InputHints.Set(pathBox,@"e.g., D:\Projects\MyRepository");}
  void Browse_Click(object sender,EventArgs e){using(var folder=new FolderBrowserDialog{Description="Select an existing Git repository",ShowNewFolderButton=false})if(folder.ShowDialog(this)==DialogResult.OK)pathBox.Text=folder.SelectedPath;}
  void Ok_Click(object sender,EventArgs e){if(!Directory.Exists(TargetPath)){MessageBox.Show(this,"Choose an existing repository folder.","Add repository",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}DialogResult=DialogResult.OK;Close();}
 }
}
