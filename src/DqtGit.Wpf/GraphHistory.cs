using System;
using System.Collections.Generic;
using System.Linq;
using DqtGit.Core;

namespace DqtGit.Wpf {
 public sealed class GraphHistoryRow {
  public string Lines {get;set;}
  public CommitInfo Commit {get;set;}
  public string Caption {get;set;}
 }

 // Git itself chooses the topology and lane order, including crossings and merges.
 public static class GraphHistory {
  public static List<GraphHistoryRow> Load(GitRepository repo,int limit,bool remote) {
   if(!repo.HasHead)return new List<GraphHistoryRow>();
   var args=new List<string>{"log","--graph","--topo-order","--color=never","--decorate=short","-"+Math.Max(1,Math.Min(limit,2000)),"--format=%H%x1f%s%x1f%an%x1f%aI%x1f%D","HEAD","--branches","--tags"};
   if(remote)args.Add("--remotes");
   return Parse(repo.Execute(args.ToArray()));
  }

  public static List<GraphHistoryRow> Parse(string output) {
   var rows=new List<GraphHistoryRow>();
   foreach(string raw in (output??"").Replace("\r\n","\n").Split('\n')) {
    if(raw.Length==0)continue;
    int delimiter=raw.IndexOf('\u001f');
    if(delimiter<0) {rows.Add(new GraphHistoryRow { Lines=raw });continue;}
    int shaStart=delimiter-40;
    if(shaStart<0||!raw.Substring(shaStart,40).All(Uri.IsHexDigit))continue;
    string[] parts=raw.Substring(shaStart).Split('\u001f');
    if(parts.Length<5)continue;
    var commit=new CommitInfo {Sha=parts[0],Subject=parts[1],Author=parts[2],Date=parts[3]};
    string[] labels=parts[4].Split(new[]{", "},StringSplitOptions.RemoveEmptyEntries);
    rows.Add(new GraphHistoryRow { Lines=raw.Substring(0,shaStart),Commit=commit,Caption=commit.Subject+"  "+commit.Sha.Substring(0,7)+(labels.Length==0?"":"  ["+string.Join(", ",labels)+"]") });
   }
   return rows;
  }
 }
}
