using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace DqtGit.Wpf {
 // A two-position theme switch. The button retains native keyboard and automation behavior.
 public sealed class ThemeSwitch : Button {
  const double LeftPosition=2;
  const double RightPosition=52;
  readonly Border track=new Border {Width=88,Height=34,CornerRadius=new CornerRadius(17),BorderThickness=new Thickness(1)};
  readonly Border thumb=new Border {Width=40,Height=40,CornerRadius=new CornerRadius(20),BorderThickness=new Thickness(1)};
  readonly Grid switchFace=new Grid {Width=94,Height=50,Background=Brushes.Transparent};
  readonly Canvas thumbLayer=new Canvas {Width=94,Height=50,IsHitTestVisible=false};
  readonly Grid trackContents=new Grid();
  readonly Grid thumbContents=new Grid();
  readonly FrameworkElement sun=Icon(false);
  readonly FrameworkElement moon=Icon(true);
  readonly TextBlock modeLabel=new TextBlock {FontSize=10,FontWeight=FontWeights.Bold,VerticalAlignment=VerticalAlignment.Center};
  Brush focusBrush=Brushes.DodgerBlue;
  Brush normalBorder=Brushes.Gray;
  public bool IsDark {get;private set;}

  public ThemeSwitch() {
   Width=98;Height=52;Padding=new Thickness(0);Background=Brushes.Transparent;
   BorderThickness=new Thickness(0);Cursor=System.Windows.Input.Cursors.Hand;
   FocusVisualStyle=null;
   var templateBorder=new FrameworkElementFactory(typeof(ContentPresenter));
   templateBorder.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Center);
   templateBorder.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);
   var template=new ControlTemplate(typeof(Button));template.VisualTree=templateBorder;Template=template;
   trackContents.Width=88;trackContents.Height=34;
   thumbContents.Width=40;thumbContents.Height=40;
   sun.HorizontalAlignment=HorizontalAlignment.Center;sun.VerticalAlignment=VerticalAlignment.Center;
   moon.HorizontalAlignment=HorizontalAlignment.Center;moon.VerticalAlignment=VerticalAlignment.Center;
   sun.LayoutTransform=new ScaleTransform(1.22,1.22);
   moon.LayoutTransform=new ScaleTransform(1.22,1.22);
   thumbContents.Children.Add(sun);thumbContents.Children.Add(moon);
   thumb.Child=thumbContents;
   thumb.Effect=new DropShadowEffect {BlurRadius=4,ShadowDepth=1,Opacity=.16};
   trackContents.Children.Add(modeLabel);
   track.Child=trackContents;
   Canvas.SetTop(thumb,5);Canvas.SetLeft(thumb,LeftPosition);thumbLayer.Children.Add(thumb);
   switchFace.Children.Add(track);switchFace.Children.Add(thumbLayer);
   Content=switchFace;
  }

  public void SetAppearance(WpfTheme palette,bool animate=false) {
   bool changed=IsDark!=palette.Dark;
   // Read the current animated position before replacing a running transition.
   double start=Canvas.GetLeft(thumb);
   if(animate&&changed)start=(double)thumb.GetValue(Canvas.LeftProperty);
   IsDark=palette.Dark;
   track.Background=palette.HighContrast?palette.Surface:
    new SolidColorBrush(IsDark?Color.FromRgb(48,68,91):Color.FromRgb(210,224,235));
   focusBrush=palette.Accent;normalBorder=palette.Border;
   track.BorderBrush=IsKeyboardFocused?focusBrush:normalBorder;
   track.BorderThickness=new Thickness(IsKeyboardFocused?2:1);
   thumb.Background=palette.HighContrast?palette.Background:Brushes.White;
   thumb.BorderBrush=palette.HighContrast?palette.Border:new SolidColorBrush(Color.FromRgb(234,238,243));
   double target=IsDark?RightPosition:LeftPosition;
   thumb.BeginAnimation(Canvas.LeftProperty,null);
   Canvas.SetLeft(thumb,target);
   if(animate&&changed) {
    thumb.BeginAnimation(Canvas.LeftProperty,new DoubleAnimation(start,target,TimeSpan.FromMilliseconds(210)) {
     EasingFunction=new CubicEase {EasingMode=EasingMode.EaseInOut}
    });
    modeLabel.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(90)) {
     BeginTime=TimeSpan.FromMilliseconds(140)
    });
   }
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
