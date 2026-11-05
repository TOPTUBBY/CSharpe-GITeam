using System;
using System.IO;
using System.Text;
using System.Threading;
namespace DqtGit.Core {
 public sealed class RepositoryCreationOptions {
  public string Name,ParentPath,Description,IgnoreTemplate,License,Visibility;
  public bool InitializeReadme;
 }
 public static class RepositoryCreation {
  public static GitRepository Create(RepositoryCreationOptions option,string gitPath){
   if(option==null)throw new ArgumentNullException("option");
   string name=(option.Name??"").Trim();
   if(name.Length==0||name=="."||name==".."||name.EndsWith(".")||name.EndsWith(" ")||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0||name.IndexOfAny(new[]{'/', '\\', ':'})>=0)
    throw new ArgumentException("Enter a valid repository name without path separators.");
   string reserved=name.Split('.')[0].ToUpperInvariant();
   if(reserved=="CON"||reserved=="PRN"||reserved=="AUX"||reserved=="NUL"||System.Text.RegularExpressions.Regex.IsMatch(reserved,@"^(COM|LPT)[1-9]$"))throw new ArgumentException("This repository name is reserved on Windows.");
   if(string.IsNullOrWhiteSpace(option.ParentPath)||!Directory.Exists(option.ParentPath))throw new DirectoryNotFoundException("Choose an existing local parent folder.");
   string parent=Path.GetFullPath(option.ParentPath),target=Path.Combine(parent,name);
   if(Directory.Exists(target)||File.Exists(target))throw new IOException("A folder or file with that repository name already exists.");
   string ignore=RepositoryTemplates.IgnoreText(option.IgnoreTemplate);
   string license=null;
   if(RepositoryTemplates.NeedsCopyrightHolder(option.License)){
    var config=new GitRunner(gitPath).Run(parent,new[]{"config","--get","user.name"},null,CancellationToken.None);
    if(config.ExitCode!=0||string.IsNullOrWhiteSpace(config.Output))throw new InvalidOperationException("Set Git user.name before selecting a license that needs a copyright holder.");
    license=RepositoryTemplates.LicenseText(option.License,DateTime.Now.Year,config.Output.Trim());
   }else license=RepositoryTemplates.LicenseText(option.License,DateTime.Now.Year,null);
   string visibility=string.IsNullOrWhiteSpace(option.Visibility)?"Private":option.Visibility;
   if(visibility!="Private"&&visibility!="Public")throw new ArgumentException("Choose Public or Private visibility.");
   var repo=GitRepository.Create(target,gitPath);
   repo.Execute("config","--local","giteam.publishVisibility",visibility);
   var utf8=new UTF8Encoding(false);
   if(!string.IsNullOrWhiteSpace(option.Description))File.WriteAllText(Path.Combine(target,".git","description"),option.Description.Trim()+"\n",utf8);
   if(option.InitializeReadme)File.WriteAllText(Path.Combine(target,"README.md"),"# "+name+"\n"+(string.IsNullOrWhiteSpace(option.Description)?"":"\n"+option.Description.Trim()+"\n"),utf8);
   if(ignore!=null)File.WriteAllText(Path.Combine(target,".gitignore"),ignore,utf8);
   if(license!=null)File.WriteAllText(Path.Combine(target,"LICENSE"),license,utf8);
   return repo;
  }
 }
}
