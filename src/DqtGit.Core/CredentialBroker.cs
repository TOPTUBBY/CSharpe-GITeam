using System;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
namespace DqtGit.Core {
 public sealed class CredentialBroker:IDisposable {
  readonly SessionCredential credential;readonly Uri allowed;readonly string pipeName;NamedPipeServerStream current;volatile bool disposed;
  readonly Task worker;
  public CredentialBroker(SessionCredential credential,string remote){
   this.credential=credential;allowed=GiteaClient.ValidateServer(credential.ServerUrl);
   Uri actual;if(!Uri.TryCreate(remote,UriKind.Absolute,out actual)||actual.Scheme!=allowed.Scheme||actual.Authority!=allowed.Authority||!actual.AbsolutePath.StartsWith(allowed.AbsolutePath,StringComparison.Ordinal))throw new InvalidOperationException("This remote is outside the signed-in Gitea server. Configure a matching account first.");
   pipeName="DqtGit-"+Guid.NewGuid().ToString("N");worker=Task.Run((Action)Serve);
  }
  void Serve(){
   while(!disposed){
    NamedPipeServerStream server=null;
    try{
     var security=new PipeSecurity();security.SetAccessRuleProtection(true,false);security.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User,PipeAccessRights.FullControl,AccessControlType.Allow));
     server=new NamedPipeServerStream(pipeName,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,4096,4096,security);current=server;
     if(disposed)break;server.WaitForConnection();
     using(var reader=new BinaryReader(server,System.Text.Encoding.UTF8,true))
     using(var writer=new BinaryWriter(server,System.Text.Encoding.UTF8,true)){
      string prompt=reader.ReadString();string secret="";
      var match=System.Text.RegularExpressions.Regex.Match(prompt,@"https?://[^'\s]+");
      Uri request;
      if(match.Success&&Uri.TryCreate(match.Value,UriKind.Absolute,out request)&&request.Scheme==allowed.Scheme&&request.Authority==allowed.Authority)
       secret=prompt.StartsWith("Username",StringComparison.OrdinalIgnoreCase)?credential.Username:prompt.StartsWith("Password",StringComparison.OrdinalIgnoreCase)?credential.Secret:"";
      writer.Write(secret??"");writer.Flush();
     }
    }catch(IOException){if(disposed)break;}catch(ObjectDisposedException){break;}
    catch(UnauthorizedAccessException){break;}
    finally{if(server!=null)server.Dispose();current=null;}
   }
  }
  public IDictionary<string,string> EnvironmentFor(string askPassPath){
   if(!File.Exists(askPassPath))throw new FileNotFoundException("DqtGit.AskPass.exe is missing from the package.");
   return new Dictionary<string,string>{{"GIT_ASKPASS",Path.GetFullPath(askPassPath)},{"DQT_CREDENTIAL_PIPE",pipeName}};
  }
  public void Dispose(){disposed=true;var pipe=current;if(pipe!=null)pipe.Dispose();try{worker.Wait(1000);}catch(AggregateException){}}
 }
}
