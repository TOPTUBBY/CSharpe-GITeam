using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DqtGit.Core;

namespace DqtGit.Wpf {
 // Separate from WinForms credentials: saved WPF passwords and tokens expire after one hour.
 public sealed class WpfAccountStore {
  sealed class SavedAccount {public SessionCredential Credential;public DateTime ExpiresUtc;}
  static readonly byte[] entropy=Encoding.UTF8.GetBytes("GITeam WPF Gitea account v1");
  readonly string path;
  public WpfAccountStore(string root){path=Path.Combine(root,"wpf-gitea-session.dat");}
  public void Save(SessionCredential credential,DateTime expiresUtc){
   if(credential==null||string.IsNullOrWhiteSpace(credential.Secret))throw new ArgumentException("Gitea credentials are required.");
   byte[] raw=Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(new SavedAccount {Credential=credential,ExpiresUtc=expiresUtc.ToUniversalTime()}));
   byte[] encrypted=ProtectedData.Protect(raw,entropy,DataProtectionScope.CurrentUser);
   SettingsStore.WriteAtomic(path,Convert.ToBase64String(encrypted));
   Array.Clear(raw,0,raw.Length);
  }
  public SessionCredential Load(out DateTime expiresUtc){
   expiresUtc=DateTime.MinValue;
   if(!File.Exists(path))return null;
   var raw=ProtectedData.Unprotect(Convert.FromBase64String(File.ReadAllText(path)),entropy,DataProtectionScope.CurrentUser);
   try{
    var saved=new JavaScriptSerializer().Deserialize<SavedAccount>(Encoding.UTF8.GetString(raw));
    if(saved==null||saved.Credential==null||saved.ExpiresUtc<=DateTime.UtcNow){Clear();return null;}
    expiresUtc=saved.ExpiresUtc;
    return saved.Credential;
   }finally{Array.Clear(raw,0,raw.Length);}
  }
  public void Clear(){if(File.Exists(path))File.Delete(path);}
 }

 public static class GiteaBrand {
  static BitmapSource source;
  public static BitmapSource Full {
   get{
    if(source==null){using(var stream=typeof(GiteaBrand).Assembly.GetManifestResourceStream("DqtGit.Wpf.Brand.Gitea.png")){
     if(stream==null)throw new InvalidOperationException("Gitea logo resource is missing.");
     var bitmap=new BitmapImage();bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.StreamSource=stream;bitmap.EndInit();bitmap.Freeze();source=bitmap;
    }}
    return source;
   }
  }
  public static BitmapSource Symbol {get{return new CroppedBitmap(Full,new Int32Rect(0,0,134,84));}}
  public static Border Badge(double width,double height,bool symbol){
   return new Border {Width=width,Height=height,CornerRadius=new CornerRadius(5),Background=Brushes.White,
    Padding=new Thickness(symbol?3:6,3,symbol?3:6,3),Child=new Image {Source=symbol?Symbol:Full,Stretch=Stretch.Uniform}};
  }
 }

 public static class FieldHint {
  public static Grid Wrap(Control control,string hint,Brush foreground){
   var grid=new Grid();grid.Children.Add(control);
   var label=new TextBlock {Text=hint,Foreground=foreground,Margin=new Thickness(9,0,18,0),
    VerticalAlignment=VerticalAlignment.Center,IsHitTestVisible=false,TextTrimming=TextTrimming.CharacterEllipsis};
   grid.Children.Add(label);control.ToolTip=hint;
   var box=control as TextBox;
   if(box!=null){Action update=()=>label.Visibility=box.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
    box.TextChanged+=(s,e)=>update();update();}
   var password=control as PasswordBox;
   if(password!=null){Action update=()=>label.Visibility=password.Password.Length==0?Visibility.Visible:Visibility.Collapsed;
    password.PasswordChanged+=(s,e)=>update();update();}
   var combo=control as ComboBox;
   if(combo!=null){Action update=()=>label.Visibility=string.IsNullOrEmpty(combo.Text)?Visibility.Visible:Visibility.Collapsed;
    combo.Loaded+=(s,e)=>{if(combo.IsEditable){var editor=combo.Template.FindName("PART_EditableTextBox",combo) as TextBox;
      if(editor!=null)editor.TextChanged+=(sender,args)=>update();}update();};
    combo.SelectionChanged+=(s,e)=>update();update();}
   return grid;
  }
 }
}
