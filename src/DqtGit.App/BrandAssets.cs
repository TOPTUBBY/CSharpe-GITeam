using System;
using System.Drawing;
using System.IO;
using System.Reflection;
namespace DqtGit.App {
 internal static class BrandAssets {
  static readonly Lazy<Image> lightSymbol=new Lazy<Image>(()=>ReadImage("SymbolLight.png"));
  static readonly Lazy<Image> darkSymbol=new Lazy<Image>(()=>ReadImage("SymbolDark.png"));
  static readonly Lazy<Image> lightWordmark=new Lazy<Image>(()=>ReadImage("WordmarkLight.png"));
  static readonly Lazy<Image> darkWordmark=new Lazy<Image>(()=>ReadImage("WordmarkDark.png"));
  static readonly Lazy<Icon> icon=new Lazy<Icon>(()=>{
   using(var source=Open("GITeam.ico"))return new Icon(source);
  });
  static Stream Open(string name){
   Stream source=typeof(BrandAssets).Assembly.GetManifestResourceStream("DqtGit.App.Brand."+name);
   if(source==null)throw new InvalidOperationException("Missing GITeam brand resource: "+name);
   return source;
  }
  static Image ReadImage(string name){
   using(var source=Open(name))using(var image=Image.FromStream(source))return new Bitmap(image);
  }
  public static Image Symbol(bool dark){return dark?darkSymbol.Value:lightSymbol.Value;}
  public static Image Wordmark(bool dark){return dark?darkWordmark.Value:lightWordmark.Value;}
  public static Icon AppIcon{get{return icon.Value;}}
 }
}
