using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using DqtGit.Core;
namespace DqtGit.App {
 public partial class MainForm {
  readonly Dictionary<string,RepositoryTracking> trackedRepositories=new Dictionary<string,RepositoryTracking>(StringComparer.OrdinalIgnoreCase);
  readonly Dictionary<string,DateTime> trackingCheckedAt=new Dictionary<string,DateTime>(StringComparer.OrdinalIgnoreCase);
  bool scanningRepositories;
  void UpdateActiveTracking(RepositoryTracking state){
   pullButton.Text=state!=null&&state.Behind>0?"Pull ↓"+state.Behind:"Pull";
   pushButton.Text=state!=null&&state.Ahead>0?"Push ↑"+state.Ahead:"Push";
   if(repository==null||state==null)return;
   string path=repository.DirectoryPath;
   trackedRepositories[path]=state;trackingCheckedAt[path]=DateTime.UtcNow;
   foreach(RepositoryChoice item in repositoryPicker.Items)if(string.Equals(item.Path,path,StringComparison.OrdinalIgnoreCase))item.Tracking=state;
   repositoryPicker.Invalidate();repositoryList.Invalidate();
  }
  void RepositoryPicker_DrawItem(object sender,DrawItemEventArgs e){
   if(e.Index<0||e.Index>=repositoryPicker.Items.Count)return;
   e.DrawBackground();var choice=repositoryPicker.Items[e.Index] as RepositoryChoice;if(choice==null)return;
   bool selected=(e.State&DrawItemState.Selected)!=0;
   Color fore=selected?SystemColors.HighlightText:repositoryPicker.ForeColor;
   string name=Path.GetFileName(choice.Path)+(Directory.Exists(choice.Path)?"":" (missing)");
   string badge=choice.Tracking==null?"":choice.Tracking.HasUpstream?
    (choice.Tracking.Behind>0?"↓"+choice.Tracking.Behind+"  ":"")+(choice.Tracking.Ahead>0?"↑"+choice.Tracking.Ahead:""):
    "Local";
   using(var font=new Font(repositoryPicker.Font,FontStyle.Regular)){
    int badgeWidth=badge.Length==0?0:TextRenderer.MeasureText(badge,font).Width+12;
    var nameBounds=new Rectangle(e.Bounds.Left+8,e.Bounds.Top+2,Math.Max(20,e.Bounds.Width-badgeWidth-16),e.Bounds.Height-4);
    TextRenderer.DrawText(e.Graphics,name,font,nameBounds,fore,TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
    if(badgeWidth>0){var badgeBounds=new Rectangle(e.Bounds.Right-badgeWidth-4,e.Bounds.Top+2,badgeWidth,e.Bounds.Height-4);
     Color accent=selected?fore:choice.Tracking!=null&&choice.Tracking.Behind>0?Color.FromArgb(0,143,203):choice.Tracking!=null&&choice.Tracking.Ahead>0?Color.FromArgb(90,164,54):fore;
     TextRenderer.DrawText(e.Graphics,badge,font,badgeBounds,accent,TextFormatFlags.Right|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
    }
   }
   e.DrawFocusRectangle();
  }
  void RepositoryPicker_DropDown(object sender,EventArgs e){UpdateRepositoryDropDownWidth();ScanSavedRepositories();}
  void RepositoryAdd_Click(object sender,EventArgs e){repositoryAddMenu.Show(repositoryAddButton,new Point(0,repositoryAddButton.Height));}
  async void ScanSavedRepositories(){
   if(scanningRepositories||settings==null)return;scanningRepositories=true;
   try{
    foreach(string path in settings.Repositories.Take(60).ToArray()){
     if(IsDisposed)return;
     DateTime checkedAt;
     if(repository!=null&&string.Equals(repository.DirectoryPath,path,StringComparison.OrdinalIgnoreCase))continue;
     if(!Directory.Exists(path)||trackingCheckedAt.TryGetValue(path,out checkedAt)&&DateTime.UtcNow-checkedAt<TimeSpan.FromMinutes(2))continue;
     try{
      string git=GitPath;
      var state=await Task.Run(()=>{
       var repo=new GitRepository(path,git);repo.Runner.TimeoutMilliseconds=12000;
       var result=repo.TryExecute(new[]{"rev-list","--left-right","--count","HEAD...@{upstream}"},null,null);
       return RepositoryTracking.Parse(result.ExitCode==0?result.Output:null);
      });
      if(IsDisposed)return;
      trackedRepositories[path]=state;trackingCheckedAt[path]=DateTime.UtcNow;
      foreach(RepositoryChoice choice in repositoryPicker.Items)if(string.Equals(choice.Path,path,StringComparison.OrdinalIgnoreCase))choice.Tracking=state;
      repositoryPicker.Invalidate();repositoryList.Invalidate();
     }catch(Exception ex){trackingCheckedAt[path]=DateTime.UtcNow;Log("Repository tracking check unavailable: "+ex.Message);}
    }
   }finally{scanningRepositories=false;}
  }
 }
}
