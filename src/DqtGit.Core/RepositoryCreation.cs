using System;
using System.IO;
using System.Text;
using System.Threading;
namespace DqtGit.Core {
 public sealed class RepositoryCreationOptions {
  public string Name,ParentPath,Description,IgnoreTemplate,License;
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
   string ignore=string.IsNullOrWhiteSpace(option.IgnoreTemplate)||option.IgnoreTemplate=="None"?null:EngineeringProfiles.Preview(option.IgnoreTemplate);
   string license=null;
   if(option.License=="MIT"){
    var config=new GitRunner(gitPath).Run(parent,new[]{"config","--get","user.name"},null,CancellationToken.None);
    if(config.ExitCode!=0||string.IsNullOrWhiteSpace(config.Output))throw new InvalidOperationException("Set Git user.name before selecting the MIT license.");
    license=MitLicense(DateTime.Now.Year,config.Output.Trim());
   }else if(!string.IsNullOrWhiteSpace(option.License)&&option.License!="None")throw new ArgumentException("Unknown license.");
   var repo=GitRepository.Create(target,gitPath);
   var utf8=new UTF8Encoding(false);
   if(!string.IsNullOrWhiteSpace(option.Description))File.WriteAllText(Path.Combine(target,".git","description"),option.Description.Trim()+"\n",utf8);
   if(option.InitializeReadme)File.WriteAllText(Path.Combine(target,"README.md"),"# "+name+"\n"+(string.IsNullOrWhiteSpace(option.Description)?"":"\n"+option.Description.Trim()+"\n"),utf8);
   if(ignore!=null)File.WriteAllText(Path.Combine(target,".gitignore"),ignore,utf8);
   if(license!=null)File.WriteAllText(Path.Combine(target,"LICENSE"),license,utf8);
   return repo;
  }
  static string MitLicense(int year,string holder){return "MIT License\n\nCopyright (c) "+year+" "+holder+"\n\n"+
   "Permission is hereby granted, free of charge, to any person obtaining a copy\nof this software and associated documentation files (the \"Software\"), to deal\nin the Software without restriction, including without limitation the rights\nto use, copy, modify, merge, publish, distribute, sublicense, and/or sell\ncopies of the Software, and to permit persons to whom the Software is\nfurnished to do so, subject to the following conditions:\n\n"+
   "The above copyright notice and this permission notice shall be included in all\ncopies or substantial portions of the Software.\n\n"+
   "THE SOFTWARE IS PROVIDED \"AS IS\", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR\nIMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,\nFITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE\nAUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER\nLIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,\nOUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE\nSOFTWARE.\n";}
 }
}
