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
     var resources=typeof(Program).Assembly.GetManifestResourceNames();
     if(Array.IndexOf(resources,"DqtGit.Wpf.Brand.WordmarkLight.png")<0||Array.IndexOf(resources,"DqtGit.Wpf.Brand.WordmarkDark.png")<0)return 4;
     var canvas=GraphCanvas.Create("|\\*",new System.Windows.Media.Brush[]{System.Windows.Media.Brushes.Blue,System.Windows.Media.Brushes.Green});
     if(canvas.Children.Cast<UIElement>().Count(x=>x is System.Windows.Shapes.Line)<2||canvas.Children.Cast<UIElement>().Count(x=>x is System.Windows.Shapes.Ellipse)!=1)return 5;
     var dark=WpfTheme.FromMode("Dark");
     if(!dark.Dark||dark.InputBackground==dark.InputText)return 6;
     return new MainWindow(null,dataRoot).Content==null?3:0;
    }
    var app=new Application { ShutdownMode=ShutdownMode.OnMainWindowClose };
    app.Run(new MainWindow(repository,dataRoot));
    return 0;
   } catch(Exception ex) { MessageBox.Show(ex.Message,"GITeam WPF could not start",MessageBoxButton.OK,MessageBoxImage.Error);return 1; }
  }
 }
}
