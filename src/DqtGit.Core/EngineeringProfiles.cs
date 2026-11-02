using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
namespace DqtGit.Core {
 public static class EngineeringProfiles {
  public static readonly string[] Names={"CANoe / vTESTstudio","C# / .NET","Python"};
  public static string Preview(string profile){
   switch(profile){
    case "CANoe / vTESTstudio":return "# Review these generated-output rules before applying.\noutput/\nlogs/\n*.log\n";
    case "C# / .NET":return "bin/\nobj/\n.vs/\n*.user\n*.suo\noutput/\n.env\n";
    case "Python":return "__pycache__/\n*.pyc\n.venv/\nvenv/\n.env\noutput/\n";
    default:throw new ArgumentException("Select an engineering profile.");
   }
  }
  public static void Apply(string directory,string profile){
   string contents=Preview(profile);string ignore=Path.Combine(directory,".gitignore");
   if(File.Exists(ignore))throw new InvalidOperationException("An ignore file exists. Copy only the rules you want from the preview; the existing file was preserved.");
   string meta=Path.Combine(directory,".dqt","project.json");
   if(File.Exists(meta))throw new InvalidOperationException("DQT project metadata already exists.");
   Directory.CreateDirectory(directory);SettingsStore.WriteAtomic(meta,new JavaScriptSerializer().Serialize(new{profile=profile,project=Path.GetFileName(directory),version="0.1.0",canoeVersion="",vteststudioVersion="",setupNote="",createdUtc=DateTime.UtcNow.ToString("o")}));
   File.WriteAllText(ignore,contents,new UTF8Encoding(false));
  }
 }
}
