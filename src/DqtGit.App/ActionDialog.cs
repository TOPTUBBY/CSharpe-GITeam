using System;
using System.Windows.Forms;
namespace DqtGit.App {
 public partial class ActionDialog:Form,IThemedView {
  public ThemeProvider Theme {get{return themeProvider;}}
  public string Operation {get{return Convert.ToString(operationBox.SelectedItem);}}
  public string Target {get{return targetBox.Text.Trim();}set{targetBox.Text=value;}}
  public string Extra {get{return secondaryBox.Text;}}
  public static readonly string[] Operations={"Create branch","Rename current branch","Delete local branch","Merge branch","Rebase onto branch","Continue merge","Abort merge","Continue rebase","Abort rebase","Cherry-pick commit","Continue cherry-pick","Abort cherry-pick","Revert commit","Undo last commit","Reset to commit (mixed)","Amend last message","Save stash","Apply stash","Apply stash with staged state","Show stash details","Pop stash","Drop stash","Create tag","Delete local tag","Delete remote tag","Push tags","Set GitHub credentials","Clear GitHub credentials","Set origin URL","Set Git identity","Show stashes","Show tags","Show remotes","File history","Check out commit","Engineering profile","Edit ignore rules","Show LFS status","Show LFS tracked patterns","Track LFS pattern","Initialize LFS for this repository","Update submodules","Open shell","Trust repository extensions","Disable repository extensions"};
  public ActionDialog(){InitializeComponent();Icon=BrandAssets.AppIcon;InputHints.Set(targetBox,"e.g., feature/canoe-tests, commit SHA or remote URL");InputHints.Set(secondaryBox,"e.g., message or email, when this action needs one");operationBox.Items.AddRange(Operations);operationBox.SelectedIndex=0;}
  void Operation_Changed(object sender,EventArgs e){
   helpBox.Text="Current action: "+Operation+"\r\n\r\nTarget: branch/commit/tag/stash reference, URL, or name depending on the action.\r\nFor Track LFS pattern, enter e.g. *.bin and commit the resulting .gitattributes. For stash actions use an exact reference from Show stashes; blank uses stash@{0}. Deleting a remote tag requires the tag name and an additional confirmation.\r\nSecond value: message, email (Set Git identity), or unused.\r\n\r\nHistory changes require a clean working tree. Reset is mixed: it preserves working files. Recovery refs are created before destructive history operations.\r\n\r\nMerge/rebase/cherry-pick conflicts remain visible until you resolve files and continue, or abort. No action force-pushes automatically.";
  }
 }
}
