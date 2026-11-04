using System;
using System.Globalization;
using System.Text.RegularExpressions;
namespace DqtGit.Core {
 public sealed class GitTransferProgress {
  static readonly Regex Line=new Regex(@"^(?:remote:\s*)?(Counting objects|Compressing objects|Writing objects|Receiving objects|Resolving deltas):\s*\d+%\s*\((\d+)/(\d+)\)",RegexOptions.Compiled|RegexOptions.IgnoreCase);
  public string Phase {get;private set;}
  public int Completed {get;private set;}
  public int Total {get;private set;}
  public string Unit {get{return Phase.IndexOf("deltas",StringComparison.OrdinalIgnoreCase)>=0?"deltas":"objects";}}
  public double Percent {get{return Total==0?0:100.0*Completed/Total;}}
  public string Display {get{return Phase+": "+Completed+"/"+Total+" "+Unit+" ("+Percent.ToString("F1",CultureInfo.InvariantCulture)+"%)";}}
  public static bool TryParse(string text,out GitTransferProgress progress){
   progress=null;var match=Line.Match(text??"");if(!match.Success)return false;
   int completed,total;
   if(!int.TryParse(match.Groups[2].Value,out completed)||!int.TryParse(match.Groups[3].Value,out total)||total<=0||completed>total)return false;
   progress=new GitTransferProgress{Phase=match.Groups[1].Value,Completed=completed,Total=total};return true;
  }
 }
}
