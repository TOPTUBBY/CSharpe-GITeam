using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using Microsoft.Win32;
namespace DqtGit.App {
 [ProvideProperty("UseThemeColors",typeof(Control))]
 [ProvideProperty("ThemeRole",typeof(Control))]
 public sealed class ThemeProvider:Component,IExtenderProvider {
  readonly Dictionary<Control,bool> uses=new Dictionary<Control,bool>();
  readonly Dictionary<Control,string> roles=new Dictionary<Control,string>();
  public ThemeProvider(){}
  public ThemeProvider(IContainer container){container.Add(this);}
  public bool CanExtend(object item){return item is Control;}
  [DefaultValue(true),Category("GITeam Theme"),Description("False preserves the BackColor/ForeColor set in the Designer.")]
  public bool GetUseThemeColors(Control control){bool v;return !uses.TryGetValue(control,out v)||v;}
  public void SetUseThemeColors(Control control,bool value){uses[control]=value;}
  [DefaultValue("Surface"),Category("GITeam Theme"),Description("Surface, Canvas, Primary, Muted, or Success.")]
  public string GetThemeRole(Control control){string role;return roles.TryGetValue(control,out role)?role:"Surface";}
  public void SetThemeRole(Control control,string value){roles[control]=value;}
  public static bool IsDark(string mode){
   if(mode=="Dark")return true;if(mode=="Light")return false;
   using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")){
    return key!=null&&Convert.ToInt32(key.GetValue("AppsUseLightTheme",1))==0;
   }
  }
  public void Apply(Control root,string theme,string paletteDirectory){
   bool dark=IsDark(theme);
   var palette=new Dictionary<string,string>{{"Primary","#008FCB"},{"Background",dark?"#101923":"#F4F8FB"},{"Surface",dark?"#182532":"#FFFFFF"},{"Text",dark?"#E5EFF7":"#19354B"},{"Muted",dark?"#A9BAC8":"#526D82"},{"Success","#C7ED67"},{"Warning","#F7CF72"},{"Error","#E36C67"},{"Button",dark?"#294257":"#E7F2F9"},{"ButtonBorder",dark?"#52718A":"#A3C5D9"},{"ButtonHover",dark?"#365B76":"#D2EAF7"}};
   string file=paletteDirectory==null?null:Path.Combine(paletteDirectory,dark?"Dark.json":"Light.json");
   if(file!=null&&File.Exists(file)){
    var configured=new JavaScriptSerializer().Deserialize<Dictionary<string,string>>(File.ReadAllText(file));
    foreach(var pair in configured){ColorTranslator.FromHtml(pair.Value);palette[pair.Key]=pair.Value;}
   }
   ApplyRecursive(root,palette);
  }
  void ApplyRecursive(Control control,Dictionary<string,string> p){
   if(GetUseThemeColors(control)){
    string role=GetThemeRole(control);string background=role=="Canvas"?"Background":role=="Primary"?"Primary":role=="Success"?"Success":role=="Warning"?"Warning":role=="Error"?"Error":"Surface";
    control.BackColor=SystemInformation.HighContrast?SystemColors.Control:ColorTranslator.FromHtml(p[background]);
    control.ForeColor=SystemInformation.HighContrast?SystemColors.ControlText:role=="Primary"||role=="Error"?Color.White:role=="Success"||role=="Warning"?Color.FromArgb(25,53,75):ColorTranslator.FromHtml(p[role=="Muted"?"Muted":"Text"]);
    if(ReferenceEquals(control.Tag,InputHints.Marker))control.ForeColor=SystemInformation.HighContrast?SystemColors.GrayText:ColorTranslator.FromHtml(p["Muted"]);
   }
   var button=control as Button;
   if(button!=null&&GetUseThemeColors(control)&&!SystemInformation.HighContrast){
    button.FlatStyle=FlatStyle.Flat;
    string role=GetThemeRole(control);
    if(role=="Surface"||role=="Muted")button.BackColor=ColorTranslator.FromHtml(p["Button"]);
    button.FlatAppearance.BorderSize=role=="Primary"?0:1;
    button.FlatAppearance.BorderColor=ColorTranslator.FromHtml(p["ButtonBorder"]);
    button.FlatAppearance.MouseOverBackColor=role=="Primary"?ColorTranslator.FromHtml(p["Primary"]):ColorTranslator.FromHtml(p["ButtonHover"]);
   }
   var strip=control as ToolStrip;if(strip!=null)foreach(ToolStripItem item in strip.Items)ApplyItem(item,control.BackColor,control.ForeColor);
   foreach(Control child in control.Controls)ApplyRecursive(child,p);
  }
  void ApplyItem(ToolStripItem item,Color back,Color fore){
   item.BackColor=back;item.ForeColor=fore;var menu=item as ToolStripDropDownItem;
   if(menu!=null)foreach(ToolStripItem child in menu.DropDownItems)ApplyItem(child,back,fore);
  }
 }
 public interface IThemedView {ThemeProvider Theme {get;}}
}
