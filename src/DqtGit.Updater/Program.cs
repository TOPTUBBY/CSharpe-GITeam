using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;
using DqtGit.Core;
namespace DqtGit.Updater {
 internal static class Program {
  [STAThread] static int Main(string[] args){
   try{
    if(args.Length!=6)throw new ArgumentException("Start updates from DQT Git Manager.");
    string archive=args[0],manifestPath=args[1],keyPath=args[2],install=Path.GetFullPath(args[3]),data=args[5];int parent=int.Parse(args[4]);
    var manifest=UpdateService.VerifyManifest(File.ReadAllText(manifestPath),File.ReadAllText(keyPath));UpdateService.VerifyPackage(archive,manifest);
    try{var process=Process.GetProcessById(parent);if(!process.WaitForExit(60000))throw new InvalidOperationException("DQT Git Manager is still running. Close it and retry.");}catch(ArgumentException){}
    string executable=Path.Combine(install,"DqtGit.App.exe");
    PackageInstaller.Install(archive,install,()=>{
     using(var check=Process.Start(new ProcessStartInfo(executable,"--health-check"){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=install})){
      if(!check.WaitForExit(15000)){check.Kill();return false;}return check.ExitCode==0;
     }
    });
    Process.Start(new ProcessStartInfo(executable,"--data-dir "+GitRunner.Quote(data)){UseShellExecute=false,WorkingDirectory=install});return 0;
   }catch(Exception ex){MessageBox.Show(ex.Message,"DQT update failed — previous version restored where replacement began",MessageBoxButtons.OK,MessageBoxIcon.Error);return 1;}
  }
 }
}
