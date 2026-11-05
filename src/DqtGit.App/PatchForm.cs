using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
namespace DqtGit.App {
 public partial class PatchForm:Form,IThemedView {
  public ThemeProvider Theme {get{return themeProvider;}}
  string header="";string[] hunks=new string[0];bool[][] selectedLines=new bool[0][];int[] visibleLines=new int[0];bool configuring;
  public PatchForm(){InitializeComponent();Icon=BrandAssets.AppIcon;InputHints.Set(patchBox,"e.g., review the selected patch before applying it");}
  public string SelectedPatch {get{return patchBox.Text;}}
  public void SetPatch(string patch){
   configuring=true;hunkList.Items.Clear();
   int first=Regex.Match(patch,@"^@@ ",RegexOptions.Multiline).Index;
   if(!Regex.IsMatch(patch,@"^@@ ",RegexOptions.Multiline))throw new InvalidOperationException("No text hunks are available. Commit a whole new/binary file instead.");
   header=patch.Substring(0,first);hunks=Regex.Split(patch.Substring(first),@"(?=^@@ )",RegexOptions.Multiline).Where(x=>x.Length>0).ToArray();
   selectedLines=hunks.Select(h=>h.Split('\n').Skip(1).Where(line=>line.StartsWith("+")||line.StartsWith("-")).Select(line=>true).ToArray()).ToArray();
   for(int i=0;i<hunks.Length;i++)hunkList.Items.Add(hunks[i].Split('\n')[0],true);
   hunkList.SelectedIndex=0;configuring=false;Hunk_Selected(this,EventArgs.Empty);Rebuild();
  }
  void Hunk_Checked(object sender,ItemCheckEventArgs e){if(!configuring&&IsHandleCreated)BeginInvoke(new Action(Rebuild));}
  void Hunk_Selected(object sender,EventArgs e){
   configuring=true;lineList.Items.Clear();int index=hunkList.SelectedIndex;
   if(index>=0){
    var lines=hunks[index].Split('\n').Skip(1).Where(line=>line.StartsWith("+")||line.StartsWith("-")).ToArray();
    visibleLines=Enumerable.Range(0,lines.Length).ToArray();
    for(int i=0;i<lines.Length;i++)lineList.Items.Add(lines[i],selectedLines[index][i]);
   }else visibleLines=new int[0];
   configuring=false;
  }
  void Line_Checked(object sender,ItemCheckEventArgs e){
   if(configuring||hunkList.SelectedIndex<0)return;
   selectedLines[hunkList.SelectedIndex][visibleLines[e.Index]]=e.NewValue==CheckState.Checked;
   if(IsHandleCreated)BeginInvoke(new Action(Rebuild));else Rebuild();
  }
  void Rebuild(){
   var checks=Enumerable.Range(0,hunks.Length).Select(i=>hunkList.GetItemChecked(i)).ToArray();
   patchBox.Text=PatchLineSelection.Build(header,hunks,checks,selectedLines);
   commitPatchButton.Enabled=checks.Where((value,index)=>value&&selectedLines[index].Any(x=>x)).Any();
  }
 }
 public static class PatchLineSelection {
  public static string Build(string header,string[] hunks,bool[] include,bool[][] selected){
   if(hunks==null||include==null||selected==null||hunks.Length!=include.Length||hunks.Length!=selected.Length)throw new ArgumentException("Invalid patch selection.");
   var result=new StringBuilder(header);int skippedDelta=0;
   for(int h=0;h<hunks.Length;h++){
    var lines=hunks[h].Replace("\r\n","\n").Split('\n');
    var match=Regex.Match(lines[0],@"^@@ -(\d+)(?:,(\d+))? \+(\d+)(?:,(\d+))? @@(.*)$");
    if(!match.Success)throw new ArgumentException("Unsupported hunk header.");
    int oldCount=match.Groups[2].Success?int.Parse(match.Groups[2].Value):1;
    int newCount=match.Groups[4].Success?int.Parse(match.Groups[4].Value):1;
    int originalDelta=newCount-oldCount;
    if(!include[h]||!selected[h].Any(x=>x)){skippedDelta+=originalDelta;continue;}
    int position=0,oldSelected=0,newSelected=0,selectedDelta=0;
    var body=new StringBuilder();bool previousIncluded=true;
    for(int i=1;i<lines.Length;i++){
     string line=lines[i];if(i==lines.Length-1&&line.Length==0)continue;
     if(line.StartsWith("+")||line.StartsWith("-")){
      if(position>=selected[h].Length)throw new ArgumentException("Patch selection does not match the hunk.");
      bool keep=selected[h][position++];
      if(keep){body.Append(line).Append('\n');if(line[0]=='+'){newSelected++;selectedDelta++;}else{oldSelected++;selectedDelta--;}previousIncluded=true;}
      else if(line[0]=='-'){body.Append(' ').Append(line.Substring(1)).Append('\n');oldSelected++;newSelected++;previousIncluded=true;}
      else previousIncluded=false;
     }else if(line.StartsWith("\\ No newline")){if(previousIncluded)body.Append(line).Append('\n');}
     else{body.Append(line).Append('\n');if(line.StartsWith(" ")){oldSelected++;newSelected++;}previousIncluded=true;}
    }
    if(position!=selected[h].Length)throw new ArgumentException("Patch selection does not match changed lines.");
    int adjustedNew=int.Parse(match.Groups[3].Value)-skippedDelta;
    result.Append("@@ -").Append(match.Groups[1].Value).Append(',').Append(oldSelected).Append(" +").Append(adjustedNew).Append(',').Append(newSelected).Append(" @@").Append(match.Groups[5].Value).Append('\n').Append(body);
    skippedDelta+=originalDelta-selectedDelta;
   }
   return result.ToString();
  }
 }
}
