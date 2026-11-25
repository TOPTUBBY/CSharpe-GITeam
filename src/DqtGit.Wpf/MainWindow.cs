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
  readonly ComboBox repositoryPath=new ComboBox { IsEditable=true, MinWidth=260, VerticalContentAlignment=VerticalAlignment.Center };
  readonly DiffView diff=new DiffView();
  readonly ListBox files=new ListBox();
  readonly ListBox commits=new ListBox();
  readonly ListBox commitFiles=new ListBox();
  readonly TextBlock status=new TextBlock { Margin=new Thickness(12,5,12,5) };
  readonly TextBlock branch=new TextBlock { Margin=new Thickness(8,0,12,0), VerticalAlignment=VerticalAlignment.Center };
  readonly TabControl tabs=new TabControl();
  readonly StackPanel welcome=new StackPanel { HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,MaxWidth=600 };
  readonly AppSettings settings;
  GitRepository repository;
  int generation;
  int historyLimit=100;
  bool initializing=true;

  public MainWindow(string initialPath,string dataRoot) {
   Title="GITeam WPF migration preview"; Width=1050;Height=700;MinWidth=680;MinHeight=420;
   string settingsError=null;
   try {settings=new SettingsStore(dataRoot).Load();}catch(Exception ex){settings=new AppSettings();settingsError=ex.Message;}
   repositoryPath.ItemsSource=settings.Repositories.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
   var layout=new DockPanel();Content=layout;
   var heading=new TextBlock { Text="GITeam   /   WPF preview",FontSize=20,FontWeight=FontWeights.SemiBold,Margin=new Thickness(12,12,12,0) };
   DockPanel.SetDock(heading,Dock.Top);layout.Children.Add(heading);
   var toolbar=new DockPanel { Margin=new Thickness(12,10,12,10), LastChildFill=true };
   DockPanel.SetDock(toolbar,Dock.Top);layout.Children.Add(toolbar);
   var browse=Button("Browse",(s,e)=>Browse());DockPanel.SetDock(browse,Dock.Right);toolbar.Children.Add(browse);
   var open=Button("Open",async (s,e)=>await OpenAsync());DockPanel.SetDock(open,Dock.Right);toolbar.Children.Add(open);
   var refresh=Button("Refresh",async (s,e)=>await RefreshAsync());DockPanel.SetDock(refresh,Dock.Right);toolbar.Children.Add(refresh);
   DockPanel.SetDock(branch,Dock.Right);toolbar.Children.Add(branch);
   repositoryPath.Margin=new Thickness(0,0,8,0);toolbar.Children.Add(repositoryPath);
   repositoryPath.KeyDown+=async(s,e)=>{if(e.Key==System.Windows.Input.Key.Return)await OpenAsync();};
   repositoryPath.SelectionChanged+=async(s,e)=>{
    if(initializing||repositoryPath.SelectedItem==null)return;
    string selected=repositoryPath.SelectedItem as string;
    if(string.IsNullOrWhiteSpace(selected))return;
    repositoryPath.Text=selected;
    await OpenAsync();
   };
   DockPanel.SetDock(status,Dock.Bottom);layout.Children.Add(status);
   var workspace=new Grid();layout.Children.Add(workspace);workspace.Children.Add(tabs);
   welcome.Children.Add(new TextBlock { Text="Open a local Git repository",FontSize=23,FontWeight=FontWeights.SemiBold,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,0,0,10) });
   welcome.Children.Add(new TextBlock { Text="Choose a recent repository above, paste a folder path, or browse for a folder. Changes and History will appear here.",TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,16) });
   var choose=Button("Browse for repository",(s,e)=>Browse());choose.MinWidth=190;choose.HorizontalAlignment=HorizontalAlignment.Center;welcome.Children.Add(choose);
   workspace.Children.Add(welcome);
   var changes=new Grid();changes.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(310) });changes.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(1,GridUnitType.Star) });
   Grid.SetColumn(files,0);changes.Children.Add(files);Grid.SetColumn(diff,1);changes.Children.Add(diff);
   files.SelectionChanged+=async(s,e)=>await ShowChangeAsync();
   tabs.Items.Add(new TabItem { Header="Changes",Content=changes });
   var history=new Grid();history.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(310) });history.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(220) });history.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(1,GridUnitType.Star) });
   var commitsPane=new DockPanel();var more=Button("Load more",async(s,e)=>{historyLimit+=100;await RefreshAsync();});DockPanel.SetDock(more,Dock.Bottom);commitsPane.Children.Add(more);commitsPane.Children.Add(commits);
   Grid.SetColumn(commitsPane,0);history.Children.Add(commitsPane);Grid.SetColumn(commitFiles,1);history.Children.Add(commitFiles);
   var historyDiff=new DiffView();
   Grid.SetColumn(historyDiff,2);history.Children.Add(historyDiff);
   commits.SelectionChanged+=async(s,e)=>await ShowCommitAsync(historyDiff);
   commitFiles.SelectionChanged+=async(s,e)=>await ShowCommitFileAsync(historyDiff);
   tabs.Items.Add(new TabItem { Header="History",Content=history });
   string start=initialPath??settings.LastRepository;
   if(!string.IsNullOrWhiteSpace(start)&&Directory.Exists(start)) {repositoryPath.Text=start;Loaded+=async(s,e)=>await OpenAsync();}
   else status.Text=settingsError==null?"Choose a repository to inspect.":"Could not read saved repositories: "+settingsError;
   initializing=false;
  }

  static Button Button(string label,RoutedEventHandler click) {var button=new Button { Content=label,MinWidth=70,Margin=new Thickness(4,0,4,0),Padding=new Thickness(8,4,8,4) };button.Click+=click;return button;}
  async void Browse() { using(var dialog=new System.Windows.Forms.FolderBrowserDialog()) if(dialog.ShowDialog()==System.Windows.Forms.DialogResult.OK) { repositoryPath.Text=dialog.SelectedPath;await OpenAsync(); } }
  async Task OpenAsync() {
   var path=repositoryPath.Text.Trim();
   if(string.IsNullOrWhiteSpace(path)){status.Text="Choose a repository folder first, or click Browse.";return;}
   if(!Directory.Exists(path)){status.Text="Repository folder does not exist: "+path;return;}
   status.Text="Opening repository…";var request=++generation;
   repository=null;branch.Text="";files.ItemsSource=null;commits.ItemsSource=null;commitFiles.ItemsSource=null;diff.ShowDiff(null);
   try {
    var result=await Task.Run(()=>{string git=File.Exists(settings.GitPath)?settings.GitPath:null;var repo=new GitRepository(path,git);var top=repo.Execute("rev-parse","--show-toplevel").Trim();return new { Repo=new GitRepository(top,git),Path=top };});
    if(request!=generation)return;
    repository=result.Repo;repositoryPath.Text=result.Path;historyLimit=100;welcome.Visibility=Visibility.Collapsed;
    await LoadAsync();
   }catch(Exception ex){if(request!=generation)return;welcome.Visibility=Visibility.Visible;status.Text="Could not open repository: "+ex.Message;}
  }
  async Task RefreshAsync() {
   string selected=repositoryPath.Text.Trim();
   if(repository==null||!string.Equals(selected,repository.DirectoryPath,StringComparison.OrdinalIgnoreCase))await OpenAsync();
   else await LoadAsync();
  }
  async Task LoadAsync() {
   var repo=repository;var request=++generation;status.Text="Loading changes and history…";
   try {
    var result=await Task.Run(()=>new { Changed=repo.Status(),Commits=repo.History(historyLimit),Branch=repo.CurrentBranch });
    if(request!=generation||repo!=repository)return;
    files.ItemsSource=result.Changed;commits.ItemsSource=result.Commits;branch.Text=result.Branch;
    diff.ShowDiff(null);commitFiles.ItemsSource=null;
    status.Text=result.Changed.Count+" changed files · "+result.Commits.Count+" recent commits";
   }catch(Exception ex){if(request==generation)status.Text="Refresh failed: "+ex.Message;}
  }
  async Task ShowChangeAsync() {
   var file=files.SelectedItem as ChangedFile;var repo=repository;if(file==null||repo==null)return;
   var request=generation;try {
    var text=await Task.Run(()=>repo.Diff(file.Path,false));
    if(request==generation&&file==files.SelectedItem&&repo==repository)diff.ShowDiff(string.IsNullOrEmpty(text)?"No text diff available.":text);
   }catch(Exception ex){status.Text="Diff failed: "+ex.Message;}
  }
  async Task ShowCommitAsync(DiffView historyDiff) {
   var commit=commits.SelectedItem as CommitInfo;var repo=repository;
   if(commit==null||repo==null){commitFiles.ItemsSource=null;historyDiff.ShowDiff(null);return;}
   var request=generation;try {
    var detail=await Task.Run(()=>repo.LoadHistoryDetail(commit.Sha));
    if(request!=generation||commit!=commits.SelectedItem||repo!=repository)return;
    commitFiles.ItemsSource=detail.Files;historyDiff.ShowDiff(detail.Text);
   }catch(Exception ex){status.Text="History failed: "+ex.Message;}
  }
  async Task ShowCommitFileAsync(DiffView historyDiff) {
   var commit=commits.SelectedItem as CommitInfo;var file=commitFiles.SelectedItem as string;var repo=repository;
   if(commit==null||file==null||repo==null)return;
   var request=generation;try {
    var patch=await Task.Run(()=>repo.Execute("show","--no-color","--format=","--no-ext-diff","--no-textconv",commit.Sha,"--",file));
    if(request==generation&&repo==repository&&string.Equals(file,commitFiles.SelectedItem as string,StringComparison.Ordinal)&&commit==commits.SelectedItem)historyDiff.ShowDiff(patch);
   }catch(Exception ex){status.Text="History diff failed: "+ex.Message;}
  }
 }
}
