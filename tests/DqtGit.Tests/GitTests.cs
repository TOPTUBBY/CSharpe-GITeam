using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DqtGit.App;
using DqtGit.Core;
namespace DqtGit.Tests {
 internal static class GitTests {
  public static void RunGraph(){
   Program.Test("Git graph shows branches, remote labels and merge parents",()=>{using(var f=new Fixture()){
    f.Write("base.txt","base");f.Commit("base");string original=f.Repo.CurrentBranch;
    f.Repo.Execute("checkout","-b","feature/graph");f.Write("feature.txt","feature");f.Commit("feature");
    string feature=f.Repo.Execute("rev-parse","HEAD").Trim();
    f.Repo.Execute("checkout",original);f.Write("main.txt","main");f.Commit("main");
    f.Repo.Execute("merge","--no-ff","feature/graph","-m","merge feature");
    var rows=f.Repo.GraphHistory(30,false);
    Program.Equal(2,rows[0].Parents.Length);
    Program.True(rows.Any(x=>x.Sha==feature&&x.Labels.Contains("feature/graph")),"Branch label missing");
    Program.True(rows[0].Labels.Any(x=>x.Contains(original)),"Current branch missing");
    f.Repo.Execute("update-ref","refs/remotes/origin/graph",feature);
    Program.True(!f.Repo.GraphHistory(30,false).Any(x=>x.Labels.Contains("origin/graph")),"Remote label appeared while remote branches were hidden");
    Program.True(f.Repo.GraphHistory(30,true).Any(x=>x.Labels.Contains("origin/graph")),"Remote label missing");
   }});
  }
  public static void Run(){
   RunGraph();
   Program.Test("stash preview and index-aware apply preserve staged and unstaged work",()=>{using(var f=new Fixture()){
    f.Write("staged.txt","base\n");f.Write("unstaged.txt","base\n");f.Commit("base");
    f.Write("staged.txt","staged edit\n");f.Repo.Execute("add","--","staged.txt");f.Write("unstaged.txt","working edit\n");
    f.Repo.Execute("stash","push","-m","test snapshot");
    Program.Equal("stash@{0}",f.Repo.ValidStash(""));
    Program.Throws(()=>f.Repo.ValidStash("--index"));
    string preview=f.Repo.StashPreview("stash@{0}");Program.True(preview.Contains("staged.txt")&&preview.Contains("unstaged.txt"),"Stash preview should show both files");
    f.Repo.ApplyStashWithIndex("stash@{0}");
    Program.True(f.Repo.Execute("diff","--cached","--name-only").Contains("staged.txt"),"Staged snapshot not restored");
    Program.True(f.Repo.Execute("diff","--name-only").Contains("unstaged.txt"),"Working changes not restored");
    Program.Equal(1,f.Repo.StashReferences().Length);
   }});
   Program.Test("tag validation and LFS tracking keep attributes in the working tree",()=>{using(var f=new Fixture()){
    Program.Throws(()=>GitRepository.ValidateTagName("--delete"));Program.Equal("v1.0",GitRepository.ValidateTagName("v1.0"));
    if(f.Repo.TryExecute(new[]{"lfs","version"},null,null).ExitCode!=0)throw new SkipTest("Git LFS is not installed on this test machine");
    f.Write("README.md","baseline\n");f.Commit("base");
    Program.Throws(()=>f.Repo.TrackLfs("--help"));
    f.Repo.TrackLfs("*.bin");
    Program.True(File.ReadAllText(System.IO.Path.Combine(f.Path,".gitattributes")).Contains("*.bin"),"LFS tracking pattern was not written");
    Program.True(f.Repo.Status().Any(x=>x.Path==".gitattributes"),"Attributes must remain available for review and commit");
   }});
   Program.Test("deleting an origin tag leaves the local tag intact",()=>{using(var f=new Fixture()){
    f.Write("README.md","baseline\n");f.Commit("base");string remote=f.Path+"-tag-remote";
    f.Repo.Execute("init","--bare",remote);f.Repo.Execute("remote","add","origin",remote);
    f.Repo.Execute("tag","v1.0");
    try{
     f.Repo.Network("push","origin","refs/tags/v1.0");
     Program.True(f.Repo.Execute("ls-remote","--tags","origin").Contains("v1.0"),"Tag missing on remote");
     f.Repo.Network("push","origin","--delete","refs/tags/"+GitRepository.ValidateTagName("v1.0"));
     Program.True(!f.Repo.Execute("ls-remote","--tags","origin").Contains("v1.0"),"Tag was not deleted from remote");
     Program.True(f.Repo.Execute("tag","--list").Contains("v1.0"),"Local tag was deleted unexpectedly");
    }catch(GitException ex){if(ex.Message.Contains("NtCreateDirectoryObject"))throw new SkipTest("Host sandbox denies MSYS local transport; verify on Windows CI.");throw;}
   }});
   Program.Test("conflict choices preserve both sides and only stage the selected file",()=>{using(var f=new Fixture()){
    f.Write("a[1].txt","base\n");f.Write("a1.txt","keep\n");f.Commit("base");
    string original=f.Repo.CurrentBranch;
    f.Repo.Execute("checkout","-b","incoming");f.Write("a[1].txt","incoming\n");f.Commit("incoming");
    f.Repo.Execute("checkout",original);f.Write("a[1].txt","current\n");f.Commit("current");
    Program.Throws(()=>f.Repo.Execute("merge","incoming"));
    Program.Equal("merge",f.Repo.OperationInProgress());
    var preview=f.Repo.PreviewConflict("a[1].txt");
    Program.Equal("UU",preview.State);Program.True(preview.HasOurs&&preview.HasTheirs,"Both sides should be available");
    Program.True(preview.Base.Contains("base")&&preview.Ours.Contains("current")&&preview.Theirs.Contains("incoming")&&preview.Working.Contains("<<<<<<<"),"Conflict preview must show the original, both versions, and the current working file");
    Program.Throws(()=>f.Repo.PreviewConflict("a1.txt"));
    string recovery=System.IO.Path.Combine(f.Path,"..","conflict-recovery-"+Guid.NewGuid().ToString("N"));
    try{
     Program.Throws(()=>f.Repo.ResolveConflict("a1.txt","ours",recovery));
     Program.Throws(()=>f.Repo.ResolveConflict("a[1].txt","invalid",recovery));
     f.Repo.ResolveConflict("a[1].txt","theirs",recovery);
     Program.Equal("merge",f.Repo.OperationInProgress());
     Program.Equal("incoming",File.ReadAllText(System.IO.Path.Combine(f.Path,"a[1].txt")).Trim());
     Program.Equal("current",File.ReadAllText(System.IO.Path.Combine(recovery,"a[1].txt.stage2")).Trim());
     Program.Equal("incoming",File.ReadAllText(System.IO.Path.Combine(recovery,"a[1].txt.stage3")).Trim());
     Program.True(f.Repo.Status().Any(x=>x.Path=="a[1].txt"&&x.IsConflict),"Choosing a side must allow review before staging");
     f.Repo.ResolveConflict("a[1].txt","stage",recovery);
     Program.True(!f.Repo.Status().Any(x=>x.IsConflict),"Selected conflict did not resolve");
     Program.Equal("keep",File.ReadAllText(System.IO.Path.Combine(f.Path,"a1.txt")).Trim());
     Program.Throws(()=>f.Repo.ResolveConflict("a[1].txt","ours",recovery));
     f.Repo.Execute("commit","--no-edit");
     Program.Equal<string>(null,f.Repo.OperationInProgress());
     Program.Equal("incoming",f.Repo.Execute("show","HEAD:a[1].txt").Trim());
    }finally{if(Directory.Exists(recovery))Directory.Delete(recovery,true);}
   }});
   Program.Test("delete versus modify conflict disables the missing side",()=>{using(var f=new Fixture()){
    f.Write("delete.txt","base\n");f.Commit("base");string original=f.Repo.CurrentBranch;
    f.Repo.Execute("checkout","-b","remove-file");f.Repo.Execute("rm","--","delete.txt");f.Commit("delete");
    f.Repo.Execute("checkout",original);f.Write("delete.txt","modified\n");f.Commit("modify");
    Program.Throws(()=>f.Repo.Execute("merge","remove-file"));
    var preview=f.Repo.PreviewConflict("delete.txt");
    Program.True(preview.HasOurs&&!preview.HasTheirs,"Deletion must leave stage 3 unavailable");
    Program.True(preview.Ours.Contains("modified")&&preview.Theirs.Contains("no file"),"Preview must explain the absent side");
    f.Repo.Execute("merge","--abort");Program.Equal<string>(null,f.Repo.OperationInProgress());
   }});
   Program.Test("line selection commits only chosen edits and preserves the other changes",()=>{using(var f=new Fixture()){
    f.Write("sample.txt","first\nsecond\nthird\nfourth\nfifth\n");f.Commit("base");
    f.Write("sample.txt","FIRST\nsecond\nTHIRD\nfourth\nfifth\n");
    string patch=f.Repo.Diff("sample.txt",false);int first=Regex.Match(patch,@"^@@ ",RegexOptions.Multiline).Index;
    string header=patch.Substring(0,first);
    string[] hunks=Regex.Split(patch.Substring(first),@"(?=^@@ )",RegexOptions.Multiline).Where(x=>x.Length>0).ToArray();
    var selected=hunks.Select(h=>h.Split('\n').Skip(1).Where(line=>line.StartsWith("+")||line.StartsWith("-")).Select((line,i)=>i<2).ToArray()).ToArray();
    string partial=PatchLineSelection.Build(header,hunks,Enumerable.Repeat(true,hunks.Length).ToArray(),selected);
    Program.True(partial.Contains("+FIRST")&&!partial.Contains("+THIRD"),"Preview did not isolate selected lines");
    f.Repo.CommitPatch("sample.txt",partial,"Change first line","");
    Program.Equal("FIRST\nsecond\nthird\nfourth\nfifth\n",f.Repo.Execute("show","HEAD:sample.txt").Replace("\r\n","\n"));
    Program.True(f.Repo.Diff("sample.txt",false).Contains("+THIRD"),"Unselected line was lost");
   }});
   Program.Test("diff preview hides whitespace and expands context without changing the default patch",()=>{using(var f=new Fixture()){
    f.Write("sample.txt","one\ntwo\nthree\nfour\nfive\nsix\nseven\neight\nnine\nten\n");f.Commit("base");
    f.Write("sample.txt","one\ntwo\nthree\nfour\nfive\nchanged six\nseven\neight\nnine\nten\n");
    Program.True(f.Repo.Diff("sample.txt",false).Contains("changed six"),"Default diff lost changes");
    Program.True(f.Repo.Diff("sample.txt",false,false,20).Contains(" one"),"Expanded context should include the start of the file");
    f.Write("sample.txt","one\ntwo\nthree\nfour\nfive\nsix \nseven\neight\nnine\nten\n");
    Program.True(f.Repo.Diff("sample.txt",false).Contains("+six "),"Default diff must retain whitespace edits");
    Program.True(string.IsNullOrWhiteSpace(f.Repo.Diff("sample.txt",false,true,3)),"Hide whitespace should suppress whitespace-only edits");
    Program.Throws(()=>f.Repo.Diff("sample.txt",false,false,-1));
   }});
   Program.Test("publish preflight requires a branch commit and no existing origin",()=>{using(var f=new Fixture()){
    try{f.Repo.ValidatePublishReady();throw new Exception("Expected an initial commit requirement");}
    catch(InvalidOperationException ex){Program.True(ex.Message.Contains("Commit at least one"),"Missing first commit guidance");}
    f.Write("readme.txt","initial\n");f.Commit("Initial commit");
    Program.True(!string.IsNullOrWhiteSpace(f.Repo.ValidatePublishReady()),"Committed branch should be publishable");
    f.Repo.Execute("checkout","--detach","HEAD");
    try{f.Repo.ValidatePublishReady();throw new Exception("Expected detached HEAD rejection");}
    catch(InvalidOperationException ex){Program.True(ex.Message.Contains("Detached HEAD"),"Missing branch guidance");}
    f.Repo.Execute("checkout","-");
    f.Repo.Execute("remote","add","origin","https://git.example.invalid/team/project.git");
    try{f.Repo.ValidatePublishReady();throw new Exception("Expected existing origin rejection");}
    catch(InvalidOperationException ex){Program.True(ex.Message.Contains("Origin already exists"),"Missing origin guidance");}
   }});
   Program.Test("push progress labels objects and deltas without presenting them as files",()=>{
    GitTransferProgress progress;
    Program.True(GitTransferProgress.TryParse("Writing objects:  42% (524/1235), 1.20 MiB | 10.00 KiB/s",out progress),"Git transfer percentage was not recognized");
    Program.Equal("Writing objects: 524/1235 objects (42.4%)",progress.Display);
    Program.True(GitTransferProgress.TryParse("remote: Resolving deltas: 100% (13/13), completed with 4 local objects.",out progress),"Remote deltas were not recognized");
    Program.Equal("Resolving deltas: 13/13 deltas (100.0%)",progress.Display);
    Program.True(!GitTransferProgress.TryParse("fatal: could not read Username",out progress),"Error output must not appear as progress");
   });
   Program.Test("history of a large first commit lists files without loading an oversized patch",()=>{using(var f=new Fixture()){
    f.Write("large.can",new string('X',9*1024*1024));f.Write("small.txt","first commit\n");f.Commit("Initial configurations");
    string sha=f.Repo.Execute("rev-parse","HEAD").Trim();
    var detail=f.Repo.LoadHistoryDetail(sha);
    Program.True(detail.Text.Contains("Initial configurations"),"Commit message is missing");
    Program.True(detail.Files.Contains("large.can")&&detail.Files.Contains("small.txt"),"First commit files are missing");
   }});
   Program.Test("selected commit accepts a deep Windows file path",()=>{using(var f=new Fixture()){
    string relative=string.Join("/",Enumerable.Repeat("configuration_0123456789",12))+"/example.can";
    string full=System.IO.Path.Combine(f.Path,relative.Replace('/',System.IO.Path.DirectorySeparatorChar));
    Program.True(full.Length>260,"Fixture does not exercise a long path");
    string windowsFull="\\\\?\\"+full;
    Directory.CreateDirectory(System.IO.Path.GetDirectoryName(windowsFull));File.WriteAllText(windowsFull,"initial content");
    Program.Equal(relative,f.Repo.ValidatePath(relative));
    f.Repo.CommitSelected(new[]{relative},"Commit deep file","");
    Program.True(f.Repo.Execute("ls-tree","-r","--name-only","HEAD").Contains(relative),"Deep path was not committed");
   }});
   Program.Test("selected commit accepts many long pathspecs without a Windows command line overflow",()=>{using(var f=new Fixture()){
    var names=Enumerable.Range(0,180).Select(i=>"config_"+i.ToString("D4")+"_"+new string('x',165)+".can").ToArray();
    foreach(string name in names)File.WriteAllText("\\\\?\\"+System.IO.Path.Combine(f.Path,name),"configuration");
    var progress=new System.Collections.Generic.List<string>();
    f.Repo.CommitSelected(names,"Commit many configurations","",(completed,total,phase)=>progress.Add(phase+" "+completed+"/"+total));
    Program.True(progress.Contains("Preparing selected files 128/180")&&progress.Contains("Preparing selected files 180/180")&&progress.Contains("Updating index 180/180"),"Commit progress did not follow verified staging batches");
    Program.Equal(180,f.Repo.Execute("ls-tree","-r","--name-only","HEAD").Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries).Length);
   }});
   Program.Test("new repository creates only requested templates",()=>{
    string parent=Path.Combine(Environment.CurrentDirectory,"output","new-repo",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(parent);
    var options=new RepositoryCreationOptions{Name="Example",ParentPath=parent,Description="Test project",InitializeReadme=true,IgnoreTemplate="C# / .NET",License="None",Visibility="Public"};
    Program.Throws(()=>RepositoryCreation.Create(new RepositoryCreationOptions{Name="../escape",ParentPath=parent},null));
    var repo=RepositoryCreation.Create(options,Environment.GetEnvironmentVariable("DQT_TEST_GIT_EXE"));
    Program.True(repo.Execute("rev-parse","--is-inside-work-tree").Trim()=="true","New folder is not a Git repository");
    Program.Equal("Public",repo.Execute("config","--local","--get","giteam.publishVisibility").Trim());
    Program.True(File.ReadAllText(Path.Combine(repo.DirectoryPath,"README.md")).Contains("Test project"),"Description missing from README");
    Program.True(File.ReadAllText(Path.Combine(repo.DirectoryPath,".gitignore")).Contains("obj/"),"Selected ignore template missing");
    Program.True(!File.Exists(Path.Combine(repo.DirectoryPath,"LICENSE")),"Unexpected license file");
    Program.Throws(()=>RepositoryCreation.Create(options,Environment.GetEnvironmentVariable("DQT_TEST_GIT_EXE")));
   });
   Program.Test("discard selected files restores tracked content and saves every original",()=>{using(var f=new Fixture()){
    f.Write("a.txt","before a\n");f.Write("b.txt","before b\n");f.Commit("base");
    f.Write("a.txt","after a\n");f.Write("b.txt","after b\n");f.Write("keep.txt","keep\n");
    string recovery=System.IO.Path.Combine(f.Path+"-recovery",Guid.NewGuid().ToString("N"));
    var result=f.Repo.DiscardWithRecovery(new[]{"a.txt","b.txt"},recovery);
    // Git checkout honors core.autocrlf on Windows; verify restored content
    // while keeping the recovery-copy assertions byte-exact below.
    Program.Equal("before a\n",File.ReadAllText(System.IO.Path.Combine(f.Path,"a.txt")).Replace("\r\n","\n"));
    Program.Equal("before b\n",File.ReadAllText(System.IO.Path.Combine(f.Path,"b.txt")).Replace("\r\n","\n"));
    Program.Equal("after a\n",File.ReadAllText(System.IO.Path.Combine(result.RecoveryDirectory,"a.txt")));
    Program.Equal("after b\n",File.ReadAllText(System.IO.Path.Combine(result.RecoveryDirectory,"b.txt")));
    Program.Equal(0,result.RemainingPaths.Count);Program.Equal("keep\n",File.ReadAllText(System.IO.Path.Combine(f.Path,"keep.txt")));
   }});
   Program.Test("discard handles staged new and untracked files with recovery",()=>{using(var f=new Fixture()){
    f.Write("base.txt","base\n");f.Commit("base");f.Write("new.txt","staged\n");f.Repo.Execute("add","--","new.txt");
    f.Write("new.txt","working\n");f.Write("untracked.txt","new\n");
    var result=f.Repo.DiscardWithRecovery(new[]{"new.txt","untracked.txt"},System.IO.Path.Combine(f.Path+"-recovery",Guid.NewGuid().ToString("N")));
    Program.True(!File.Exists(System.IO.Path.Combine(f.Path,"new.txt")),"Staged addition remained");
    Program.True(!File.Exists(System.IO.Path.Combine(f.Path,"untracked.txt")),"Untracked file remained");
    Program.Equal("working\n",File.ReadAllText(System.IO.Path.Combine(result.RecoveryDirectory,"new.txt")));
    Program.Equal("staged\n",File.ReadAllText(System.IO.Path.Combine(result.RecoveryDirectory,"new.txt.staged")));
    Program.Equal("new\n",File.ReadAllText(System.IO.Path.Combine(result.RecoveryDirectory,"untracked.txt")));
    Program.Equal(0,result.RemainingPaths.Count);
   }});
   Program.Test("discard staged addition before the first commit preserves its recovery copy",()=>{using(var f=new Fixture()){
    f.Write("first.txt","draft\n");f.Repo.Execute("add","--","first.txt");
    var result=f.Repo.DiscardWithRecovery(new[]{"first.txt"},System.IO.Path.Combine(f.Path+"-recovery",Guid.NewGuid().ToString("N")));
    Program.Equal("draft\n",File.ReadAllText(System.IO.Path.Combine(result.RecoveryDirectory,"first.txt")));
    Program.True(!File.Exists(System.IO.Path.Combine(f.Path,"first.txt")),"Initial staged file remained");
    Program.Equal(0,f.Repo.Status().Count);
   }});
   Program.Test("owned process input preserves exact bytes and EOF without adding a BOM",()=>{
    var runner=new GitRunner(System.Reflection.Assembly.GetExecutingAssembly().Location);
    string[] inputs={null,"","Initial\n","ภาษาไทย\n","\uFEFFInitial\n",new string('x',65536)};
    string[] expected={"","","SW5pdGlhbAo=","4Lig4Liy4Lip4Liy4LmE4LiX4LiiCg==","77u/SW5pdGlhbAo=",Convert.ToBase64String(Enumerable.Repeat((byte)0x78,65536).ToArray())};
    for(int i=0;i<inputs.Length;i++){
     var result=runner.Run(Environment.CurrentDirectory,new[]{"--fixture-echo-input"},inputs[i],System.Threading.CancellationToken.None);
     Program.Equal(0,result.ExitCode);Program.Equal(expected[i],result.Output);
    }
   });
   Program.Test("cancellation completes when the child never reads a large input",()=>{
    string root=System.IO.Path.Combine(Environment.CurrentDirectory,"output","process-tests",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
    var runner=new GitRunner(System.Reflection.Assembly.GetExecutingAssembly().Location);
    using(var cancel=new System.Threading.CancellationTokenSource()){
     var task=System.Threading.Tasks.Task.Run(()=>runner.Run(root,new[]{"--fixture-no-read-input"},new string('x',1024*1024),cancel.Token,new System.Collections.Generic.Dictionary<string,string>{{"DQT_PROCESS_FIXTURE",root}}));
     try{Program.True(System.Threading.SpinWait.SpinUntil(()=>File.Exists(System.IO.Path.Combine(root,"ready")),5000),"Input fixture did not start");}
     finally{cancel.Cancel();}
     Program.True(System.Threading.SpinWait.SpinUntil(()=>task.IsCompleted,5000),"Cancelled input write did not finish");
     bool cancelled=false;try{task.GetAwaiter().GetResult();}catch(OperationCanceledException){cancelled=true;}
     Program.True(cancelled,"Expected operation cancellation");
    }
   });
   Program.Test("automatic process timeout is reported separately from user cancellation",()=>{
    string root=System.IO.Path.Combine(Environment.CurrentDirectory,"output","process-tests",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
    var runner=new GitRunner(System.Reflection.Assembly.GetExecutingAssembly().Location){TimeoutMilliseconds=100};
    bool timedOut=false;try{runner.Run(root,new[]{"--fixture-no-read-input"},null,System.Threading.CancellationToken.None,new System.Collections.Generic.Dictionary<string,string>{{"DQT_PROCESS_FIXTURE",root}});}catch(TimeoutException ex){timedOut=ex.Message.Contains("timed out");}
    Program.True(timedOut,"Automatic timeout must not be presented as user cancellation");
   });
   Program.Test("untrusted local clean filter cannot execute while inspecting status",()=>{using(var f=new Fixture()){f.Write("a.txt","base\n");f.Commit("base");f.Repo.Execute("config","filter.dqt.clean","DQT-invalid-clean-filter-fixture");f.Write(".gitattributes","a.txt filter=dqt\n");f.Write("a.txt","changed\n");Program.Throws(()=>f.Repo.Status());Program.Equal("changed\n",File.ReadAllText(System.IO.Path.Combine(f.Path,"a.txt")));}});
   Program.Test("status hides metadata-only worktree changes after clean conversion",()=>{using(var f=new Fixture()){
    string testHost=System.Reflection.Assembly.GetExecutingAssembly().Location.Replace("\\","/");
    f.Repo.Runner.AllowExecutableExtensions=true;
    f.Repo.Execute("config","filter.dqt.clean","\""+testHost+"\" --fixture-clean-phantom");
    f.Write(".gitattributes","a.txt filter=dqt\n");f.Write("a.txt","base\n");f.Commit("base");
    f.Write("a.txt","phantombase\n");
    Program.True(f.Repo.Execute("--no-optional-locks","status","--porcelain").Contains("a.txt"),"Fixture did not create the phantom status");
    Program.Equal("",f.Repo.Execute("diff","--name-only").Trim());
    Program.Equal(0,f.Repo.Status().Count);
   }});
   Program.Test("status preserves real staged worktree untracked and conflict states",()=>{using(var f=new Fixture()){
    f.Write("staged.txt","base\n");f.Write("working.txt","base\n");f.Write("both.txt","base\n");f.Commit("base");
    f.Write("staged.txt","staged\n");f.Repo.Execute("add","--","staged.txt");
    f.Write("working.txt","working\n");
    f.Write("both.txt","staged\n");f.Repo.Execute("add","--","both.txt");f.Write("both.txt","working\n");
    f.Write("untracked.txt","new\n");
    var status=f.Repo.Status().ToDictionary(x=>x.Path,x=>x.State);
    Program.Equal("M ",status["staged.txt"]);Program.Equal(" M",status["working.txt"]);
    Program.Equal("MM",status["both.txt"]);Program.Equal("??",status["untracked.txt"]);
   }});
   Program.Test("cancellation terminates the entire owned process tree",()=>{string root=System.IO.Path.Combine(Environment.CurrentDirectory,"output","process-tests",Guid.NewGuid().ToString("N"));System.IO.Directory.CreateDirectory(root);var runner=new GitRunner(System.Reflection.Assembly.GetExecutingAssembly().Location);using(var cancel=new System.Threading.CancellationTokenSource()){var task=System.Threading.Tasks.Task.Run(()=>runner.Run(root,new[]{"--fixture-parent"},null,cancel.Token,new System.Collections.Generic.Dictionary<string,string>{{"DQT_PROCESS_FIXTURE",root}}));Program.True(System.Threading.SpinWait.SpinUntil(()=>System.IO.File.Exists(System.IO.Path.Combine(root,"ready")),5000),"Child did not start");cancel.Cancel();Program.Throws(()=>task.GetAwaiter().GetResult());System.Threading.Thread.Sleep(1000);Program.True(!System.IO.File.Exists(System.IO.Path.Combine(root,"survived")),"Cancelled helper child continued running");}});
   Program.Test("owned process tree exits when the GITeam owner process terminates",()=>{string root=System.IO.Path.Combine(Environment.CurrentDirectory,"output","process-tests",Guid.NewGuid().ToString("N"));System.IO.Directory.CreateDirectory(root);var info=new System.Diagnostics.ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location,"--fixture-abandon-runner"){UseShellExecute=false,CreateNoWindow=true};info.EnvironmentVariables["DQT_PROCESS_FIXTURE"]=root;using(var owner=System.Diagnostics.Process.Start(info)){Program.True(System.Threading.SpinWait.SpinUntil(()=>System.IO.File.Exists(System.IO.Path.Combine(root,"orphan-ready")),5000),"Owned child did not start");owner.Kill();owner.WaitForExit();}System.Threading.Thread.Sleep(1500);Program.True(!System.IO.File.Exists(System.IO.Path.Combine(root,"orphan-survived")),"ProcessHost continued after its owning application exited");});
   Program.Test("selected commit cannot prematurely finish a resolved merge",()=>{using(var f=new Fixture()){f.Write("a.txt","base\n");f.Write("b.txt","base\n");f.Commit("base");string first=f.Repo.CurrentBranch;f.Repo.Execute("checkout","-b","feature");f.Write("a.txt","feature\n");f.Write("b.txt","incoming\n");f.Commit("feature");f.Repo.Execute("checkout",first);f.Write("a.txt","main\n");f.Commit("main");Program.Throws(()=>f.Repo.Execute("merge","feature"));f.Write("a.txt","resolved\n");f.Repo.Execute("add","--","a.txt");string head=f.Repo.Execute("rev-parse","HEAD");Program.Throws(()=>f.Repo.CommitSelected(new[]{"a.txt"},"wrong subset",""));Program.Equal(head,f.Repo.Execute("rev-parse","HEAD"));f.Repo.Execute("commit","--no-edit");Program.Equal("incoming",f.Repo.Execute("show","HEAD:b.txt").Trim());}});
   Program.Test("selected literal wildcard filename does not commit its sibling",()=>{using(var f=new Fixture()){f.Write("a[1].txt","base\n");f.Write("a1.txt","base\n");f.Commit("base");f.Write("a[1].txt","selected\n");f.Write("a1.txt","not selected\n");f.Repo.CommitSelected(new[]{"a[1].txt"},"one literal file","");Program.Equal("selected",f.Repo.Execute("show","HEAD:a[1].txt").Trim());Program.Equal("base",f.Repo.Execute("show","HEAD:a1.txt").Trim());}});
   Program.Test("status never invokes a repository fsmonitor command",()=>{using(var f=new Fixture()){f.Repo.Execute("config","core.fsmonitor","C:/DQT-invalid-fsmonitor-fixture.exe");var result=f.Repo.TryExecute(new[]{"status","--porcelain"},null,null);Program.Equal(0,result.ExitCode);Program.True(!result.Error.Contains("DQT-invalid-fsmonitor"),"Status attempted external fsmonitor execution");}});
   Program.Test("safe merge supports a clean fast-forward branch",()=>{using(var f=new Fixture()){f.Write("a.txt","base");f.Commit("base");string branch=f.Repo.CurrentBranch;f.Repo.Execute("checkout","-b","feature");f.Write("a.txt","new");f.Commit("feature");f.Repo.Execute("checkout",branch);f.Repo.SafeHistory("merge","feature");Program.Equal("new",f.Repo.Execute("show","HEAD:a.txt").Trim());}});
   Program.Test("empty repository and unicode/option-looking filenames",()=>{using(var f=new Fixture()){Program.Equal(0,f.Repo.History(20).Count);f.Write("-start file.txt","one");f.Write("ภาษาไทย.txt","two");var files=f.Repo.Status();Program.Equal(2,files.Count);Program.True(files.Any(x=>x.Path=="-start file.txt"),"Leading hyphen path lost");f.Repo.CommitSelected(new[]{"-start file.txt","ภาษาไทย.txt"},"Initial","");Program.Equal(0,f.Repo.Status().Count);Program.Equal("Initial",f.Repo.History(5)[0].Subject);}});
   Program.Test("selected commit never sweeps existing staged content",()=>{using(var f=new Fixture()){f.Write("a.txt","base\n");f.Write("b.txt","base\n");f.Commit("base");f.Write("a.txt","selected\n");f.Write("b.txt","staged\n");f.Repo.Execute("add","--","b.txt");f.Repo.CommitSelected(new[]{"a.txt"},"only a","");Program.Equal("base",f.Repo.Execute("show","HEAD:b.txt").Trim());Program.True(f.Repo.Execute("diff","--cached","--","b.txt").Contains("+staged"),"Unrelated index content lost");}});
   Program.Test("partial staged state on unrelated file survives selected commit",()=>{using(var f=new Fixture()){f.Write("a.txt","base\n");f.Write("b.txt","base\n");f.Commit("base");f.Write("b.txt","stage\n");f.Repo.Execute("add","--","b.txt");f.Write("b.txt","working\n");f.Write("a.txt","new\n");f.Repo.CommitSelected(new[]{"a.txt"},"selected","");Program.True(f.Repo.Execute("diff","--cached","--","b.txt").Contains("+stage"),"Stage snapshot changed");Program.True(f.Repo.Execute("diff","--","b.txt").Contains("+working"),"Worktree changed");}});
   Program.Test("rename status carries new path",()=>{using(var f=new Fixture()){f.Write("old.txt","base");f.Commit("base");f.Repo.Execute("mv","old.txt","new name.txt");Program.Equal("new name.txt",f.Repo.Status()[0].Path);}});
   Program.Test("branch merge conflict can abort without losing original branch",()=>{using(var f=new Fixture()){f.Write("a.txt","base\n");f.Commit("base");string first=f.Repo.Execute("branch","--show-current").Trim();f.Repo.Execute("checkout","-b","other");f.Write("a.txt","other\n");f.Commit("other");f.Repo.Execute("checkout",first);f.Write("a.txt","main\n");f.Commit("main");Program.Throws(()=>f.Repo.Execute("merge","other"));Program.True(f.Repo.Status().Any(x=>x.State=="UU"),"Missing conflict");f.Repo.Execute("merge","--abort");Program.Equal(0,f.Repo.Status().Count);}});
   Program.Test("stash and tags preserve working changes",()=>{using(var f=new Fixture()){f.Write("a.txt","base");f.Commit("base");f.Write("a.txt","dirty");f.Repo.Execute("stash","push","--include-untracked","-m","draft");Program.Equal(0,f.Repo.Status().Count);f.Repo.Execute("stash","pop");Program.True(File.ReadAllText(System.IO.Path.Combine(f.Path,"a.txt"))=="dirty","Stash not restored");f.Repo.Execute("tag","v-test");Program.Equal("v-test",f.Repo.Execute("tag","--list").Trim());}});
   Program.Test("local bare remote push fetch and pull work",()=>{using(var f=new Fixture()){f.Write("a.txt","base");f.Commit("base");var remote=f.Path+"-remote";f.Repo.Execute("init","--bare",remote);f.Repo.Execute("remote","add","origin",remote);try{f.Repo.Execute("push","-u","origin","HEAD");f.Repo.Execute("fetch","origin");Program.True(f.Repo.Execute("branch","-r").Contains("origin/"),"No remote tracking ref");f.Repo.Execute("pull","--ff-only");}catch(GitException ex){if(ex.Message.Contains("NtCreateDirectoryObject"))throw new SkipTest("Host sandbox denies MSYS shared namespace; run this transport test on the target machine.");throw;}}});
   Program.Test("invalid summary and empty selection are rejected",()=>{using(var f=new Fixture()){f.Write("a.txt","a");Program.Throws(()=>f.Repo.CommitSelected(new string[0],"message",""));Program.Throws(()=>f.Repo.CommitSelected(new[]{"a.txt"},"",""));}});
   Program.Test("partial patch commits one hunk and keeps other work unstaged",()=>{using(var f=new Fixture()){f.Write("a.txt","one\ntwo\nthree\nfour\nfive\nsix\nseven\neight\nnine\nten\n");f.Commit("base");f.Write("a.txt","ONE\ntwo\nthree\nfour\nfive\nsix\nseven\neight\nnine\nTEN\n");f.Repo.CommitPatch("a.txt","diff --git a/a.txt b/a.txt\n--- a/a.txt\n+++ b/a.txt\n@@ -1 +1 @@\n-one\n+ONE\n","partial","");string committed=f.Repo.Execute("show","HEAD:a.txt");Program.True(committed.StartsWith("ONE\n"),"First hunk missing");Program.True(committed.EndsWith("ten\n"),"Unselected hunk committed");Program.True(f.Repo.Diff("a.txt",false).Contains("+TEN"),"Remaining work lost");}});
   Program.Test("partial patch refuses to overwrite existing staged version",()=>{using(var f=new Fixture()){f.Write("a.txt","base\n");f.Commit("base");f.Write("a.txt","staged\n");f.Repo.Execute("add","--","a.txt");Program.Throws(()=>f.Repo.CommitPatch("a.txt","","partial",""));Program.True(f.Repo.Execute("diff","--cached").Contains("+staged"),"Index changed on rejection");}});
   Program.Test("history reset makes a recovery ref and keeps discarded commit reachable",()=>{using(var f=new Fixture()){f.Write("a.txt","one");f.Commit("one");string old=f.Repo.Execute("rev-parse","HEAD").Trim();f.Write("a.txt","two");f.Commit("two");string newer=f.Repo.Execute("rev-parse","HEAD").Trim();f.Repo.SafeHistory("reset",old);Program.Equal(old,f.Repo.Execute("rev-parse","HEAD").Trim());Program.True(f.Repo.Execute("for-each-ref","--format=%(objectname)","refs/dqt/recovery").Contains(newer),"No recovery ref");Program.Equal("two",File.ReadAllText(System.IO.Path.Combine(f.Path,"a.txt")));}});
  }
 }
}
