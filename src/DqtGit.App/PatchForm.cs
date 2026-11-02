using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
namespace DqtGit.App {
 public partial class PatchForm:Form,IThemedView {
  public ThemeProvider Theme {get{return themeProvider;}}
  string header="";string[] hunks=new string[0];bool configuring;
  public PatchForm(){InitializeComponent();}
  public string SelectedPatch {get{return patchBox.Text;}}
  public void SetPatch(string patch){
   configuring=true;hunkList.Items.Clear();
   int first=Regex.Match(patch,@"^@@ ",RegexOptions.Multiline).Index;
   if(!Regex.IsMatch(patch,@"^@@ ",RegexOptions.Multiline))throw new InvalidOperationException("No text hunks are available. Commit a whole new/binary file instead.");
   header=patch.Substring(0,first);hunks=Regex.Split(patch.Substring(first),@"(?=^@@ )",RegexOptions.Multiline).Where(x=>x.Length>0).ToArray();
   for(int i=0;i<hunks.Length;i++)hunkList.Items.Add(hunks[i].Split('\n')[0],true);
   configuring=false;Rebuild();
  }
  void Hunk_Checked(object sender,ItemCheckEventArgs e){if(!configuring&&IsHandleCreated)BeginInvoke(new Action(Rebuild));}
  void Rebuild(){patchBox.Text=header+string.Concat(hunkList.CheckedIndices.Cast<int>().Select(i=>hunks[i]));}
 }
}
