using System;
using System.Globalization;
namespace DqtGit.Core {
 public sealed class RepositoryTracking {
  public int Ahead {get;private set;}
  public int Behind {get;private set;}
  public bool HasUpstream {get;private set;}
  public string Label {get{
   if(!HasUpstream)return "No upstream";
   if(Ahead==0&&Behind==0)return "Up to date";
   if(Ahead>0&&Behind>0)return "Pull "+Behind+" / Push "+Ahead;
   return Behind>0?"Pull "+Behind:"Push "+Ahead;
  }}
  public static RepositoryTracking Parse(string counts){
   if(string.IsNullOrWhiteSpace(counts))return new RepositoryTracking();
   string[] parts=counts.Trim().Split(new[]{' ','\t','\r','\n'},StringSplitOptions.RemoveEmptyEntries);
   int ahead,behind;
   if(parts.Length!=2||!int.TryParse(parts[0],NumberStyles.None,CultureInfo.InvariantCulture,out ahead)||!int.TryParse(parts[1],NumberStyles.None,CultureInfo.InvariantCulture,out behind))throw new FormatException("Git tracking counts are invalid.");
   return new RepositoryTracking{Ahead=ahead,Behind=behind,HasUpstream=true};
  }
 }
}
