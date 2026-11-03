using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using DqtGit.Core;
namespace DqtGit.Tests {
 internal static class ReleaseTests {
  static string Root(){string p=Path.Combine(Environment.CurrentDirectory,"output","release-tests",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(p);return p;}
  static string Zip(string root,string entry,string text){string p=Path.Combine(root,Guid.NewGuid().ToString("N")+".zip");using(var zip=ZipFile.Open(p,ZipArchiveMode.Create)){using(var writer=new StreamWriter(zip.CreateEntry(entry).Open()))writer.Write(text);}return p;}
  public static void Run(){
   Program.Test("valid package installs files and validates before reporting success",()=>{string root=Root();string install=Path.Combine(root,"app");Directory.CreateDirectory(install);File.WriteAllText(Path.Combine(install,"DqtGit.App.exe"),"old");string zip=Zip(root,"DqtGit.App.exe","new");bool checkedHealth=false;PackageInstaller.Install(zip,install,()=>{checkedHealth=true;return File.ReadAllText(Path.Combine(install,"DqtGit.App.exe"))=="new";});Program.True(checkedHealth,"No health check performed");Program.Equal("new",File.ReadAllText(Path.Combine(install,"DqtGit.App.exe")));});
   Program.Test("version comparison handles prerelease numerically",()=>{Program.True(UpdateService.CompareVersions("1.0.0","1.0.0-dev.9")>0,"Stable must follow prerelease");Program.True(UpdateService.CompareVersions("1.0.0-dev.10","1.0.0-dev.2")>0,"Numeric prerelease ordering");Program.True(UpdateService.CompareVersions("1.0.10","1.0.2")>0,"Numeric patch ordering");});
   Program.Test("snooze and skipped release suppress startup notification",()=>{var s=new AppSettings{SnoozeUntilUtc="2026-11-03T00:00:00Z"};Program.True(!UpdateService.ShouldNotify(s,"1.1.0",new DateTime(2026,11,2,0,0,0,DateTimeKind.Utc)),"Snooze ignored");Program.True(UpdateService.ShouldNotify(s,"1.1.0",new DateTime(2026,11,4,0,0,0,DateTimeKind.Utc)),"Snooze did not expire");s.SkippedVersion="1.1.0";Program.True(!UpdateService.ShouldNotify(s,"1.1.0",new DateTime(2026,11,4,0,0,0,DateTimeKind.Utc)),"Skipped version shown");});
   Program.Test("signed update rejects tampered manifest and wrong hash",()=>{using(var rsa=new RSACryptoServiceProvider(2048)){rsa.PersistKeyInCsp=false;var json=new JavaScriptSerializer();string raw=json.Serialize(new UpdateManifest{Version="1.1.0",PackageUrl="https://update.example.invalid/app.zip",Size=1,Sha256=new string('0',64),Architecture="x64"});byte[] bytes=Encoding.UTF8.GetBytes(raw);string payload=Convert.ToBase64String(bytes);string signature=Convert.ToBase64String(rsa.SignData(bytes,CryptoConfig.MapNameToOID("SHA256")));string key=rsa.ToXmlString(false);var manifest=UpdateService.VerifyManifest(json.Serialize(new SignedManifest{Payload=payload,Signature=signature}),key);Program.Equal("1.1.0",manifest.Version);Program.Throws(()=>UpdateService.VerifyManifest(json.Serialize(new SignedManifest{Payload=Convert.ToBase64String(Encoding.UTF8.GetBytes(raw+" ")),Signature=signature}),key));string root=Root();string package=Path.Combine(root,"download.zip");File.WriteAllText(package,"bad");Program.Throws(()=>UpdateService.VerifyPackage(package,manifest));}});
   Program.Test("archive traversal cannot write outside installation",()=>{string root=Root();string install=Path.Combine(root,"app");Directory.CreateDirectory(install);string zip=Zip(root,"../escape.txt","bad");Program.Throws(()=>PackageInstaller.Install(zip,install,()=>true));Program.True(!File.Exists(Path.Combine(root,"escape.txt")),"Archive escaped destination");});
   Program.Test("portable Git replacement validates and rolls back independently",()=>{
    string root=Root();string old=PortableGitInstaller.Executable(root);Directory.CreateDirectory(Path.GetDirectoryName(old));File.WriteAllText(old,"old");
    string package=Zip(root,"tools/git/cmd/git.exe","new");
    Program.Throws(()=>PortableGitInstaller.Install(package,root,"2.52.0",exe=>false));Program.Equal("old",File.ReadAllText(old));
    PortableGitInstaller.Install(package,root,"2.52.0",exe=>File.ReadAllText(exe)=="new");
    Program.Equal("new",File.ReadAllText(old));Program.Equal("2.52.0",PortableGitInstaller.InstalledVersion(root));
    string malicious=Zip(root,"tools/git/../escape.txt","bad");
    Program.Throws(()=>PortableGitInstaller.Install(malicious,root,"2.53.0",exe=>true));
    Program.Equal("new",File.ReadAllText(old));Program.True(!File.Exists(Path.Combine(root,"tools","escape.txt")),"Git update escaped stage");
    string backup=Path.Combine(root,"tools",".git-backup-interrupted");Directory.Move(Path.GetDirectoryName(Path.GetDirectoryName(old)),backup);
    PortableGitInstaller.Recover(root);Program.Equal("new",File.ReadAllText(old));
   });
   Program.Test("failed health check restores old executable files",()=>{string root=Root();string install=Path.Combine(root,"app");Directory.CreateDirectory(install);File.WriteAllText(Path.Combine(install,"DqtGit.App.exe"),"old");string zip=Zip(root,"DqtGit.App.exe","new");Program.Throws(()=>PackageInstaller.Install(zip,install,()=>false));Program.Equal("old",File.ReadAllText(Path.Combine(install,"DqtGit.App.exe")));});
   Program.Test("engineering profile never overwrites existing ignore rules",()=>{string root=Root();File.WriteAllText(Path.Combine(root,".gitignore"),"my-existing-rule\n");Program.Throws(()=>EngineeringProfiles.Apply(root,"CANoe / vTESTstudio"));Program.Equal("my-existing-rule\n",File.ReadAllText(Path.Combine(root,".gitignore")));Program.True(EngineeringProfiles.Preview("CANoe / vTESTstudio").Contains("output/"),"No generated output profile");});
   Program.Test("portable Git archive rejects Unix symbolic links on both .NET targets",()=>{
    string root=Root(),zip=Zip(root,"tools/git/cmd/git.exe","link");byte[] data=File.ReadAllBytes(zip);int directory=-1;
    for(int i=0;i<data.Length-46;i++)if(data[i]==0x50&&data[i+1]==0x4b&&data[i+2]==0x01&&data[i+3]==0x02){directory=i;break;}
    Program.True(directory>=0,"Central directory not found in fixture");
    data[directory+38]=0;data[directory+39]=0;data[directory+40]=0;data[directory+41]=0xa0;File.WriteAllBytes(zip,data);
    Program.Throws(()=>PortableGitInstaller.Install(zip,root,"2.53.0",exe=>true));
    Program.True(!File.Exists(PortableGitInstaller.Executable(root)),"A symlink was installed as Git");
   });
  }
 }
}
