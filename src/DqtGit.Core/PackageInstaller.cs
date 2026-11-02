using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Linq;
namespace DqtGit.Core {
 public static class PackageInstaller {
  public static void Install(string archive,string directory,Func<bool> health){
   string install=Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar);
   if(install==Path.GetPathRoot(install).TrimEnd(Path.DirectorySeparatorChar))throw new InvalidOperationException("Cannot install into a drive root.");
   Directory.CreateDirectory(install);RejectLinks(install);
   string parent=Path.GetDirectoryName(install),stage=Path.Combine(parent,".dqt-stage-"+Guid.NewGuid().ToString("N")),backup=Path.Combine(parent,".dqt-backup-"+Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(stage);Directory.CreateDirectory(backup);
   var files=new List<string>();var touched=new List<string>();var existed=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   try{
    using(var zip=ZipFile.OpenRead(archive)){
     var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);long total=0;
     foreach(var entry in zip.Entries){
      string relative=entry.FullName.Replace('/',Path.DirectorySeparatorChar);
      // net45 ExtractToFile writes regular files; it does not create archive symlinks.
      if(Path.IsPathRooted(relative)||relative.IndexOf(':')>=0||relative.Split(Path.DirectorySeparatorChar).Any(x=>x==".."||x==".git"))throw new InvalidDataException("Unsafe archive path.");
      string target=Path.GetFullPath(Path.Combine(stage,relative));
      if(!target.StartsWith(stage+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Archive path escapes stage.");
      if(relative.EndsWith(Path.DirectorySeparatorChar.ToString())){Directory.CreateDirectory(target);continue;}
      if(!seen.Add(relative)||seen.Count>30000)throw new InvalidDataException("Duplicate or excessive archive entries.");
      string name=Path.GetFileName(relative);
      if(name.Equals("settings.json",StringComparison.OrdinalIgnoreCase)||name.Equals("session.dat",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Update cannot contain user settings or credentials.");
      total+=entry.Length;if(total>2147483648L)throw new InvalidDataException("Unpacked package is too large.");
      Directory.CreateDirectory(Path.GetDirectoryName(target));entry.ExtractToFile(target);files.Add(relative);
     }
    }
    if(!files.Contains("DqtGit.App.exe",StringComparer.OrdinalIgnoreCase))throw new InvalidDataException("Package does not contain DqtGit.App.exe.");
    foreach(string relative in files){
     string target=Path.Combine(install,relative),saved=Path.Combine(backup,relative);RejectLinks(target);
     if(File.Exists(target)){Directory.CreateDirectory(Path.GetDirectoryName(saved));File.Copy(target,saved);existed.Add(relative);}
     Directory.CreateDirectory(Path.GetDirectoryName(target));touched.Add(relative);File.Copy(Path.Combine(stage,relative),target,true);
    }
    if(health==null||!health())throw new InvalidOperationException("Updated application failed its health check.");
   }catch{
    foreach(string relative in touched.AsEnumerable().Reverse()){
     string target=Path.Combine(install,relative);
     if(existed.Contains(relative))File.Copy(Path.Combine(backup,relative),target,true);else if(File.Exists(target))File.Delete(target);
    }throw;
   }
   finally{
    // Only remove files created in this exact, validated staging directory.
    foreach(string file in Directory.GetFiles(stage,"*",SearchOption.AllDirectories))File.Delete(file);
    foreach(string child in Directory.GetDirectories(stage,"*",SearchOption.AllDirectories).OrderByDescending(x=>x.Length))Directory.Delete(child);
    Directory.Delete(stage);
   }
  }
  static void RejectLinks(string path){
   for(string p=Path.GetFullPath(path);p!=null;p=Path.GetDirectoryName(p)){
    if((File.Exists(p)||Directory.Exists(p))&&(File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException("Installation paths must not contain symbolic links or junctions.");
   }
  }
 }
}
