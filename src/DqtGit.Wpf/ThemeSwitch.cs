using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace DqtGit.Wpf {
 // A two-position theme switch. The button retains native keyboard and automation behavior.
 public sealed class ThemeSwitch : Button {
  readonly Border track=new Border {Width=102,Height=38,CornerRadius=new CornerRadius(19),BorderThickness=new Thickness(1)};
  readonly Border thumb=new Border {Width=34,Height=34,CornerRadius=new CornerRadius(17),BorderThickness=new Thickness(1),VerticalAlignment=VerticalAlignment.Center};
  readonly Grid trackContents=new Grid();
  readonly Grid thumbContents=new Grid();
  readonly FrameworkElement sun=Icon(false);
  readonly FrameworkElement moon=Icon(true);
  readonly TextBlock modeLabel=new TextBlock {FontSize=10,FontWeight=FontWeights.Bold,VerticalAlignment=VerticalAlignment.Center};
  Brush focusBrush=Brushes.DodgerBlue;
  Brush normalBorder=Brushes.Gray;
  public bool IsDark {get;private set;}

  public ThemeSwitch() {
   Width=108;Height=44;Padding=new Thickness(0);Background=Brushes.Transparent;
   BorderThickness=new Thickness(0);Cursor=System.Windows.Input.Cursors.Hand;
   FocusVisualStyle=null;
   var templateBorder=new FrameworkElementFactory(typeof(ContentPresenter));
   templateBorder.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Center);
   templateBorder.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);
   var template=new ControlTemplate(typeof(Button));template.VisualTree=templateBorder;Template=template;
   trackContents.Width=102;trackContents.Height=38;
   thumbContents.Width=34;thumbContents.Height=34;
   sun.HorizontalAlignment=HorizontalAlignment.Center;sun.VerticalAlignment=VerticalAlignment.Center;
   moon.HorizontalAlignment=HorizontalAlignment.Center;moon.VerticalAlignment=VerticalAlignment.Center;
   thumbContents.Children.Add(sun);thumbContents.Children.Add(moon);
   thumb.Child=thumbContents;
   thumb.Effect=new DropShadowEffect {BlurRadius=7,ShadowDepth=2,Opacity=.24};
   trackContents.Children.Add(modeLabel);trackContents.Children.Add(thumb);
   track.Child=trackContents;Content=track;
  }

  public void SetAppearance(WpfTheme palette) {
   IsDark=palette.Dark;
   track.Background=palette.HighContrast?palette.Surface:
    new SolidColorBrush(IsDark?Color.FromRgb(48,68,91):Color.FromRgb(210,224,235));
   focusBrush=palette.Accent;normalBorder=palette.Border;
   track.BorderBrush=IsKeyboardFocused?focusBrush:normalBorder;
   track.BorderThickness=new Thickness(IsKeyboardFocused?2:1);
   thumb.Background=palette.HighContrast?palette.Background:Brushes.White;
   thumb.BorderBrush=palette.HighContrast?palette.Border:new SolidColorBrush(Color.FromRgb(234,238,243));
   thumb.HorizontalAlignment=IsDark?HorizontalAlignment.Right:HorizontalAlignment.Left;
   thumb.Margin=new Thickness(IsDark?0:2,0,IsDark?2:0,0);
   sun.Visibility=IsDark?Visibility.Collapsed:Visibility.Visible;
   moon.Visibility=IsDark?Visibility.Visible:Visibility.Collapsed;
   modeLabel.Text=IsDark?"DARK":"LIGHT";
   modeLabel.Foreground=palette.Text;
   modeLabel.HorizontalAlignment=IsDark?HorizontalAlignment.Left:HorizontalAlignment.Right;
   modeLabel.Margin=IsDark?new Thickness(10,0,0,0):new Thickness(0,0,10,0);
   var bright=palette.HighContrast?palette.Text:new SolidColorBrush(Color.FromRgb(245,151,16));
   var night=palette.HighContrast?palette.Text:new SolidColorBrush(Color.FromRgb(71,103,183));
   Paint(sun,bright);Paint(moon,night);
   ToolTip=IsDark?"Switch to light mode":"Switch to dark mode";
   AutomationProperties.SetName(this,IsDark?"Theme: dark mode. Switch to light mode":"Theme: light mode. Switch to dark mode");
  }

  protected override void OnGotKeyboardFocus(System.Windows.Input.KeyboardFocusChangedEventArgs e) {
   base.OnGotKeyboardFocus(e);track.BorderThickness=new Thickness(2);track.BorderBrush=focusBrush;
  }
  protected override void OnLostKeyboardFocus(System.Windows.Input.KeyboardFocusChangedEventArgs e) {
   base.OnLostKeyboardFocus(e);track.BorderThickness=new Thickness(1);track.BorderBrush=normalBorder;
  }

  static void Paint(FrameworkElement element,Brush brush) {
   foreach(var path in ((Canvas)element).Children) {
    var shape=path as Shape;if(shape!=null){shape.Stroke=brush;shape.Fill=Equals(shape.Tag,"Star")?brush:Brushes.Transparent;}
   }
  }
  static FrameworkElement Icon(bool crescent) {
   var canvas=new Canvas {Width=20,Height=20,IsHitTestVisible=false};
   if(crescent) {
    canvas.Children.Add(new Path {Data=Geometry.Parse("M 12,1 A 9,9 0 1 0 19,14 A 8,8 0 0 1 12,1 Z"),StrokeThickness=1.5});
    var star=new Ellipse {Width=2.5,Height=2.5,Tag="Star"};Canvas.SetLeft(star,15);Canvas.SetTop(star,2);canvas.Children.Add(star);
   } else {
    canvas.Children.Add(new Ellipse {Width=8,Height=8,StrokeThickness=1.8,Fill=Brushes.Transparent,Margin=new Thickness(6)});
    for(int i=0;i<8;i++) {
     double a=i*Math.PI/4;
     canvas.Children.Add(new Line {X1=10+7*Math.Cos(a),Y1=10+7*Math.Sin(a),X2=10+9*Math.Cos(a),Y2=10+9*Math.Sin(a),StrokeThickness=1.7,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
    }
   }
   return canvas;
  }
 }
}
