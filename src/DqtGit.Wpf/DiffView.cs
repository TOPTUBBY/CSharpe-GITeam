using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace DqtGit.Wpf {
 // Keep the source text selectable while making additions, deletions and hunks readable.
 public sealed class DiffView : RichTextBox {
  static readonly Brush LightAdded=FrozenBrush(224,247,230);
  static readonly Brush LightRemoved=FrozenBrush(255,229,229);
  static readonly Brush LightHunk=FrozenBrush(229,240,254);
  static readonly Brush LightAddedText=FrozenBrush(23,86,42);
  static readonly Brush LightRemovedText=FrozenBrush(131,34,34);
  static readonly Brush LightHunkText=FrozenBrush(27,72,133);
  static readonly Brush DarkAdded=FrozenBrush(34,63,49);
  static readonly Brush DarkRemoved=FrozenBrush(76,42,51);
  static readonly Brush DarkHunk=FrozenBrush(37,67,93);
  static readonly Brush DarkAddedText=FrozenBrush(179,246,197);
  static readonly Brush DarkRemovedText=FrozenBrush(255,196,202);
  static readonly Brush DarkHunkText=FrozenBrush(196,223,255);
  const int MaxLines=4000;
  bool dark;
  bool highContrast;
  string currentText;

  public DiffView() {
   IsReadOnly=true;FontFamily=new FontFamily("Consolas");FontSize=12;
   VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
   HorizontalScrollBarVisibility=ScrollBarVisibility.Auto;
   Document.PagePadding=new Thickness(8);
  }

  static Brush FrozenBrush(byte red,byte green,byte blue) {
   var brush=new SolidColorBrush(Color.FromRgb(red,green,blue));brush.Freeze();return brush;
  }

  public void SetTheme(WpfTheme palette) {
   dark=palette.Dark;highContrast=palette.HighContrast;Background=palette.Surface;Foreground=palette.Text;BorderBrush=palette.Border;
   ShowDiff(currentText);
  }

  public void ShowDiff(string value) {
   currentText=value;
   var document=new FlowDocument { FontFamily=FontFamily,FontSize=FontSize,PagePadding=new Thickness(8),Background=Background,Foreground=Foreground };
   if(string.IsNullOrEmpty(value)) {Document=document;return;}
   var lines=value.Replace("\r\n","\n").Split('\n');
   int count=Math.Min(lines.Length,MaxLines);
   for(int i=0;i<count;i++) {
    if(i==count-1&&lines[i].Length==0)break;
    string line=lines[i];var paragraph=new Paragraph(new Run(line)) { Margin=new Thickness(0),LineHeight=15 };
    if(!highContrast&&line.StartsWith("+",StringComparison.Ordinal)&&!line.StartsWith("+++",StringComparison.Ordinal)) {paragraph.Background=dark?DarkAdded:LightAdded;paragraph.Foreground=dark?DarkAddedText:LightAddedText;}
    else if(!highContrast&&line.StartsWith("-",StringComparison.Ordinal)&&!line.StartsWith("---",StringComparison.Ordinal)) {paragraph.Background=dark?DarkRemoved:LightRemoved;paragraph.Foreground=dark?DarkRemovedText:LightRemovedText;}
    else if(!highContrast&&line.StartsWith("@@",StringComparison.Ordinal)) {paragraph.Background=dark?DarkHunk:LightHunk;paragraph.Foreground=dark?DarkHunkText:LightHunkText;}
    document.Blocks.Add(paragraph);
   }
   if(lines.Length>MaxLines)document.Blocks.Add(new Paragraph(new Run("[Preview limited to 4,000 lines; open the file externally for the complete diff.]")) { Foreground=dark?DarkHunkText:LightHunkText });
   Document=document;ScrollToHome();
  }
 }
}
