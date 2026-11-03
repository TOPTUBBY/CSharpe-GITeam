using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
namespace DqtGit.Core {
 public sealed class UpdateManifest {public string Version;public string PackageUrl;public string Sha256;public long Size;public string Architecture;public string MinimumRuntime;}
 public sealed class SignedManifest {public string Payload;public string Signature;}
 public sealed class UpdateCheck {public UpdateManifest Manifest;public string Envelope;}
 public static class UpdateService {
  public const string CurrentVersion="1.0.0-dev.1";
  public static readonly bool AutomaticInstallationEnabled=false;
  public static int CompareVersions(string a,string b){
   var regex=new Regex(@"^v?(\d+)\.(\d+)\.(\d+)(?:-([0-9A-Za-z.-]+))?(?:\+[0-9A-Za-z.-]+)?$");
   var x=regex.Match(a??"");var y=regex.Match(b??"");
   if(!x.Success||!y.Success)throw new ArgumentException("Versions must use major.minor.patch[-prerelease].");
   for(int i=1;i<=3;i++){int compare=long.Parse(x.Groups[i].Value,CultureInfo.InvariantCulture).CompareTo(long.Parse(y.Groups[i].Value,CultureInfo.InvariantCulture));if(compare!=0)return compare;}
   string xp=x.Groups[4].Value,yp=y.Groups[4].Value;
   if(xp==yp)return 0;if(xp=="")return 1;if(yp=="")return -1;
   var xs=xp.Split('.');var ys=yp.Split('.');
   for(int i=0;i<Math.Min(xs.Length,ys.Length);i++){
    long xn,yn;bool xi=long.TryParse(xs[i],out xn),yi=long.TryParse(ys[i],out yn);int c;
    if(xi&&yi)c=xn.CompareTo(yn);else if(xi!=yi)c=xi?-1:1;else c=StringComparer.Ordinal.Compare(xs[i],ys[i]);if(c!=0)return c;
   }return xs.Length.CompareTo(ys.Length);
  }
  public static bool ShouldNotify(AppSettings settings,string candidate,DateTime utc){
   DateTime snooze;if(settings.SkippedVersion==candidate)return false;
   if(DateTime.TryParse(settings.SnoozeUntilUtc,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out snooze)&&snooze.ToUniversalTime()>utc.ToUniversalTime())return false;
   return CompareVersions(candidate,CurrentVersion)>0;
  }
  public static UpdateManifest VerifyManifest(string envelope,string publicKey){
   var signed=new JavaScriptSerializer().Deserialize<SignedManifest>(envelope);
   if(signed==null)throw new InvalidDataException("Missing update manifest.");
   byte[] payload=Convert.FromBase64String(signed.Payload);
   using(var rsa=new RSACryptoServiceProvider()){
    rsa.PersistKeyInCsp=false;rsa.FromXmlString(publicKey);
    if(!rsa.VerifyData(payload,CryptoConfig.MapNameToOID("SHA256"),Convert.FromBase64String(signed.Signature)))throw new CryptographicException("Update signature did not match the trusted key.");
   }
   var manifest=new JavaScriptSerializer().Deserialize<UpdateManifest>(Encoding.UTF8.GetString(payload));
   if(manifest==null||!Regex.IsMatch(manifest.Sha256??"",@"^[0-9a-fA-F]{64}$")||manifest.Size<=0||manifest.Size>2147483648L)throw new InvalidDataException("Invalid package size/hash.");
   CompareVersions(manifest.Version,CurrentVersion);ValidateUrl(manifest.PackageUrl);return manifest;
  }
  static Uri ValidateUrl(string value){
   Uri uri;if(!Uri.TryCreate(value,UriKind.Absolute,out uri)||(uri.Scheme!="https"&&uri.Scheme!="http")||uri.UserInfo!=""||uri.Fragment!="")throw new InvalidDataException("Invalid update URL.");return uri;
  }
  public static void VerifyPackage(string archive,UpdateManifest manifest){
   if(new FileInfo(archive).Length!=manifest.Size)throw new InvalidDataException("Downloaded package size does not match.");
   using(var stream=File.OpenRead(archive))using(var sha=SHA256.Create()){
    string actual=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
    if(!string.Equals(actual,manifest.Sha256,StringComparison.OrdinalIgnoreCase))throw new CryptographicException("Downloaded package hash does not match.");
   }
  }
  public static async Task<UpdateCheck> CheckAsync(string feed,string publicKey){
   ValidateUrl(feed);
   using(var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(5),MaxResponseContentBufferSize=65536}){
    string envelope=await client.GetStringAsync(feed).ConfigureAwait(false);
    return new UpdateCheck{Envelope=envelope,Manifest=VerifyManifest(envelope,publicKey)};
   }
  }
  public static async Task DownloadAsync(UpdateManifest manifest,string destination,CancellationToken cancellation){
   ValidateUrl(manifest.PackageUrl);Directory.CreateDirectory(Path.GetDirectoryName(destination));
   using(var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromMinutes(5)})
   using(var response=await client.GetAsync(manifest.PackageUrl,HttpCompletionOption.ResponseHeadersRead,cancellation).ConfigureAwait(false)){
    response.EnsureSuccessStatusCode();
    using(var source=await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
    using(var target=new FileStream(destination,FileMode.Create,FileAccess.Write,FileShare.None)){
     byte[] buffer=new byte[65536];long total=0;int count;
     while((count=await source.ReadAsync(buffer,0,buffer.Length,cancellation).ConfigureAwait(false))>0){
      total+=count;if(total>manifest.Size)throw new InvalidDataException("Download exceeds signed package size.");
      await target.WriteAsync(buffer,0,count,cancellation).ConfigureAwait(false);
     }
    }
   }
   VerifyPackage(destination,manifest);
  }
 }
}
