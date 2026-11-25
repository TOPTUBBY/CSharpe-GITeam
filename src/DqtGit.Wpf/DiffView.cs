using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace DqtGit.Wpf {
 // Keep the source text selectable while making additions, deletions and hunks readable.
 public sealed class DiffView : RichTextBox {
  static readonly Brush Added=FrozenBrush(224,247,230);
  static readonly Brush Removed=FrozenBrush(255,229,229);
  static readonly Brush Hunk=FrozenBrush(229,240,254);
  static readonly Brush AddedText=FrozenBrush(23,86,42);
  static readonly Brush RemovedText=FrozenBrush(131,34,34);
  static readonly Brush HunkText=FrozenBrush(27,72,133);
  const int MaxLines=4000;

  public DiffView() {
   IsReadOnly=true;FontFamily=new FontFamily("Consolas");FontSize=12;
   VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
   HorizontalScrollBarVisibility=ScrollBarVisibility.Auto;
   Document.PagePadding=new Thickness(8);
  }

  static Brush FrozenBrush(byte red,byte green,byte blue) {
   var brush=new SolidColorBrush(Color.FromRgb(red,green,blue));brush.Freeze();return brush;
  }

  public void ShowDiff(string value) {
   var document=new FlowDocument { FontFamily=FontFamily,FontSize=FontSize,PagePadding=new Thickness(8) };
   if(string.IsNullOrEmpty(value)) {Document=document;return;}
   var lines=value.Replace("\r\n","\n").Split('\n');
   int count=Math.Min(lines.Length,MaxLines);
   for(int i=0;i<count;i++) {
    if(i==count-1&&lines[i].Length==0)break;
    string line=lines[i];var paragraph=new Paragraph(new Run(line)) { Margin=new Thickness(0),LineHeight=15 };
    if(line.StartsWith("+",StringComparison.Ordinal)&&!line.StartsWith("+++",StringComparison.Ordinal)) {paragraph.Background=Added;paragraph.Foreground=AddedText;}
    else if(line.StartsWith("-",StringComparison.Ordinal)&&!line.StartsWith("---",StringComparison.Ordinal)) {paragraph.Background=Removed;paragraph.Foreground=RemovedText;}
    else if(line.StartsWith("@@",StringComparison.Ordinal)) {paragraph.Background=Hunk;paragraph.Foreground=HunkText;}
    document.Blocks.Add(paragraph);
   }
   if(lines.Length>MaxLines)document.Blocks.Add(new Paragraph(new Run("[Preview limited to 4,000 lines; open the file externally for the complete diff.]")) { Foreground=HunkText });
   Document=document;ScrollToHome();
  }
 }
}
