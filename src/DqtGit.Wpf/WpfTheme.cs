using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace DqtGit.Wpf {
 public sealed class WpfTheme {
  public bool Dark {get;private set;}
  public bool HighContrast {get;private set;}
  public Brush Background {get;private set;}
  public Brush Surface {get;private set;}
  public Brush Header {get;private set;}
  public Brush Text {get;private set;}
  public Brush Muted {get;private set;}
  public Brush Border {get;private set;}
  public Brush Accent {get;private set;}
  public Brush Selected {get;private set;}
  public Brush OnAccent {get;private set;}

  static Brush Color(byte r,byte g,byte b) {var brush=new SolidColorBrush(System.Windows.Media.Color.FromRgb(r,g,b));brush.Freeze();return brush;}
  public static WpfTheme FromMode(string mode) {
   if(string.Equals(mode,"System",StringComparison.OrdinalIgnoreCase)&&SystemParameters.HighContrast) {
    var baseColor=((SolidColorBrush)SystemColors.WindowBrush).Color;
    bool contrastDark=(baseColor.R*299+baseColor.G*587+baseColor.B*114)<128000;
    return new WpfTheme { Dark=contrastDark,HighContrast=true,Background=SystemColors.WindowBrush,Surface=SystemColors.WindowBrush,Header=SystemColors.ControlBrush,
     Text=SystemColors.WindowTextBrush,Muted=SystemColors.WindowTextBrush,Border=SystemColors.WindowTextBrush,
     Accent=SystemColors.HighlightBrush,Selected=SystemColors.HighlightBrush,OnAccent=SystemColors.HighlightTextBrush };
   }
   bool dark=string.Equals(mode,"Dark",StringComparison.OrdinalIgnoreCase);
   if(string.Equals(mode,"System",StringComparison.OrdinalIgnoreCase)) {
    try {using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
     dark=key!=null&&Convert.ToInt32(key.GetValue("AppsUseLightTheme",1))==0;
    }catch(Exception){dark=false;}
   }
   return dark?new WpfTheme {
    Dark=true,Background=Color(16,27,40),Surface=Color(23,38,53),Header=Color(30,52,74),Text=Color(242,247,252),Muted=Color(188,207,223),Border=Color(58,83,106),Accent=Color(8,124,178),Selected=Color(36,67,90),OnAccent=Brushes.White
   }:new WpfTheme {
    Dark=false,Background=Color(245,248,251),Surface=Brushes.White,Header=Color(235,244,250),Text=Color(23,50,77),Muted=Color(78,101,121),Border=Color(193,211,225),Accent=Color(0,106,154),Selected=Color(218,239,249),OnAccent=Brushes.White
   };
  }
  public void Apply(Control control) {
   control.Background=Surface;control.Foreground=Text;
   control.BorderBrush=Border;control.BorderThickness=new Thickness(1);
  }
  public void Apply(Button button,bool primary) {
   button.Background=primary?Accent:Header;button.Foreground=primary?OnAccent:Text;
   button.BorderBrush=primary?Accent:Border;button.BorderThickness=new Thickness(1);
   button.Padding=new Thickness(12,6,12,6);button.MinHeight=32;
  }
 }
}
