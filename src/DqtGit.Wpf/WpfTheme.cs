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
  public Brush InputBackground {get;private set;}
  public Brush InputText {get;private set;}
  public Brush Placeholder {get{return Dark?Color(91,112,133):Color(91,112,133);}}

  static Brush Color(byte r,byte g,byte b) {var brush=new SolidColorBrush(System.Windows.Media.Color.FromRgb(r,g,b));brush.Freeze();return brush;}
  public static WpfTheme FromMode(string mode) {
   if(string.Equals(mode,"System",StringComparison.OrdinalIgnoreCase)&&SystemParameters.HighContrast) {
    var baseColor=((SolidColorBrush)SystemColors.WindowBrush).Color;
    bool contrastDark=(baseColor.R*299+baseColor.G*587+baseColor.B*114)<128000;
    return new WpfTheme { Dark=contrastDark,HighContrast=true,Background=SystemColors.WindowBrush,Surface=SystemColors.WindowBrush,Header=SystemColors.ControlBrush,
     Text=SystemColors.WindowTextBrush,Muted=SystemColors.WindowTextBrush,Border=SystemColors.WindowTextBrush,
     Accent=SystemColors.HighlightBrush,Selected=SystemColors.HighlightBrush,OnAccent=SystemColors.HighlightTextBrush,
     InputBackground=SystemColors.WindowBrush,InputText=SystemColors.WindowTextBrush };
   }
   bool dark=string.Equals(mode,"Dark",StringComparison.OrdinalIgnoreCase);
   if(string.Equals(mode,"System",StringComparison.OrdinalIgnoreCase)) {
    try {using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
     dark=key!=null&&Convert.ToInt32(key.GetValue("AppsUseLightTheme",1))==0;
    }catch(Exception){dark=false;}
   }
   return dark?new WpfTheme {
    Dark=true,Background=Color(16,27,40),Surface=Color(23,38,53),Header=Color(30,52,74),Text=Color(242,247,252),Muted=Color(188,207,223),Border=Color(58,83,106),Accent=Color(8,124,178),Selected=Color(36,67,90),OnAccent=Brushes.White,InputBackground=Brushes.White,InputText=Color(23,50,77)
   }:new WpfTheme {
    Dark=false,Background=Color(245,248,251),Surface=Brushes.White,Header=Color(235,244,250),Text=Color(23,50,77),Muted=Color(78,101,121),Border=Color(193,211,225),Accent=Color(0,106,154),Selected=Color(218,239,249),OnAccent=Brushes.White,InputBackground=Brushes.White,InputText=Color(23,50,77)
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
   var border=new FrameworkElementFactory(typeof(Border));
   border.Name="Chrome";
   border.SetBinding(System.Windows.Controls.Border.BackgroundProperty,new System.Windows.Data.Binding("Background") { RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
   border.SetBinding(System.Windows.Controls.Border.BorderBrushProperty,new System.Windows.Data.Binding("BorderBrush") { RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
   border.SetValue(System.Windows.Controls.Border.BorderThicknessProperty,new Thickness(1));border.SetValue(System.Windows.Controls.Border.CornerRadiusProperty,new CornerRadius(3));
   var content=new FrameworkElementFactory(typeof(ContentPresenter));
   content.Name="ButtonContent";
   content.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Center);
   content.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);
   content.SetBinding(ContentPresenter.MarginProperty,new System.Windows.Data.Binding("Padding") { RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
   border.AppendChild(content);
   var template=new ControlTemplate(typeof(Button));template.VisualTree=border;
   var focus=new Trigger {Property=Button.IsKeyboardFocusedProperty,Value=true};
   focus.Setters.Add(new Setter(System.Windows.Controls.Border.BorderBrushProperty,Accent,"Chrome"));template.Triggers.Add(focus);
   var hover=new Trigger {Property=Button.IsMouseOverProperty,Value=true};
   hover.Setters.Add(new Setter(System.Windows.Controls.Border.BackgroundProperty,primary?Color(25,154,207):Selected,"Chrome"));
   hover.Setters.Add(new Setter(System.Windows.Controls.Border.BorderBrushProperty,Accent,"Chrome"));template.Triggers.Add(hover);
   var pressed=new Trigger {Property=Button.IsPressedProperty,Value=true};
   pressed.Setters.Add(new Setter(System.Windows.Controls.Border.BackgroundProperty,primary?Color(0,91,141):Accent,"Chrome"));
   pressed.Setters.Add(new Setter(System.Windows.Documents.TextElement.ForegroundProperty,OnAccent,"ButtonContent"));template.Triggers.Add(pressed);
   var disabled=new Trigger {Property=Button.IsEnabledProperty,Value=false};
   disabled.Setters.Add(new Setter(UIElement.OpacityProperty,0.46));template.Triggers.Add(disabled);
   button.Template=template;
  }
  public void Apply(ComboBox box) {
   box.Background=InputBackground;box.Foreground=InputText;box.BorderBrush=Border;box.BorderThickness=new Thickness(1);
   box.VerticalContentAlignment=VerticalAlignment.Center;
   var items=new Style(typeof(ComboBoxItem));
   var border=new FrameworkElementFactory(typeof(Border));
   border.SetBinding(System.Windows.Controls.Border.BackgroundProperty,new System.Windows.Data.Binding("Background") {RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)});
   var content=new FrameworkElementFactory(typeof(ContentPresenter));
   content.SetValue(ContentPresenter.MarginProperty,new Thickness(7,4,7,4));
   content.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);
   content.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Left);
   border.AppendChild(content);var template=new ControlTemplate(typeof(ComboBoxItem));template.VisualTree=border;
   items.Setters.Add(new Setter(Control.TemplateProperty,template));
   items.Setters.Add(new Setter(Control.BackgroundProperty,InputBackground));
   items.Setters.Add(new Setter(Control.ForegroundProperty,InputText));
   items.Setters.Add(new Setter(FrameworkElement.MinHeightProperty,27.0));
   items.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty,VerticalAlignment.Center));
   var hover=new Trigger {Property=ComboBoxItem.IsHighlightedProperty,Value=true};
   hover.Setters.Add(new Setter(Control.BackgroundProperty,Accent));
   hover.Setters.Add(new Setter(Control.ForegroundProperty,OnAccent));items.Triggers.Add(hover);
   var selected=new Trigger {Property=ComboBoxItem.IsSelectedProperty,Value=true};
   selected.Setters.Add(new Setter(Control.BackgroundProperty,Accent));
   selected.Setters.Add(new Setter(Control.ForegroundProperty,OnAccent));items.Triggers.Add(selected);
   box.ItemContainerStyle=items;
  }
  public void Apply(CheckBox box) {
   box.Foreground=Text;box.Background=Surface;box.VerticalContentAlignment=VerticalAlignment.Center;
   var stack=new FrameworkElementFactory(typeof(StackPanel));
   stack.SetValue(StackPanel.OrientationProperty,Orientation.Horizontal);
   stack.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
   var square=new FrameworkElementFactory(typeof(Border));square.Name="Square";
   square.SetValue(FrameworkElement.WidthProperty,17.0);square.SetValue(FrameworkElement.HeightProperty,17.0);
   square.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
   square.SetValue(System.Windows.Controls.Border.BorderThicknessProperty,new Thickness(1));
   square.SetValue(System.Windows.Controls.Border.BorderBrushProperty,Border);
   square.SetValue(System.Windows.Controls.Border.BackgroundProperty,InputBackground);
   square.SetValue(System.Windows.Controls.Border.CornerRadiusProperty,new CornerRadius(2));
   var mark=new FrameworkElementFactory(typeof(TextBlock));mark.Name="Mark";
   mark.SetValue(TextBlock.TextProperty,"✓");mark.SetValue(TextBlock.FontFamilyProperty,new FontFamily("Segoe UI Symbol"));
   mark.SetValue(TextBlock.FontWeightProperty,FontWeights.Bold);mark.SetValue(TextBlock.FontSizeProperty,13.0);
   mark.SetValue(TextBlock.TextAlignmentProperty,TextAlignment.Center);
   mark.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
   mark.SetValue(UIElement.VisibilityProperty,Visibility.Collapsed);
   mark.SetValue(TextBlock.ForegroundProperty,OnAccent);
   square.AppendChild(mark);stack.AppendChild(square);
   var label=new FrameworkElementFactory(typeof(ContentPresenter));
   label.SetValue(ContentPresenter.ContentSourceProperty,"Content");
   label.SetValue(FrameworkElement.MarginProperty,new Thickness(6,0,0,0));
   label.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
   stack.AppendChild(label);
   var template=new ControlTemplate(typeof(CheckBox));template.VisualTree=stack;
   var checkedState=new Trigger {Property=CheckBox.IsCheckedProperty,Value=true};
   checkedState.Setters.Add(new Setter(UIElement.VisibilityProperty,Visibility.Visible,"Mark"));
   checkedState.Setters.Add(new Setter(System.Windows.Controls.Border.BackgroundProperty,Accent,"Square"));
   template.Triggers.Add(checkedState);
   var focus=new Trigger {Property=CheckBox.IsKeyboardFocusedProperty,Value=true};
   focus.Setters.Add(new Setter(System.Windows.Controls.Border.BorderBrushProperty,Accent,"Square"));
   focus.Setters.Add(new Setter(System.Windows.Controls.Border.BorderThicknessProperty,new Thickness(2),"Square"));
   template.Triggers.Add(focus);
   box.Template=template;
  }
  public Style TabStyle() {
   var border=new FrameworkElementFactory(typeof(Border));
   border.SetBinding(System.Windows.Controls.Border.BackgroundProperty,new System.Windows.Data.Binding("Background") { RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
   border.SetBinding(System.Windows.Controls.Border.BorderBrushProperty,new System.Windows.Data.Binding("BorderBrush") { RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
   border.SetValue(System.Windows.Controls.Border.BorderThicknessProperty,new Thickness(1,1,1,0));
   var content=new FrameworkElementFactory(typeof(ContentPresenter));
   content.SetValue(ContentPresenter.ContentSourceProperty,"Header");
   content.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Center);
   content.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);
   content.SetValue(ContentPresenter.MarginProperty,new Thickness(16,7,16,7));
   border.AppendChild(content);
   var template=new ControlTemplate(typeof(TabItem));template.VisualTree=border;
   var style=new Style(typeof(TabItem));style.Setters.Add(new Setter(Control.TemplateProperty,template));
   style.Setters.Add(new Setter(Control.BackgroundProperty,Header));
   style.Setters.Add(new Setter(Control.ForegroundProperty,Text));
   style.Setters.Add(new Setter(Control.BorderBrushProperty,Border));
   var selected=new Trigger {Property=TabItem.IsSelectedProperty,Value=true};
   selected.Setters.Add(new Setter(Control.BackgroundProperty,Accent));selected.Setters.Add(new Setter(Control.ForegroundProperty,OnAccent));style.Triggers.Add(selected);
   var focus=new Trigger {Property=TabItem.IsKeyboardFocusedProperty,Value=true};focus.Setters.Add(new Setter(Control.BorderBrushProperty,Accent));style.Triggers.Add(focus);
   return style;
  }
 }
}
