using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using DqtGit.Core;

namespace DqtGit.Wpf {
 internal sealed class RepositoryOption : INotifyPropertyChanged {
  public string Path {get;private set;}
  string badge="";
  string hint="";
  int changedCount, aheadCount, behindCount;
  public int ChangedCount {get{return changedCount;}set{changedCount=value;Changed("ChangeBadge");Changed("ChangeVisibility");}}
  public int AheadCount {get{return aheadCount;}set{aheadCount=value;Changed("PushBadge");Changed("PushVisibility");}}
  public int BehindCount {get{return behindCount;}set{behindCount=value;Changed("PullBadge");Changed("PullVisibility");}}
  public string ChangeBadge {get{return "● "+changedCount;}}
  public string PushBadge {get{return "↑ "+aheadCount;}}
  public string PullBadge {get{return "↓ "+behindCount;}}
  public Visibility ChangeVisibility {get{return changedCount>0?Visibility.Visible:Visibility.Collapsed;}}
  public Visibility PushVisibility {get{return aheadCount>0?Visibility.Visible:Visibility.Collapsed;}}
  public Visibility PullVisibility {get{return behindCount>0?Visibility.Visible:Visibility.Collapsed;}}
  public string Badge {get{return badge;}set{badge=value;Changed("Badge");}}
  public string Hint {get{return hint;}set{hint=value;Changed("Hint");}}
  public RepositoryOption(string path){Path=path;}
  public override string ToString(){return Path;}
  public event PropertyChangedEventHandler PropertyChanged;
  void Changed(string name){var handler=PropertyChanged;if(handler!=null)handler(this,new PropertyChangedEventArgs(name));}
 }

 public sealed partial class MainWindow {
  sealed class RepositoryIndicator {
   public int Changed, Ahead, Behind;
   public string Badge {get{return (Changed>0?"● "+Changed+"  ":"")+
    (Ahead>0?"↑ "+Ahead+"  ":"")+(Behind>0?"↓ "+Behind:"");}}
   public string Hint {get{return Changed+" changed files; "+Ahead+" commits to push; "+Behind+
    " commits to pull (based on last fetch).";}}
  }
  readonly Dictionary<string,RepositoryIndicator> repositoryIndicators=new Dictionary<string,RepositoryIndicator>(StringComparer.OrdinalIgnoreCase);
  bool repositoryScanRunning;

  internal static string CanonicalRepositoryPath(string path){
   if(string.IsNullOrWhiteSpace(path))return null;
   try {
    var full=Path.GetFullPath(path.Trim());var root=Path.GetPathRoot(full);
    return full.Length>root.Length?full.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar):full;
   }catch(ArgumentException){return null;}catch(NotSupportedException){return null;}catch(PathTooLongException){return null;}
  }
  internal static string[] DistinctRepositoryPaths(IEnumerable<string> paths){
   if(paths==null)return new string[0];
   return paths.Select(CanonicalRepositoryPath).Where(x=>x!=null)
    .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
  }
  static readonly Brush ChangedColor=StatusColor(30,102,137);
  static readonly Brush PushColor=StatusColor(10,119,66);
  static readonly Brush PullColor=StatusColor(152,79,12);
  static Brush StatusColor(byte r,byte g,byte b){var brush=new SolidColorBrush(Color.FromRgb(r,g,b));brush.Freeze();return brush;}
  static FrameworkElementFactory IndicatorBadgeTemplate(string text,string visible,Brush color){
   var badge=new FrameworkElementFactory(typeof(Border));
   badge.SetValue(Border.BackgroundProperty,color);
   badge.SetValue(Border.CornerRadiusProperty,new CornerRadius(3));
   badge.SetValue(Border.PaddingProperty,new Thickness(5,1,5,1));
   badge.SetValue(Border.MarginProperty,new Thickness(3,0,0,0));
   badge.SetBinding(UIElement.VisibilityProperty,new Binding(visible));
   var label=new FrameworkElementFactory(typeof(TextBlock));
   label.SetValue(TextBlock.ForegroundProperty,Brushes.White);
   label.SetValue(TextBlock.FontWeightProperty,FontWeights.SemiBold);
   label.SetBinding(TextBlock.TextProperty,new Binding(text));
   badge.AppendChild(label);return badge;
  }
  static Border IndicatorBadge(string content,Brush color){
   return new Border {Background=color,CornerRadius=new CornerRadius(3),Padding=new Thickness(5,1,5,1),Margin=new Thickness(4,0,0,0),Child=new TextBlock {Text=content,Foreground=Brushes.White,FontWeight=FontWeights.SemiBold}};
  }
  void ConfigureRepositoryPicker(){
   TextSearch.SetTextPath(repositoryPath,"Path");
   var template=new DataTemplate(typeof(RepositoryOption));
   var row=new FrameworkElementFactory(typeof(DockPanel));
   row.SetValue(FrameworkElement.MinWidthProperty,170.0);
   var badges=new FrameworkElementFactory(typeof(StackPanel));
   badges.SetValue(StackPanel.OrientationProperty,Orientation.Horizontal);
   badges.SetValue(DockPanel.DockProperty,Dock.Right);
   badges.SetValue(FrameworkElement.MarginProperty,new Thickness(10,0,5,0));
   badges.SetBinding(FrameworkElement.ToolTipProperty,new Binding("Hint"));
   badges.AppendChild(IndicatorBadgeTemplate("ChangeBadge","ChangeVisibility",ChangedColor));
   badges.AppendChild(IndicatorBadgeTemplate("PushBadge","PushVisibility",PushColor));
   badges.AppendChild(IndicatorBadgeTemplate("PullBadge","PullVisibility",PullColor));
   row.AppendChild(badges);
   var name=new FrameworkElementFactory(typeof(TextBlock));
   name.SetValue(TextBlock.TextTrimmingProperty,TextTrimming.CharacterEllipsis);
   name.SetBinding(TextBlock.TextProperty,new Binding("Path"));
   name.SetBinding(TextBlock.ToolTipProperty,new Binding("Path"));
   row.AppendChild(name);template.VisualTree=row;
   repositoryPath.ItemTemplate=template;
  }
  void SetRecentRepositories(IEnumerable<string> paths){
   ++repositoryStatusGeneration;
   recentRepositories.Clear();
   foreach(var path in DistinctRepositoryPaths(paths).Where(Directory.Exists)){
    var option=new RepositoryOption(path);
    RepositoryIndicator cached;
    if(repositoryIndicators.TryGetValue(path,out cached)){option.Badge=cached.Badge;option.Hint=cached.Hint;option.ChangedCount=cached.Changed;option.AheadCount=cached.Ahead;option.BehindCount=cached.Behind;}
    recentRepositories.Add(option);
   }
   repositoryPath.ItemsSource=recentRepositories.ToArray();
  }
  void SetRepositoryIndicator(string path,RepositoryIndicator indicator){
   path=CanonicalRepositoryPath(path);if(path==null)return;
   repositoryIndicators[path]=indicator;
   foreach(var item in recentRepositories.Where(x=>string.Equals(x.Path,path,StringComparison.OrdinalIgnoreCase))){
    item.Badge=indicator.Badge;item.Hint=indicator.Hint;item.ChangedCount=indicator.Changed;item.AheadCount=indicator.Ahead;item.BehindCount=indicator.Behind;
   }
   if(repository!=null&&string.Equals(repository.DirectoryPath,path,StringComparison.OrdinalIgnoreCase)){
    var branchStatus=new StackPanel {Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
    branchStatus.Children.Add(new TextBlock {Text="Branch",VerticalAlignment=VerticalAlignment.Center});
    if(indicator.Changed>0)branchStatus.Children.Add(IndicatorBadge("● "+indicator.Changed,ChangedColor));
    if(indicator.Ahead>0)branchStatus.Children.Add(IndicatorBadge("↑ "+indicator.Ahead,PushColor));
    if(indicator.Behind>0)branchStatus.Children.Add(IndicatorBadge("↓ "+indicator.Behind,PullColor));
    branchLabel.Content=branchStatus;
    branchLabel.ToolTip=indicator.Hint;
    pushButton.Content=indicator.Ahead>0?"Push "+indicator.Ahead:"Push";
    pullButton.Content=indicator.Behind>0?"Pull "+indicator.Behind:"Pull";
   }
  }
  static RepositoryIndicator ReadRepositoryIndicator(GitRepository repo,int changed){
   var indicator=new RepositoryIndicator {Changed=changed};
   var counts=repo.TryExecute(new[]{"rev-list","--left-right","--count","HEAD...@{upstream}"},null,null);
   if(counts.ExitCode!=0){
    var branch=repo.CurrentBranch;
    if(!string.IsNullOrWhiteSpace(branch))
     counts=repo.TryExecute(new[]{"rev-list","--left-right","--count","HEAD...refs/remotes/origin/"+branch},null,null);
   }
   if(counts.ExitCode==0){
    var numbers=counts.Output.Split(new[]{' ','\t','\r','\n'},StringSplitOptions.RemoveEmptyEntries);
    if(numbers.Length>=2){int.TryParse(numbers[0],out indicator.Ahead);int.TryParse(numbers[1],out indicator.Behind);}
   }
   return indicator;
  }
  async Task UpdateCurrentRepositoryIndicatorAsync(GitRepository repo,int changed,int request){
   RepositoryIndicator indicator;
   try{indicator=await Task.Run(()=>ReadRepositoryIndicator(repo,changed));}
   catch(Exception){indicator=new RepositoryIndicator {Changed=changed};}
   if(repo==repository&&request==generation)SetRepositoryIndicator(repo.DirectoryPath,indicator);
  }
  async Task RefreshRepositoryIndicatorsAsync(){
   if(repositoryScanRunning)return;
   repositoryScanRunning=true;
   try{
   int scan=++repositoryStatusGeneration;
   var paths=recentRepositories.Select(x=>x.Path).ToArray();
   using(var gate=new SemaphoreSlim(3)){
    var tasks=paths.Select(async path=>{
     await gate.WaitAsync();
     try{
      var indicator=await Task.Run(()=>{
       string git=File.Exists(settings.GitPath)?settings.GitPath:null;
       var repo=new GitRepository(path,git);
       return ReadRepositoryIndicator(repo,repo.Status().Count);
      });
      if(scan==repositoryStatusGeneration)SetRepositoryIndicator(path,indicator);
     }catch(Exception){}finally{gate.Release();}
    });
    await Task.WhenAll(tasks);
   }
   }finally{repositoryScanRunning=false;}
  }
 }
}
