using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
namespace DqtGit.Core {
 public sealed class GitResult {public int ExitCode; public string Output; public string Error; public byte[] Bytes;}
 public sealed class GitException:Exception {
  public int ExitCode {get;private set;}
  public GitException(GitResult r):base(Redact(r.Error+"\n"+r.Output)){ExitCode=r.ExitCode;}
  public static string Redact(string s){return System.Text.RegularExpressions.Regex.Replace(s??"", @"(?i)(https?://)[^\s/@]+:[^\s/@]+@", "$1[redacted]@").Trim();}
 }
 public sealed class GitRunner {
  public const int NetworkTimeoutMilliseconds=30*60*1000;
  [DllImport("kernel32.dll",SetLastError=true)] static extern bool CancelIoEx(Microsoft.Win32.SafeHandles.SafePipeHandle pipe,IntPtr overlapped);
  static void CloseInput(NamedPipeServerStream pipe){try{CancelIoEx(pipe.SafePipeHandle,IntPtr.Zero);}catch(ObjectDisposedException){}pipe.Dispose();}
  public string ExecutablePath {get;private set;}
  public int TimeoutMilliseconds {get;set;}
  public int OutputLimit {get;set;}
  public bool AllowExecutableExtensions {get;set;}
  readonly string disabledHooks=Path.Combine(Path.GetTempPath(),"DqtGit-no-hooks-"+Guid.NewGuid().ToString("N"));
  public GitRunner(string path){
   ExecutablePath=path==null?FindGit():Path.GetFullPath(path);
   if(!File.Exists(ExecutablePath))throw new FileNotFoundException("Git executable not found. Select Git in Settings or use the complete portable package.");
   TimeoutMilliseconds=120000;OutputLimit=8*1024*1024;
   Directory.CreateDirectory(disabledHooks);
  }
  public static string FindGit(){
   var candidates=new List<string>{
    Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"tools","git","cmd","git.exe"),
    Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"tools","git","bin","git.exe"),
    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Git","cmd","git.exe")
   };
   foreach(var dir in (Environment.GetEnvironmentVariable("PATH")??"").Split(Path.PathSeparator))
    if(Path.IsPathRooted(dir.Trim('"')))candidates.Add(Path.Combine(dir.Trim('"'),"git.exe"));
   var found=candidates.FirstOrDefault(File.Exists);
   if(found==null)throw new FileNotFoundException("Git was not found. Select git.exe in Settings.");
   return Path.GetFullPath(found);
  }
  public static string Quote(string value){
   if(value==null||value.IndexOf('\0')>=0)throw new ArgumentException("Invalid process argument.");
   var b=new StringBuilder("\"");int slashes=0;
   foreach(char c in value){
    if(c=='\\'){slashes++;continue;}
    b.Append('\\',c=='"'?slashes*2+1:slashes);slashes=0;b.Append(c);
   }
   b.Append('\\',slashes*2);return b.Append('"').ToString();
  }
  byte[] Capture(Stream stream,int limit,Action<string> progress=null){
   using(var memory=new MemoryStream()){
    var buffer=new byte[8192];int count;bool large=false;var line=new StringBuilder();
    while((count=stream.Read(buffer,0,buffer.Length))>0){
     if(memory.Length+count<=limit)memory.Write(buffer,0,count);else large=true;
     if(progress!=null)for(int i=0;i<count;i++){
      char c=(char)buffer[i];
      if(c=='\r'||c=='\n'){
       if(line.Length>0){try{progress(line.ToString());}catch(Exception){}line.Clear();}
      }else if(line.Length<4096)line.Append(c);
     }
    }
    if(progress!=null&&line.Length>0)try{progress(line.ToString());}catch(Exception){}
    if(large)throw new IOException("Git output exceeded the display limit. Narrow the selection or use an external Git tool.");
    return memory.ToArray();
   }
  }
  public GitResult Run(string dir,IEnumerable<string> args,string input,CancellationToken cancel){return Run(dir,args,input,cancel,null);}
  public GitResult Run(string dir,IEnumerable<string> args,string input,CancellationToken cancel,IDictionary<string,string> environment){return Run(dir,args,input,cancel,environment,null);}
  public GitResult Run(string dir,IEnumerable<string> args,string input,CancellationToken cancel,IDictionary<string,string> environment,Action<string> progress){
   var actual=args.ToArray();string command="";
   for(int i=0;i<actual.Length;i++){if(actual[i]=="-c"||actual[i]=="-C"){i++;continue;}if(actual[i].StartsWith("-"))continue;command=actual[i];break;}
   // Keep Windows Git's long-path support scoped to this application; users need
   // no machine-wide Git setting to commit deeply nested engineering projects.
   var prefix=new List<string>{"--literal-pathspecs","-c","core.fsmonitor=false","-c","core.longpaths=true"};
   if(!AllowExecutableExtensions)prefix.AddRange(new[]{"-c","core.hooksPath="+disabledHooks});
   if(!AllowExecutableExtensions&&new[]{"status","diff","add","commit","checkout","switch","reset","restore","merge","rebase","cherry-pick","stash","read-tree","fetch","pull","push","submodule"}.Contains(command)){
    var extensions=RunOwned(dir,prefix.Concat(new[]{"config","--local","--includes","--name-only","--get-regexp",@"^(filter\..*\.(clean|smudge|process)|merge\..*\.driver|core\.sshcommand|core\.gitproxy)$"}),null,cancel,null);
    if(extensions.ExitCode==0)throw new InvalidOperationException("This repository configures external Git filters, merge drivers or transport commands. Review it, then explicitly trust repository extensions in Git actions before inspecting or changing files.");
   }
   return RunOwned(dir,prefix.Concat(actual),input,cancel,environment,progress);
  }
  GitResult RunOwned(string dir,IEnumerable<string> args,string input,CancellationToken cancel,IDictionary<string,string> environment,Action<string> progress=null){
   string host=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"DqtGit.ProcessHost.exe");
   if(!File.Exists(host))throw new FileNotFoundException("DqtGit.ProcessHost.exe is missing. Keep all package helpers with the application.");
   // Process.StandardInput creates a text writer using Console.InputEncoding on
   // .NET Framework. Its initial flush can emit a BOM before our raw bytes.
   // Give the helper a private byte pipe instead, without opening a writer.
   // No inheritable input handle is exposed in the GUI process: concurrently
   // launched editors/helpers must not keep another operation's pipe alive.
   string pipeName="DqtGit-input-"+Guid.NewGuid().ToString("N");
   var security=new PipeSecurity();security.SetAccessRuleProtection(true,false);security.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User,PipeAccessRights.FullControl,AccessControlType.Allow));
   using(var inputPipe=new NamedPipeServerStream(pipeName,PipeDirection.Out,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,4096,4096,security)){
   var connection=Task.Factory.FromAsync(inputPipe.BeginWaitForConnection,inputPipe.EndWaitForConnection,null);
   try{
   var info=new ProcessStartInfo(host,string.Join(" ",new[]{pipeName,Process.GetCurrentProcess().Id.ToString(),ExecutablePath}.Concat(args).Select(Quote))){
    WorkingDirectory=Path.GetFullPath(dir),UseShellExecute=false,CreateNoWindow=true,
    RedirectStandardOutput=true,RedirectStandardError=true
   };
   info.EnvironmentVariables["GIT_TERMINAL_PROMPT"]="0";info.EnvironmentVariables["GCM_INTERACTIVE"]="Never";info.EnvironmentVariables["GIT_PAGER"]="cat";
   if(environment!=null)foreach(var pair in environment)info.EnvironmentVariables[pair.Key]=pair.Value;
   using(var linked=CancellationTokenSource.CreateLinkedTokenSource(cancel))
   using(var process=new Process{StartInfo=info}){
    linked.CancelAfter(TimeoutMilliseconds);cancel.ThrowIfCancellationRequested();process.Start();
    using(linked.Token.Register(()=>{try{if(!process.HasExited)process.Kill();}catch(InvalidOperationException){}CloseInput(inputPipe);})){
     var output=Task.Run(()=>Capture(process.StandardOutput.BaseStream,OutputLimit));
     var error=Task.Run(()=>Capture(process.StandardError.BaseStream,OutputLimit,progress));
     var write=Task.Run(()=>{
      try{connection.GetAwaiter().GetResult();linked.Token.ThrowIfCancellationRequested();if(input!=null){var bytes=new UTF8Encoding(false).GetBytes(input);inputPipe.Write(bytes,0,bytes.Length);}}
      // A command with no input can exit before this task observes the pipe
      // connection. Its real exit code/output remains the result to report.
      catch(IOException){if(!string.IsNullOrEmpty(input))throw;}
      catch(ObjectDisposedException){if(!string.IsNullOrEmpty(input))throw;}
      finally{inputPipe.Close();}
     });
     process.WaitForExit();
     if(!write.IsCompleted)CloseInput(inputPipe);
     if(linked.IsCancellationRequested){
      try{Task.WaitAll(output,error,write);}catch(AggregateException){}
      if(cancel.IsCancellationRequested)throw new OperationCanceledException("Git operation cancelled.",cancel);
      throw new TimeoutException("Git operation timed out after "+TimeSpan.FromMilliseconds(TimeoutMilliseconds).TotalMinutes.ToString("0.#")+" minute(s).");
     }
     Task.WaitAll(output,error,write);
     return new GitResult{ExitCode=process.ExitCode,Bytes=output.Result,Output=Encoding.UTF8.GetString(output.Result),Error=Encoding.UTF8.GetString(error.Result)};
    }
   }
   }finally{CloseInput(inputPipe);}
   }
  }
 }
}
