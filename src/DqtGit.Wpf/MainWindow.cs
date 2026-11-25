using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DqtGit.Core;

namespace DqtGit.Wpf {
 // First native WPF view: browsing local changes and history using the existing Git core.
 public sealed class MainWindow : Window {
  readonly TextBox repositoryPath=new TextBox { MinWidth=260, VerticalContentAlignment=VerticalAlignment.Center };
  readonly TextBox diff=new TextBox { IsReadOnly=true, AcceptsReturn=true, AcceptsTab=true, FontFamily=new FontFamily("Consolas"), FontSize=12, VerticalScrollBarVisibility=ScrollBarVisibility.Auto, HorizontalScrollBarVisibility=ScrollBarVisibility.Auto, TextWrapping=TextWrapping.NoWrap };
  readonly ListBox files=new ListBox();
  readonly ListBox commits=new ListBox();
  readonly ListBox commitFiles=new ListBox();
  readonly TextBlock status=new TextBlock { Margin=new Thickness(12,5,12,5) };
  readonly TextBlock branch=new TextBlock { Margin=new Thickness(8,0,12,0), VerticalAlignment=VerticalAlignment.Center };
  readonly TabControl tabs=new TabControl();
  GitRepository repository;
  int generation;
  int historyLimit=100;
  bool busy;

  public MainWindow(string initialPath) {
   Title="GITeam WPF migration preview"; Width=1050;Height=700;MinWidth=680;MinHeight=420;
   var layout=new DockPanel();Content=layout;
   var toolbar=new DockPanel { Margin=new Thickness(12,10,12,10), LastChildFill=true };
   DockPanel.SetDock(toolbar,Dock.Top);layout.Children.Add(toolbar);
   var browse=Button("Browse",(s,e)=>Browse());DockPanel.SetDock(browse,Dock.Right);toolbar.Children.Add(browse);
   var open=Button("Open",async (s,e)=>await OpenAsync());DockPanel.SetDock(open,Dock.Right);toolbar.Children.Add(open);
   var refresh=Button("Refresh",async (s,e)=>await RefreshAsync());DockPanel.SetDock(refresh,Dock.Right);toolbar.Children.Add(refresh);
   DockPanel.SetDock(branch,Dock.Right);toolbar.Children.Add(branch);
   repositoryPath.Margin=new Thickness(0,0,8,0);toolbar.Children.Add(repositoryPath);
   repositoryPath.KeyDown+=async(s,e)=>{if(e.Key==System.Windows.Input.Key.Return)await OpenAsync();};
   DockPanel.SetDock(status,Dock.Bottom);layout.Children.Add(status);
   layout.Children.Add(tabs);
   var changes=new Grid();changes.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(310) });changes.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(1,GridUnitType.Star) });
   Grid.SetColumn(files,0);changes.Children.Add(files);Grid.SetColumn(diff,1);changes.Children.Add(diff);
   files.SelectionChanged+=async(s,e)=>await ShowChangeAsync();
   tabs.Items.Add(new TabItem { Header="Changes",Content=changes });
   var history=new Grid();history.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(310) });history.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(220) });history.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(1,GridUnitType.Star) });
   var commitsPane=new DockPanel();var more=Button("Load more",async(s,e)=>{historyLimit+=100;await RefreshAsync();});DockPanel.SetDock(more,Dock.Bottom);commitsPane.Children.Add(more);commitsPane.Children.Add(commits);
   Grid.SetColumn(commitsPane,0);history.Children.Add(commitsPane);Grid.SetColumn(commitFiles,1);history.Children.Add(commitFiles);
   var historyDiff=new TextBox { IsReadOnly=true,AcceptsReturn=true,FontFamily=new FontFamily("Consolas"),FontSize=12,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,TextWrapping=TextWrapping.NoWrap };
   Grid.SetColumn(historyDiff,2);history.Children.Add(historyDiff);
   commits.SelectionChanged+=async(s,e)=>await ShowCommitAsync(historyDiff);
   commitFiles.SelectionChanged+=async(s,e)=>await ShowCommitFileAsync(historyDiff);
   tabs.Items.Add(new TabItem { Header="History",Content=history });
   if(!string.IsNullOrWhiteSpace(initialPath)) { repositoryPath.Text=initialPath;Loaded+=async(s,e)=>await OpenAsync(); }
   else status.Text="Choose a local Git repository to inspect.";
  }

  static Button Button(string label,RoutedEventHandler click) {var button=new Button { Content=label,MinWidth=70,Margin=new Thickness(4,0,4,0),Padding=new Thickness(8,4,8,4) };button.Click+=click;return button;}
  async void Browse() { using(var dialog=new System.Windows.Forms.FolderBrowserDialog()) if(dialog.ShowDialog()==System.Windows.Forms.DialogResult.OK) { repositoryPath.Text=dialog.SelectedPath;await OpenAsync(); } }
  async Task OpenAsync() {
   if(busy)return;
   var path=repositoryPath.Text.Trim();
   if(!Directory.Exists(path)){status.Text="Repository folder does not exist.";return;}
   busy=true;status.Text="Opening repository…";var request=++generation;
   try {
    var result=await Task.Run(()=>{var repo=new GitRepository(path);var top=repo.Execute("rev-parse","--show-toplevel").Trim();return new { Repo=new GitRepository(top),Path=top };});
    if(request!=generation)return;
    repository=result.Repo;repositoryPath.Text=result.Path;historyLimit=100;
    await LoadAsync();
   }catch(Exception ex){repository=null;status.Text="Could not open repository: "+ex.Message;}
   finally {busy=false;}
  }
  async Task RefreshAsync() { if(repository==null||busy)return;busy=true;try{await LoadAsync();}finally{busy=false;} }
  async Task LoadAsync() {
   var repo=repository;var request=++generation;status.Text="Loading changes and history…";
   try {
    var result=await Task.Run(()=>new { Changed=repo.Status(),Commits=repo.History(historyLimit),Branch=repo.CurrentBranch });
    if(request!=generation||repo!=repository)return;
    files.ItemsSource=result.Changed;commits.ItemsSource=result.Commits;branch.Text=result.Branch;
    diff.Text="";commitFiles.ItemsSource=null;
    status.Text=result.Changed.Count+" changed files · "+result.Commits.Count+" recent commits";
   }catch(Exception ex){status.Text="Refresh failed: "+ex.Message;}
  }
  async Task ShowChangeAsync() {
   var file=files.SelectedItem as ChangedFile;var repo=repository;if(file==null||repo==null)return;
   var request=generation;try {
    var text=await Task.Run(()=>repo.Diff(file.Path,false));
    if(request==generation&&file==files.SelectedItem&&repo==repository)diff.Text=string.IsNullOrEmpty(text)?"No text diff available.":text;
   }catch(Exception ex){status.Text="Diff failed: "+ex.Message;}
  }
  async Task ShowCommitAsync(TextBox historyDiff) {
   var commit=commits.SelectedItem as CommitInfo;var repo=repository;
   if(commit==null||repo==null){commitFiles.ItemsSource=null;historyDiff.Text="";return;}
   var request=generation;try {
    var detail=await Task.Run(()=>repo.LoadHistoryDetail(commit.Sha));
    if(request!=generation||commit!=commits.SelectedItem||repo!=repository)return;
    commitFiles.ItemsSource=detail.Files;historyDiff.Text=detail.Text;
   }catch(Exception ex){status.Text="History failed: "+ex.Message;}
  }
  async Task ShowCommitFileAsync(TextBox historyDiff) {
   var commit=commits.SelectedItem as CommitInfo;var file=commitFiles.SelectedItem as string;var repo=repository;
   if(commit==null||file==null||repo==null)return;
   var request=generation;try {
    var patch=await Task.Run(()=>repo.Execute("show","--format=","--no-ext-diff","--no-textconv",commit.Sha,"--",file));
    if(request==generation&&string.Equals(file,commitFiles.SelectedItem as string,StringComparison.Ordinal)&&commit==commits.SelectedItem)historyDiff.Text=patch;
   }catch(Exception ex){status.Text="History diff failed: "+ex.Message;}
  }
 }
}
