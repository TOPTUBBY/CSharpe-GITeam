using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Data;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Reflection;
using DqtGit.Core;

namespace DqtGit.Wpf {
 // First native WPF view: browsing local changes and history using the existing Git core.
 public sealed class MainWindow : Window {
  readonly ComboBox repositoryPath=new ComboBox { IsEditable=true, MinWidth=260, VerticalContentAlignment=VerticalAlignment.Center };
  readonly DiffView diff=new DiffView();
  readonly ListBox files=new ListBox();
  readonly ListBox commits=new ListBox();
  readonly ListBox graphRows=new ListBox { FontFamily=new FontFamily("Consolas"),FontSize=12 };
  readonly ListBox commitFiles=new ListBox();
  readonly TabControl historyModes=new TabControl();
  readonly TabItem graphTab=new TabItem { Header="Git graph" };
  readonly CheckBox remoteBranches=new CheckBox { Content="Show remote branches",IsChecked=true,Margin=new Thickness(6,4,6,4) };
  readonly TextBlock status=new TextBlock { Margin=new Thickness(12,5,12,5) };
  readonly TextBlock branch=new TextBlock { Margin=new Thickness(8,0,12,0), VerticalAlignment=VerticalAlignment.Center };
  readonly TabControl tabs=new TabControl();
  readonly StackPanel welcome=new StackPanel { HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,MaxWidth=600 };
  readonly Border headerCard=new Border { Padding=new Thickness(14,9,14,9) };
  readonly Border toolbarCard=new Border { Padding=new Thickness(10,8,10,8),Margin=new Thickness(10,8,10,8),CornerRadius=new CornerRadius(5) };
  readonly Border statusCard=new Border { Padding=new Thickness(3,2,3,2) };
  readonly Image brand=new Image { Height=46,Width=182,Stretch=Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Left };
  readonly TextBlock tagline=new TextBlock { Text="Engineering Git workflows for Windows and Gitea",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(18,0,0,0),FontWeight=FontWeights.SemiBold,TextTrimming=TextTrimming.CharacterEllipsis };
  readonly ComboBox themeMode=new ComboBox { Width=104,MinHeight=30,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(6,0,0,0) };
  readonly List<Button> actions=new List<Button>();
  readonly List<GridSplitter> splitters=new List<GridSplitter>();
  readonly DiffView historyDiff=new DiffView();
  WpfTheme palette;
  readonly AppSettings settings;
  GitRepository repository;
  int generation;
  int historyLimit=100;
  bool initializing=true;
  bool graphLoaded;
  bool restylingGraph;
  CommitInfo selectedCommit;
  readonly Brush[] graphColors={Brushes.DodgerBlue,Brushes.MediumVioletRed,Brushes.ForestGreen,Brushes.DarkOrange,Brushes.DarkViolet,Brushes.Teal};

  public MainWindow(string initialPath,string dataRoot) {
   Title="GITeam WPF migration preview"; Width=1050;Height=700;MinWidth=680;MinHeight=420;
   FontFamily=new FontFamily("Segoe UI");FontSize=13;
   string settingsError=null;
   try {settings=new SettingsStore(dataRoot).Load();}catch(Exception ex){settings=new AppSettings();settingsError=ex.Message;}
   repositoryPath.ItemsSource=settings.Repositories.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
   var layout=new DockPanel();Content=layout;
   var header=new DockPanel();headerCard.Child=header;DockPanel.SetDock(headerCard,Dock.Top);layout.Children.Add(headerCard);
   themeMode.ItemsSource=new[]{"System","Light","Dark"};themeMode.SelectedItem=new[]{"System","Light","Dark"}.FirstOrDefault(x=>string.Equals(x,settings.Theme,StringComparison.OrdinalIgnoreCase))??"System";
   themeMode.SelectionChanged+=(s,e)=>ApplyTheme();
   DockPanel.SetDock(themeMode,Dock.Right);header.Children.Add(themeMode);
   var themeLabel=new Label { Content="Theme",Target=themeMode,VerticalAlignment=VerticalAlignment.Center };
   DockPanel.SetDock(themeLabel,Dock.Right);header.Children.Add(themeLabel);
   DockPanel.SetDock(brand,Dock.Left);header.Children.Add(brand);header.Children.Add(tagline);
   var toolbar=new DockPanel { Margin=new Thickness(12,10,12,10), LastChildFill=true };
   toolbar.Margin=new Thickness(0);toolbarCard.Child=toolbar;DockPanel.SetDock(toolbarCard,Dock.Top);layout.Children.Add(toolbarCard);
   var browse=Button("Browse",(s,e)=>Browse());DockPanel.SetDock(browse,Dock.Right);toolbar.Children.Add(browse);
   var open=Button("Open",async (s,e)=>await OpenAsync());DockPanel.SetDock(open,Dock.Right);toolbar.Children.Add(open);
   var refresh=Button("Refresh",async (s,e)=>await RefreshAsync());DockPanel.SetDock(refresh,Dock.Right);toolbar.Children.Add(refresh);
   DockPanel.SetDock(branch,Dock.Right);toolbar.Children.Add(branch);
   var repoLabel=new Label { Content="Repository",Target=repositoryPath,VerticalAlignment=VerticalAlignment.Center };
   DockPanel.SetDock(repoLabel,Dock.Left);toolbar.Children.Add(repoLabel);
   repositoryPath.Margin=new Thickness(0,0,8,0);toolbar.Children.Add(repositoryPath);
   AutomationProperties.SetName(repositoryPath,"Repository folder");AutomationProperties.SetName(themeMode,"WPF preview theme");
   repositoryPath.KeyDown+=async(s,e)=>{if(e.Key==System.Windows.Input.Key.Return)await OpenAsync();};
   repositoryPath.SelectionChanged+=async(s,e)=>{
    if(initializing||repositoryPath.SelectedItem==null)return;
    string selected=repositoryPath.SelectedItem as string;
    if(string.IsNullOrWhiteSpace(selected))return;
    repositoryPath.Text=selected;
    await OpenAsync();
   };
   statusCard.Child=status;DockPanel.SetDock(statusCard,Dock.Bottom);layout.Children.Add(statusCard);
   var workspace=new Grid();layout.Children.Add(workspace);workspace.Children.Add(tabs);
   welcome.Children.Add(new TextBlock { Text="Open a local Git repository",FontSize=23,FontWeight=FontWeights.SemiBold,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,0,0,10) });
   welcome.Children.Add(new TextBlock { Text="Choose a recent repository above, paste a folder path, or browse for a folder. Changes and History will appear here.",TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,16) });
   var choose=Button("Browse for repository",(s,e)=>Browse());choose.MinWidth=190;choose.HorizontalAlignment=HorizontalAlignment.Center;welcome.Children.Add(choose);
   workspace.Children.Add(welcome);
   var changes=new Grid();changes.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(310) });changes.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(1,GridUnitType.Star) });
   Grid.SetColumn(files,0);changes.Children.Add(files);Grid.SetColumn(diff,1);changes.Children.Add(diff);
   files.SelectionChanged+=async(s,e)=>await ShowChangeAsync();
   tabs.Items.Add(new TabItem { Header="Changes",Content=changes });
   var history=new Grid();history.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(40,GridUnitType.Star),MinWidth=220 });history.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(5) });history.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(23,GridUnitType.Star),MinWidth=145 });history.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(5) });history.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(37,GridUnitType.Star),MinWidth=120 });
   var commitsPane=new DockPanel();var more=Button("Load more",async(s,e)=>{historyLimit+=100;await RefreshAsync();});DockPanel.SetDock(more,Dock.Bottom);commitsPane.Children.Add(more);commitsPane.Children.Add(historyModes);
   historyModes.Items.Add(new TabItem { Header="Commit list",Content=commits });
   var commitTemplate=new DataTemplate();
   var commitStack=new FrameworkElementFactory(typeof(StackPanel));commitStack.SetValue(FrameworkElement.MarginProperty,new Thickness(4,3,4,3));
   var subject=new FrameworkElementFactory(typeof(TextBlock));subject.SetBinding(TextBlock.TextProperty,new Binding("Subject"));subject.SetValue(TextBlock.TextWrappingProperty,TextWrapping.Wrap);subject.SetValue(TextBlock.FontWeightProperty,FontWeights.SemiBold);
   var author=new FrameworkElementFactory(typeof(TextBlock));author.SetBinding(TextBlock.TextProperty,new Binding("Author"));author.SetValue(TextBlock.FontSizeProperty,11.0);
   commitStack.AppendChild(subject);commitStack.AppendChild(author);commitTemplate.VisualTree=commitStack;commits.ItemTemplate=commitTemplate;
   var fullTextHint=new Style(typeof(ListBoxItem));fullTextHint.Setters.Add(new Setter(FrameworkElement.ToolTipProperty,new Binding(".")));
   commits.ItemContainerStyle=fullTextHint;commitFiles.ItemContainerStyle=fullTextHint;
   var graphPanel=new DockPanel();DockPanel.SetDock(remoteBranches,Dock.Top);graphPanel.Children.Add(remoteBranches);graphPanel.Children.Add(graphRows);
   graphTab.Content=graphPanel;historyModes.Items.Add(graphTab);historyModes.SelectedIndex=0;
   ScrollViewer.SetHorizontalScrollBarVisibility(graphRows,ScrollBarVisibility.Auto);
   remoteBranches.Checked+=async(s,e)=>{graphLoaded=false;if(historyModes.SelectedItem==graphTab)await LoadGraphAsync();};
   remoteBranches.Unchecked+=async(s,e)=>{graphLoaded=false;if(historyModes.SelectedItem==graphTab)await LoadGraphAsync();};
   historyModes.SelectionChanged+=async(s,e)=>{if(historyModes.SelectedItem==graphTab&&!graphLoaded)await LoadGraphAsync();};
   Grid.SetColumn(commitsPane,0);history.Children.Add(commitsPane);
   var split1=new GridSplitter { Width=5,HorizontalAlignment=HorizontalAlignment.Stretch,ResizeDirection=GridResizeDirection.Columns };
   Grid.SetColumn(split1,1);history.Children.Add(split1);
   splitters.Add(split1);
   Grid.SetColumn(commitFiles,2);history.Children.Add(commitFiles);
   var split2=new GridSplitter { Width=5,HorizontalAlignment=HorizontalAlignment.Stretch,ResizeDirection=GridResizeDirection.Columns };
   Grid.SetColumn(split2,3);history.Children.Add(split2);
   splitters.Add(split2);
   Grid.SetColumn(historyDiff,4);history.Children.Add(historyDiff);
   commits.SelectionChanged+=async(s,e)=>{var selected=commits.SelectedItem as CommitInfo;if(selected!=null)await ShowCommitAsync(selected,historyDiff);};
   graphRows.SelectionChanged+=async(s,e)=>{if(restylingGraph)return;var selected=graphRows.SelectedItem as ListBoxItem;var row=selected==null?null:selected.Tag as GraphHistoryRow;if(row!=null&&row.Commit!=null)await ShowCommitAsync(row.Commit,historyDiff);};
   commitFiles.SelectionChanged+=async(s,e)=>await ShowCommitFileAsync(historyDiff);
   tabs.Items.Add(new TabItem { Header="History",Content=history });
   string start=initialPath??settings.LastRepository;
   if(!string.IsNullOrWhiteSpace(start)&&Directory.Exists(start)) {repositoryPath.Text=start;Loaded+=async(s,e)=>await OpenAsync();}
   else status.Text=settingsError==null?"Choose a repository to inspect.":"Could not read saved repositories: "+settingsError;
   tabs.Visibility=Visibility.Collapsed;
   ApplyTheme();
   initializing=false;
  }

  Button Button(string label,RoutedEventHandler click) {var button=new Button { Content=label,MinWidth=70,Margin=new Thickness(4,0,4,0),Padding=new Thickness(8,4,8,4) };button.Click+=click;actions.Add(button);return button;}
  async void Browse() { using(var dialog=new System.Windows.Forms.FolderBrowserDialog()) if(dialog.ShowDialog()==System.Windows.Forms.DialogResult.OK) { repositoryPath.Text=dialog.SelectedPath;await OpenAsync(); } }
  async Task OpenAsync() {
   var path=repositoryPath.Text.Trim();
   if(string.IsNullOrWhiteSpace(path)){status.Text="Choose a repository folder first, or click Browse.";return;}
   if(!Directory.Exists(path)){status.Text="Repository folder does not exist: "+path;return;}
   status.Text="Opening repository…";var request=++generation;
   repository=null;branch.Text="";files.ItemsSource=null;commits.ItemsSource=null;graphRows.Items.Clear();graphLoaded=false;selectedCommit=null;commitFiles.ItemsSource=null;diff.ShowDiff(null);
   try {
    var result=await Task.Run(()=>{string git=File.Exists(settings.GitPath)?settings.GitPath:null;var repo=new GitRepository(path,git);var top=repo.Execute("rev-parse","--show-toplevel").Trim();return new { Repo=new GitRepository(top,git),Path=top };});
    if(request!=generation)return;
    repository=result.Repo;repositoryPath.Text=result.Path;historyLimit=100;welcome.Visibility=Visibility.Collapsed;tabs.Visibility=Visibility.Visible;
    await LoadAsync();
   }catch(Exception ex){if(request!=generation)return;welcome.Visibility=Visibility.Visible;tabs.Visibility=Visibility.Collapsed;status.Text="Could not open repository: "+ex.Message;}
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
    graphLoaded=false;graphRows.Items.Clear();selectedCommit=null;
    diff.ShowDiff(null);commitFiles.ItemsSource=null;
    status.Text=result.Changed.Count+" changed files · "+result.Commits.Count+" recent commits";
    if(historyModes.SelectedItem==graphTab)await LoadGraphAsync();
   }catch(Exception ex){if(request==generation)status.Text="Refresh failed: "+ex.Message;}
  }
  static BitmapImage ReadBrand(bool dark) {
   string name="DqtGit.Wpf.Brand.Wordmark"+(dark?"Dark":"Light")+".png";
   using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) {
    if(stream==null)return null;
    var bitmap=new BitmapImage();bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.StreamSource=stream;bitmap.EndInit();bitmap.Freeze();return bitmap;
   }
  }
  void ApplyTheme() {
   if(themeMode.SelectedItem==null)return;
   palette=WpfTheme.FromMode(themeMode.SelectedItem.ToString());
   Brush[] lanes=palette.HighContrast?new[]{palette.Text,palette.Text,palette.Text,palette.Text,palette.Text,palette.Text}:
    palette.Dark?new Brush[]{Brushes.LightSkyBlue,Brushes.HotPink,Brushes.LightGreen,Brushes.Orange,Brushes.Violet,Brushes.Turquoise}:
    new Brush[]{Brushes.DodgerBlue,Brushes.MediumVioletRed,Brushes.ForestGreen,Brushes.DarkOrange,Brushes.DarkViolet,Brushes.Teal};
   for(int i=0;i<graphColors.Length;i++)graphColors[i]=lanes[i];
   Background=palette.Background;Foreground=palette.Text;
   headerCard.Background=palette.Header;headerCard.BorderBrush=palette.Border;headerCard.BorderThickness=new Thickness(0,0,0,1);
   toolbarCard.Background=palette.Surface;toolbarCard.BorderBrush=palette.Border;toolbarCard.BorderThickness=new Thickness(1);
   statusCard.Background=palette.Header;statusCard.BorderBrush=palette.Border;statusCard.BorderThickness=new Thickness(0,1,0,0);
   status.Foreground=palette.Muted;tagline.Foreground=palette.Text;
   brand.Source=ReadBrand(palette.Dark);
   foreach(var button in actions)palette.Apply(button,button.Content.ToString()=="Open"||button.Content.ToString()=="Browse for repository");
   foreach(var box in new[]{repositoryPath,themeMode})palette.Apply(box);
   foreach(var list in new[]{files,commits,commitFiles,graphRows})palette.Apply(list);
   remoteBranches.Foreground=palette.Text;remoteBranches.Background=palette.Surface;
   foreach(var splitter in splitters)splitter.Background=palette.Border;
   tabs.Background=palette.Background;historyModes.Background=palette.Surface;
   var tabStyle=new Style(typeof(TabItem));
   tabStyle.Setters.Add(new Setter(Control.BackgroundProperty,palette.Header));tabStyle.Setters.Add(new Setter(Control.ForegroundProperty,palette.Text));
   var selectedTab=new Trigger { Property=TabItem.IsSelectedProperty,Value=true };
   selectedTab.Setters.Add(new Setter(Control.BackgroundProperty,palette.Accent));selectedTab.Setters.Add(new Setter(Control.ForegroundProperty,palette.OnAccent));tabStyle.Triggers.Add(selectedTab);
   tabs.ItemContainerStyle=tabStyle;historyModes.ItemContainerStyle=tabStyle;
   foreach(TabItem item in tabs.Items)item.Style=tabStyle;
   foreach(TabItem item in historyModes.Items)item.Style=tabStyle;
   var itemStyle=new Style(typeof(ListBoxItem));itemStyle.Setters.Add(new Setter(FrameworkElement.ToolTipProperty,new Binding(".")));
   itemStyle.Setters.Add(new Setter(Control.ForegroundProperty,palette.Text));itemStyle.Setters.Add(new Setter(Control.BackgroundProperty,palette.Surface));
   var selectedItem=new Trigger { Property=ListBoxItem.IsSelectedProperty,Value=true };
   selectedItem.Setters.Add(new Setter(Control.BackgroundProperty,palette.Selected));
   selectedItem.Setters.Add(new Setter(Control.ForegroundProperty,palette.HighContrast?palette.OnAccent:palette.Text));itemStyle.Triggers.Add(selectedItem);
   foreach(var list in new[]{files,commits,commitFiles,graphRows})list.ItemContainerStyle=itemStyle;
   diff.SetTheme(palette);historyDiff.SetTheme(palette);
   foreach(var text in welcome.Children.OfType<TextBlock>())text.Foreground=palette.Text;
   if(graphRows.Items.Count>0) {
    var rows=graphRows.Items.Cast<ListBoxItem>().Select(x=>x.Tag as GraphHistoryRow).Where(x=>x!=null).ToArray();
    string selected=selectedCommit==null?null:selectedCommit.Sha;
    restylingGraph=true;
    try {
     graphRows.Items.Clear();
     foreach(var row in rows) {
      var item=MakeGraphItem(row);graphRows.Items.Add(item);
      if(row.Commit!=null&&row.Commit.Sha==selected)graphRows.SelectedItem=item;
     }
    }finally{restylingGraph=false;}
   }
  }
  async Task ShowChangeAsync() {
   var file=files.SelectedItem as ChangedFile;var repo=repository;if(file==null||repo==null)return;
   var request=generation;try {
    var text=await Task.Run(()=>repo.Diff(file.Path,false));
    if(request==generation&&file==files.SelectedItem&&repo==repository)diff.ShowDiff(string.IsNullOrEmpty(text)?"No text diff available.":text);
   }catch(Exception ex){status.Text="Diff failed: "+ex.Message;}
  }
  async Task LoadGraphAsync() {
   var repo=repository;if(repo==null||graphLoaded)return;
   graphLoaded=true;
   int request=generation;int limit=historyLimit;bool remote=remoteBranches.IsChecked==true;
   status.Text="Loading Git graph…";
   try {
    var rows=await Task.Run(()=>GraphHistory.Load(repo,limit,remote));
    if(request!=generation||repo!=repository||remote!=(remoteBranches.IsChecked==true))return;
    graphRows.Items.Clear();
    foreach(var row in rows)graphRows.Items.Add(MakeGraphItem(row));
    status.Text="Git graph: "+rows.Count(x=>x.Commit!=null)+" commits"+(remote?" (including remote branches)":"");
   }catch(Exception ex){if(request!=generation||repo!=repository)return;graphLoaded=false;status.Text="Could not load Git graph: "+ex.Message;}
  }
  ListBoxItem MakeGraphItem(GraphHistoryRow row) {
   var line=new StackPanel { Orientation=Orientation.Horizontal };
   var lanes=new TextBlock { FontFamily=new FontFamily("Consolas"),FontSize=12 };
   for(int i=0;i<row.Lines.Length;i++)lanes.Inlines.Add(new Run(row.Lines[i].ToString()) { Foreground=graphColors[(i/2)%graphColors.Length] });
   line.Children.Add(lanes);
   if(row.Commit!=null)line.Children.Add(new TextBlock { Text=row.Caption,ToolTip=row.Caption,FontSize=12,Margin=new Thickness(5,0,0,0) });
   return new ListBoxItem { Content=line,Tag=row,Padding=new Thickness(0,1,0,1),Focusable=row.Commit!=null,IsHitTestVisible=row.Commit!=null,Style=graphRows.ItemContainerStyle };
  }
  async Task ShowCommitAsync(CommitInfo commit,DiffView historyDiff) {
   var repo=repository;
   if(commit==null||repo==null){commitFiles.ItemsSource=null;historyDiff.ShowDiff(null);return;}
   selectedCommit=commit;
   var request=generation;try {
    var detail=await Task.Run(()=>repo.LoadHistoryDetail(commit.Sha));
    if(request!=generation||commit!=selectedCommit||repo!=repository)return;
    commitFiles.ItemsSource=detail.Files;historyDiff.ShowDiff(detail.Text);
   }catch(Exception ex){status.Text="History failed: "+ex.Message;}
  }
  async Task ShowCommitFileAsync(DiffView historyDiff) {
   var commit=selectedCommit;var file=commitFiles.SelectedItem as string;var repo=repository;
   if(commit==null||file==null||repo==null)return;
   var request=generation;try {
    var patch=await Task.Run(()=>repo.Execute("show","--no-color","--format=","--no-ext-diff","--no-textconv",commit.Sha,"--",file));
    if(request==generation&&repo==repository&&string.Equals(file,commitFiles.SelectedItem as string,StringComparison.Ordinal)&&commit==selectedCommit)historyDiff.ShowDiff(patch);
   }catch(Exception ex){status.Text="History diff failed: "+ex.Message;}
  }
 }
}
