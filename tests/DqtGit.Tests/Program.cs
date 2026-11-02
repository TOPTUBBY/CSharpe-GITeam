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
  [STAThread] static int Main(string[] args){if(args.Length==0||args[0]=="git")GitTests.Run();if(args.Length==0||args[0]=="account")AccountTests.Run();if(args.Length==0||args[0]=="release")ReleaseTests.Run();if(args.Length==0||args[0]=="ui")UiTests.Run();Console.WriteLine(passed+" passed, "+failed+" failed, "+skipped+" skipped");return failed==0?0:1;}
 }
 internal sealed class SkipTest:Exception{public SkipTest(string reason):base(reason){}}
 internal sealed class Fixture : IDisposable {
  public string Path; public GitRepository Repo;
  public Fixture(){Path=System.IO.Path.Combine(Environment.GetEnvironmentVariable("DQT_TEST_ROOT")??System.IO.Path.Combine(Environment.CurrentDirectory,"output","test-repositories"),"DqtGit-tests-"+Guid.NewGuid().ToString("N"));Repo=GitRepository.Create(Path);Repo.Execute("config","user.name","Synthetic Tester");Repo.Execute("config","user.email","synthetic@example.invalid");}
  public void Write(string name,string value){File.WriteAllText(System.IO.Path.Combine(Path,name),value);}
  public void Commit(string summary){Repo.Execute("add","--all");Repo.Execute("commit","-m",summary);}
  public void Dispose(){/* Keep failed fixtures available for diagnosis; test fixtures are outside user repositories. */}
 }
}
