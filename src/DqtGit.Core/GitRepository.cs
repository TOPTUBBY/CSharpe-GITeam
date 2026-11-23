using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
namespace DqtGit.Core {
 public sealed class ChangedFile {
  public string Path {get;set;} public string State {get;set;} public string OriginalPath {get;set;}
  public bool IsConflict {get{return State.Contains("U")||State=="AA"||State=="DD";}}
  public override string ToString(){return State+"  "+Path;}
 }
 public sealed class CommitInfo {
  public string Sha {get;set;} public string Subject {get;set;} public string Author {get;set;} public string Date {get;set;}
  public string[] Parents {get;set;} public string[] Labels {get;set;}
  public override string ToString(){return Sha.Substring(0,7)+"  "+Subject+"  ("+Author+")";}
 }
 public sealed class HistoryDetail {public string Text {get;set;}public string[] Files {get;set;}}
 public sealed class DiscardResult {
  public string RecoveryDirectory {get;set;}
  public List<string> RemainingPaths {get;set;}
 }
 public sealed class ConflictPreview {
  public string Path {get;set;} public string State {get;set;}
  public string Base {get;set;} public string Ours {get;set;} public string Theirs {get;set;} public string Working {get;set;}
  public bool HasOurs {get;set;} public bool HasTheirs {get;set;}
 }
 public sealed class GitRepository {
  static readonly ConcurrentDictionary<string,object> Locks=new ConcurrentDictionary<string,object>(StringComparer.OrdinalIgnoreCase);
  public string DirectoryPath {get;private set;} public GitRunner Runner {get;private set;}
  public CancellationToken Cancellation {get;set;} public IDictionary<string,string> NetworkEnvironment {get;set;}
  object Gate {get{return Locks.GetOrAdd(DirectoryPath,x=>new object());}}
  public GitRepository(string path):this(path,null){}
  public GitRepository(string path,string git){DirectoryPath=Path.GetFullPath(path);Runner=new GitRunner(git);}
  public static GitRepository Create(string path){return Create(path,null);}
  public static GitRepository Create(string path,string gitPath){Directory.CreateDirectory(path);var r=new GitRepository(path,gitPath);r.Execute("init");return r;}
  public static GitRepository Clone(string url,string path,GitRunner runner,IDictionary<string,string> environment,CancellationToken cancel){return Clone(url,path,runner,environment,cancel,null);}
  public static GitRepository Clone(string url,string path,GitRunner runner,IDictionary<string,string> environment,CancellationToken cancel,Action<string> progress){
   ValidateRemote(url);string parent=Path.GetDirectoryName(Path.GetFullPath(path));Directory.CreateDirectory(parent);
   runner.TimeoutMilliseconds=Math.Max(runner.TimeoutMilliseconds,GitRunner.NetworkTimeoutMilliseconds);
   var result=runner.Run(parent,new[]{"-c","credential.helper=","-c","credential.useHttpPath=true","-c","http.followRedirects=false","clone","--progress","--",url,Path.GetFullPath(path)},null,cancel,environment,progress);
   if(result.ExitCode!=0)throw new GitException(result);return new GitRepository(path,runner.ExecutablePath);
  }
  public static void ValidateRemote(string url){
   Uri uri;
   if(Uri.TryCreate(url,UriKind.Absolute,out uri)&&(uri.Scheme=="http"||uri.Scheme=="https"))
    if(!string.IsNullOrEmpty(uri.UserInfo)||!string.IsNullOrEmpty(uri.Query)||!string.IsNullOrEmpty(uri.Fragment))throw new ArgumentException("Remote URL must not contain credentials, query strings or fragments.");
   if(string.IsNullOrWhiteSpace(url)||url.StartsWith("-")||url.IndexOf('\0')>=0)throw new ArgumentException("Invalid remote URL.");
  }
  public GitResult TryExecute(IEnumerable<string> args,string input,IDictionary<string,string> env){lock(Gate){return Runner.Run(DirectoryPath,args,input,Cancellation,env);}}
  public string Execute(params string[] args){var r=TryExecute(args,null,null);if(r.ExitCode!=0)throw new GitException(r);return r.Output;}
  GitResult RunNetwork(IEnumerable<string> args,Action<string> progress){
   lock(Gate){
    int timeout=Runner.TimeoutMilliseconds;Runner.TimeoutMilliseconds=Math.Max(timeout,GitRunner.NetworkTimeoutMilliseconds);
    try{return Runner.Run(DirectoryPath,new[]{"-c","credential.helper=","-c","credential.useHttpPath=true","-c","http.followRedirects=false"}.Concat(args),null,Cancellation,NetworkEnvironment,progress);}
    finally{Runner.TimeoutMilliseconds=timeout;}
   }
  }
  public string Network(params string[] args){var r=RunNetwork(args,null);if(r.ExitCode!=0)throw new GitException(r);return r.Output+r.Error;}
  public string NetworkWithProgress(IEnumerable<string> args,Action<string> progress){
   var result=RunNetwork(args,progress);
   if(result.ExitCode!=0)throw new GitException(result);
   return result.Output+result.Error;
  }
  public bool HasHead {get{return TryExecute(new[]{"rev-parse","--verify","HEAD"},null,null).ExitCode==0;}}
  public string CurrentBranch {get{return Execute("branch","--show-current").Trim();}}
  public string ValidatePublishReady(){
   if(!HasHead)throw new InvalidOperationException("Commit at least one file before publishing. Your Gitea repository has not been created.");
   string branch=CurrentBranch;
   if(string.IsNullOrWhiteSpace(branch))throw new InvalidOperationException("Switch to a local branch before publishing. Detached HEAD cannot be pushed as a branch.");
   if(Execute("remote").Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Any(x=>string.Equals(x.Trim(),"origin",StringComparison.Ordinal)))
    throw new InvalidOperationException("Origin already exists. Use Git actions > Set origin URL to change it, or Push to the existing remote.");
   return branch;
  }
  public List<ChangedFile> Status(){
   var fields=Execute("--no-optional-locks","-c","core.quotepath=false","status","--porcelain=v1","-z","--untracked-files=all").Split('\0');var result=new List<ChangedFile>();
   for(int i=0;i<fields.Length;i++){
    if(fields[i].Length<4)continue;var f=new ChangedFile{State=fields[i].Substring(0,2),Path=fields[i].Substring(3)};
    if(f.State.Contains("R")||f.State.Contains("C")){if(++i<fields.Length)f.OriginalPath=fields[i];}
    result.Add(f);
   }
   // Porcelain status can retain a worktree-only M when file metadata differs
   // even though Git's clean conversion produces the same content as the index.
   // Reconcile only the worktree column; staged, untracked and conflicted states
   // remain authoritative.
   if(result.Any(x=>x.State.Length>1&&x.State[1]!=' '&&x.State[1]!='?'&&!x.IsConflict)){
    var changed=new HashSet<string>(
     Execute("-c","core.quotepath=false","diff","--no-ext-diff","--no-textconv","--ignore-submodules=none","--name-only","-z","--")
      .Split(new[]{'\0'},StringSplitOptions.RemoveEmptyEntries),StringComparer.Ordinal);
    foreach(var file in result.Where(x=>x.State.Length>1&&x.State[1]!=' '&&x.State[1]!='?'&&!x.IsConflict))
     if(!changed.Contains(file.Path))file.State=file.State[0]+" ";
    result.RemoveAll(x=>x.State=="  ");
   }
   return result;
  }
  public string Diff(string path,bool staged){
   return Diff(path,staged,false,3);
  }
  public string Diff(string path,bool staged,bool hideWhitespace,int contextLines){
   if(contextLines!=3&&contextLines!=20)throw new ArgumentOutOfRangeException("contextLines");
   var args=new List<string>{"diff","--no-ext-diff","--no-textconv","--no-color"};
   args.Add("--unified="+contextLines);
   if(hideWhitespace)args.Add("--ignore-all-space");
   if(staged)args.Add("--cached");else if(HasHead)args.Add("HEAD");args.Add("--");args.Add(ValidatePath(path));string diff=Execute(args.ToArray());
   if(string.IsNullOrEmpty(diff)&&File.Exists(Path.Combine(DirectoryPath,path))&&Status().Any(x=>x.Path==path&&x.State=="??")){
    var info=new FileInfo(Path.Combine(DirectoryPath,path));if(info.Length>1024*1024)return "Untracked file exceeds preview limit. Open in your editor.";
    var bytes=File.ReadAllBytes(info.FullName);if(bytes.Contains((byte)0))return "Binary/untracked file. Open externally for preview.";
    diff="Untracked file: "+path+"\n\n"+Encoding.UTF8.GetString(bytes);
   }return diff;
  }
  public DiscardResult DiscardWithRecovery(IEnumerable<string> paths,string recoveryDirectory){
   lock(Gate){
    if(paths==null)throw new ArgumentNullException("paths");
    var chosen=paths.Select(ValidatePath).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    if(chosen.Count==0)throw new ArgumentException("Select at least one changed file.","paths");
    if(string.IsNullOrWhiteSpace(recoveryDirectory))throw new ArgumentException("Recovery folder is required.","recoveryDirectory");
    var current=Status().ToDictionary(x=>x.Path,StringComparer.OrdinalIgnoreCase);
    foreach(string path in chosen){
     ChangedFile change;
     if(!current.TryGetValue(path,out change))throw new InvalidOperationException("The selected file is no longer changed: "+path);
     if(change.OriginalPath!=null||change.IsConflict)throw new InvalidOperationException("Resolve renames and conflicts outside Discard: "+path);
     string full=Path.GetFullPath(Path.Combine(DirectoryPath,path));
     if(Directory.Exists(full))throw new InvalidOperationException("Discard of a submodule or directory requires an external Git client: "+path);
     string boundary=DirectoryPath.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
     for(string part=full;part!=null&&!string.Equals(part.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar),boundary,StringComparison.OrdinalIgnoreCase);part=Path.GetDirectoryName(part)){
      if(File.Exists(part)||Directory.Exists(part))
       if((File.GetAttributes(part)&FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException("Discard of linked files or directories requires an external Git client: "+path);
     }
    }
    string root=Path.GetFullPath(recoveryDirectory);
    // Preserve every worktree file and staged snapshot before changing any file.
    foreach(string path in chosen){
     string full=Path.Combine(DirectoryPath,path),saved=Path.Combine(root,path);
     Directory.CreateDirectory(Path.GetDirectoryName(saved));
     if(File.Exists(full))File.Copy(full,saved);
     if(current[path].State[0]!=' '&&current[path].State[0]!='?'){
      var staged=TryExecute(new[]{"show",":"+path},null,null);
      if(staged.ExitCode==0)File.WriteAllBytes(saved+".staged",staged.Bytes);
     }
    }
    var headPaths=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    bool hasHead=HasHead;
    if(hasHead){
     var query=new[]{"ls-tree","-r","-z","--name-only","HEAD","--"}.Concat(chosen).ToArray();
     foreach(string path in Execute(query).Split(new[]{'\0'},StringSplitOptions.RemoveEmptyEntries))headPaths.Add(path);
    }
    var tracked=chosen.Where(headPaths.Contains).ToArray();
    if(tracked.Length>0)Execute(new[]{"restore","--source=HEAD","--staged","--worktree","--"}.Concat(tracked).ToArray());
    var added=chosen.Where(x=>!headPaths.Contains(x)&&current[x].State!="??").ToArray();
    if(added.Length>0){
     if(hasHead)Execute(new[]{"restore","--staged","--"}.Concat(added).ToArray());
     else Execute(new[]{"rm","--cached","--force","--"}.Concat(added).ToArray());
    }
    foreach(string path in chosen.Where(x=>!headPaths.Contains(x))){
     string full=Path.Combine(DirectoryPath,path);if(File.Exists(full))File.Delete(full);
    }
    var remaining=new HashSet<string>(Status().Select(x=>x.Path),StringComparer.OrdinalIgnoreCase);
    return new DiscardResult{RecoveryDirectory=root,RemainingPaths=chosen.Where(remaining.Contains).ToList()};
   }
  }
  public string ValidatePath(string path){
   if(string.IsNullOrEmpty(path)||Path.IsPathRooted(path)||path.IndexOf('\0')>=0)throw new ArgumentException("Expected a repository-relative path.");
   var full=Path.GetFullPath(Path.Combine(DirectoryPath,path));
   if(!full.StartsWith(DirectoryPath.TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Path leaves repository.");
   return path;
  }
  // Keep the worktree and both index stages before replacing or staging a conflicted file.
  public ConflictPreview PreviewConflict(string path){
   lock(Gate){
    path=ValidatePath(path);
    var file=Status().FirstOrDefault(x=>string.Equals(x.Path,path,StringComparison.Ordinal));
    if(file==null||!file.IsConflict)throw new InvalidOperationException("This file no longer has a conflict. Refresh the repository.");
    string full=Path.GetFullPath(Path.Combine(DirectoryPath,path));
    string boundary=DirectoryPath.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
    for(string part=full;part!=null&&!string.Equals(part.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar),boundary,StringComparison.OrdinalIgnoreCase);part=Path.GetDirectoryName(part))
     if((File.Exists(part)||Directory.Exists(part))&&(File.GetAttributes(part)&FileAttributes.ReparsePoint)!=0)
      throw new InvalidOperationException("Inspect linked files outside the application: "+path);
    var ours=TryExecute(new[]{"show",":2:"+path},null,null);
    var theirs=TryExecute(new[]{"show",":3:"+path},null,null);
    var original=TryExecute(new[]{"show",":1:"+path},null,null);
    string working="[File absent in working tree]";
    if(File.Exists(full))working=new FileInfo(full).Length>256*1024?"[File exceeds 256 KiB preview limit. Open in an editor to inspect it.]":ConflictText(File.ReadAllBytes(full));
    return new ConflictPreview{Path=path,State=file.State,Base=ConflictText(original.ExitCode==0?original.Bytes:null),Ours=ConflictText(ours.ExitCode==0?ours.Bytes:null),Theirs=ConflictText(theirs.ExitCode==0?theirs.Bytes:null),Working=working,HasOurs=ours.ExitCode==0,HasTheirs=theirs.ExitCode==0};
   }
  }
  static string ConflictText(byte[] data){
   if(data==null)return "[This side has no file]";
   if(data.Length>256*1024)return "[File exceeds 256 KiB preview limit. Open in an editor to inspect it.]";
   if(Array.IndexOf(data,(byte)0)>=0)return "[Binary file. Open externally to inspect it.]";
   try{return new UTF8Encoding(false,true).GetString(data);}
   catch(DecoderFallbackException){return "[Non-UTF-8 text. Open externally to inspect it.]";}
  }
  public string OperationInProgress(){
   string directory=Execute("rev-parse","--absolute-git-dir").Trim();
   if(Directory.Exists(Path.Combine(directory,"rebase-merge"))||Directory.Exists(Path.Combine(directory,"rebase-apply")))return "rebase";
   if(File.Exists(Path.Combine(directory,"MERGE_HEAD")))return "merge";
   if(File.Exists(Path.Combine(directory,"CHERRY_PICK_HEAD")))return "cherry-pick";
   if(File.Exists(Path.Combine(directory,"REVERT_HEAD")))return "revert";
   return null;
  }
  public string[] StashReferences(){return Execute("stash","list","--format=%gd").Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);}
  public string ValidStash(string reference){
   string chosen=string.IsNullOrWhiteSpace(reference)?"stash@{0}":reference.Trim();
   if(!StashReferences().Contains(chosen,StringComparer.Ordinal))throw new ArgumentException("Select an existing stash reference from Show stashes.");
   return chosen;
  }
  public string StashPreview(string reference){
   string chosen=ValidStash(reference);
   string summary=Execute("stash","show","--stat",chosen);
   string patch=Execute("stash","show","--patch","--no-ext-diff","--no-textconv","--no-color",chosen);
   if(patch.Length>256*1024)patch=patch.Substring(0,256*1024)+"\n[Preview truncated. Inspect this stash with Git before applying.]";
   return chosen+"\n\n"+summary+"\n"+patch;
  }
  public string ApplyStashWithIndex(string reference){return Execute("stash","apply","--index",ValidStash(reference));}
  public static string ValidateTagName(string name){
   if(string.IsNullOrWhiteSpace(name)||name!=name.Trim()||name.StartsWith("-",StringComparison.Ordinal)||name.IndexOfAny(new[]{'\r','\n','\0'})>=0)throw new ArgumentException("Enter a valid tag name.");
   return name;
  }
  public string TrackLfs(string pattern){
   if(string.IsNullOrWhiteSpace(pattern)||pattern!=pattern.Trim()||pattern.StartsWith("-",StringComparison.Ordinal)||pattern.IndexOfAny(new[]{'\r','\n','\0'})>=0)throw new ArgumentException("Enter a file pattern such as *.bin.");
   string result=Execute("lfs","track","--",pattern);
   return result+"\nReview and commit .gitattributes before pushing LFS files.";
  }
  public string ResolveConflict(string path,string choice,string recoveryDirectory){
   lock(Gate){
    path=ValidatePath(path);
    if(choice!="ours"&&choice!="theirs"&&choice!="stage")throw new ArgumentException("Choose ours, theirs, or stage.","choice");
    var file=Status().FirstOrDefault(x=>string.Equals(x.Path,path,StringComparison.Ordinal));
    if(file==null||!file.IsConflict)throw new InvalidOperationException("This file no longer has a conflict. Refresh and select a conflicted file.");
    if(string.IsNullOrWhiteSpace(recoveryDirectory))throw new ArgumentException("Recovery folder is required.","recoveryDirectory");
    string full=Path.GetFullPath(Path.Combine(DirectoryPath,path));
    string boundary=DirectoryPath.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
    for(string part=full;part!=null&&!string.Equals(part.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar),boundary,StringComparison.OrdinalIgnoreCase);part=Path.GetDirectoryName(part)){
     if(File.Exists(part)||Directory.Exists(part))
      if((File.GetAttributes(part)&FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException("Resolve linked files outside the application: "+path);
    }
    if(Directory.Exists(full))throw new InvalidOperationException("Resolve submodules outside the application: "+path);
    string saved=Path.Combine(Path.GetFullPath(recoveryDirectory),path);
    Directory.CreateDirectory(Path.GetDirectoryName(saved));
    if(File.Exists(full))File.Copy(full,saved,true);
    foreach(int stage in new[]{1,2,3}){
     var version=TryExecute(new[]{"show",":"+stage+":"+path},null,null);
     if(version.ExitCode==0)File.WriteAllBytes(saved+".stage"+stage,version.Bytes);
    }
    if(choice=="stage")Checked(new[]{"add","--pathspec-from-file=-","--pathspec-file-nul"},PathspecInput(new[]{path}),null);
    else Checked(new[]{"checkout","--"+choice,"--pathspec-from-file=-","--pathspec-file-nul"},PathspecInput(new[]{path}),null);
    return Path.GetFullPath(recoveryDirectory);
   }
  }
  public string CommitSelected(IEnumerable<string> paths,string summary,string body){return CommitSelected(paths,summary,body,null);}
  public string CommitSelected(IEnumerable<string> paths,string summary,string body,Action<int,int,string> progress){
   lock(Gate){
    EnsureOrdinaryCommit();
    var chosen=paths.Select(ValidatePath).Distinct().ToList();
    if(chosen.Count==0||string.IsNullOrWhiteSpace(summary))throw new ArgumentException("Select files and enter a commit summary.");
    var status=Status();if(status.Any(x=>x.IsConflict))throw new InvalidOperationException("Resolve conflicts before committing.");
    var renames=status.Where(x=>x.OriginalPath!=null).ToDictionary(x=>x.Path,x=>x.OriginalPath);
    int total=chosen.Count;
    if(progress!=null)progress(0,total,"Preparing selected files");
    var resetPaths=new List<string>(chosen);
    foreach(string path in chosen){string original;if(renames.TryGetValue(path,out original))resetPaths.Add(ValidatePath(original));}
    return WithAlternateIndex(summary,body,env=>{
     if(progress==null)Checked(new[]{"add","-A","--pathspec-from-file=-","--pathspec-file-nul"},PathspecInput(resetPaths),env);
     else for(int start=0;start<total;start+=128){
      var selectedBatch=chosen.Skip(start).Take(128).ToList();var batch=new List<string>(selectedBatch);
      foreach(string path in selectedBatch){string original;if(renames.TryGetValue(path,out original))batch.Add(ValidatePath(original));}
      Checked(new[]{"add","-A","--pathspec-from-file=-","--pathspec-file-nul"},PathspecInput(batch),env);
      progress(Math.Min(total,start+128),total,"Preparing selected files");
     }
    },resetPaths,progress==null?null:(Action<string>)(phase=>progress(total,total,phase)));
   }
  }
  string WithAlternateIndex(string summary,string body,Action<IDictionary<string,string>> stage,List<string> resetPaths,Action<string> progress=null){
   string index=Path.Combine(Execute("rev-parse","--absolute-git-dir").Trim(),"dqt-index-"+Guid.NewGuid().ToString("N"));var env=new Dictionary<string,string>{{"GIT_INDEX_FILE",index}};
   try{
    Checked(HasHead?new[]{"read-tree","HEAD"}:new[]{"read-tree","--empty"},null,env);stage(env);
    var diff=TryExecute(new[]{"diff","--cached","--quiet"},null,env);
    if(diff.ExitCode==0)throw new InvalidOperationException("No selected changes to commit.");if(diff.ExitCode!=1)throw new GitException(diff);
    if(progress!=null)progress("Creating commit");
    Checked(new[]{"commit","--file=-"},summary.Trim()+(string.IsNullOrWhiteSpace(body)?"\n":"\n\n"+body+"\n"),env);
    if(progress!=null)progress("Updating index");
    string sha=Execute("rev-parse","HEAD").Trim();Checked(new[]{"reset","-q","HEAD","--pathspec-from-file=-","--pathspec-file-nul"},PathspecInput(resetPaths),null);return sha;
   }finally{if(File.Exists(index))File.Delete(index);if(File.Exists(index+".lock"))File.Delete(index+".lock");}
  }
  static string PathspecInput(IEnumerable<string> paths){return string.Join("\0",paths)+"\0";}
  void Checked(string[] args,string input,IDictionary<string,string> env){var r=TryExecute(args,input,env);if(r.ExitCode!=0)throw new GitException(r);}
  public List<CommitInfo> History(int limit){
   if(!HasHead)return new List<CommitInfo>();var fields=Execute("log","-"+Math.Max(1,Math.Min(limit,2000)),"--format=%H%x00%s%x00%an%x00%aI%x00").Split('\0');var result=new List<CommitInfo>();
   for(int i=0;i+3<fields.Length;i+=4)result.Add(new CommitInfo{Sha=fields[i].Trim(),Subject=fields[i+1],Author=fields[i+2],Date=fields[i+3]});return result;
  }
  public List<CommitInfo> GraphHistory(int limit,bool remote){
   if(!HasHead)return new List<CommitInfo>();
   var args=new List<string>{"log","--topo-order","--decorate=full","-"+Math.Max(1,Math.Min(limit,2000)),"--format=%H%x00%s%x00%an%x00%aI%x00%P%x00%D%x00","HEAD","--branches","--tags"};
   if(remote)args.Add("--remotes");
   var fields=Execute(args.ToArray()).Split('\0');var commits=new List<CommitInfo>();
   for(int i=0;i+5<fields.Length;i+=6){
    string sha=fields[i].Trim();if(sha.Length!=40)continue;
    string[] labels=fields[i+5].Split(new[]{", "},StringSplitOptions.RemoveEmptyEntries)
     .Select(x=>x.Trim()).Where(x=>x=="HEAD"||x.StartsWith("HEAD -> ")||x.StartsWith("refs/heads/")||(remote&&x.StartsWith("refs/remotes/"))||x.StartsWith("tag: refs/tags/"))
     .Select(x=>x.StartsWith("HEAD -> ")?"HEAD → "+x.Substring(8).Replace("refs/heads/",""):x.StartsWith("tag: refs/tags/")?x.Substring(15):x.Replace("refs/heads/","").Replace("refs/remotes/","")).ToArray();
    commits.Add(new CommitInfo{Sha=sha,Subject=fields[i+1],Author=fields[i+2],Date=fields[i+3],Parents=fields[i+4].Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries),Labels=labels});
   }
   return commits;
  }
  public HistoryDetail LoadHistoryDetail(string sha){
   if(string.IsNullOrWhiteSpace(sha)||sha.Length!=40||sha.Any(c=>!Uri.IsHexDigit(c)))throw new ArgumentException("Select a valid commit.");
   string text=Execute("show","--no-patch","--format=fuller",sha);
   string files=Execute("diff-tree","--root","--no-commit-id","--name-only","-z","-r",sha);
   return new HistoryDetail{Text=text,Files=files.Split(new[]{'\0'},StringSplitOptions.RemoveEmptyEntries)};
  }
  public string CommitPatch(string path,string patch,string summary,string body){
   lock(Gate){
    EnsureOrdinaryCommit();
    ValidatePath(path);if(!HasHead||string.IsNullOrWhiteSpace(summary))throw new InvalidOperationException("A partial commit requires an existing commit and summary.");
    if(Status().Any(x=>x.IsConflict))throw new InvalidOperationException("Resolve conflicts first.");
    if(!string.IsNullOrWhiteSpace(Execute("diff","--cached","--name-only","--",path)))throw new InvalidOperationException("Unstage this file before a partial commit. Its staged snapshot has been preserved.");
    if(string.IsNullOrWhiteSpace(patch))throw new ArgumentException("Select a patch.");
    return WithAlternateIndex(summary,body,env=>{
     var check=TryExecute(new[]{"apply","--numstat","-z"},patch,env);if(check.ExitCode!=0)throw new GitException(check);
     var entries=check.Output.Split(new[]{'\0'},StringSplitOptions.RemoveEmptyEntries);
     if(entries.Length!=1||!entries[0].EndsWith("\t"+path,StringComparison.Ordinal))throw new ArgumentException("Partial patch must change only the selected file.");
     Checked(new[]{"apply","--cached","--unidiff-zero","--whitespace=nowarn"},patch,env);
    },new List<string>{path});
   }
  }
  public string SafeHistory(string operation,string target){
   lock(Gate){
    if(Status().Count>0)throw new InvalidOperationException("Commit or stash all changes before modifying history.");
    if(!new[]{"reset","revert","cherry-pick","rebase","merge"}.Contains(operation))throw new ArgumentException("Unknown history operation.");
    if(string.IsNullOrWhiteSpace(target)||target.StartsWith("-"))throw new ArgumentException("Select a valid commit or branch.");
    string sha=Execute("rev-parse","--verify","--end-of-options",target+"^{commit}").Trim();
    Execute("update-ref","refs/dqt/recovery/"+DateTime.UtcNow.ToString("yyyyMMddHHmmss")+"-"+Guid.NewGuid().ToString("N"),Execute("rev-parse","HEAD").Trim());
    return operation=="reset"?Execute("reset","--mixed",sha):Execute(operation,sha);
   }
  }
  void EnsureOrdinaryCommit(){
   string directory=Execute("rev-parse","--absolute-git-dir").Trim();
   if(new[]{"MERGE_HEAD","CHERRY_PICK_HEAD","REVERT_HEAD","rebase-merge","rebase-apply","sequencer"}.Any(name=>File.Exists(Path.Combine(directory,name))||Directory.Exists(Path.Combine(directory,name))))
    throw new InvalidOperationException("A merge, rebase or cherry-pick is in progress. Stage resolved files, then use the matching Continue action. Selected/partial commits cannot finish this operation.");
  }
  public List<string> Branches(){return Execute("for-each-ref","--format=%(refname:short)","refs/heads").Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).ToList();}
 }
}
