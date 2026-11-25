using System;
using System.IO;
using System.Windows;

namespace DqtGit.Wpf {
 internal static class Program {
  [STAThread] public static int Main(string[] args) {
   try {
    string repository=null;
    for(int i=0;i<args.Length;i++) if(args[i]=="--repository"&&i+1<args.Length)repository=Path.GetFullPath(args[++i]);
    if(Array.IndexOf(args,"--health-check")>=0) {
     if(!File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"DqtGit.ProcessHost.exe")))return 2;
     return new MainWindow(null).Content==null?3:0;
    }
    var app=new Application { ShutdownMode=ShutdownMode.OnMainWindowClose };
    app.Run(new MainWindow(repository));
    return 0;
   } catch(Exception ex) { MessageBox.Show(ex.Message,"GITeam WPF could not start",MessageBoxButton.OK,MessageBoxImage.Error);return 1; }
  }
 }
}
