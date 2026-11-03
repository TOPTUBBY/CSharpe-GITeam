using System;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace DqtGit.Core {
 public static class PortableGitInstaller {
  public static string Executable(string dataRoot){return Path.Combine(dataRoot,"tools","git","cmd","git.exe");}
  public static string InstalledVersion(string dataRoot){
   string path=Path.Combine(dataRoot,"tools","git","dqt-git-version.txt");
   return File.Exists(path)?File.ReadAllText(path).Trim():null;
  }
  public static void Recover(string dataRoot){
   string root=Path.GetFullPath(Path.Combine(dataRoot,"tools")),destination=Path.Combine(root,"git");
   if(!Directory.Exists(root)||Directory.Exists(destination))return;
   RejectLinks(root);
   string backup=Directory.GetDirectories(root,".git-backup-*").OrderByDescending(x=>Directory.GetLastWriteTimeUtc(x)).FirstOrDefault();
   if(backup!=null){RejectLinks(backup);Directory.Move(backup,destination);}
  }
  public static void Install(string archive,string dataRoot,string version,Func<string,bool> health){
   UpdateService.CompareVersions(version,"0.0.0");
   string root=Path.GetFullPath(Path.Combine(dataRoot,"tools"));
   Directory.CreateDirectory(root);
   string destination=Path.Combine(root,"git"),stage=Path.Combine(root,".git-stage-"+Guid.NewGuid().ToString("N")),backup=Path.Combine(root,".git-backup-"+Guid.NewGuid().ToString("N"));
   RejectLinks(root);RejectLinks(destination);
   Recover(dataRoot);
   Directory.CreateDirectory(stage);
   bool movedOld=false,movedNew=false;
   try{
    using(var zip=ZipFile.OpenRead(archive)){
     long total=0;int count=0;
     foreach(var entry in zip.Entries){
      string name=entry.FullName.Replace('\\','/');
      if(!name.StartsWith("tools/git/",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Git update must contain only tools/git files.");
      string relative=name.Substring("tools/git/".Length);
      if(relative.Length==0)continue;
      if(relative.Split('/').Any(x=>x==""||x=="."||x=="..")||name.IndexOf(':')>=0||(entry.ExternalAttributes>>16&0xF000)==0xA000)throw new InvalidDataException("Unsafe Git archive entry.");
      string target=Path.GetFullPath(Path.Combine(stage,relative.Replace('/',Path.DirectorySeparatorChar)));
      if(!target.StartsWith(stage+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Git archive path escapes staging.");
      if(name.EndsWith("/")){Directory.CreateDirectory(target);continue;}
      if(++count>30000||(total+=entry.Length)>2147483648L)throw new InvalidDataException("Git archive is too large.");
      Directory.CreateDirectory(Path.GetDirectoryName(target));entry.ExtractToFile(target);
     }
    }
    if(!File.Exists(Path.Combine(stage,"cmd","git.exe")))throw new InvalidDataException("Git package is missing cmd/git.exe.");
    File.WriteAllText(Path.Combine(stage,"dqt-git-version.txt"),version);
    if(Directory.Exists(destination)){Directory.Move(destination,backup);movedOld=true;}
    Directory.Move(stage,destination);movedNew=true;
    if(health==null||!health(Path.Combine(destination,"cmd","git.exe")))throw new InvalidOperationException("Updated Git failed its health check.");
    if(movedOld)Directory.Delete(backup,true);
   }catch{
    if(movedNew&&Directory.Exists(destination))Directory.Delete(destination,true);
    if(movedOld&&Directory.Exists(backup))Directory.Move(backup,destination);
    throw;
   }finally{if(Directory.Exists(stage))Directory.Delete(stage,true);}
  }
  static void RejectLinks(string path){
   for(string p=Path.GetFullPath(path);p!=null;p=Path.GetDirectoryName(p))
    if((File.Exists(p)||Directory.Exists(p))&&(File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException("Git installation cannot follow a symbolic link or junction.");
  }
 }
}
