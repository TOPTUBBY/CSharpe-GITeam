using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using DqtGit.Core;

namespace DqtGit.Wpf {
 internal static class Program {
  [STAThread] public static int Main(string[] args) {
   try {
    string repository=null;
    string dataRoot=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DQT","GitManager");
    for(int i=0;i<args.Length;i++) {
     if(args[i]=="--repository"&&i+1<args.Length)repository=Path.GetFullPath(args[++i]);
     else if(args[i]=="--data-dir"&&i+1<args.Length)dataRoot=Path.GetFullPath(args[++i]);
    }
    if(Array.IndexOf(args,"--network-self-test")>=0)return NetworkSelfTest();
    if(Array.IndexOf(args,"--health-check")>=0) {
     if(!File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"DqtGit.ProcessHost.exe")))return 2;
     if(!File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"DqtGit.AskPass.exe")))return 24;
     var resources=typeof(Program).Assembly.GetManifestResourceNames();
     if(Array.IndexOf(resources,"DqtGit.Wpf.Brand.WordmarkLight.png")<0||Array.IndexOf(resources,"DqtGit.Wpf.Brand.WordmarkDark.png")<0||
      Array.IndexOf(resources,"DqtGit.Wpf.Brand.Gitea.png")<0||GiteaBrand.Full.PixelWidth<100)return 4;
     string accountTest=Path.Combine(Path.GetTempPath(),"giteam-account-check-"+Guid.NewGuid().ToString("N"));
     try{
      var store=new WpfAccountStore(accountTest);
      store.Save(new SessionCredential {ServerUrl="https://gitea.example/",Username="tester",Secret="temporary-password"},DateTime.UtcNow.AddMinutes(1));
      DateTime expiry;
      var loaded=store.Load(out expiry);
      if(loaded==null||loaded.Secret!="temporary-password"||expiry<=DateTime.UtcNow)return 25;
      store.Save(loaded,DateTime.UtcNow.AddSeconds(-1));
      if(store.Load(out expiry)!=null)return 26;
     }finally{if(Directory.Exists(accountTest))Directory.Delete(accountTest);}
     var sha1=new string('a',40);var sha2=new string('b',40);var sha3=new string('c',40);
     var sample=sha1+"\u001f"+sha2+" "+sha3+"\u001fMerge\u001fTester\u001f2026-11-25\u001fHEAD\n"+
      sha2+"\u001f"+sha3+"\u001fParent\u001fTester\u001f2026-11-25\u001f\n";
     var rows=GraphHistory.Parse(sample);
     if(rows.Count!=2||rows[0].Parents.Length!=2||rows[0].After.Length!=2||rows[1].Column!=0||
      rows[1].NodeColor!=rows[0].AfterColors[0])return 7;
     var canvas=GraphCanvas.Create(rows[0],new System.Windows.Media.Brush[]{System.Windows.Media.Brushes.Blue,System.Windows.Media.Brushes.Green},false);
     if(canvas.Children.Cast<UIElement>().Count(x=>x is System.Windows.Shapes.Line)<2||canvas.Children.Cast<UIElement>().Count(x=>x is System.Windows.Shapes.Ellipse)!=2)return 5;
     var dark=WpfTheme.FromMode("Dark");
     if(!dark.Dark||dark.InputBackground==dark.InputText)return 6;
     var hoverButton=new System.Windows.Controls.Button();dark.Apply(hoverButton,false);
     var hoverState=hoverButton.Template.Triggers.OfType<System.Windows.Trigger>().FirstOrDefault(x=>x.Property==System.Windows.Controls.Button.IsMouseOverProperty);
     if(hoverState==null||!hoverState.Setters.OfType<System.Windows.Setter>().Any(x=>x.TargetName=="Chrome"&&
      x.Property==System.Windows.Controls.Border.BackgroundProperty))return 29;
     var splitPreview=new DiffView();splitPreview.SetTheme(dark);
     splitPreview.ShowDiff("@@ -1 +1 @@\n-old\n+new\n context\n");splitPreview.SetSplit(true);
     var splitTable=splitPreview.Document.Blocks.OfType<System.Windows.Documents.Table>().FirstOrDefault();
     if(splitTable==null||splitTable.RowGroups[0].Rows.Count!=3||
      splitTable.RowGroups[0].Rows[1].Cells.Count!=2)return 30;
     var account=new AccountDialog(dark,"https://gitea.example/");
     var pushCredentials=new GitHubPushDialog(dark);
     var preferences=new PreferencesDialog(new DqtGit.Core.AppSettings(),"Dark",dark);
     if(account.Content==null||pushCredentials.Content==null||preferences.Content==null||
      !Equals(account.Background,dark.Background)||!Equals(preferences.Background,dark.Background))return 25;
     if(GiteaBrand.Symbol.PixelHeight!=GiteaBrand.Full.PixelHeight)return 28;
     account.Show();account.UpdateLayout();account.Close();
     var themeSwitch=new ThemeSwitch();themeSwitch.SetAppearance(dark);
     if(!themeSwitch.IsDark||!System.Windows.Automation.AutomationProperties.GetName(themeSwitch).Contains("dark mode"))return 17;
     themeSwitch.SetAppearance(WpfTheme.FromMode("Light"));
     if(themeSwitch.IsDark||!System.Windows.Automation.AutomationProperties.GetName(themeSwitch).Contains("light mode"))return 18;
     if(RepositoryActionDialog.CloneFolderName("https://github.com/example/sample.git",null)!="sample"||
      RepositoryActionDialog.CloneFolderName("https://example.com/other.git","my-repo")!="my-repo")return 19;
     if(RepositoryActionDialog.NormalizeCloneUrl("https://github.com/example/sample/tree/main")!=
      "https://github.com/example/sample.git")return 21;
     try {RepositoryActionDialog.NormalizeCloneUrl("https://github.com/example/sample/issues");return 22;}
     catch(ArgumentException) {}
     var cloneDialog=new RepositoryActionDialog(null,dark,0);
     var clonePanel=((System.Windows.Controls.DockPanel)cloneDialog.Content).Children.OfType<System.Windows.Controls.Border>().FirstOrDefault();
     if(clonePanel==null||!Equals(clonePanel.Background,dark.Surface)||clonePanel.Child is System.Windows.Controls.ScrollViewer)return 23;
     try {RepositoryActionDialog.CloneFolderName("https://example.com/CON.git",null);return 20;}
     catch(ArgumentException) {}
     if(!MainWindow.CanStage(new DqtGit.Core.ChangedFile {Path="new.txt",State="??"})||
      !MainWindow.CanStage(new DqtGit.Core.ChangedFile {Path="edit.txt",State=" M"})||
      MainWindow.CanStage(new DqtGit.Core.ChangedFile {Path="staged.txt",State="M "})||
      !MainWindow.CanUnstage(new DqtGit.Core.ChangedFile {Path="staged.txt",State="M "})||
      MainWindow.CanUnstage(new DqtGit.Core.ChangedFile {Path="new.txt",State="??"})||
      MainWindow.CanStage(new DqtGit.Core.ChangedFile {Path="conflict.txt",State="UU"}))return 16;
     var checkedBox=new System.Windows.Controls.CheckBox {Content="Show remote branches",IsChecked=true};
     dark.Apply(checkedBox);checkedBox.Measure(new Size(220,32));
     checkedBox.Arrange(new Rect(0,0,220,32));checkedBox.ApplyTemplate();checkedBox.UpdateLayout();
     var mark=checkedBox.Template.FindName("Mark",checkedBox) as System.Windows.Controls.TextBlock;
     if(mark==null||mark.Visibility!=Visibility.Visible)return 12;
     checkedBox.IsChecked=false;if(mark.Visibility!=Visibility.Collapsed)return 14;
     checkedBox.IsChecked=true;if(mark.Visibility!=Visibility.Visible)return 15;
     var dropdown=new System.Windows.Controls.ComboBox();dark.Apply(dropdown);
     var choice=new System.Windows.Controls.ComboBoxItem {Content="Repository",Style=dropdown.ItemContainerStyle,IsSelected=true};
     choice.Measure(new Size(220,32));choice.Arrange(new Rect(0,0,220,32));choice.ApplyTemplate();
     if(!Equals(choice.Foreground,dark.OnAccent)||!Equals(choice.Background,dark.Accent))return 13;
     var window=new MainWindow(null,Path.Combine(Path.GetTempPath(),"giteam-menu-check-"+Guid.NewGuid().ToString("N")));
     window.Show();window.UpdateLayout();
     var mainMenu=((System.Windows.Controls.DockPanel)window.Content).Children.OfType<System.Windows.Controls.Menu>().First();
     var firstMenu=(System.Windows.Controls.MenuItem)mainMenu.Items[0];
     firstMenu.ApplyTemplate();
     if(!firstMenu.Style.Triggers.OfType<System.Windows.Trigger>().Any(x=>x.Property==System.Windows.Controls.MenuItem.IsMouseOverProperty&&
      x.Setters.OfType<System.Windows.Setter>().Any(y=>y.Property==System.Windows.Controls.Control.BackgroundProperty)))
      {window.Close();return 33;}
     var submenu=firstMenu.Template.FindName("PART_Popup",firstMenu) as System.Windows.Controls.Primitives.Popup;
     if(submenu==null){window.Close();return 31;}
     firstMenu.IsSubmenuOpen=true;window.UpdateLayout();
     if(!submenu.IsOpen){window.Close();return 32;}
     firstMenu.IsSubmenuOpen=false;window.Close();
     var duplicates=MainWindow.DistinctRepositoryPaths(new[]{@"C:\GITeam\repo",@"C:/GITeam/repo",@"C:\GITeam\other"});
     if(duplicates.Length!=2)return 34;
     var branches=GitRepository.BranchChoices(new[]{"development"},new[]{"origin/HEAD","origin/development","origin/main","origin/feature/topic"});
     if(branches.Count!=4||branches.Contains("origin/HEAD")||!branches.Contains("origin/feature/topic"))return 35;
     return 0;
    }
    var app=new Application { ShutdownMode=ShutdownMode.OnMainWindowClose };
    app.Run(new MainWindow(repository,dataRoot));
    return 0;
   } catch(Exception ex) {
    if(Array.IndexOf(args,"--health-check")>=0){
     File.WriteAllText(Path.Combine(Path.GetTempPath(),"GITeam-wpf-health-check.log"),ex.ToString());return 1;
    }
    if(Array.IndexOf(args,"--network-self-test")>=0){
     File.WriteAllText(Path.Combine(Path.GetTempPath(),"GITeam-wpf-network-test.log"),ex.ToString());return 27;
    }
    MessageBox.Show(ex.Message,"GITeam WPF could not start",MessageBoxButton.OK,MessageBoxImage.Error);return 1;
   }
  }
  static int NetworkSelfTest(){
   string root=Path.Combine(Path.GetTempPath(),"GITeam-wpf-network-"+Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(root);
   try {
   var runner=new GitRunner(null){TimeoutMilliseconds=45000};
   string bare=Path.Combine(root,"origin.git"),seedPath=Path.Combine(root,"seed"),clonePath=Path.Combine(root,"clone");
   var result=runner.Run(root,new[]{"init","--bare",bare},null,CancellationToken.None);
   if(result.ExitCode!=0)throw new GitException(result);
   var seed=GitRepository.Create(seedPath,runner.ExecutablePath);
   seed.Execute("config","user.name","GITeam smoke test");seed.Execute("config","user.email","git-test@example.invalid");
   seed.Execute("remote","add","origin",bare);
   File.WriteAllText(Path.Combine(seedPath,"check.txt"),"first");seed.Execute("add","--","check.txt");seed.Execute("commit","-m","first");
   seed.NetworkWithProgress(new[]{"push","--progress","--set-upstream","origin","HEAD"},line=>{});
   var clone=GitRepository.Clone(bare,clonePath,runner,null,CancellationToken.None);
   File.WriteAllText(Path.Combine(seedPath,"check.txt"),"second");seed.Execute("add","--","check.txt");seed.Execute("commit","-m","second");
   seed.NetworkWithProgress(new[]{"push","--progress","origin","HEAD"},line=>{});
   clone.NetworkWithProgress(new[]{"fetch","--progress","--prune","origin"},line=>{});
   clone.NetworkWithProgress(new[]{"pull","--progress","--ff-only","origin"},line=>{});
   if(File.ReadAllText(Path.Combine(clonePath,"check.txt"))!="second")return 26;
   return 0;
   }finally{
    string temp=Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
    if(Path.GetFullPath(root).StartsWith(temp+"GITeam-wpf-network-",StringComparison.OrdinalIgnoreCase)&&Directory.Exists(root))
     try{Directory.Delete(root,true);}catch(IOException){}catch(UnauthorizedAccessException){}
   }
  }
 }
}
