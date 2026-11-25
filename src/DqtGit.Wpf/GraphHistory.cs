using System;
using System.Collections.Generic;
using System.Linq;
using DqtGit.Core;

namespace DqtGit.Wpf {
 public sealed class GraphHistoryRow {
  public CommitInfo Commit {get;set;}
  public string Caption {get;set;}
  public string[] Before {get;set;}
  public string[] After {get;set;}
  public int[] BeforeColors {get;set;}
  public int[] AfterColors {get;set;}
  public string[] Parents {get;set;}
  public int Column {get;set;}
  public int NodeColor {get;set;}
 }

 // Use the WinForms graph's parent-based lane ordering so merges join actual parents.
 public static class GraphHistory {
  public static List<GraphHistoryRow> Load(GitRepository repo,int limit,bool remote) {
   if(!repo.HasHead)return new List<GraphHistoryRow>();
   var args=new List<string>{"log","--topo-order","--color=never","--decorate=short","-"+Math.Max(1,Math.Min(limit,2000)),
    "--format=%H%x1f%P%x1f%s%x1f%an%x1f%aI%x1f%D","HEAD","--branches","--tags"};
   if(remote)args.Add("--remotes");
   return Parse(repo.Execute(args.ToArray()));
  }

  public static List<GraphHistoryRow> Parse(string output) {
   var rows=new List<GraphHistoryRow>();var lanes=new List<string>();
   var laneColors=new Dictionary<string,int>(StringComparer.Ordinal);int nextColor=0;
   foreach(string raw in (output??"").Replace("\r\n","\n").Split('\n')) {
    string[] parts=raw.TrimEnd('\r').Split('\u001f');
    if(parts.Length<6||parts[0].Length!=40||!parts[0].All(Uri.IsHexDigit))continue;
    string sha=parts[0];
    var parents=parts[1].Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
    int column=lanes.IndexOf(sha);
    if(column<0){column=lanes.Count;lanes.Add(sha);laneColors[sha]=nextColor++;}
    var before=lanes.ToArray();var beforeColors=before.Select(x=>laneColors[x]).ToArray();
    int nodeColor=laneColors[sha];lanes.RemoveAt(column);
    int insert=column;
    for(int i=0;i<parents.Length;i++)if(!lanes.Contains(parents[i])) {
     lanes.Insert(Math.Min(insert++,lanes.Count),parents[i]);laneColors[parents[i]]=i==0?nodeColor:nextColor++;
    }
    var after=lanes.ToArray();
    var commit=new CommitInfo { Sha=sha,Subject=parts[2],Author=parts[3],Date=parts[4] };
    rows.Add(new GraphHistoryRow { Commit=commit,Parents=parents,Before=before,BeforeColors=beforeColors,
     After=after,AfterColors=after.Select(x=>laneColors[x]).ToArray(),Column=column,NodeColor=nodeColor,
     Caption=commit.Subject+"  "+sha.Substring(0,7)+(string.IsNullOrWhiteSpace(parts[5])?"":"  ["+parts[5]+"]") });
   }
   return rows;
  }
 }
}
