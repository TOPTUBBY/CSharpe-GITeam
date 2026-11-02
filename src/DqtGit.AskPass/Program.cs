using System;
using System.IO;
using System.IO.Pipes;
using System.Text;
namespace DqtGit.AskPass {
 internal static class Program {
  static int Main(string[] args){
   try{
    string name=Environment.GetEnvironmentVariable("DQT_CREDENTIAL_PIPE");
    if(string.IsNullOrWhiteSpace(name)||!name.StartsWith("DqtGit-",StringComparison.Ordinal))return 1;
    using(var pipe=new NamedPipeClientStream(".",name,PipeDirection.InOut,PipeOptions.None)){
     pipe.Connect(5000);
     using(var writer=new BinaryWriter(pipe,Encoding.UTF8,true))
     using(var reader=new BinaryReader(pipe,Encoding.UTF8,true)){
      writer.Write(args.Length==0?"":args[0]);writer.Flush();string value=reader.ReadString();
      if(value.Length==0)return 1;Console.Out.WriteLine(value);return 0;
     }
    }
   }catch{return 1;}
  }
 }
}
