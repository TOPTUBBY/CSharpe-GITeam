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
     // Read central-directory attributes directly; ZipArchiveEntry.ExternalAttributes
     // is not exposed by the .NET Framework 4.5 reference assemblies.
     int[] attributes=ReadExternalAttributes(archive);
     if(attributes.Length!=zip.Entries.Count)throw new InvalidDataException("Git archive directory is inconsistent.");
     long total=0;int count=0,index=0;
     foreach(var entry in zip.Entries){
      int unixMode=(attributes[index++]>>16)&0xF000;
      string name=entry.FullName.Replace('\\','/');
      if(!name.StartsWith("tools/git/",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Git update must contain only tools/git files.");
      string relative=name.Substring("tools/git/".Length);
      if(relative.Length==0)continue;
      if(relative.Split('/').Any(x=>x==""||x=="."||x=="..")||name.IndexOf(':')>=0||unixMode==0xA000)throw new InvalidDataException("Unsafe Git archive entry.");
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
  static int[] ReadExternalAttributes(string archive){
   using(var stream=File.OpenRead(archive))using(var reader=new BinaryReader(stream)){
    // The end-of-central-directory record is in the last 65,557 bytes.
    long start=Math.Max(0,stream.Length-65557L),end=stream.Length-22;
    for(long offset=end;offset>=start;offset--){
     stream.Position=offset;if(reader.ReadUInt32()!=0x06054b50)continue;
     byte[] endRecord=reader.ReadBytes(18);if(endRecord.Length!=18)break;
     int entries=BitConverter.ToUInt16(endRecord,6);
     uint directory=BitConverter.ToUInt32(endRecord,12);
     if(entries==65535||directory==uint.MaxValue||BitConverter.ToUInt16(endRecord,0)!=0||BitConverter.ToUInt16(endRecord,2)!=0)throw new InvalidDataException("Unsupported Git ZIP directory.");
     long position=directory;var result=new int[entries];
     for(int i=0;i<entries;i++){
      if(position<0||position>stream.Length-46)throw new InvalidDataException("Invalid Git ZIP directory.");
      stream.Position=position;byte[] record=reader.ReadBytes(46);
      if(record.Length!=46||BitConverter.ToUInt32(record,0)!=0x02014b50)throw new InvalidDataException("Invalid Git ZIP entry.");
      result[i]=BitConverter.ToInt32(record,38);
      position+=46+BitConverter.ToUInt16(record,28)+BitConverter.ToUInt16(record,30)+BitConverter.ToUInt16(record,32);
     }
     return result;
    }
    throw new InvalidDataException("Git ZIP central directory is missing.");
   }
  }
  static void RejectLinks(string path){
   for(string p=Path.GetFullPath(path);p!=null;p=Path.GetDirectoryName(p))
    if((File.Exists(p)||Directory.Exists(p))&&(File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException("Git installation cannot follow a symbolic link or junction.");
  }
 }
}
