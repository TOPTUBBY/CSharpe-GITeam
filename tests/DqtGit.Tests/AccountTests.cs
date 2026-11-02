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
   Program.Test("Git credential scope includes server base path",()=>{Program.True(CredentialBroker.IsInScope("https://host.example.invalid/gitea/","https://host.example.invalid/gitea/team/repo.git"),"Valid repository rejected");Program.True(!CredentialBroker.IsInScope("https://host.example.invalid/gitea/","https://host.example.invalid/other/repo.git"),"Token could escape server base path");Program.True(!CredentialBroker.IsInScope("https://host.example.invalid/gitea/","https://other.example.invalid/gitea/repo.git"),"Token could escape server host");});
   Program.Test("settings survive saves without losing repository list",()=>{var store=new SettingsStore(Root());Program.Equal("System",store.Load().Theme);var settings=new AppSettings{Theme="Dark",SnoozeUntilUtc="2026-11-03T00:00:00Z"};settings.Repositories.Add("C:\\projects\\test");store.Save(settings);var loaded=store.Load();Program.Equal("Dark",loaded.Theme);Program.Equal("C:\\projects\\test",loaded.Repositories[0]);Program.Equal(settings.SnoozeUntilUtc,loaded.SnoozeUntilUtc);});
   Program.Test("remember sign-in stores token encrypted and rejects passwords",()=>{string root=Root();var store=new CredentialStore(root);Program.Throws(()=>store.Save(new SessionCredential{ServerUrl="https://git.example.invalid",Username="tester",Secret="a-password",IsToken=false}));store.Save(new SessionCredential{ServerUrl="https://git.example.invalid",Username="tester",Secret="fixture-token-value",IsToken=true});Program.Equal("fixture-token-value",store.Load().Secret);Program.True(!File.ReadAllText(Path.Combine(root,"session.dat")).Contains("fixture-token-value"),"Plain token on disk");store.Clear();Program.True(store.Load()==null,"Logout retained session");});
   Program.Test("Gitea base path and basic auth identify actual user",()=>{var handler=new FixtureHandler{Reply=req=>{Program.Equal("https://gitea.example.invalid/team/api/v1/user",req.RequestUri.AbsoluteUri);Program.Equal("Basic",req.Headers.Authorization.Scheme);return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("{\"login\":\"tester\",\"email\":\"tester@example.invalid\"}")};}};using(var client=new GiteaClient(new SessionCredential{ServerUrl="https://gitea.example.invalid/team/",Username="tester",Secret="fixture-password"},handler)){Program.Equal("tester",client.GetUserAsync().GetAwaiter().GetResult().login);}});
   Program.Test("Gitea rejects redirects rather than leaking credentials",()=>{var handler=new FixtureHandler{Reply=req=>{var response=new HttpResponseMessage(HttpStatusCode.Redirect);response.Headers.Location=new Uri("https://untrusted.example.invalid");return response;}};using(var client=new GiteaClient(new SessionCredential{ServerUrl="https://git.example.invalid",Secret="fixture-token",IsToken=true},handler)){Program.Throws(()=>client.GetUserAsync().GetAwaiter().GetResult());}});
   Program.Test("Gitea 401 failure never echoes secret",()=>{using(var client=new GiteaClient(new SessionCredential{ServerUrl="https://git.example.invalid",Secret="fixture-secret",IsToken=true},new FixtureHandler{Reply=req=>new HttpResponseMessage(HttpStatusCode.Unauthorized){Content=new StringContent("fixture-secret")}})){try{client.GetUserAsync().GetAwaiter().GetResult();throw new Exception("Expected auth failure");}catch(InvalidOperationException ex){Program.True(!ex.Message.Contains("fixture-secret"),"Secret leaked in error");}}});
  }
 }
}
