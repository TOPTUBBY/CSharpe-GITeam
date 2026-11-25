using System;
using System.IO;
using System.Linq;
using System.Windows;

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
    if(Array.IndexOf(args,"--health-check")>=0) {
     if(!File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"DqtGit.ProcessHost.exe")))return 2;
     if(!File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"DqtGit.AskPass.exe")))return 24;
     var resources=typeof(Program).Assembly.GetManifestResourceNames();
     if(Array.IndexOf(resources,"DqtGit.Wpf.Brand.WordmarkLight.png")<0||Array.IndexOf(resources,"DqtGit.Wpf.Brand.WordmarkDark.png")<0)return 4;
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
     return new MainWindow(null,dataRoot).Content==null?3:0;
    }
    var app=new Application { ShutdownMode=ShutdownMode.OnMainWindowClose };
    app.Run(new MainWindow(repository,dataRoot));
    return 0;
   } catch(Exception ex) { MessageBox.Show(ex.Message,"GITeam WPF could not start",MessageBoxButton.OK,MessageBoxImage.Error);return 1; }
  }
 }
}
