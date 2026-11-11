using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
namespace DqtGit.Core {
 public sealed class GiteaUser {public string login;public string full_name;public string email;}
 public sealed class GiteaOrganization {public string name;public string username;public string full_name;public string Login {get{return !string.IsNullOrWhiteSpace(name)?name:username;}}public override string ToString(){return string.IsNullOrWhiteSpace(full_name)?Login:full_name+" ("+Login+")";}}
 public sealed class GiteaOrganizationPermissions {public bool can_create_repository;}
 public sealed class GiteaRepository {public string name;public string full_name;public string clone_url;public string html_url;public string default_branch;public override string ToString(){return full_name;}}
 public sealed class GiteaPullHead {public string @ref;public string sha;}
 public sealed class GiteaPullRequest {public int number;public string title;public string body;public string html_url;public string state;public GiteaPullHead head;public override string ToString(){return "#"+number+"  "+title+"  ["+state+"]";}}
 public sealed class GiteaPullFile {public string filename;public string status;public int additions;public int deletions;}
 public sealed class GiteaPullReview {public string state;public string body;public GiteaUser user;}
 public sealed class GiteaCommitStatus {public string context;public string state;public string description;}
 public sealed class GiteaCombinedStatus {public string sha;public string state;public GiteaCommitStatus[] statuses;}
 public sealed class GiteaReleaseAsset {public long id;public string name;public long size;}
 public sealed class GiteaRelease {public long id;public string tag_name;public string name;public string body;public bool draft;public string html_url;public override string ToString(){return tag_name+"  "+name+(draft?"  [draft]":"");}}
 public sealed class GiteaToken {public long id;public string name;public string sha1;}
 public sealed class GiteaSignIn {public SessionCredential Credential;public GiteaUser User;}
 public sealed class GiteaClient:IDisposable {
  readonly HttpClient client;readonly SessionCredential credential;readonly Uri root;readonly JavaScriptSerializer json=new JavaScriptSerializer();
  public string Otp {get;set;}
  public GiteaClient(SessionCredential credential):this(credential,null){}
  public GiteaClient(SessionCredential credential,HttpMessageHandler handler){
   this.credential=credential;root=ValidateServer(credential.ServerUrl);
   client=new HttpClient(handler??new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(30)};
   client.DefaultRequestHeaders.UserAgent.ParseAdd("GITeam/1.0.0-dev.1");
  }
  public static async Task<GiteaSignIn> SignInAsync(SessionCredential candidate,bool remember,string otp,Func<SessionCredential,GiteaClient> makeClient){
   using(var api=makeClient(candidate)){
    api.Otp=otp;var user=await api.GetUserAsync().ConfigureAwait(false);
    candidate.Username=user.login;
    if(remember&&!candidate.IsToken){
     var issued=await api.CreateDeviceTokenAsync().ConfigureAwait(false);
     if(issued==null||string.IsNullOrWhiteSpace(issued.sha1))throw new InvalidOperationException("Server did not return a device token. Sign in without Remember, or use an existing access token.");
     candidate.Secret=issued.sha1;candidate.IsToken=true;
    }
    return new GiteaSignIn{Credential=candidate,User=user};
   }
  }
  public static Uri ValidateServer(string value){
   Uri uri;if(!Uri.TryCreate((value??"").Trim().TrimEnd('/')+"/",UriKind.Absolute,out uri)||(uri.Scheme!="https"&&uri.Scheme!="http")||uri.UserInfo!=""||uri.Query!=""||uri.Fragment!="")throw new ArgumentException("Enter an HTTP/HTTPS server URL without credentials or a query string.");
   return uri;
  }
  async Task<T> Request<T>(HttpMethod method,string path,object payload){
   return await RequestContent<T>(method,path,payload==null?null:new StringContent(json.Serialize(payload),Encoding.UTF8,"application/json")).ConfigureAwait(false);
  }
  async Task<T> RequestContent<T>(HttpMethod method,string path,HttpContent content){
   var uri=new Uri(root,"api/v1/"+path);
   if(uri.Scheme!=root.Scheme||uri.Authority!=root.Authority||!uri.AbsolutePath.StartsWith(root.AbsolutePath,StringComparison.Ordinal))throw new InvalidOperationException("Refused request outside the configured Gitea server.");
   using(var request=new HttpRequestMessage(method,uri)){
    request.Headers.Authorization=credential.IsToken?new AuthenticationHeaderValue("token",credential.Secret):new AuthenticationHeaderValue("Basic",Convert.ToBase64String(Encoding.UTF8.GetBytes(credential.Username+":"+credential.Secret)));
    if(!string.IsNullOrWhiteSpace(Otp))request.Headers.Add("X-Gitea-OTP",Otp);
    request.Content=content;
    using(var response=await client.SendAsync(request).ConfigureAwait(false)){
     if(!response.IsSuccessStatusCode)throw await ApiError(response,method,path).ConfigureAwait(false);
     string data=await response.Content.ReadAsStringAsync().ConfigureAwait(false);
     return string.IsNullOrWhiteSpace(data)?default(T):json.Deserialize<T>(data);
    }
   }
  }
  async Task<Exception> ApiError(HttpResponseMessage response,HttpMethod method,string path){
   string operation=method.Method+" /api/v1/"+path;
   string detail="";
   // Only use Gitea's structured message field. Never echo an arbitrary HTML/error body.
   try{
    string body=response.Content==null?"":await response.Content.ReadAsStringAsync().ConfigureAwait(false);
    if(body.Length>0&&body.Length<4096){
     var fields=json.Deserialize<Dictionary<string,object>>(body);
     object value;
     if(fields!=null&&fields.TryGetValue("message",out value)&&value is string){
      string message=(string)value;
      if(message.Length<=300&&message.IndexOfAny(new[]{'\r','\n','\0'})<0&&
         !Regex.IsMatch(message,@"authorization|password|secret|sha1|bearer|basic|github_pat_|ghp_|[a-zA-Z0-9_-]{32,}",RegexOptions.IgnoreCase)&&
         (string.IsNullOrEmpty(credential.Secret)||message.IndexOf(credential.Secret,StringComparison.Ordinal)<0))
       detail=" Server: "+message;
     }
    }
   }catch(ArgumentException){}catch(InvalidOperationException){}
   int code=(int)response.StatusCode;
   string advice=code==401?"Sign-in failed. Check credentials and OTP; sign in again if your token expired.":
    code==403?"Permission denied. Your access token may lack Organization or Repository permissions. If using a saved sign-in, sign out and sign in again to create a new token; also check your organization's repository creation permission.":
    code==409&&method==HttpMethod.Post&&path.EndsWith("/repos",StringComparison.Ordinal)?"A repository with this name already exists for this owner. Choose another name, or use Git actions > Set origin URL to connect the existing repository.":
    code==422&&method==HttpMethod.Post&&path.EndsWith("/repos",StringComparison.Ordinal)?"Gitea rejected the repository name or settings. Check the name and your owner's permission, then retry.":
    code>=300&&code<400?"Gitea redirected this request. Check the server URL; credentials were not forwarded.":
    "Check server permissions and feature support.";
   return new InvalidOperationException("Gitea "+operation+" failed: HTTP "+code+". "+advice+detail);
  }
  public Task<GiteaUser> GetUserAsync(){return Request<GiteaUser>(HttpMethod.Get,"user",null);}
  public async Task<string> VersionAsync(){var value=await Request<Dictionary<string,string>>(HttpMethod.Get,"version",null).ConfigureAwait(false);return value.ContainsKey("version")?value["version"]:"Unknown";}
  async Task<T[]> Pages<T>(string path){
   var all=new List<T>();for(int page=1;page<=200;page++){
    var batch=await Request<T[]>(HttpMethod.Get,path+(path.Contains("?")?"&":"?")+"limit=50&page="+page,null).ConfigureAwait(false);
    if(batch==null||batch.Length==0)break;all.AddRange(batch);if(batch.Length<50)break;
    if(page==200)throw new InvalidOperationException("Too many results. Narrow this server listing.");
   }return all.ToArray();
  }
  static string RepoPath(string full){var pieces=(full??"").Split('/');if(pieces.Length!=2||pieces.Any(string.IsNullOrWhiteSpace))throw new ArgumentException("Use owner/repository.");return Uri.EscapeDataString(pieces[0])+"/"+Uri.EscapeDataString(pieces[1]);}
  public async Task<GiteaRepository[]> RepositoriesAsync(){
   var result=new Dictionary<string,GiteaRepository>(StringComparer.OrdinalIgnoreCase);
   foreach(var repo in await Pages<GiteaRepository>("user/repos").ConfigureAwait(false))
    if(repo!=null&&!string.IsNullOrWhiteSpace(repo.full_name))result[repo.full_name]=repo;
   var organizations=await Pages<GiteaOrganization>("user/orgs").ConfigureAwait(false);
   foreach(var organization in organizations){
    if(organization==null||string.IsNullOrWhiteSpace(organization.Login))continue;
    foreach(var repo in await Pages<GiteaRepository>("orgs/"+Uri.EscapeDataString(organization.Login)+"/repos").ConfigureAwait(false))
     if(repo!=null&&!string.IsNullOrWhiteSpace(repo.full_name))result[repo.full_name]=repo;
   }
   return result.Values.OrderBy(x=>x.full_name,StringComparer.OrdinalIgnoreCase).ToArray();
  }
  public async Task<GiteaOrganization[]> CreatableOrganizationsAsync(){
   var user=await GetUserAsync().ConfigureAwait(false);
   var organizations=await Pages<GiteaOrganization>("user/orgs").ConfigureAwait(false);
   var allowed=new List<GiteaOrganization>();
   foreach(var organization in organizations){
    if(string.IsNullOrWhiteSpace(organization.Login))continue;
    var permissions=await Request<GiteaOrganizationPermissions>(HttpMethod.Get,"users/"+Uri.EscapeDataString(user.login)+"/orgs/"+Uri.EscapeDataString(organization.Login)+"/permissions",null).ConfigureAwait(false);
    if(permissions!=null&&permissions.can_create_repository)allowed.Add(organization);
   }
   return allowed.ToArray();
  }
  public Task<GiteaPullRequest[]> PullRequestsAsync(string repo){return Pages<GiteaPullRequest>("repos/"+RepoPath(repo)+"/pulls?state=open");}
  public Task<GiteaPullRequest> CreatePullRequestAsync(string repo,string head,string target,string title,string body){return Request<GiteaPullRequest>(HttpMethod.Post,"repos/"+RepoPath(repo)+"/pulls",new{head=head,@base=target,title=title,body=body});}
  public Task<GiteaPullRequest> PullRequestAsync(string repo,int number){return Request<GiteaPullRequest>(HttpMethod.Get,"repos/"+RepoPath(repo)+"/pulls/"+Positive(number),null);}
  public Task<GiteaPullFile[]> PullFilesAsync(string repo,int number){return Pages<GiteaPullFile>("repos/"+RepoPath(repo)+"/pulls/"+Positive(number)+"/files");}
  public Task<GiteaPullReview[]> PullReviewsAsync(string repo,int number){return Pages<GiteaPullReview>("repos/"+RepoPath(repo)+"/pulls/"+Positive(number)+"/reviews");}
  public Task<GiteaCombinedStatus> PullChecksAsync(string repo,string sha){
   if(string.IsNullOrWhiteSpace(sha)||sha.Length!=40||sha.Any(c=>!Uri.IsHexDigit(c)))throw new ArgumentException("Select a pull request with a valid head commit.");
   return Request<GiteaCombinedStatus>(HttpMethod.Get,"repos/"+RepoPath(repo)+"/commits/"+sha+"/status",null);
  }
  public Task<GiteaPullReview> SubmitPullReviewAsync(string repo,int number,string reviewEvent,string body){
   if(reviewEvent!="COMMENT"&&reviewEvent!="APPROVED"&&reviewEvent!="REQUEST_CHANGES")throw new ArgumentException("Choose a supported review outcome.");
   if(string.IsNullOrWhiteSpace(body)&&reviewEvent!="APPROVED")throw new ArgumentException("Enter a review comment.");
   return Request<GiteaPullReview>(HttpMethod.Post,"repos/"+RepoPath(repo)+"/pulls/"+Positive(number)+"/reviews",new{body=body,@event=reviewEvent});
  }
  public Task<GiteaRelease[]> ReleasesAsync(string repo){return Pages<GiteaRelease>("repos/"+RepoPath(repo)+"/releases");}
  public Task<GiteaRelease> CreateReleaseAsync(string repo,string tag,string title,string body,bool draft){return Request<GiteaRelease>(HttpMethod.Post,"repos/"+RepoPath(repo)+"/releases",new{tag_name=tag,name=title,body=body,draft=draft});}
  static string Positive(long id){if(id<=0)throw new ArgumentException("Select an existing item.");return id.ToString(System.Globalization.CultureInfo.InvariantCulture);}
  public Task<GiteaReleaseAsset[]> ReleaseAssetsAsync(string repo,long id){return Pages<GiteaReleaseAsset>("repos/"+RepoPath(repo)+"/releases/"+Positive(id)+"/assets");}
  public Task<GiteaRelease> PublishReleaseAsync(string repo,GiteaRelease release){
   if(release==null||!release.draft)throw new InvalidOperationException("Select a draft release before publishing.");
   return Request<GiteaRelease>(new HttpMethod("PATCH"),"repos/"+RepoPath(repo)+"/releases/"+Positive(release.id),new{draft=false});
  }
  public async Task<GiteaReleaseAsset> UploadReleaseAssetAsync(string repo,long id,string filename){
   string path="repos/"+RepoPath(repo)+"/releases/"+Positive(id)+"/assets";
   if(string.IsNullOrWhiteSpace(filename)||!File.Exists(filename))throw new FileNotFoundException("Select an existing release asset.",filename);
   string name=Path.GetFileName(filename);
   using(var file=File.OpenRead(filename))using(var form=new MultipartFormDataContent()){
    form.Add(new StreamContent(file),"attachment",name);
    return await RequestContent<GiteaReleaseAsset>(HttpMethod.Post,path,form).ConfigureAwait(false);
   }
  }
  public Task<GiteaRepository> CreateRepositoryAsync(string name,bool isPrivate){return Request<GiteaRepository>(HttpMethod.Post,"user/repos",new{name=name,@private=isPrivate,auto_init=false});}
  public Task<GiteaRepository> CreateOrganizationRepositoryAsync(string organization,string name,bool isPrivate){
   if(string.IsNullOrWhiteSpace(organization)||organization.Contains("/"))throw new ArgumentException("Select an organization from the available list.");
   return Request<GiteaRepository>(HttpMethod.Post,"orgs/"+Uri.EscapeDataString(organization)+"/repos",new{name=name,@private=isPrivate,auto_init=false});
  }
  public Task<GiteaToken> CreateDeviceTokenAsync(){return Request<GiteaToken>(HttpMethod.Post,"users/"+Uri.EscapeDataString(credential.Username)+"/tokens",new{name="GITeam-"+Environment.MachineName+"-"+DateTime.UtcNow.ToString("yyyyMMddHHmmss"),scopes=new[]{"read:user","write:organization","write:repository","write:issue"}});}
  public void Dispose(){client.Dispose();}
 }
}
