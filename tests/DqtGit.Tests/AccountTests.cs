using System;
using System.IO;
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
