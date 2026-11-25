using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace DqtGit.Wpf {
 public static class GraphCanvas {
  const double Step=16,Height=40,Left=14;
  public static Canvas Create(GraphHistoryRow row,Brush[] colors,bool allLanes) {
   int lanes=Math.Max(row.Before.Length,row.After.Length);
   double width=allLanes?Math.Max(150,Left+(lanes+1)*Step):150;
   var canvas=new Canvas {Width=width,Height=Height,SnapsToDevicePixels=true,IsHitTestVisible=false,
    Clip=new RectangleGeometry(new Rect(0,0,width,Height))};
   Func<int,double> x=column=>Left+column*Step;
   for(int i=0;i<row.Before.Length;i++) {
    string lane=row.Before[i];int to=Array.IndexOf(row.After,lane);
    Brush color=colors[row.BeforeColors[i]%colors.Length];
    Stroke(canvas,x(i),0,x(i),Height/2,color);
    if(to>=0)Stroke(canvas,x(i),Height/2,x(to),Height,color);
   }
   foreach(string parent in row.Parents) {
    int to=Array.IndexOf(row.After,parent);
    if(to>=0)Stroke(canvas,x(row.Column),Height/2,x(to),Height,colors[row.AfterColors[to]%colors.Length]);
   }
   var circle=new Ellipse {Width=10,Height=10,Fill=colors[row.NodeColor%colors.Length],Stroke=Brushes.White,StrokeThickness=1};
   Canvas.SetLeft(circle,x(row.Column)-5);Canvas.SetTop(circle,Height/2-5);canvas.Children.Add(circle);
   if(row.Parents.Length>1){var outline=new Ellipse {Width=14,Height=14,Stroke=colors[row.NodeColor%colors.Length],StrokeThickness=1.5};
    Canvas.SetLeft(outline,x(row.Column)-7);Canvas.SetTop(outline,Height/2-7);canvas.Children.Add(outline);}
   if(!allLanes){int hidden=Math.Max(0,lanes-8);if(hidden>0){var badge=new TextBlock {Text="+"+hidden,
     Foreground=colors[0],FontSize=11,FontWeight=FontWeights.SemiBold};
     Canvas.SetLeft(badge,width-25);Canvas.SetTop(badge,2);canvas.Children.Add(badge);}}
   return canvas;
  }
  static void Stroke(Canvas canvas,double x1,double y1,double x2,double y2,Brush brush) {
   canvas.Children.Add(new Line {X1=x1,Y1=y1,X2=x2,Y2=y2,Stroke=brush,StrokeThickness=2,
    StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
  }
 }
}
