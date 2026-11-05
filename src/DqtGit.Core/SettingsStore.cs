using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
namespace DqtGit.Core {
 public sealed class AppSettings {
  public string Theme="System";public string GitPath="";public string GitUpdateFeed="";public string GitSkippedVersion="";public string GitSnoozeUntilUtc="";public string ServerUrl="";public string EditorPath="";public string UpdateFeed="";public string UpdatePublicKey="";public string SkippedVersion="";public string SnoozeUntilUtc="";public string LastRepository="";
  public List<string> Repositories=new List<string>();
  public List<string> TrustedRepositories=new List<string>();
  public List<RememberedGiteaUser> RememberedGiteaUsers=new List<RememberedGiteaUser>();
  public bool RememberGiteaUser(string server,string username){
   if(string.IsNullOrWhiteSpace(server)||string.IsNullOrWhiteSpace(username))return false;
   string url=GiteaClient.ValidateServer(server).AbsoluteUri;
   if(RememberedGiteaUsers==null)RememberedGiteaUsers=new List<RememberedGiteaUser>();
   if(RememberedGiteaUsers.Exists(x=>x!=null&&string.Equals(x.ServerUrl,url,StringComparison.OrdinalIgnoreCase)&&string.Equals(x.Username,username.Trim(),StringComparison.OrdinalIgnoreCase)))return false;
   RememberedGiteaUsers.Add(new RememberedGiteaUser{ServerUrl=url,Username=username.Trim()});return true;
  }
  public void RemoveSavedRepository(string path){
   if(string.IsNullOrWhiteSpace(path))throw new ArgumentException("Repository path is required.","path");
   Repositories.RemoveAll(x=>string.Equals(x,path,StringComparison.OrdinalIgnoreCase));
   TrustedRepositories.RemoveAll(x=>string.Equals(x,path,StringComparison.OrdinalIgnoreCase));
   if(string.Equals(LastRepository,path,StringComparison.OrdinalIgnoreCase))LastRepository="";
  }
  public void ReplaceSavedRepository(string oldPath,string newPath){
   if(string.IsNullOrWhiteSpace(newPath))throw new ArgumentException("New repository path is required.","newPath");
   bool wasLast=string.Equals(LastRepository,oldPath,StringComparison.OrdinalIgnoreCase);
   RemoveSavedRepository(oldPath);
   Repositories.RemoveAll(x=>string.Equals(x,newPath,StringComparison.OrdinalIgnoreCase));
   Repositories.Add(newPath);
   if(wasLast)LastRepository=newPath;
  }
 }
 public sealed class RememberedGiteaUser {public string ServerUrl;public string Username;}
 public sealed class SettingsStore {
  public string Root {get;private set;}
  public SettingsStore(string root){Root=Path.GetFullPath(root);}
  public AppSettings Load(){
   string path=Path.Combine(Root,"settings.json");if(!File.Exists(path))return new AppSettings();
   var settings=new JavaScriptSerializer().Deserialize<AppSettings>(File.ReadAllText(path,Encoding.UTF8));
   if(settings==null)throw new InvalidDataException("Settings file is invalid.");
   if(settings.Repositories==null)settings.Repositories=new List<string>();if(settings.TrustedRepositories==null)settings.TrustedRepositories=new List<string>();if(settings.RememberedGiteaUsers==null)settings.RememberedGiteaUsers=new List<RememberedGiteaUser>();return settings;
  }
  public void Save(AppSettings settings){WriteAtomic(Path.Combine(Root,"settings.json"),new JavaScriptSerializer().Serialize(settings));}
  public static void WriteAtomic(string path,string contents){
   Directory.CreateDirectory(Path.GetDirectoryName(path));string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{File.WriteAllText(temp,contents,new UTF8Encoding(false));if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);}
   finally{if(File.Exists(temp))File.Delete(temp);}
  }
 }
 public sealed class SessionCredential {public string ServerUrl; public string Username; public string Secret; public bool IsToken;}
 public sealed class CredentialStore {
  readonly string path; static readonly byte[] Entropy=Encoding.UTF8.GetBytes("DQT Git Manager session v1");
  public CredentialStore(string root){path=Path.Combine(root,"session.dat");}
  public void Save(SessionCredential credential){
   if(credential==null||!credential.IsToken)throw new InvalidOperationException("Only an access token can be remembered. Passwords are never stored.");
   byte[] encrypted=ProtectedData.Protect(Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(credential)),Entropy,DataProtectionScope.CurrentUser);
   SettingsStore.WriteAtomic(path,Convert.ToBase64String(encrypted));
  }
  public SessionCredential Load(){
   if(!File.Exists(path))return null;
   byte[] raw=ProtectedData.Unprotect(Convert.FromBase64String(File.ReadAllText(path)),Entropy,DataProtectionScope.CurrentUser);
   return new JavaScriptSerializer().Deserialize<SessionCredential>(Encoding.UTF8.GetString(raw));
  }
  public void Clear(){if(File.Exists(path))File.Delete(path);}
 }
}
