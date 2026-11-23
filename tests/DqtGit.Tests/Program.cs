using System;
using System.IO;
using System.Collections.Generic;
using DqtGit.Core;
namespace DqtGit.Tests {
 internal static class Program {
  static int failed; static int passed; static int skipped;
  public static void Equal<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception("Expected "+expected+" but got "+actual);}
  public static void True(bool v,string message){if(!v)throw new Exception(message);}
  public static void Throws(Action action){try{action();}catch{return;}throw new Exception("Expected rejection");}
  public static void Test(string name,Action test){try{test();Console.WriteLine("PASS "+name);passed++;}catch(SkipTest ex){Console.WriteLine("SKIP "+name+": "+ex.Message);skipped++;}catch(Exception ex){Console.WriteLine("FAIL "+name+": "+ex.Message);failed++;}}
  [STAThread] static int Main(string[] args){
   if(Array.IndexOf(args,"--fixture-clean-phantom")>=0){string input=Console.In.ReadToEnd();Console.Out.Write(input.Replace("phantom",""));return 0;}
   if(Array.IndexOf(args,"--fixture-no-read-input")>=0){File.WriteAllText(System.IO.Path.Combine(Environment.GetEnvironmentVariable("DQT_PROCESS_FIXTURE"),"ready"),"ready");System.Threading.Thread.Sleep(60000);return 0;}
   if(Array.IndexOf(args,"--fixture-echo-input")>=0){using(var bytes=new MemoryStream()){Console.OpenStandardInput().CopyTo(bytes);Console.Write(Convert.ToBase64String(bytes.ToArray()));return 0;}}
   if(Array.IndexOf(args,"--fixture-child")>=0){string root=Environment.GetEnvironmentVariable("DQT_PROCESS_FIXTURE");File.WriteAllText(System.IO.Path.Combine(root,"ready"),"ready");System.Threading.Thread.Sleep(800);File.WriteAllText(System.IO.Path.Combine(root,"survived"),"unexpected");return 0;}
   if(Array.IndexOf(args,"--fixture-parent")>=0){using(var child=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location,"--fixture-child"){UseShellExecute=false,CreateNoWindow=true})){child.WaitForExit();return child.ExitCode;}}
   if(Array.IndexOf(args,"--fixture-orphan-child")>=0){string root=Environment.GetEnvironmentVariable("DQT_PROCESS_FIXTURE");File.WriteAllText(System.IO.Path.Combine(root,"orphan-ready"),"ready");System.Threading.Thread.Sleep(5000);File.WriteAllText(System.IO.Path.Combine(root,"orphan-survived"),"unexpected");return 0;}
   if(Array.IndexOf(args,"--fixture-orphan-parent")>=0){using(var child=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location,"--fixture-orphan-child"){UseShellExecute=false,CreateNoWindow=true})){child.WaitForExit();return child.ExitCode;}}
   if(Array.IndexOf(args,"--fixture-abandon-runner")>=0){string root=Environment.GetEnvironmentVariable("DQT_PROCESS_FIXTURE");var runner=new GitRunner(System.Reflection.Assembly.GetExecutingAssembly().Location);runner.Run(root,new[]{"--fixture-orphan-parent"},null,System.Threading.CancellationToken.None,new System.Collections.Generic.Dictionary<string,string>{{"DQT_PROCESS_FIXTURE",root}});return 0;}
   if(args.Length>0&&args[0]=="graph")GitTests.RunGraph();if(args.Length==0||args[0]=="git")GitTests.Run();if(args.Length==0||args[0]=="account")AccountTests.Run();if(args.Length==0||args[0]=="release")ReleaseTests.Run();if(args.Length==0||args[0]=="ui")UiTests.Run();Console.WriteLine(passed+" passed, "+failed+" failed, "+skipped+" skipped");return failed==0?0:1;
  }
 }
 internal sealed class SkipTest:Exception{public SkipTest(string reason):base(reason){}}
 internal sealed class Fixture : IDisposable {
  public string Path; public GitRepository Repo;
  public Fixture(){Path=System.IO.Path.Combine(Environment.GetEnvironmentVariable("DQT_TEST_ROOT")??System.IO.Path.Combine(Environment.CurrentDirectory,"output","test-repositories"),"DqtGit-tests-"+Guid.NewGuid().ToString("N"));Repo=GitRepository.Create(Path,Environment.GetEnvironmentVariable("DQT_TEST_GIT_EXE"));Repo.Execute("config","user.name","Synthetic Tester");Repo.Execute("config","user.email","synthetic@example.invalid");}
  public void Write(string name,string value){File.WriteAllText(System.IO.Path.Combine(Path,name),value);}
  public void Commit(string summary){Repo.Execute("add","--all");Repo.Execute("commit","-m",summary);}
  public void Dispose(){/* Keep failed fixtures available for diagnosis; test fixtures are outside user repositories. */}
 }
}
