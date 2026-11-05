using System;
using System.IO;
namespace DqtGit.Core {
 public static class RepositoryTemplates {
  static readonly string[] licenseIds={"apache-2.0","gpl-3.0","mit","bsd-2-clause","bsd-3-clause","bsl-1.0","cc0-1.0","epl-2.0","agpl-3.0","gpl-2.0","lgpl-2.1","mpl-2.0","unlicense"};
  public static readonly string[] Licenses={"None","Apache License 2.0","GNU General Public License v3.0","MIT License","BSD 2-Clause License","BSD 3-Clause License","Boost Software License 1.0","Creative Commons Zero v1.0 Universal","Eclipse Public License 2.0","GNU Affero General Public License v3.0","GNU General Public License v2.0","GNU Lesser General Public License v2.1","Mozilla Public License 2.0","The Unlicense"};
  public static readonly string[] Ignores={"None","CANoe / vTESTstudio","C# / .NET","Python","Node.js","C / C++","Java","Go","Rust","Unity"};
  static readonly string[] ignoreFiles={"VisualStudio","Python","Node","Cpp","Java","Go","Rust","Unity"};
  static string Embedded(string folder,string filename){
   string resource="DqtGit.Core."+folder+"."+filename;
   using(var stream=typeof(RepositoryTemplates).Assembly.GetManifestResourceStream(resource)){
    if(stream==null)throw new InvalidOperationException("The repository template is missing from the application: "+filename);
    using(var reader=new StreamReader(stream))return reader.ReadToEnd().Replace("\r\n","\n");
   }
  }
  public static bool NeedsCopyrightHolder(string name){
   return name=="MIT"||name==Licenses[3]||name==Licenses[1]||name==Licenses[4]||name==Licenses[5];
  }
  public static string LicenseText(string name,int year,string holder){
   if(string.IsNullOrWhiteSpace(name)||name=="None")return null;
   int index=Array.IndexOf(Licenses,name);if(name=="MIT")index=3;
   if(index<=0)throw new ArgumentException("Choose a supported license.");
   if(NeedsCopyrightHolder(name)&&string.IsNullOrWhiteSpace(holder))throw new InvalidOperationException("Set Git user.name before selecting this license.");
   string text=Embedded("Licenses",licenseIds[index-1]+".txt");
   return text.Replace("[year]",year.ToString()).Replace("[yyyy]",year.ToString()).Replace("[fullname]",holder??"").Replace("[name of copyright owner]",holder??"");
  }
  public static string IgnoreText(string name){
   if(string.IsNullOrWhiteSpace(name)||name=="None")return null;
   if(name=="CANoe / vTESTstudio")return EngineeringProfiles.Preview(name);
   int index=Array.IndexOf(Ignores,name);if(index<2)throw new ArgumentException("Choose a supported Git ignore template.");
   string text=Embedded("IgnoreTemplates",ignoreFiles[index-2]+".gitignore");
   if(name=="C# / .NET"||name=="Python")text+="\n# Local engineering outputs and credentials\n.env\noutput/\n";
   return text;
  }
 }
}
