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
using System.Diagnostics;
using System.Windows.Media.Animation;
using DqtGit.Core;

namespace DqtGit.Wpf {
 // First native WPF view: browsing local changes and history using the existing Git core.
 public sealed partial class MainWindow : Window {
  readonly ComboBox repositoryPath=new ComboBox { IsEditable=true,MinWidth=260,MaxWidth=700,HorizontalAlignment=HorizontalAlignment.Left,VerticalContentAlignment=VerticalAlignment.Center };
  readonly List<RepositoryOption> recentRepositories=new List<RepositoryOption>();
  int repositoryStatusGeneration;
  readonly DiffView diff=new DiffView();
  readonly Grid diffHost=new Grid();
  readonly Grid imageComparison=new Grid();
  readonly Image originalPreview=new Image {Stretch=Stretch.Uniform,Margin=new Thickness(12)};
  readonly Image imagePreview=new Image {Stretch=Stretch.Uniform,Margin=new Thickness(16)};
  readonly TextBlock imageHint=new TextBlock {Text="Select an image file to preview it.",HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
  readonly List<Button> diffModes=new List<Button>();
  string diffMode="Unified";
  readonly Border noChangesPanel=new Border {Visibility=Visibility.Collapsed};
  readonly TextBlock noChangesTitle=new TextBlock {Text="No local changes",FontSize=25,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,0,0,12)};
  readonly TextBlock noChangesHint=new TextBlock {Text="There are no uncommitted changes in this repository. Choose what to do next.",TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,18)};
  Button remoteWebButton;
  string remoteWebUrl;
  readonly ListBox files=new ListBox();
  readonly ListBox commits=new ListBox();
  readonly ListBox graphRows=new ListBox { FontFamily=new FontFamily("Consolas"),FontSize=12 };
  readonly ListBox commitFiles=new ListBox();
  readonly TabControl historyModes=new TabControl();
  readonly TabItem graphTab=new TabItem { Header="Git graph" };
  readonly CheckBox remoteBranches=new CheckBox { Content="Show remote branches",IsChecked=true,Margin=new Thickness(6,4,6,4) };
  readonly TextBlock status=new TextBlock();
  readonly ComboBox branchPicker=new ComboBox {Width=180,MinHeight=32,HorizontalContentAlignment=HorizontalAlignment.Left,VerticalContentAlignment=VerticalAlignment.Center,Margin=new Thickness(8,0,12,0),VerticalAlignment=VerticalAlignment.Center};
  readonly Label branchLabel=new Label {Content="Branch",VerticalAlignment=VerticalAlignment.Center};
  readonly CheckBox allGraphLanes=new CheckBox {Content="Show all lanes",ToolTip="Expand graph lanes when more than eight are present",Margin=new Thickness(6,4,6,4)};
  readonly Border operationCard=new Border {Padding=new Thickness(14,9,14,9),MinHeight=45,Visibility=Visibility.Visible};
  readonly TextBlock operationText=new TextBlock {VerticalAlignment=VerticalAlignment.Center,FontWeight=FontWeights.SemiBold};
  readonly ProgressBar operationProgress=new ProgressBar {Width=115,Height=8,IsIndeterminate=true,Margin=new Thickness(12,0,0,0),VerticalAlignment=VerticalAlignment.Center};
  readonly List<string> operationHistory=new List<string>();
  Button viewDetailsButton;
  Button closeStatusButton;
  readonly TabControl tabs=new TabControl();
  readonly StackPanel welcome=new StackPanel { HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,MaxWidth=600 };
  readonly Border headerCard=new Border { Padding=new Thickness(14,9,14,9) };
  readonly Border toolbarCard=new Border { Padding=new Thickness(10,8,10,8),Margin=new Thickness(10,8,10,8),CornerRadius=new CornerRadius(5) };
  readonly Grid toolbar=new Grid();
  readonly RotateTransform refreshSpin=new RotateTransform();
  Button refreshButton;
  Button gitActionsButton;
  readonly Menu appMenu=new Menu();
  Button addRepositoryButton;
  readonly Image brandSymbol=new Image {Height=50,Width=50,Stretch=Stretch.Uniform};
  readonly Image brand=new Image { Height=44,Width=170,Margin=new Thickness(18,0,0,0),Stretch=Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Left };
  readonly StackPanel giteaHeader=new StackPanel {Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
  readonly TextBlock giteaWord=new TextBlock {Text="Gitea",FontSize=22,FontWeight=FontWeights.Bold,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(4,0,0,0)};
  readonly TextBlock tagline=new TextBlock { Text="Engineering Git workflows for Windows and Gitea",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(18,0,0,0),FontWeight=FontWeights.SemiBold,TextTrimming=TextTrimming.CharacterEllipsis };
  readonly ThemeSwitch themeMode=new ThemeSwitch {Margin=new Thickness(6,0,0,0)};
  string currentThemeMode;
  readonly Label repoLabel=new Label { Content="Repository",VerticalAlignment=VerticalAlignment.Center,Padding=new Thickness(5,0,10,0) };
  readonly List<Button> actions=new List<Button>();
  readonly List<Button> toolbarActions=new List<Button>();
  readonly List<Border> paneHeaders=new List<Border>();
  readonly List<TextBlock> paneTitles=new List<TextBlock>();
  readonly TextBlock changedFilesTitle=new TextBlock {Text="Changed files"};
  readonly TextBlock workingDiffTitle=new TextBlock {Text="Working tree diff"};
  readonly TextBlock historyFilesTitle=new TextBlock {Text="Files in commit"};
  readonly TextBlock historyDiffTitle=new TextBlock {Text="Commit diff"};
  readonly Border commitEditor=new Border {Margin=new Thickness(6,4,6,5),Padding=new Thickness(8,6,8,8),MinHeight=185};
  readonly TextBlock commitEditorTitle=new TextBlock {Text="Commit selected files",FontWeight=FontWeights.SemiBold};
  readonly TextBox commitSummary=new TextBox {Margin=new Thickness(0,3,0,7),MaxLength=200};
  readonly TextBox commitDescription=new TextBox {Margin=new Thickness(0,3,0,7),Height=72,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  Button stageButton;
  Button unstageButton;
  Button commitButton;
  bool staging;
  bool committing;
  readonly List<GridSplitter> splitters=new List<GridSplitter>();
  readonly DiffView historyDiff=new DiffView();
  WpfTheme palette;
  readonly AppSettings settings;
  readonly string settingsRoot;
  GitRepository repository;
  int generation;
  int historyLimit=100;
  bool initializing=true;
  bool graphLoaded;
  bool restylingGraph;
  bool selectingBranch;
  bool switchingBranch;
  bool updatingRepositoryList;
  string openingRepoPath;
  string activeBranch;
  int activeOperations;
  string operationKind="busy";
  CommitInfo selectedCommit;
  readonly Brush[] graphColors={Brushes.DodgerBlue,Brushes.MediumVioletRed,Brushes.ForestGreen,Brushes.DarkOrange,Brushes.DarkViolet,Brushes.Teal};

  public MainWindow(string initialPath,string dataRoot) {
   Title="GITeam WPF migration preview";
   // Native maximize uses the current monitor work area and respects its taskbar.
   MinWidth=480;MinHeight=320;
   var workArea=SystemParameters.WorkArea;
   Width=workArea.Width>0?Math.Min(1050,Math.Max(MinWidth,workArea.Width-24)):1050;
   Height=workArea.Height>0?Math.Min(700,Math.Max(MinHeight,workArea.Height-24)):700;
   FontFamily=new FontFamily("Segoe UI");FontSize=13;
   settingsRoot=dataRoot;
   string settingsError=null;
   try {settings=new SettingsStore(dataRoot).Load();}catch(Exception ex){settings=new AppSettings();settingsError=ex.Message;}
   ConfigureRepositoryPicker();SetRecentRepositories(settings.Repositories);
   var layout=new DockPanel();Content=layout;
   DockPanel.SetDock(appMenu,Dock.Top);layout.Children.Add(appMenu);
   BuildAppMenu();
   var header=new DockPanel();headerCard.Child=header;DockPanel.SetDock(headerCard,Dock.Top);layout.Children.Add(headerCard);
   currentThemeMode=new[]{"System","Light","Dark"}.FirstOrDefault(x=>string.Equals(x,settings.Theme,StringComparison.OrdinalIgnoreCase))??"System";
   themeMode.Click+=(s,e)=>{currentThemeMode=themeMode.IsDark?"Light":"Dark";ApplyTheme(true);};
   DockPanel.SetDock(themeMode,Dock.Right);header.Children.Add(themeMode);
   InitializeAccountControls(header);
   DockPanel.SetDock(brandSymbol,Dock.Left);header.Children.Add(brandSymbol);
   DockPanel.SetDock(brand,Dock.Left);header.Children.Add(brand);
   giteaHeader.Children.Add(GiteaBrand.Badge(62,48,true));giteaHeader.Children.Add(giteaWord);
   giteaHeader.Margin=new Thickness(0,0,0,0);
   DockPanel.SetDock(giteaHeader,Dock.Left);header.Children.Add(giteaHeader);header.Children.Add(tagline);
   toolbar.RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto});
   toolbar.RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto});
   toolbar.RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto});
   toolbar.ColumnDefinitions.Add(new ColumnDefinition {Width=GridLength.Auto});
   toolbar.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(1,GridUnitType.Star)});
   toolbar.RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto});
   for(int i=0;i<10;i++)toolbar.ColumnDefinitions.Add(new ColumnDefinition {Width=GridLength.Auto});
   toolbarCard.Child=toolbar;DockPanel.SetDock(toolbarCard,Dock.Top);layout.Children.Add(toolbarCard);
   refreshButton=Button("Refresh",async(s,e)=>await RefreshWithAnimationAsync());
   var refreshContent=new StackPanel {Orientation=Orientation.Horizontal};
   var refreshIcon=new TextBlock {Text="⟳",FontSize=17,VerticalAlignment=VerticalAlignment.Center,RenderTransform=refreshSpin,RenderTransformOrigin=new Point(0.5,0.5),Margin=new Thickness(0,0,5,0)};
   refreshContent.Children.Add(refreshIcon);refreshContent.Children.Add(new TextBlock {Text="Refresh",VerticalAlignment=VerticalAlignment.Center});refreshButton.Content=refreshContent;
   Grid.SetColumn(refreshButton,8);toolbar.Children.Add(refreshButton);
   gitActionsButton=Button("Git actions ▾",(s,e)=>gitActionsButton.ContextMenu.IsOpen=true);
   Grid.SetColumn(gitActionsButton,9);toolbar.Children.Add(gitActionsButton);
   var gitMenu=new ContextMenu {PlacementTarget=gitActionsButton,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom};
   foreach(var entry in new[]{"Open in editor","Show in Explorer","View on remote","Open repository","Browse repository"}){
    var item=new MenuItem {Header=entry};
    item.Click+=async(s,e)=>{
     if(entry=="Open in editor")OpenInEditor();else if(entry=="Show in Explorer")ShowInExplorer();
     else if(entry=="View on remote")ViewRemote();else if(entry=="Open repository")await OpenAsync();else Browse();};
    gitMenu.Items.Add(item);
   }
   gitActionsButton.ContextMenu=gitMenu;
   toolbarActions.Add(refreshButton);toolbarActions.Add(gitActionsButton);
   Grid.SetColumn(branchPicker,4);toolbar.Children.Add(branchPicker);
   branchLabel.Target=branchPicker;Grid.SetColumn(branchLabel,3);toolbar.Children.Add(branchLabel);
   addRepositoryButton=Button("Add ▾",(s,e)=>addRepositoryButton.ContextMenu.IsOpen=true);
   Grid.SetColumn(addRepositoryButton,2);toolbar.Children.Add(addRepositoryButton);
   var addMenu=new ContextMenu {Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom,PlacementTarget=addRepositoryButton};
   foreach(var entry in new[]{new {Title="Clone repository...",Tab=0},new {Title="Create new repository...",Tab=1},new {Title="Add existing repository...",Tab=2}}){
    int tab=entry.Tab;
    var item=new MenuItem {Header=entry.Title};
    item.Click+=async(s,e)=>await ShowRepositoryDialogAsync(tab);
    addMenu.Items.Add(item);
   }
   addRepositoryButton.ContextMenu=addMenu;
   repoLabel.Target=repositoryPath;
   toolbar.Children.Add(repoLabel);
   repositoryPath.Margin=new Thickness(4,0,8,0);Grid.SetColumn(repositoryPath,1);toolbar.Children.Add(repositoryPath);
   InitializeNetworkControls(toolbar);
   SizeChanged+=(s,e)=>UpdateToolbarLayout();
   UpdateToolbarLayout();
   AutomationProperties.SetName(repositoryPath,"Repository folder");
   AutomationProperties.SetName(branchPicker,"Current branch; select a local branch to switch");
   branchPicker.SelectionChanged+=async(s,e)=>await ChangeBranchAsync();
   repositoryPath.KeyDown+=async(s,e)=>{if(e.Key==System.Windows.Input.Key.Return)await OpenAsync();};
   repositoryPath.SelectionChanged+=async(s,e)=>{
    if(initializing||updatingRepositoryList||repositoryPath.SelectedItem==null)return;
    var option=repositoryPath.SelectedItem as RepositoryOption;
    string selected=option==null?null:option.Path;
    if(string.IsNullOrWhiteSpace(selected)||string.Equals(selected,openingRepoPath,StringComparison.OrdinalIgnoreCase)||
     (repository!=null&&string.Equals(selected,repository.DirectoryPath,StringComparison.OrdinalIgnoreCase)))return;
    repositoryPath.Text=selected;
    await OpenAsync();
   };
   repositoryPath.DropDownOpened+=(s,e)=>{var scan=RefreshRepositoryIndicatorsAsync();};
   var operationPanel=new DockPanel {LastChildFill=true};
   closeStatusButton=Button("Close",(s,e)=>operationCard.Visibility=Visibility.Collapsed);
   viewDetailsButton=Button("View details",(s,e)=>ShowOperationDetails());
   closeStatusButton.MinWidth=88;viewDetailsButton.MinWidth=125;
   DockPanel.SetDock(closeStatusButton,Dock.Right);DockPanel.SetDock(viewDetailsButton,Dock.Right);
   operationPanel.Children.Add(closeStatusButton);operationPanel.Children.Add(viewDetailsButton);
   DockPanel.SetDock(operationProgress,Dock.Right);
   operationText.TextTrimming=TextTrimming.CharacterEllipsis;operationText.FontSize=14;
   operationPanel.Children.Add(operationProgress);operationPanel.Children.Add(operationText);operationCard.Child=operationPanel;
   DockPanel.SetDock(operationCard,Dock.Bottom);layout.Children.Add(operationCard);
   var workspace=new Grid();layout.Children.Add(workspace);workspace.Children.Add(tabs);
   welcome.Children.Add(new TextBlock { Text="Open a local Git repository",FontSize=23,FontWeight=FontWeights.SemiBold,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,0,0,10) });
   welcome.Children.Add(new TextBlock { Text="Choose a recent repository above, paste a folder path, or browse for a folder. Changes and History will appear here.",TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,16) });
   var choose=Button("Browse for repository",(s,e)=>Browse());choose.MinWidth=190;choose.HorizontalAlignment=HorizontalAlignment.Center;welcome.Children.Add(choose);
   workspace.Children.Add(welcome);
   var changes=new Grid();changes.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(310) });changes.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(1,GridUnitType.Star) });
   var changedPane=Pane(changedFilesTitle,files);
   var stageBar=new StackPanel {Orientation=Orientation.Horizontal,Margin=new Thickness(6,5,0,5)};
   stageButton=Button("Stage",async(s,e)=>await StageSelectedAsync(true));
   unstageButton=Button("Unstage",async(s,e)=>await StageSelectedAsync(false));
   stageBar.Children.Add(stageButton);stageBar.Children.Add(unstageButton);
   var selectAll=Button("All",(s,e)=>SetCommitSelection(true));selectAll.MinWidth=46;
   selectAll.ToolTip="Include all changed files in the commit";
   var selectNone=Button("None",(s,e)=>SetCommitSelection(false));selectNone.MinWidth=46;
   selectNone.ToolTip="Exclude all changed files from the commit";
   stageBar.Children.Add(selectAll);stageBar.Children.Add(selectNone);
   DockPanel.SetDock(stageBar,Dock.Top);changedPane.Children.Insert(1,stageBar);
   var commitForm=new StackPanel {Margin=new Thickness(6,4,6,4)};
   commitForm.Children.Add(commitEditorTitle);
   commitForm.Children.Add(new TextBlock {Text="Summary",FontWeight=FontWeights.SemiBold});commitForm.Children.Add(commitSummary);
   commitForm.Children.Add(new TextBlock {Text="Description (optional)"});commitForm.Children.Add(commitDescription);
   commitButton=Button("Commit selected",async(s,e)=>await CommitSelectedAsync());
   commitButton.HorizontalAlignment=HorizontalAlignment.Stretch;commitForm.Children.Add(commitButton);
   commitEditor.Child=commitForm;DockPanel.SetDock(commitEditor,Dock.Bottom);changedPane.Children.Insert(2,commitEditor);
   commitSummary.TextChanged+=(s,e)=>UpdateCommitActions();
   Grid.SetColumn(changedPane,0);changes.Children.Add(changedPane);
   diffHost.Children.Add(diff);
   imageComparison.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(1,GridUnitType.Star)});
   imageComparison.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(1,GridUnitType.Star)});
   foreach(var entry in new[]{new {Image=originalPreview,Title="Before (HEAD)",Column=0},new {Image=imagePreview,Title="Working tree",Column=1}}){
    var pane=new DockPanel();var label=new TextBlock {Text=entry.Title,Margin=new Thickness(12,8,0,0),FontWeight=FontWeights.SemiBold};
    DockPanel.SetDock(label,Dock.Top);pane.Children.Add(label);pane.Children.Add(entry.Image);
    Grid.SetColumn(pane,entry.Column);imageComparison.Children.Add(pane);
   }
   imageHint.Visibility=Visibility.Collapsed;imageComparison.Visibility=Visibility.Collapsed;
   diffHost.Children.Add(imageComparison);diffHost.Children.Add(imageHint);
   SetDiffMode("Unified");
   var workingDiffPane=Pane(workingDiffTitle,diffHost);
   var diffToolbar=new StackPanel {Orientation=Orientation.Horizontal,Margin=new Thickness(5,4,5,4)};
   foreach(var mode in new[]{"Unified","Split","Image"}) {
    var selectedMode=mode;var modeButton=Button(mode,(s,e)=>SetDiffMode(selectedMode));
    modeButton.MinWidth=62;diffModes.Add(modeButton);diffToolbar.Children.Add(modeButton);
   }
   DockPanel.SetDock(diffToolbar,Dock.Top);workingDiffPane.Children.Insert(1,diffToolbar);
   Grid.SetColumn(workingDiffPane,1);changes.Children.Add(workingDiffPane);
   var emptyContent=new StackPanel {MaxWidth=650,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
   emptyContent.Children.Add(noChangesTitle);emptyContent.Children.Add(noChangesHint);
   var nextActions=new WrapPanel {HorizontalAlignment=HorizontalAlignment.Center};
   nextActions.Children.Add(Button("Open in editor",(s,e)=>OpenInEditor()));
   nextActions.Children.Add(Button("Show in Explorer",(s,e)=>ShowInExplorer()));
   remoteWebButton=Button("View on Gitea",(s,e)=>ViewRemote());nextActions.Children.Add(remoteWebButton);
   emptyContent.Children.Add(nextActions);noChangesPanel.Child=emptyContent;
   Grid.SetColumn(noChangesPanel,1);changes.Children.Add(noChangesPanel);
   files.SelectionChanged+=async(s,e)=>{UpdateStageActions();await ShowChangeAsync();};
   UpdateStageActions();
   UpdateCommitActions();
   AutomationProperties.SetName(files,"Changed files");AutomationProperties.SetName(diff,"Working tree diff");
   tabs.Items.Add(new TabItem { Header="Changes",Content=changes });
   var history=new Grid();history.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(40,GridUnitType.Star),MinWidth=180 });history.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(5) });history.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(23,GridUnitType.Star),MinWidth=100 });history.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(5) });history.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(37,GridUnitType.Star),MinWidth=90 });
   var commitsPane=new DockPanel();
   var historyTitle=new TextBlock {Text="Commit history"};
   var historyHeading=Heading(historyTitle);DockPanel.SetDock(historyHeading,Dock.Top);commitsPane.Children.Add(historyHeading);
   var more=Button("Load more",async(s,e)=>{historyLimit+=100;await RefreshAsync();});DockPanel.SetDock(more,Dock.Bottom);commitsPane.Children.Add(more);commitsPane.Children.Add(historyModes);
   historyModes.Items.Add(new TabItem { Header="Commit list",Content=commits });
   var commitTemplate=new DataTemplate();
   var commitStack=new FrameworkElementFactory(typeof(StackPanel));commitStack.SetValue(FrameworkElement.MarginProperty,new Thickness(4,3,4,3));
   var subject=new FrameworkElementFactory(typeof(TextBlock));subject.SetBinding(TextBlock.TextProperty,new Binding("Subject"));subject.SetValue(TextBlock.TextWrappingProperty,TextWrapping.Wrap);subject.SetValue(TextBlock.FontWeightProperty,FontWeights.SemiBold);
   var author=new FrameworkElementFactory(typeof(TextBlock));author.SetBinding(TextBlock.TextProperty,new Binding("Author"));author.SetValue(TextBlock.FontSizeProperty,11.0);
   commitStack.AppendChild(subject);commitStack.AppendChild(author);commitTemplate.VisualTree=commitStack;commits.ItemTemplate=commitTemplate;
   var fullTextHint=new Style(typeof(ListBoxItem));fullTextHint.Setters.Add(new Setter(FrameworkElement.ToolTipProperty,new Binding(".")));
   commits.ItemContainerStyle=fullTextHint;commitFiles.ItemContainerStyle=fullTextHint;
   var graphPanel=new DockPanel();var graphOptions=new WrapPanel {Orientation=Orientation.Horizontal};
   graphOptions.Children.Add(remoteBranches);graphOptions.Children.Add(allGraphLanes);
   DockPanel.SetDock(graphOptions,Dock.Top);graphPanel.Children.Add(graphOptions);graphPanel.Children.Add(graphRows);
   graphTab.Content=graphPanel;historyModes.Items.Add(graphTab);historyModes.SelectedIndex=0;
   ScrollViewer.SetHorizontalScrollBarVisibility(graphRows,ScrollBarVisibility.Auto);
   remoteBranches.Checked+=async(s,e)=>{graphLoaded=false;if(historyModes.SelectedItem==graphTab)await LoadGraphAsync();};
   remoteBranches.Unchecked+=async(s,e)=>{graphLoaded=false;if(historyModes.SelectedItem==graphTab)await LoadGraphAsync();};
   allGraphLanes.Checked+=(s,e)=>RepaintGraph();allGraphLanes.Unchecked+=(s,e)=>RepaintGraph();
   historyModes.SelectionChanged+=async(s,e)=>{if(historyModes.SelectedItem==graphTab&&!graphLoaded)await LoadGraphAsync();};
   Grid.SetColumn(commitsPane,0);history.Children.Add(commitsPane);
   var split1=new GridSplitter { Width=5,HorizontalAlignment=HorizontalAlignment.Stretch,ResizeDirection=GridResizeDirection.Columns };
   Grid.SetColumn(split1,1);history.Children.Add(split1);
   splitters.Add(split1);
   var historyFilesPane=Pane(historyFilesTitle,commitFiles);
   AutomationProperties.SetName(commitFiles,"Files in selected commit");
   Grid.SetColumn(historyFilesPane,2);history.Children.Add(historyFilesPane);
   var split2=new GridSplitter { Width=5,HorizontalAlignment=HorizontalAlignment.Stretch,ResizeDirection=GridResizeDirection.Columns };
   Grid.SetColumn(split2,3);history.Children.Add(split2);
   splitters.Add(split2);
   var historyDiffPane=Pane(historyDiffTitle,historyDiff);
   AutomationProperties.SetName(historyDiff,"Selected commit diff");
   Grid.SetColumn(historyDiffPane,4);history.Children.Add(historyDiffPane);
   commits.SelectionChanged+=async(s,e)=>{var selected=commits.SelectedItem as CommitInfo;if(selected!=null)await ShowCommitAsync(selected,historyDiff);};
   graphRows.SelectionChanged+=async(s,e)=>{if(restylingGraph)return;var selected=graphRows.SelectedItem as ListBoxItem;var row=selected==null?null:selected.Tag as GraphHistoryRow;if(row!=null&&row.Commit!=null)await ShowCommitAsync(row.Commit,historyDiff);};
   commitFiles.SelectionChanged+=async(s,e)=>await ShowCommitFileAsync(historyDiff);
   tabs.Items.Add(new TabItem { Header="History",Content=history });
   string start=initialPath??settings.LastRepository;
   if(!string.IsNullOrWhiteSpace(start)&&Directory.Exists(start)) {repositoryPath.Text=start;Loaded+=async(s,e)=>await OpenAsync();}
   else status.Text=settingsError==null?"Choose a repository to inspect.":"Could not read saved repositories: "+settingsError;
   tabs.Visibility=Visibility.Collapsed;
   ApplyTheme();
   if(string.IsNullOrWhiteSpace(start)||!Directory.Exists(start))ShowNotice(status.Text,settingsError!=null);
   initializing=false;
  }

  MenuItem MenuAction(MenuItem parent,string title,RoutedEventHandler click){
   var item=new MenuItem {Header=title};item.Click+=click;parent.Items.Add(item);return item;
  }
  void BuildAppMenu(){
   var file=new MenuItem {Header="File"};var repos=new MenuItem {Header="Repository"};
   appMenu.Items.Add(file);appMenu.Items.Add(repos);
   MenuAction(file,"Sign in to Gitea",async(s,e)=>await SignInAsync(null));
   MenuAction(file,"Settings",(s,e)=>OpenPreferences());
   file.Items.Add(new Separator());MenuAction(file,"Exit",(s,e)=>Close());
   MenuAction(repos,"Open repository",async(s,e)=>await OpenAsync());
   MenuAction(repos,"Browse repository",(s,e)=>Browse());
   repos.Items.Add(new Separator());
   MenuAction(repos,"Clone repository",async(s,e)=>await ShowRepositoryDialogAsync(0));
   MenuAction(repos,"Create new repository",async(s,e)=>await ShowRepositoryDialogAsync(1));
   MenuAction(repos,"Add existing repository",async(s,e)=>await ShowRepositoryDialogAsync(2));
   repos.Items.Add(new Separator());
   MenuAction(repos,"Fetch origin",async(s,e)=>await NetworkAsync("Fetch",new[]{"fetch","--progress","--prune","origin"}));
   MenuAction(repos,"Pull",async(s,e)=>await NetworkAsync("Pull",new[]{"pull","--progress","--ff-only","origin"}));
   MenuAction(repos,"Push",async(s,e)=>await NetworkAsync("Push",new[]{"push","--progress","--set-upstream","origin","HEAD"}));
  }
  void OpenInEditor(){
   if(repository==null)return;
   if(string.IsNullOrWhiteSpace(settings.EditorPath)||!File.Exists(settings.EditorPath)){
    ShowNotice("Set an editor executable in Settings to open this repository.",true);return;}
   try{Process.Start(new ProcessStartInfo {FileName=settings.EditorPath,Arguments="\""+repository.DirectoryPath+"\"",UseShellExecute=false});}
   catch(Exception ex){ShowNotice("Could not open editor: "+ex.Message,true);}
  }
  void ShowInExplorer(){
   if(repository==null)return;
   try{Process.Start(new ProcessStartInfo {FileName="explorer.exe",Arguments="\""+repository.DirectoryPath+"\"",UseShellExecute=false});}
   catch(Exception ex){ShowNotice("Could not open Explorer: "+ex.Message,true);}
  }
  void ViewRemote(){
   if(remoteWebUrl==null)return;
   try{Process.Start(new ProcessStartInfo {FileName=remoteWebUrl,UseShellExecute=true});}
   catch(Exception ex){ShowNotice("Could not open repository website: "+ex.Message,true);}
  }
  static string WebUrl(string remote){
   Uri uri;if(!Uri.TryCreate(remote,UriKind.Absolute,out uri)||
    (uri.Scheme!=Uri.UriSchemeHttp&&uri.Scheme!=Uri.UriSchemeHttps))return null;
   var address=new UriBuilder(uri) {UserName="",Password="",Query="",Fragment=""};
   if(address.Path.EndsWith(".git",StringComparison.OrdinalIgnoreCase))address.Path=address.Path.Substring(0,address.Path.Length-4);
   return address.Uri.AbsoluteUri;
  }
  async Task UpdateNoChangesAsync(GitRepository source,bool clean){
   noChangesPanel.Visibility=clean?Visibility.Visible:Visibility.Collapsed;
   remoteWebUrl=null;remoteWebButton.IsEnabled=false;remoteWebButton.Content="View on Gitea";
   if(!clean||source==null)return;
   string remote=null;
   try{remote=await Task.Run(()=>source.Execute("remote","get-url","origin").Trim());}catch(Exception){}
   if(source!=repository||noChangesPanel.Visibility!=Visibility.Visible)return;
   remoteWebUrl=WebUrl(remote);
   if(remoteWebUrl==null)return;
   remoteWebButton.Content=new Uri(remoteWebUrl).Host.Equals("github.com",StringComparison.OrdinalIgnoreCase)?"View on GitHub":"View on Gitea";
   remoteWebButton.IsEnabled=true;
  }
  async Task RefreshWithAnimationAsync(){
   if(refreshButton==null||!refreshButton.IsEnabled)return;
   refreshButton.IsEnabled=false;
   refreshSpin.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(0,360,TimeSpan.FromMilliseconds(850)){
    RepeatBehavior=RepeatBehavior.Forever});
   try{await RefreshAsync();}
   finally{refreshSpin.BeginAnimation(RotateTransform.AngleProperty,null);refreshSpin.Angle=0;refreshButton.IsEnabled=true;}
  }

  void UpdateToolbarLayout() {
   double width=ActualWidth>0?ActualWidth:Width;
   bool compact=width<1450;
   bool narrow=width<640;
   toolbar.ColumnDefinitions[1].Width=compact?new GridLength(1,GridUnitType.Star):GridLength.Auto;
   repositoryPath.Width=Math.Max(260,Math.Min(700,width-(compact?120:1050)));
   Grid.SetRow(repoLabel,0);Grid.SetRow(repositoryPath,0);
   Grid.SetColumnSpan(repositoryPath,compact?11:1);
   Grid.SetRow(branchLabel,compact?1:0);Grid.SetColumn(branchLabel,compact?0:3);
   Grid.SetRow(branchPicker,compact?1:0);Grid.SetColumn(branchPicker,compact?1:4);
   Grid.SetRow(addRepositoryButton,compact?1:0);
   int networkRow=narrow?2:width<960?2:compact?1:0;
   Grid.SetRow(refreshButton,networkRow);Grid.SetRow(gitActionsButton,narrow?3:networkRow);
   foreach(var button in new[]{fetchButton,pullButton,pushButton,stopNetworkButton})Grid.SetRow(button,networkRow);
   branchPicker.Margin=compact?new Thickness(8,6,12,0):new Thickness(8,0,12,0);
   brand.Width=width<720?140:165;
   brand.Height=width<720?36:42;
   brandSymbol.Width=width<720?40:44;brandSymbol.Height=width<720?40:44;
   giteaHeader.Visibility=width<900?Visibility.Collapsed:Visibility.Visible;
   tagline.Visibility=width<760?Visibility.Collapsed:Visibility.Visible;
  }

  Border Heading(TextBlock title) {
   title.FontWeight=FontWeights.SemiBold;title.TextTrimming=TextTrimming.CharacterEllipsis;
   var header=new Border {Child=title,Padding=new Thickness(11,7,8,7)};
   paneHeaders.Add(header);paneTitles.Add(title);return header;
  }
  DockPanel Pane(TextBlock title,UIElement content) {
   var panel=new DockPanel {LastChildFill=true};var header=Heading(title);
   DockPanel.SetDock(header,Dock.Top);panel.Children.Add(header);panel.Children.Add(content);
   return panel;
  }
  public static bool CanStage(ChangedFile file) {
   return file!=null&&!file.IsConflict&&file.State!=null&&file.State.Length==2&&
    (file.State=="??"||file.State[1]!=' ');
  }
  public static bool CanUnstage(ChangedFile file) {
   return file!=null&&!file.IsConflict&&file.State!=null&&file.State.Length==2&&
    file.State[0]!=' '&&file.State[0]!='?';
  }
  ChangedFile SelectedChangedFile {get{var item=files.SelectedItem as ListBoxItem;return item==null?null:item.Tag as ChangedFile;}}
  ListBoxItem[] SelectedCommitItems {get{return files.Items.OfType<ListBoxItem>().Where(item=>((CheckBox)item.Content).IsChecked==true).ToArray();}}
  void SetCommitSelection(bool included) {
   if(committing)return;
   foreach(var item in files.Items.OfType<ListBoxItem>())((CheckBox)item.Content).IsChecked=included;
   UpdateCommitActions();
  }
  void UpdateCommitActions() {
   if(commitButton==null)return;
   int selectedCount=SelectedCommitItems.Length;
   commitEditorTitle.Text="Commit selected files ("+selectedCount+")";
   commitButton.Content="Commit "+selectedCount+" files";
   commitButton.IsEnabled=repository!=null&&!staging&&!committing&&
    !string.IsNullOrWhiteSpace(commitSummary.Text)&&selectedCount>0;
  }
  void UpdateStageActions() {
   if(stageButton==null)return;
   var file=SelectedChangedFile;
   stageButton.IsEnabled=!staging&&!committing&&CanStage(file);
   unstageButton.IsEnabled=!staging&&!committing&&CanUnstage(file);
   UpdateCommitActions();
  }
  async Task StageSelectedAsync(bool stage) {
   var repo=repository;var selected=SelectedChangedFile;
   if(repo==null||selected==null||staging||committing)return;
   if(!(stage?CanStage(selected):CanUnstage(selected)))return;
   staging=true;UpdateStageActions();StartOperation((stage?"Staging ":"Unstaging ")+selected.Path+"...");
   try {
    await Task.Run(()=>{
     var current=repo.Status().FirstOrDefault(x=>string.Equals(x.Path,selected.Path,StringComparison.Ordinal));
     if(!(stage?CanStage(current):CanUnstage(current)))throw new InvalidOperationException("File status changed. Refresh and select it again.");
     var paths=new[]{current.Path,current.OriginalPath}.Where(x=>!string.IsNullOrEmpty(x)).Select(repo.ValidatePath).Distinct(StringComparer.Ordinal).ToArray();
     if(stage)repo.Execute(new[]{"add","-A","--"}.Concat(paths).ToArray());
     else if(repo.HasHead)repo.Execute(new[]{"reset","-q","HEAD","--"}.Concat(paths).ToArray());
     else repo.Execute(new[]{"rm","--cached","--"}.Concat(paths).ToArray());
    });
    if(repo==repository){bool loaded=await LoadAsync();EndOperation(loaded?(stage?"Staged: ":"Unstaged: ")+selected.Path:"File updated, but refresh failed.",!loaded);}
    else EndOperation("Repository changed; refresh to inspect the file.",true);
   }catch(Exception ex){EndOperation((stage?"Stage":"Unstage")+" failed: "+ex.Message,true);}
   finally{staging=false;UpdateStageActions();}
  }
  async Task CommitSelectedAsync() {
   var repo=repository;
   if(repo==null||staging||committing)return;
   var paths=SelectedCommitItems.Select(item=>((ChangedFile)item.Tag).Path).ToArray();
   string summary=commitSummary.Text.Trim(),body=commitDescription.Text;
   if(paths.Length==0||string.IsNullOrWhiteSpace(summary))return;
   committing=true;UpdateStageActions();branchPicker.IsEnabled=false;repositoryPath.IsEnabled=false;addRepositoryButton.IsEnabled=false;
   foreach(var button in toolbarActions)button.IsEnabled=false;
   foreach(var item in files.Items.OfType<ListBoxItem>())((CheckBox)item.Content).IsEnabled=false;
   StartOperation("Committing "+paths.Length+" selected files...");
   try {
    var sha=await Task.Run(()=>repo.CommitSelected(paths,summary,body,(done,total,phase)=>
     Dispatcher.BeginInvoke(new Action(()=>{if(committing&&repo==repository)operationText.Text=phase+" ("+done+"/"+total+")";}))));
    if(repo==repository){
     commitSummary.Clear();commitDescription.Clear();
     bool loaded=await LoadAsync();
     EndOperation(loaded?"Committed "+sha.Substring(0,7)+": "+summary:"Commit created; refresh failed.",!loaded);
    } else EndOperation("Commit created in the previous repository: "+sha.Substring(0,7));
   }catch(Exception ex){EndOperation("Commit failed: "+ex.Message,true);}
   finally {
    committing=false;branchPicker.IsEnabled=repository!=null;repositoryPath.IsEnabled=true;addRepositoryButton.IsEnabled=true;
    foreach(var button in toolbarActions)button.IsEnabled=true;
    foreach(var item in files.Items.OfType<ListBoxItem>())((CheckBox)item.Content).IsEnabled=true;
    UpdateStageActions();
   }
  }
  Button Button(string label,RoutedEventHandler click) {var button=new Button { Content=label,MinWidth=70,Margin=new Thickness(4,0,4,0),Padding=new Thickness(8,4,8,4) };button.Click+=click;actions.Add(button);return button;}
  void StartOperation(string message) {
   activeOperations++;operationKind="busy";operationText.Text=message;operationProgress.Visibility=Visibility.Visible;
   operationCard.Visibility=Visibility.Visible;ColorOperation();status.Text=message;RecordOperation(message);
  }
  void ShowNotice(string message,bool error=false) {
   status.Text=message;operationKind=error?"error":"info";operationText.Text=message;
   operationProgress.Visibility=Visibility.Collapsed;operationCard.Visibility=Visibility.Visible;ColorOperation();RecordOperation(message);
  }
  void EndOperation(string message,bool error=false) {
   activeOperations=Math.Max(0,activeOperations-1);
   if(activeOperations>0)return;
   operationKind=error?"error":"success";operationText.Text=message;
   operationProgress.Visibility=Visibility.Collapsed;operationCard.Visibility=Visibility.Visible;ColorOperation();status.Text=message;RecordOperation(message);
  }
  void RecordOperation(string message){
   operationHistory.Add(DateTime.Now.ToString("HH:mm:ss")+"  "+message);
   if(operationHistory.Count>200)operationHistory.RemoveAt(0);
  }
  void ShowOperationDetails(){
   var details=new Window {Title="Operation details - GITeam",Owner=this,Width=720,Height=410,
    WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=palette.Surface,Foreground=palette.Text};
   var log=new TextBox {Text=string.Join(Environment.NewLine,operationHistory),IsReadOnly=true,
    AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
    FontFamily=new FontFamily("Consolas"),Margin=new Thickness(12)};
   palette.Apply(log);details.Content=log;details.ShowDialog();
  }
  void ColorOperation() {
   if(palette==null)return;
   operationCard.Background=operationKind=="busy"?palette.Accent:operationKind=="error"?
    new SolidColorBrush(Color.FromRgb(244,156,148)):operationKind=="success"?
    new SolidColorBrush(Color.FromRgb(197,238,108)):palette.Header;
   operationText.Foreground=operationKind=="busy"?palette.OnAccent:operationKind=="info"?palette.Text:Brushes.Black;
   operationProgress.Foreground=palette.OnAccent;operationProgress.Background=palette.Accent;
  }
  async Task ChangeBranchAsync() {
   if(selectingBranch||switchingBranch||committing||repository==null)return;
   string target=branchPicker.SelectedItem as string;
   if(string.IsNullOrEmpty(target))return;
   var repo=repository;
   switchingBranch=true;branchPicker.IsEnabled=false;
   bool started=false;
   try {
    string current=await Task.Run(()=>repo.CurrentBranch);
    if(repo!=repository||string.Equals(current,target,StringComparison.Ordinal))return;
    StartOperation("Switching to "+target+"...");started=true;
    await Task.Run(()=>{
     if(repo.Status().Count>0)throw new InvalidOperationException("Commit or stash your changes before switching branches.");
     var local=repo.Branches();
     if(local.Contains(target,StringComparer.Ordinal)){repo.Execute("checkout",target);return;}
     if(!repo.RemoteBranches().Contains(target,StringComparer.Ordinal))
      throw new InvalidOperationException("This branch is no longer available. Fetch origin and refresh the branch list.");
     var separator=target.IndexOf('/');
     var localName=separator>=0?target.Substring(separator+1):target;
     if(local.Contains(localName,StringComparer.Ordinal))repo.Execute("checkout",localName);
     else repo.Execute("checkout","--track",target);
    });
    if(repo==repository){bool loaded=await LoadAsync();EndOperation(loaded?"Switched to "+target:"Branch switched; refresh failed.",!loaded);}
    else EndOperation("Repository changed while switching branch.",true);
   }catch(Exception ex){
    if(repo==repository){selectingBranch=true;try{branchPicker.SelectedItem=activeBranch;}finally{selectingBranch=false;}}
    if(started)EndOperation("Could not switch branch: "+ex.Message,true);
    else {StartOperation("Could not read current branch.");EndOperation("Could not read current branch: "+ex.Message,true);}
   }finally{branchPicker.IsEnabled=true;switchingBranch=false;}
  }
  async void Browse() { using(var dialog=new System.Windows.Forms.FolderBrowserDialog()) if(dialog.ShowDialog()==System.Windows.Forms.DialogResult.OK) { repositoryPath.Text=dialog.SelectedPath;await OpenAsync(); } }
  async Task ShowRepositoryDialogAsync(int selectedTab) {
   var git=File.Exists(settings.GitPath)?settings.GitPath:null;
   var dialog=new RepositoryActionDialog(git,palette,selectedTab,CurrentGiteaSession()) {Owner=this};
   if(dialog.ShowDialog()==true&&!string.IsNullOrEmpty(dialog.SelectedPath)) {
    repositoryPath.Text=dialog.SelectedPath;await OpenAsync();
   }
  }
  void RememberRepository(string path) {
   try {
    var store=new SettingsStore(settingsRoot);var saved=store.Load();
    path=CanonicalRepositoryPath(path);
    saved.Repositories=DistinctRepositoryPaths(saved.Repositories.Concat(new[]{path})).ToList();
    saved.LastRepository=path;store.Save(saved);
    updatingRepositoryList=true;
    try {SetRecentRepositories(saved.Repositories);
     repositoryPath.Text=path;
    } finally {updatingRepositoryList=false;}
   }catch(Exception ex){ShowNotice("Repository opened; could not save it to recent repositories: "+ex.Message,true);}
  }
  async Task OpenAsync() {
   var path=repositoryPath.Text.Trim();
   if(string.IsNullOrWhiteSpace(path)){ShowNotice("Choose a repository folder first, or click Browse.",true);return;}
   if(!Directory.Exists(path)){ShowNotice("Repository folder does not exist: "+path,true);return;}
   if(string.Equals(path,openingRepoPath,StringComparison.OrdinalIgnoreCase))return;
   openingRepoPath=path;
   var request=++generation;
   StartOperation("Opening repository...");
   repository=null;repositoryHasOrigin=false;UpdateNetworkActions();activeBranch=null;selectingBranch=true;branchPicker.ItemsSource=null;selectingBranch=false;
   files.ItemsSource=null;commits.ItemsSource=null;graphRows.Items.Clear();graphLoaded=false;selectedCommit=null;commitFiles.ItemsSource=null;diff.ShowDiff(null);
   noChangesPanel.Visibility=Visibility.Collapsed;remoteWebUrl=null;
   changedFilesTitle.Text="Changed files";workingDiffTitle.Text="Working tree diff";
   historyFilesTitle.Text="Files in commit";historyDiffTitle.Text="Commit diff";UpdateStageActions();
   try {
    var result=await Task.Run(()=>{string git=File.Exists(settings.GitPath)?settings.GitPath:null;var repo=new GitRepository(path,git);var top=repo.Execute("rev-parse","--show-toplevel").Trim();return new { Repo=new GitRepository(top,git),Path=top };});
    if(request!=generation){EndOperation("Repository selection changed.");return;}
    repository=result.Repo;UpdateNetworkActions();updatingRepositoryList=true;
    try{repositoryPath.Text=result.Path;}finally{updatingRepositoryList=false;}
    historyLimit=100;welcome.Visibility=Visibility.Collapsed;tabs.Visibility=Visibility.Visible;
    bool loaded=await LoadAsync();EndOperation(loaded?"Repository ready: "+System.IO.Path.GetFileName(result.Path):"Repository opened, but refresh failed.",!loaded);
    if(loaded)RememberRepository(result.Path);
   }catch(Exception ex){if(request!=generation){EndOperation("Repository selection changed.");return;}welcome.Visibility=Visibility.Visible;tabs.Visibility=Visibility.Collapsed;EndOperation("Could not open repository: "+ex.Message,true);}
   finally{if(string.Equals(path,openingRepoPath,StringComparison.OrdinalIgnoreCase))openingRepoPath=null;}
  }
  async Task RefreshAsync() {
   string selected=repositoryPath.Text.Trim();
   if(repository==null||!string.Equals(selected,repository.DirectoryPath,StringComparison.OrdinalIgnoreCase))await OpenAsync();
   else await LoadAsync();
  }
  async Task<bool> LoadAsync() {
   var repo=repository;var request=++generation;
   try {
    StartOperation("Loading changes and history...");
    var result=await Task.Run(()=>new { Changed=repo.Status(),Commits=repo.History(historyLimit),Branch=repo.CurrentBranch,Branches=repo.BranchesIncludingRemotes(),
     HasOrigin=repo.TryExecute(new[]{"remote","get-url","origin"},null,null).ExitCode==0 });
    if(request!=generation||repo!=repository){EndOperation("Repository selection changed.");return false;}
    repositoryHasOrigin=result.HasOrigin;UpdateNetworkActions();
    var priorChecks=files.Items.OfType<ListBoxItem>().ToDictionary(item=>((ChangedFile)item.Tag).Path,
     item=>((CheckBox)item.Content).IsChecked==true,StringComparer.Ordinal);
    var changeItems=result.Changed.Select(change=>{
     bool included;
     var box=new CheckBox {Content=change.ToString(),IsChecked=priorChecks.TryGetValue(change.Path,out included)?included:true,
      Margin=new Thickness(3,2,3,2),ToolTip=change.Path};
     palette.Apply(box);
     var item=new ListBoxItem {Tag=change,Content=box};
     box.Click+=(s,e)=>{files.SelectedItem=item;UpdateCommitActions();};
     return item;
    }).ToArray();
    files.ItemsSource=changeItems;commits.ItemsSource=result.Commits;
    await UpdateNoChangesAsync(repo,result.Changed.Count==0);
    if(request!=generation||repo!=repository){EndOperation("Repository selection changed.");return false;}
    changedFilesTitle.Text="Changed files ("+result.Changed.Count+")";
    workingDiffTitle.Text="Working tree diff";historyFilesTitle.Text="Files in commit";historyDiffTitle.Text="Commit diff";
    UpdateStageActions();
    selectingBranch=true;try{branchPicker.ItemsSource=result.Branches;branchPicker.SelectedItem=result.Branch;activeBranch=result.Branch;
     branchPicker.ToolTip=string.IsNullOrEmpty(result.Branch)?"Detached HEAD; choose a local or fetched remote branch":"Local and fetched remote branches; current: "+result.Branch;
    }finally{selectingBranch=false;}
    graphLoaded=false;graphRows.Items.Clear();selectedCommit=null;
    diff.ShowDiff(null);commitFiles.ItemsSource=null;
    if(changeItems.Length>0)files.SelectedIndex=0;
    await UpdateCurrentRepositoryIndicatorAsync(repo,result.Changed.Count,request);
    if(request!=generation||repo!=repository){EndOperation("Repository selection changed.");return false;}
    status.Text=result.Changed.Count+" changed files · "+result.Commits.Count+" recent commits";
    if(historyModes.SelectedItem==graphTab)await LoadGraphAsync();
    EndOperation(status.Text);
    return true;
   }catch(Exception ex){EndOperation("Refresh failed: "+ex.Message,true);return false;}
  }
  static BitmapImage ReadBrand(bool dark) {
   string name="DqtGit.Wpf.Brand.Wordmark"+(dark?"Dark":"Light")+".png";
   using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) {
    if(stream==null)return null;
    var bitmap=new BitmapImage();bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.StreamSource=stream;bitmap.EndInit();bitmap.Freeze();return bitmap;
   }
  }
  static BitmapImage ReadSymbol(bool dark) {
   string name="DqtGit.Wpf.Brand.Symbol"+(dark?"Dark":"Light")+".png";
   using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) {
    if(stream==null)return null;
    var bitmap=new BitmapImage();bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.StreamSource=stream;bitmap.EndInit();bitmap.Freeze();return bitmap;
   }
  }
  void ApplyTheme(bool animateSwitch=false) {
   palette=WpfTheme.FromMode(currentThemeMode);
   Brush[] lanes=palette.HighContrast?new[]{palette.Text,palette.Text,palette.Text,palette.Text,palette.Text,palette.Text}:
    palette.Dark?new Brush[]{Brushes.LightSkyBlue,Brushes.HotPink,Brushes.LightGreen,Brushes.Orange,Brushes.Violet,Brushes.Turquoise}:
    new Brush[]{Brushes.DodgerBlue,Brushes.MediumVioletRed,Brushes.ForestGreen,Brushes.DarkOrange,Brushes.DarkViolet,Brushes.Teal};
   for(int i=0;i<graphColors.Length;i++)graphColors[i]=lanes[i];
   Background=palette.Background;Foreground=palette.Text;
   headerCard.Background=palette.Header;headerCard.BorderBrush=palette.Border;headerCard.BorderThickness=new Thickness(0,0,0,1);
   toolbarCard.Background=palette.Surface;toolbarCard.BorderBrush=palette.Border;toolbarCard.BorderThickness=new Thickness(1);
   foreach(var heading in paneHeaders){heading.Background=palette.Header;heading.BorderBrush=palette.Border;heading.BorderThickness=new Thickness(0,0,0,1);}
   foreach(var title in paneTitles)title.Foreground=palette.Text;
   tagline.Foreground=palette.Text;
   appMenu.Background=palette.Background;appMenu.Foreground=palette.Text;
   foreach(MenuItem top in appMenu.Items){top.Background=palette.Background;top.Foreground=palette.Text;
    foreach(var child in top.Items.OfType<MenuItem>()){child.Background=palette.Surface;child.Foreground=palette.Text;}}
   brand.Source=ReadBrand(palette.Dark);
   brandSymbol.Source=ReadSymbol(palette.Dark);giteaWord.Foreground=palette.Text;
   noChangesPanel.Background=palette.Surface;noChangesTitle.Foreground=palette.Text;noChangesHint.Foreground=palette.Muted;
   imageHint.Foreground=palette.Text;
   foreach(var button in actions)palette.Apply(button,button==commitButton||button.Content.ToString()=="Open"||button.Content.ToString()=="Browse for repository");
   foreach(var box in new[]{repositoryPath,branchPicker})palette.Apply(box);
   themeMode.SetAppearance(palette,animateSwitch);
   ApplyAccountAndNetworkTheme();
   var addMenu=addRepositoryButton.ContextMenu;
   addMenu.Background=palette.Surface;addMenu.Foreground=palette.Text;addMenu.BorderBrush=palette.Border;
   var menuStyle=new Style(typeof(MenuItem));
   menuStyle.Setters.Add(new Setter(Control.BackgroundProperty,palette.Surface));
   menuStyle.Setters.Add(new Setter(Control.ForegroundProperty,palette.Text));
   menuStyle.Setters.Add(new Setter(Control.BorderBrushProperty,palette.Dark?new SolidColorBrush(Color.FromRgb(137,167,190)):palette.Border));
   menuStyle.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty,VerticalAlignment.Center));
   menuStyle.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty,HorizontalAlignment.Left));
   menuStyle.Setters.Add(new Setter(FrameworkElement.MinHeightProperty,30.0));
   // These are text-only actions; the native MenuItem template reserves an icon gutter.
   var menuTemplate=new ControlTemplate(typeof(MenuItem));
   var menuBorder=new FrameworkElementFactory(typeof(Border));
   menuBorder.SetValue(Border.PaddingProperty,new Thickness(12,6,12,6));
   menuBorder.SetBinding(Border.BorderBrushProperty,new Binding("BorderBrush") {RelativeSource=RelativeSource.TemplatedParent});
   menuBorder.SetValue(Border.BorderThicknessProperty,new Thickness(1));
   menuBorder.SetValue(Border.BackgroundProperty,new System.Windows.Data.Binding("Background") {RelativeSource=System.Windows.Data.RelativeSource.TemplatedParent});
   var menuContent=new FrameworkElementFactory(typeof(ContentPresenter));
   menuContent.SetValue(ContentPresenter.ContentSourceProperty,"Header");
   menuContent.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
   menuContent.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Left);
   menuBorder.AppendChild(menuContent);menuTemplate.VisualTree=menuBorder;
   menuStyle.Setters.Add(new Setter(Control.TemplateProperty,menuTemplate));
   var highlighted=new Trigger {Property=MenuItem.IsHighlightedProperty,Value=true};
   highlighted.Setters.Add(new Setter(Control.BackgroundProperty,palette.Selected));
   highlighted.Setters.Add(new Setter(Control.ForegroundProperty,palette.Text));menuStyle.Triggers.Add(highlighted);
   var leafHover=new Trigger {Property=MenuItem.IsMouseOverProperty,Value=true};
   leafHover.Setters.Add(new Setter(Control.BackgroundProperty,palette.Selected));
   leafHover.Setters.Add(new Setter(Control.BorderBrushProperty,palette.Accent));
   menuStyle.Triggers.Add(leafHover);
   foreach(MenuItem item in addMenu.Items)item.Style=menuStyle;
   var gitMenu=gitActionsButton.ContextMenu;
   gitMenu.Background=palette.Surface;gitMenu.Foreground=palette.Text;gitMenu.BorderBrush=palette.Border;
   foreach(MenuItem item in gitMenu.Items)item.Style=menuStyle;
   ApplyMainMenuTheme(menuStyle);
   repoLabel.Foreground=palette.Text;branchLabel.Foreground=palette.Text;commitEditorTitle.Foreground=palette.Text;
   foreach(var list in new[]{files,commits,commitFiles,graphRows})palette.Apply(list);
   palette.Apply(commitSummary);palette.Apply(commitDescription);
   commitEditor.Background=palette.Surface;commitEditor.BorderBrush=palette.Border;commitEditor.BorderThickness=new Thickness(1);
   foreach(var item in files.Items.OfType<ListBoxItem>())palette.Apply((CheckBox)item.Content);
   remoteBranches.Foreground=palette.Text;remoteBranches.Background=palette.Surface;
   allGraphLanes.Foreground=palette.Text;allGraphLanes.Background=palette.Surface;
   palette.Apply(remoteBranches);palette.Apply(allGraphLanes);
   foreach(var splitter in splitters)splitter.Background=palette.Border;
   tabs.Background=palette.Background;historyModes.Background=palette.Surface;
   ColorOperation();
   var tabStyle=palette.TabStyle();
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
   RepaintGraph();
  }
  void ApplyMainMenuTheme(Style leafStyle){
   var outline=palette.Dark?new SolidColorBrush(Color.FromRgb(137,167,190)):palette.Border;
   appMenu.Background=palette.Background;appMenu.Foreground=palette.Text;
   appMenu.BorderBrush=outline;appMenu.BorderThickness=new Thickness(0,0,0,1);
   var topStyle=new Style(typeof(MenuItem));
   topStyle.Setters.Add(new Setter(Control.BackgroundProperty,palette.Surface));
   topStyle.Setters.Add(new Setter(Control.ForegroundProperty,palette.Text));
   topStyle.Setters.Add(new Setter(Control.BorderBrushProperty,outline));
   topStyle.Setters.Add(new Setter(Control.BorderThicknessProperty,new Thickness(1)));
   topStyle.Setters.Add(new Setter(FrameworkElement.MinHeightProperty,23.0));
   var template=new ControlTemplate(typeof(MenuItem));
   var root=new FrameworkElementFactory(typeof(Grid));
   var header=new FrameworkElementFactory(typeof(Border));header.Name="TopChrome";
   header.SetBinding(Border.BackgroundProperty,new Binding("Background") {RelativeSource=RelativeSource.TemplatedParent});
   header.SetBinding(Border.BorderBrushProperty,new Binding("BorderBrush") {RelativeSource=RelativeSource.TemplatedParent});
   header.SetBinding(Border.BorderThicknessProperty,new Binding("BorderThickness") {RelativeSource=RelativeSource.TemplatedParent});
   header.SetValue(Border.PaddingProperty,new Thickness(9,2,9,2));
   var content=new FrameworkElementFactory(typeof(ContentPresenter));
   content.SetValue(ContentPresenter.ContentSourceProperty,"Header");
   content.SetValue(ContentPresenter.RecognizesAccessKeyProperty,true);
   header.AppendChild(content);root.AppendChild(header);
   var popup=new FrameworkElementFactory(typeof(System.Windows.Controls.Primitives.Popup));popup.Name="PART_Popup";
   popup.SetValue(System.Windows.Controls.Primitives.Popup.PlacementProperty,System.Windows.Controls.Primitives.PlacementMode.Bottom);
   popup.SetValue(System.Windows.Controls.Primitives.Popup.AllowsTransparencyProperty,true);
   popup.SetBinding(System.Windows.Controls.Primitives.Popup.PlacementTargetProperty,new Binding {RelativeSource=RelativeSource.TemplatedParent});
   popup.SetBinding(System.Windows.Controls.Primitives.Popup.IsOpenProperty,new Binding("IsSubmenuOpen") {RelativeSource=RelativeSource.TemplatedParent});
   var popupBorder=new FrameworkElementFactory(typeof(Border));
   popupBorder.SetValue(Border.BackgroundProperty,palette.Surface);
   popupBorder.SetValue(Border.BorderBrushProperty,outline);
   popupBorder.SetValue(Border.BorderThicknessProperty,new Thickness(1));
   popupBorder.SetValue(Border.PaddingProperty,new Thickness(2));
   var presenter=new FrameworkElementFactory(typeof(ItemsPresenter));popupBorder.AppendChild(presenter);
   popup.AppendChild(popupBorder);root.AppendChild(popup);
   template.VisualTree=root;
   var hover=new Trigger {Property=MenuItem.IsHighlightedProperty,Value=true};
   hover.Setters.Add(new Setter(Control.BackgroundProperty,palette.Selected));
   hover.Setters.Add(new Setter(Control.BorderBrushProperty,palette.Accent));topStyle.Triggers.Add(hover);
   var pointerHover=new Trigger {Property=MenuItem.IsMouseOverProperty,Value=true};
   pointerHover.Setters.Add(new Setter(Control.BackgroundProperty,palette.Selected));
   pointerHover.Setters.Add(new Setter(Control.BorderBrushProperty,palette.Accent));topStyle.Triggers.Add(pointerHover);
   var open=new Trigger {Property=MenuItem.IsSubmenuOpenProperty,Value=true};
   open.Setters.Add(new Setter(Border.BackgroundProperty,palette.Selected,"TopChrome"));
   open.Setters.Add(new Setter(Border.BorderBrushProperty,palette.Accent,"TopChrome"));template.Triggers.Add(open);
   topStyle.Setters.Add(new Setter(Control.TemplateProperty,template));
   foreach(MenuItem top in appMenu.Items){
    top.Style=topStyle;
    foreach(var item in top.Items.OfType<MenuItem>()){
     item.Style=leafStyle;item.MinWidth=200;
    }
    foreach(var separator in top.Items.OfType<Separator>()){
     separator.Background=outline;separator.Margin=new Thickness(4,3,4,3);
    }
   }
  }
  void RepaintGraph() {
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
   var file=SelectedChangedFile;var repo=repository;if(file==null||repo==null)return;
   var selectedItem=files.SelectedItem;
   if(diffMode=="Image")ShowImagePreview(file.Path);
   workingDiffTitle.Text="Working tree diff · "+file.Path;
   StartOperation("Loading diff: "+file.Path+"...");
   var request=generation;try {
    var text=await Task.Run(()=>repo.Diff(file.Path,false));
    if(request==generation&&selectedItem==files.SelectedItem&&repo==repository)diff.ShowDiff(string.IsNullOrEmpty(text)?"No text diff available.":text);
    EndOperation("Diff ready: "+file.Path);
   }catch(Exception ex){EndOperation("Diff failed: "+ex.Message,true);}
  }
  void SetDiffMode(string mode){
   diffMode=mode;diff.SetSplit(mode=="Split");
   diff.Visibility=mode=="Image"?Visibility.Collapsed:Visibility.Visible;
   imageComparison.Visibility=mode=="Image"?Visibility.Visible:Visibility.Collapsed;
   imageHint.Visibility=Visibility.Collapsed;
   if(mode=="Image")ShowImagePreview(SelectedChangedFile==null?null:SelectedChangedFile.Path);
   foreach(var button in diffModes)button.FontWeight=(string)button.Content==mode?FontWeights.Bold:FontWeights.Normal;
  }
  async void ShowImagePreview(string file){
   imagePreview.Source=null;originalPreview.Source=null;imageHint.Visibility=Visibility.Visible;
   imageHint.Text="Select an image file to preview it.";
   if(repository==null||string.IsNullOrWhiteSpace(file))return;
   var ext=Path.GetExtension(file).ToLowerInvariant();
   if(!new[]{".png",".jpg",".jpeg",".gif",".bmp",".tif",".tiff"}.Contains(ext)){
    imageHint.Text="This file is not an image. Use Unified or Split to inspect its changes.";return;
   }
   try{
    var root=Path.GetFullPath(repository.DirectoryPath).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
    var full=Path.GetFullPath(Path.Combine(root,file));
    if(!full.StartsWith(root,StringComparison.OrdinalIgnoreCase)||!File.Exists(full)){
     imageHint.Text="The image is not available in the working tree.";return;
    }
    var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;
    image.UriSource=new Uri(full,UriKind.Absolute);image.EndInit();image.Freeze();
    imagePreview.Source=image;imageHint.Text="Loading original image...";
    var repo=repository;var request=generation;
    var original=await Task.Run(()=>ReadOriginalImage(repo,file));
    if(repo!=repository||request!=generation||diffMode!="Image"||SelectedChangedFile==null||SelectedChangedFile.Path!=file)return;
    originalPreview.Source=original;
    imageHint.Visibility=Visibility.Collapsed;
   }catch(Exception ex){imageHint.Text="Cannot preview image: "+ex.Message;}
  }
  static BitmapImage ReadOriginalImage(GitRepository repo,string file){
   // Git's stdout preserves image bytes; the text diff runner cannot decode binary blobs.
   using(var process=new Process()){
    process.StartInfo=new ProcessStartInfo(repo.Runner.ExecutablePath){WorkingDirectory=repo.DirectoryPath,
     Arguments="show --no-ext-diff \"HEAD:"+file.Replace("\\","/").Replace("\"","\\\"")+"\"",
     UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
    process.Start();
    using(var bytes=new MemoryStream()){
     var buffer=new byte[8192];int count;
     while((count=process.StandardOutput.BaseStream.Read(buffer,0,buffer.Length))>0){
      if(bytes.Length+count>16*1024*1024){process.Kill();return null;}
      bytes.Write(buffer,0,count);
     }
     if(!process.WaitForExit(10000)){process.Kill();return null;}
     if(process.ExitCode!=0||bytes.Length==0)return null;
     bytes.Position=0;var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;
     image.StreamSource=bytes;image.EndInit();image.Freeze();return image;
    }
   }
  }
  async Task LoadGraphAsync() {
   var repo=repository;if(repo==null||graphLoaded)return;
   graphLoaded=true;StartOperation("Loading Git graph...");
   int request=generation;int limit=historyLimit;bool remote=remoteBranches.IsChecked==true;
   status.Text="Loading Git graph…";
   try {
    var rows=await Task.Run(()=>GraphHistory.Load(repo,limit,remote));
    if(request!=generation||repo!=repository||remote!=(remoteBranches.IsChecked==true)){EndOperation("Graph selection changed.");return;}
    graphRows.Items.Clear();
    foreach(var row in rows)graphRows.Items.Add(MakeGraphItem(row));
    status.Text="Git graph: "+rows.Count(x=>x.Commit!=null)+" commits"+(remote?" (including remote branches)":"");
    EndOperation(status.Text);
   }catch(Exception ex){if(request!=generation||repo!=repository){EndOperation("Graph selection changed.");return;}graphLoaded=false;EndOperation("Could not load Git graph: "+ex.Message,true);}
  }
  ListBoxItem MakeGraphItem(GraphHistoryRow row) {
   var line=new StackPanel { Orientation=Orientation.Horizontal };
   line.Children.Add(GraphCanvas.Create(row,graphColors,allGraphLanes.IsChecked==true));
   var description=new StackPanel {Margin=new Thickness(6,3,0,3),VerticalAlignment=VerticalAlignment.Center};
   description.Children.Add(new TextBlock {Text=row.Caption,ToolTip=row.Caption,FontSize=12,Foreground=palette.Text,
    TextTrimming=TextTrimming.CharacterEllipsis,MaxWidth=520});
   description.Children.Add(new TextBlock {Text=row.Commit.Author,FontSize=11,Foreground=palette.Muted});
   line.Children.Add(description);
   return new ListBoxItem {Content=line,Tag=row,Padding=new Thickness(0),Style=graphRows.ItemContainerStyle};
  }
  async Task ShowCommitAsync(CommitInfo commit,DiffView historyDiff) {
   var repo=repository;
   if(commit==null||repo==null){commitFiles.ItemsSource=null;historyDiff.ShowDiff(null);return;}
   selectedCommit=commit;
   StartOperation("Loading commit details...");
   var request=generation;try {
    var detail=await Task.Run(()=>repo.LoadHistoryDetail(commit.Sha));
    if(request!=generation||commit!=selectedCommit||repo!=repository){EndOperation("Commit selection changed.");return;}
    commitFiles.ItemsSource=detail.Files;historyFilesTitle.Text="Files in commit ("+detail.Files.Length+")";
    historyDiffTitle.Text="Commit diff · "+commit.Sha.Substring(0,7);historyDiff.ShowDiff(detail.Text);
    EndOperation("Commit ready: "+commit.Sha.Substring(0,7));
   }catch(Exception ex){EndOperation("History failed: "+ex.Message,true);}
  }
  async Task ShowCommitFileAsync(DiffView historyDiff) {
   var commit=selectedCommit;var file=commitFiles.SelectedItem as string;var repo=repository;
   if(commit==null||file==null||repo==null)return;
   historyDiffTitle.Text="Commit diff · "+file;
   StartOperation("Loading history diff: "+file+"...");
   var request=generation;try {
    var patch=await Task.Run(()=>repo.Execute("show","--no-color","--format=","--no-ext-diff","--no-textconv",commit.Sha,"--",file));
    if(request==generation&&repo==repository&&string.Equals(file,commitFiles.SelectedItem as string,StringComparison.Ordinal)&&commit==selectedCommit)historyDiff.ShowDiff(patch);
    EndOperation("History diff ready: "+file);
   }catch(Exception ex){EndOperation("History diff failed: "+ex.Message,true);}
  }
 }
}
