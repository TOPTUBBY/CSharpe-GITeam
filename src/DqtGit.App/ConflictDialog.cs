using System;
using System.Windows.Forms;
using DqtGit.Core;
namespace DqtGit.App {
 public partial class ConflictDialog:Form,IThemedView {
  public ThemeProvider Theme {get{return themeProvider;}}
  public string Choice {get;private set;}
  public ConflictDialog(ConflictPreview preview,string operation){
   InitializeComponent();Icon=BrandAssets.AppIcon;
   pathLabel.Text=preview.Path+"  ("+preview.State+")";
   guideLabel.Text="Compare both versions and the current file. " + (operation=="rebase"?"During rebase, ours is upstream; theirs is the commit being replayed.":"Ours is the current branch; theirs is the incoming change.");
   oursBox.Text=preview.Ours;theirsBox.Text=preview.Theirs;workingBox.Text=preview.Working;
   oursButton.Enabled=preview.HasOurs;theirsButton.Enabled=preview.HasTheirs;
   if(!preview.HasOurs)oursButton.Text="Ours absent";if(!preview.HasTheirs)theirsButton.Text="Theirs absent";
  }
  void Choose(object sender,EventArgs e){Choice=Convert.ToString(((Button)sender).Tag);DialogResult=DialogResult.OK;Close();}
 }
}
