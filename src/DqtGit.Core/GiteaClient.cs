using System;
using System.Linq;
using System.Text;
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
 public sealed class GiteaPullRequest {public int number;public string title;public string html_url;public string state;public override string ToString(){return "#"+number+"  "+title+"  ["+state+"]";}}
 public sealed class GiteaRelease {public long id;public string tag_name;public string name;public string html_url;public override string ToString(){return tag_name+"  "+name;}}
 public sealed class GiteaToken {public long id;public string name;public string sha1;}
 public sealed class GiteaClient:IDisposable {
  readonly HttpClient client;readonly SessionCredential credential;readonly Uri root;readonly JavaScriptSerializer json=new JavaScriptSerializer();
  public string Otp {get;set;}
  public GiteaClient(SessionCredential credential):this(credential,null){}
  public GiteaClient(SessionCredential credential,HttpMessageHandler handler){
   this.credential=credential;root=ValidateServer(credential.ServerUrl);
   client=new HttpClient(handler??new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(30)};
   client.DefaultRequestHeaders.UserAgent.ParseAdd("GITeam/1.0.0-dev.1");
  }
  public static Uri ValidateServer(string value){
   Uri uri;if(!Uri.TryCreate((value??"").Trim().TrimEnd('/')+"/",UriKind.Absolute,out uri)||(uri.Scheme!="https"&&uri.Scheme!="http")||uri.UserInfo!=""||uri.Query!=""||uri.Fragment!="")throw new ArgumentException("Enter an HTTP/HTTPS server URL without credentials or a query string.");
   return uri;
  }
  async Task<T> Request<T>(HttpMethod method,string path,object payload){
   var uri=new Uri(root,"api/v1/"+path);
   if(uri.Scheme!=root.Scheme||uri.Authority!=root.Authority||!uri.AbsolutePath.StartsWith(root.AbsolutePath,StringComparison.Ordinal))throw new InvalidOperationException("Refused request outside the configured Gitea server.");
   using(var request=new HttpRequestMessage(method,uri)){
    request.Headers.Authorization=credential.IsToken?new AuthenticationHeaderValue("token",credential.Secret):new AuthenticationHeaderValue("Basic",Convert.ToBase64String(Encoding.UTF8.GetBytes(credential.Username+":"+credential.Secret)));
    if(!string.IsNullOrWhiteSpace(Otp))request.Headers.Add("X-Gitea-OTP",Otp);
    if(payload!=null)request.Content=new StringContent(json.Serialize(payload),Encoding.UTF8,"application/json");
    using(var response=await client.SendAsync(request).ConfigureAwait(false)){
     if((int)response.StatusCode>=300&&(int)response.StatusCode<400)throw new InvalidOperationException("Gitea redirected this request. Check the server URL; credentials were not forwarded.");
     if(response.StatusCode==HttpStatusCode.Unauthorized)throw new InvalidOperationException("Gitea sign-in failed (401). Check credentials; enter OTP if required, or use an access token for an SSO-only account.");
     if(method==HttpMethod.Post&&path.EndsWith("/repos",StringComparison.Ordinal)&&response.StatusCode==HttpStatusCode.Conflict)throw new InvalidOperationException("A repository with this name already exists for this owner. Choose another name, or use Git actions > Set origin URL to connect the existing repository.");
     if(method==HttpMethod.Post&&path.EndsWith("/repos",StringComparison.Ordinal)&&(int)response.StatusCode==422)throw new InvalidOperationException("Gitea rejected the repository name or settings (422). Check the name and your owner's permission, then retry.");
     if(!response.IsSuccessStatusCode)throw new InvalidOperationException("Gitea request failed: HTTP "+(int)response.StatusCode+". Check permissions and server feature support.");
     string data=await response.Content.ReadAsStringAsync().ConfigureAwait(false);
     return string.IsNullOrWhiteSpace(data)?default(T):json.Deserialize<T>(data);
    }
   }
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
  public Task<GiteaRelease[]> ReleasesAsync(string repo){return Pages<GiteaRelease>("repos/"+RepoPath(repo)+"/releases");}
  public Task<GiteaRelease> CreateReleaseAsync(string repo,string tag,string title,string body,bool draft){return Request<GiteaRelease>(HttpMethod.Post,"repos/"+RepoPath(repo)+"/releases",new{tag_name=tag,name=title,body=body,draft=draft});}
  public Task<GiteaRepository> CreateRepositoryAsync(string name,bool isPrivate){return Request<GiteaRepository>(HttpMethod.Post,"user/repos",new{name=name,@private=isPrivate,auto_init=false});}
  public Task<GiteaRepository> CreateOrganizationRepositoryAsync(string organization,string name,bool isPrivate){
   if(string.IsNullOrWhiteSpace(organization)||organization.Contains("/"))throw new ArgumentException("Select an organization from the available list.");
   return Request<GiteaRepository>(HttpMethod.Post,"orgs/"+Uri.EscapeDataString(organization)+"/repos",new{name=name,@private=isPrivate,auto_init=false});
  }
  public Task<GiteaToken> CreateDeviceTokenAsync(){return Request<GiteaToken>(HttpMethod.Post,"users/"+Uri.EscapeDataString(credential.Username)+"/tokens",new{name="GITeam-"+Environment.MachineName+"-"+DateTime.UtcNow.ToString("yyyyMMddHHmmss"),scopes=new[]{"read:user","read:organization","write:repository","write:issue"}});}
  public void Dispose(){client.Dispose();}
 }
}
