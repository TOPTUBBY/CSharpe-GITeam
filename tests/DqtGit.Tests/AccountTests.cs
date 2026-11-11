using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using DqtGit.Core;
namespace DqtGit.Tests {
 internal sealed class FixtureHandler:HttpMessageHandler {
  public Func<HttpRequestMessage,HttpResponseMessage> Reply;
  protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancellation){return Task.FromResult(Reply(request));}
 }
 internal static class AccountTests {
  static string Root(){return Path.Combine(Environment.CurrentDirectory,"output","account-tests",Guid.NewGuid().ToString("N"));}
  public static void Run(){
   Program.Test("PR details and review use scoped Gitea endpoints",()=>{
    int calls=0;var handler=new FixtureHandler{Reply=req=>{
     calls++;Program.Equal("token",req.Headers.Authorization.Scheme);Program.Equal("fixture-token",req.Headers.Authorization.Parameter);
     string path=req.RequestUri.AbsolutePath;Program.True(path.StartsWith("/team/api/v1/repos/lab/demo/"),"PR request left server base path");
     if(path.EndsWith("/pulls/7"))return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("{\"number\":7,\"body\":\"Review this\",\"head\":{\"sha\":\"0123456789012345678901234567890123456789\"}}")};
     if(path.EndsWith("/pulls/7/files"))return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("[{\"filename\":\"project.cs\",\"additions\":3}]")};
     if(path.EndsWith("/pulls/7/reviews")&&req.Method==HttpMethod.Get)return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("[{\"state\":\"APPROVED\",\"user\":{\"login\":\"reviewer\"}}]")};
     if(path.EndsWith("/commits/0123456789012345678901234567890123456789/status"))return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("{\"state\":\"success\",\"statuses\":[{\"context\":\"build\",\"state\":\"success\"}]}")};
     if(path.EndsWith("/pulls/7/reviews")&&req.Method==HttpMethod.Post){string body=req.Content.ReadAsStringAsync().GetAwaiter().GetResult();Program.True(body.Contains("\"event\":\"APPROVED\"")&&body.Contains("\"body\":\"Reviewed\""),"Review payload incorrect");return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("{\"state\":\"APPROVED\"}")};}
     throw new Exception("Unexpected PR API path: "+path);
    }};
    using(var api=new GiteaClient(new SessionCredential{ServerUrl="https://git.example.invalid/team/",Username="engineer",Secret="fixture-token",IsToken=true},handler)){
     var pr=api.PullRequestAsync("lab/demo",7).GetAwaiter().GetResult();Program.Equal("Review this",pr.body);
     Program.Equal("project.cs",api.PullFilesAsync("lab/demo",7).GetAwaiter().GetResult()[0].filename);
     Program.Equal("reviewer",api.PullReviewsAsync("lab/demo",7).GetAwaiter().GetResult()[0].user.login);
     Program.Equal("success",api.PullChecksAsync("lab/demo",pr.head.sha).GetAwaiter().GetResult().statuses[0].state);
     Program.Equal("APPROVED",api.SubmitPullReviewAsync("lab/demo",7,"APPROVED","Reviewed").GetAwaiter().GetResult().state);
     Program.Throws(()=>api.PullChecksAsync("lab/demo","HEAD").GetAwaiter().GetResult());
     Program.Throws(()=>api.SubmitPullReviewAsync("lab/demo",7,"INVALID","").GetAwaiter().GetResult());
     Program.Equal(5,calls);
    }
   });
   Program.Test("draft release asset upload and publish preserve auth and binary payload",()=>{
    string file=Path.Combine(Root(),"asset.bin");Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllBytes(file,new byte[]{0,1,2,255});
    try{
     int calls=0;var handler=new FixtureHandler{Reply=req=>{
      calls++;Program.Equal("token",req.Headers.Authorization.Scheme);Program.Equal("fixture-token",req.Headers.Authorization.Parameter);
      string path=req.RequestUri.AbsolutePath;Program.True(path.StartsWith("/api/v1/repos/lab/demo/releases/9"),"Release request left intended repository");
      if(req.Method==HttpMethod.Get&&path.EndsWith("/assets"))return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("[{\"name\":\"old.zip\",\"size\":24}]")};
      if(req.Method==HttpMethod.Post&&path.EndsWith("/assets")){
       Program.True(req.Content.Headers.ContentType.MediaType=="multipart/form-data","Asset must use multipart form");
       string body=req.Content.ReadAsStringAsync().GetAwaiter().GetResult();Program.True((body.Contains("name=\"attachment\"")||body.Contains("name=attachment"))&&body.Contains("asset.bin"),"Missing attachment field or name");
       var bytes=req.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();Program.True(System.Linq.Enumerable.Range(0,bytes.Length-3).Any(i=>bytes[i]==0&&bytes[i+1]==1&&bytes[i+2]==2&&bytes[i+3]==255),"Asset bytes were changed during upload");
       return new HttpResponseMessage(HttpStatusCode.Created){Content=new StringContent("{\"name\":\"asset.bin\",\"size\":4}")};
      }
      if(req.Method.Method=="PATCH"&&path.EndsWith("/releases/9")){
       Program.True(req.Content.ReadAsStringAsync().GetAwaiter().GetResult().Contains("\"draft\":false"),"Release publish must only clear draft flag");
       return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("{\"id\":9,\"draft\":false}")};
      }
      throw new Exception("Unexpected release API path: "+path);
     }};
     using(var api=new GiteaClient(new SessionCredential{ServerUrl="https://git.example.invalid/",Username="engineer",Secret="fixture-token",IsToken=true},handler)){
      Program.Equal("old.zip",api.ReleaseAssetsAsync("lab/demo",9).GetAwaiter().GetResult()[0].name);
      Program.Equal("asset.bin",api.UploadReleaseAssetAsync("lab/demo",9,file).GetAwaiter().GetResult().name);
      Program.True(!api.PublishReleaseAsync("lab/demo",new GiteaRelease{id=9,draft=true}).GetAwaiter().GetResult().draft,"Draft was not published");
      Program.Throws(()=>api.PublishReleaseAsync("lab/demo",new GiteaRelease{id=9,draft=false}).GetAwaiter().GetResult());
      Program.Equal(3,calls);
     }
    }finally{File.Delete(file);}
   });
   Program.Test("sign-in without Remember keeps Basic auth and password only in memory",()=>{
    int calls=0;
    var credential=new SessionCredential{ServerUrl="https://git.example.invalid",Username="engineer",Secret="fixture-password"};
    var result=GiteaClient.SignInAsync(credential,false,"",c=>new GiteaClient(c,new FixtureHandler{Reply=req=>{
     calls++;Program.Equal("Basic",req.Headers.Authorization.Scheme);
     Program.True(req.RequestUri.AbsolutePath.EndsWith("/api/v1/user"),"Unexpected token creation without Remember");
     return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("{\"login\":\"engineer\"}")};
    }})).GetAwaiter().GetResult();
    Program.Equal(1,calls);Program.True(!result.Credential.IsToken,"Password sign-in must remain a session credential");
    Program.Equal("fixture-password",result.Credential.Secret);
   });
   Program.Test("Remember issues scoped device token and uses it for organization publish",()=>{
    int calls=0;
    var credential=new SessionCredential{ServerUrl="https://git.example.invalid",Username="engineer",Secret="fixture-password"};
    Func<SessionCredential,GiteaClient> factory=c=>new GiteaClient(c,new FixtureHandler{Reply=req=>{
     calls++;string path=req.RequestUri.AbsolutePath;
     if(path.EndsWith("/api/v1/user")){Program.Equal("Basic",req.Headers.Authorization.Scheme);return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("{\"login\":\"engineer\"}")};}
     if(path.EndsWith("/api/v1/users/engineer/tokens")){
      Program.Equal(HttpMethod.Post,req.Method);Program.Equal("Basic",req.Headers.Authorization.Scheme);
      string payload=req.Content.ReadAsStringAsync().GetAwaiter().GetResult();
      foreach(string scope in new[]{"read:user","write:organization","write:repository","write:issue"})Program.True(payload.Contains("\""+scope+"\""),"Missing token scope "+scope);
      Program.True(!payload.Contains("\"all\"")&&!payload.Contains("fixture-password"),"Overbroad scope or password in token payload");
      return new HttpResponseMessage(HttpStatusCode.Created){Content=new StringContent("{\"sha1\":\"issued-fixture-token\"}")};
     }
     throw new Exception("Unexpected sign-in operation: "+path);
    }});
    var signed=GiteaClient.SignInAsync(credential,true,"",factory).GetAwaiter().GetResult();
    Program.Equal(2,calls);Program.True(signed.Credential.IsToken,"Remember must switch to the issued token");Program.Equal("issued-fixture-token",signed.Credential.Secret);
    using(var client=new GiteaClient(signed.Credential,new FixtureHandler{Reply=req=>{
     Program.Equal("token",req.Headers.Authorization.Scheme);Program.Equal("issued-fixture-token",req.Headers.Authorization.Parameter);
     Program.Equal(HttpMethod.Post,req.Method);Program.True(req.RequestUri.AbsolutePath.EndsWith("/orgs/DQT-EVSBG_Porsche-IPB/repos"),"Wrong organization endpoint");
     string payload=req.Content.ReadAsStringAsync().GetAwaiter().GetResult();Program.True(payload.Contains("\"name\":\"CANoe_IPB-22kW-HTOE-C1\"")&&payload.Contains("\"auto_init\":false"),"Wrong publish payload");
     return new HttpResponseMessage(HttpStatusCode.Created){Content=new StringContent("{\"full_name\":\"DQT-EVSBG_Porsche-IPB/CANoe_IPB-22kW-HTOE-C1\"}")};
    }}))Program.True(client.CreateOrganizationRepositoryAsync("DQT-EVSBG_Porsche-IPB","CANoe_IPB-22kW-HTOE-C1",true).GetAwaiter().GetResult().full_name.Contains("DQT-EVSBG"),"Organization publish failed");
   });
   Program.Test("personal access token sign-in does not issue a new token even with Remember",()=>{
    var credential=new SessionCredential{ServerUrl="https://git.example.invalid",Username="engineer",Secret="fixture-pat",IsToken=true};
    int calls=0;var signed=GiteaClient.SignInAsync(credential,true,"",c=>new GiteaClient(c,new FixtureHandler{Reply=req=>{
     calls++;Program.Equal("token",req.Headers.Authorization.Scheme);Program.True(req.RequestUri.AbsolutePath.EndsWith("/api/v1/user"),"PAT must not mint a new token");
     return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("{\"login\":\"engineer\"}")};
    }})).GetAwaiter().GetResult();Program.Equal(1,calls);Program.Equal("fixture-pat",signed.Credential.Secret);
   });
   Program.Test("organization 403 explains old token scopes without leaking Gitea secrets",()=>{
    foreach(var code in new[]{HttpStatusCode.Unauthorized,HttpStatusCode.Forbidden,HttpStatusCode.Conflict,(HttpStatusCode)422}){
     using(var client=new GiteaClient(new SessionCredential{ServerUrl="https://git.example.invalid",Username="engineer",Secret="fixture-secret",IsToken=true},new FixtureHandler{Reply=req=>new HttpResponseMessage(code){Content=new StringContent("{\"message\":\"token does not have required scope; fixture-secret\"}")}})){
      try{client.CreateOrganizationRepositoryAsync("lab","new-repo",true).GetAwaiter().GetResult();throw new Exception("Expected HTTP rejection");}
      catch(InvalidOperationException ex){
       Program.True(ex.Message.Contains("HTTP "+(int)code)&&ex.Message.Contains("POST /api/v1/orgs/lab/repos"),"Missing status or API operation");
       Program.True(!ex.ToString().Contains("fixture-secret"),"Gitea error leaked credential");
       if(code==HttpStatusCode.Forbidden)Program.True(ex.Message.Contains("sign out and sign in again")&&ex.Message.Contains("may lack"),"403 must explain token refresh without assuming scope cause");
       if(code==HttpStatusCode.Unauthorized)Program.True(ex.Message.Contains("Sign-in failed"),"401 must identify authentication");
      }
     }
    }
   });
   Program.Test("Gitea safe structured error message is shown but arbitrary response bodies stay private",()=>{
    foreach(string body in new[]{"{\"message\":\"Must be an organization owner\"}","<html>Authorization: token leaked-token</html>"}){
     using(var client=new GiteaClient(new SessionCredential{ServerUrl="https://git.example.invalid",Secret="fixture-secret",IsToken=true},new FixtureHandler{Reply=req=>new HttpResponseMessage(HttpStatusCode.Forbidden){Content=new StringContent(body)}})){
      try{client.CreateOrganizationRepositoryAsync("lab","demo",true).GetAwaiter().GetResult();throw new Exception("Expected rejection");}
      catch(InvalidOperationException ex){Program.True(!ex.ToString().Contains("leaked-token"),"Raw response leaked in error");if(body.StartsWith("{"))Program.True(ex.Message.Contains("Must be an organization owner"),"Safe API explanation is missing");}
     }
    }
   });
   Program.Test("publish duplicate and invalid name errors give an actionable next step",()=>{
    foreach(var status in new[]{HttpStatusCode.Conflict,(HttpStatusCode)422}){
     using(var client=new GiteaClient(new SessionCredential{ServerUrl="https://git.example.invalid",Username="engineer",Secret="fixture-secret",IsToken=true},new FixtureHandler{Reply=req=>new HttpResponseMessage(status){Content=new StringContent("fixture-secret")}})){
      try{client.CreateRepositoryAsync("existing",true).GetAwaiter().GetResult();throw new Exception("Expected publish rejection");}
      catch(InvalidOperationException ex){Program.True(!ex.Message.Contains("fixture-secret"),"Secret leaked in publish error");Program.True(ex.Message.Contains("name"),"Missing guidance for publish error");}
     }
    }
   });
   Program.Test("publish only offers organizations with create permission and posts to chosen owner",()=>{
    var handler=new FixtureHandler{Reply=req=>{
     string path=req.RequestUri.AbsolutePath;
     if(path.EndsWith("/api/v1/user"))return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("{\"login\":\"engineer\"}")};
     if(path.EndsWith("/api/v1/user/orgs"))return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("[{\"name\":\"lab\"},{\"username\":\"read-only\"}]")};
     if(path.EndsWith("/orgs/lab/permissions"))return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("{\"can_create_repository\":true}")};
     if(path.EndsWith("/orgs/read-only/permissions"))return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("{\"can_create_repository\":false}")};
     if(path.EndsWith("/orgs/lab/repos")&&req.Method==HttpMethod.Post){Program.True(req.Content.ReadAsStringAsync().GetAwaiter().GetResult().Contains("\"private\":true"),"Published organization repo must be private");return new HttpResponseMessage(HttpStatusCode.Created){Content=new StringContent("{\"full_name\":\"lab/demo\",\"clone_url\":\"https://git.example.invalid/team/lab/demo.git\"}")};}
     throw new Exception("Unexpected Gitea API path: "+path);
    }};
    using(var client=new GiteaClient(new SessionCredential{ServerUrl="https://git.example.invalid/team",Username="engineer",Secret="fixture-token",IsToken=true},handler)){
     var orgs=client.CreatableOrganizationsAsync().GetAwaiter().GetResult();Program.Equal(1,orgs.Length);Program.Equal("lab",orgs[0].Login);
     Program.Equal("lab/demo",client.CreateOrganizationRepositoryAsync(orgs[0].Login,"demo",true).GetAwaiter().GetResult().full_name);
     Program.Throws(()=>client.CreateOrganizationRepositoryAsync("other/org","demo",true).GetAwaiter().GetResult());
    }
   });
   Program.Test("publish sends the selected Public visibility to Gitea",()=>{
    var handler=new FixtureHandler{Reply=req=>{
     Program.True(req.Method==HttpMethod.Post&&req.RequestUri.AbsolutePath.EndsWith("/user/repos"),"Unexpected publish request");
     string body=req.Content.ReadAsStringAsync().GetAwaiter().GetResult();
     Program.True(body.Contains("\"private\":false"),"Public selection was not sent to Gitea");
     return new HttpResponseMessage(HttpStatusCode.Created){Content=new StringContent("{\"full_name\":\"engineer/demo\",\"clone_url\":\"https://git.example.invalid/engineer/demo.git\"}")};
    }};
    using(var client=new GiteaClient(new SessionCredential{ServerUrl="https://git.example.invalid",Username="engineer",Secret="fixture-token",IsToken=true},handler))
     Program.Equal("engineer/demo",client.CreateRepositoryAsync("demo",false).GetAwaiter().GetResult().full_name);
   });
   Program.Test("clone lists owned and accessible organization repositories without duplicates",()=>{
    var requests=new System.Collections.Generic.List<string>();
    var handler=new FixtureHandler{Reply=req=>{
     Program.Equal("token",req.Headers.Authorization.Scheme);
     string path=req.RequestUri.AbsolutePath;requests.Add(path);
     string json=path.EndsWith("/user/repos")?"[{\"full_name\":\"engineer/Tools\",\"clone_url\":\"https://git.example.invalid/engineer/Tools.git\"}]":
      path.EndsWith("/user/orgs")?"[{\"name\":\"lab\"}]":
      path.EndsWith("/orgs/lab/repos")?"[{\"full_name\":\"lab/CANoe-Test\",\"clone_url\":\"https://git.example.invalid/lab/CANoe-Test.git\"},{\"full_name\":\"engineer/Tools\"}]":null;
     if(json==null)throw new Exception("Unexpected Gitea API path: "+path);
     return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(json)};
    }};
    using(var client=new GiteaClient(new SessionCredential{ServerUrl="https://git.example.invalid",Username="engineer",Secret="fixture-token",IsToken=true},handler)){
     var repos=client.RepositoriesAsync().GetAwaiter().GetResult();
     Program.Equal(2,repos.Length);Program.Equal("engineer/Tools",repos[0].full_name);Program.Equal("lab/CANoe-Test",repos[1].full_name);
     Program.Equal(3,requests.Count);
    }
   });
   Program.Test("removing a saved repository keeps its files and clears its trust",()=>{
    string root=Root(),path=Path.Combine(root,"old"),other=Path.Combine(root,"other");
    Directory.CreateDirectory(path);File.WriteAllText(Path.Combine(path,"work.txt"),"untouched");
    var store=new SettingsStore(root);var s=new AppSettings{LastRepository=path};
    s.Repositories.Add(path);s.Repositories.Add(path.ToUpperInvariant());s.Repositories.Add(other);s.TrustedRepositories.Add(path);
    s.RemoveSavedRepository(path);store.Save(s);var saved=store.Load();
    Program.Equal(1,saved.Repositories.Count);Program.Equal(other,saved.Repositories[0]);
    Program.Equal(0,saved.TrustedRepositories.Count);Program.Equal("",saved.LastRepository);
    Program.Equal("untouched",File.ReadAllText(Path.Combine(path,"work.txt")));
   });
   Program.Test("relocating a saved repository replaces its path without carrying trust",()=>{
    string root=Root(),old=Path.Combine(root,"missing"),newPath=Path.Combine(root,"moved");
    var store=new SettingsStore(root);var s=new AppSettings{LastRepository=old};
    s.Repositories.Add(old);s.Repositories.Add(newPath);s.TrustedRepositories.Add(old);
    s.ReplaceSavedRepository(old,newPath);store.Save(s);var saved=store.Load();
    Program.Equal(1,saved.Repositories.Count);Program.Equal(newPath,saved.Repositories[0]);
    Program.Equal(newPath,saved.LastRepository);Program.Equal(0,saved.TrustedRepositories.Count);
   });
   Program.Test("Git credential scope includes server base path",()=>{Program.True(CredentialBroker.IsInScope("https://host.example.invalid/gitea/","https://host.example.invalid/gitea/team/repo.git"),"Valid repository rejected");Program.True(!CredentialBroker.IsInScope("https://host.example.invalid/gitea/","https://host.example.invalid/other/repo.git"),"Token could escape server base path");Program.True(!CredentialBroker.IsInScope("https://host.example.invalid/gitea/","https://other.example.invalid/gitea/repo.git"),"Token could escape server host");});
   Program.Test("settings survive saves without losing repository list",()=>{var store=new SettingsStore(Root());Program.Equal("System",store.Load().Theme);var settings=new AppSettings{Theme="Dark",SnoozeUntilUtc="2026-11-03T00:00:00Z"};settings.Repositories.Add("C:\\projects\\test");store.Save(settings);var loaded=store.Load();Program.Equal("Dark",loaded.Theme);Program.Equal("C:\\projects\\test",loaded.Repositories[0]);Program.Equal(settings.SnoozeUntilUtc,loaded.SnoozeUntilUtc);});
   Program.Test("successful Gitea username suggestions persist per server without secrets",()=>{
    var store=new SettingsStore(Root());var settings=new AppSettings();
    Program.True(settings.RememberGiteaUser("https://git.example.invalid/team","engineer"),"First username should be remembered");
    Program.True(!settings.RememberGiteaUser("https://git.example.invalid/team/","ENGINEER"),"Duplicate username should not be saved");
    settings.RememberGiteaUser("https://other.example.invalid/","other-user");store.Save(settings);
    var saved=store.Load();Program.Equal(2,saved.RememberedGiteaUsers.Count);
    Program.Equal("engineer",saved.RememberedGiteaUsers[0].Username);
    Program.Equal("https://git.example.invalid/team/",saved.RememberedGiteaUsers[0].ServerUrl);
    Program.True(!File.ReadAllText(Path.Combine(store.Root,"settings.json")).Contains("password"),"Username history must not persist passwords");
   });
   Program.Test("remember sign-in stores token encrypted and rejects passwords",()=>{string root=Root();var store=new CredentialStore(root);Program.Throws(()=>store.Save(new SessionCredential{ServerUrl="https://git.example.invalid",Username="tester",Secret="a-password",IsToken=false}));store.Save(new SessionCredential{ServerUrl="https://git.example.invalid",Username="tester",Secret="fixture-token-value",IsToken=true});Program.Equal("fixture-token-value",store.Load().Secret);Program.True(!File.ReadAllText(Path.Combine(root,"session.dat")).Contains("fixture-token-value"),"Plain token on disk");store.Clear();Program.True(store.Load()==null,"Logout retained session");});
   Program.Test("Gitea base path and basic auth identify actual user",()=>{var handler=new FixtureHandler{Reply=req=>{Program.Equal("https://gitea.example.invalid/team/api/v1/user",req.RequestUri.AbsoluteUri);Program.Equal("Basic",req.Headers.Authorization.Scheme);return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("{\"login\":\"tester\",\"email\":\"tester@example.invalid\"}")};}};using(var client=new GiteaClient(new SessionCredential{ServerUrl="https://gitea.example.invalid/team/",Username="tester",Secret="fixture-password"},handler)){Program.Equal("tester",client.GetUserAsync().GetAwaiter().GetResult().login);}});
   Program.Test("Gitea rejects redirects rather than leaking credentials",()=>{var handler=new FixtureHandler{Reply=req=>{var response=new HttpResponseMessage(HttpStatusCode.Redirect);response.Headers.Location=new Uri("https://untrusted.example.invalid");return response;}};using(var client=new GiteaClient(new SessionCredential{ServerUrl="https://git.example.invalid",Secret="fixture-token",IsToken=true},handler)){Program.Throws(()=>client.GetUserAsync().GetAwaiter().GetResult());}});
   Program.Test("Gitea 401 failure never echoes secret",()=>{using(var client=new GiteaClient(new SessionCredential{ServerUrl="https://git.example.invalid",Secret="fixture-secret",IsToken=true},new FixtureHandler{Reply=req=>new HttpResponseMessage(HttpStatusCode.Unauthorized){Content=new StringContent("fixture-secret")}})){try{client.GetUserAsync().GetAwaiter().GetResult();throw new Exception("Expected auth failure");}catch(InvalidOperationException ex){Program.True(!ex.Message.Contains("fixture-secret"),"Secret leaked in error");}}});
  }
 }
}
