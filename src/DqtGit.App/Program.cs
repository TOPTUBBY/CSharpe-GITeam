using System;
using System.IO;
using System.Windows.Forms;
using DqtGit.Core;
namespace DqtGit.App {
 internal static class Program {
  [STAThread] static int Main(string[] args){
   try{
    Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
    if(Array.IndexOf(args,"--health-check")>=0){using(var check=new MainForm())return check.Controls.Count>0?0:1;}
    string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DQT","GitManager");string repo=null;
    for(int i=0;i<args.Length;i++){if(args[i]=="--data-dir"&&i+1<args.Length)root=Path.GetFullPath(args[++i]);else if(args[i]=="--repository"&&i+1<args.Length)repo=Path.GetFullPath(args[++i]);}
    using(var main=new MainForm{InitialRepository=repo}){main.InitializeSession(new SettingsStore(root));Application.Run(main);}return 0;
   }catch(Exception ex){MessageBox.Show(ex.Message,"DQT Git Manager could not start",MessageBoxButtons.OK,MessageBoxIcon.Error);return 1;}
  }
 }
}
