using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace DqtGit.Wpf {
 // Draw Git's own lane topology as vector strokes; the graph text is never shown to the user.
 public static class GraphCanvas {
  const double Step=9;
  const double Height=24;

  public static Canvas Create(string topology,Brush[] colors) {
   topology=topology??"";
   var canvas=new Canvas { Width=Math.Max(26,(topology.Length+2)*Step),Height=Height,
    SnapsToDevicePixels=true,IsHitTestVisible=false };
   // Paint circles after strokes so crossings never cover a commit node.
   var nodes=new System.Collections.Generic.List<System.Tuple<double,Brush>>();
   for(int i=0;i<topology.Length;i++) {
    double x=(i+1)*Step;
    Brush color=colors[(i/2)%colors.Length];
    switch(topology[i]) {
     case '|': Stroke(canvas,x,0,x,Height,color);break;
     case '*': case 'o':
      Stroke(canvas,x,0,x,Height,color);
      nodes.Add(System.Tuple.Create(x,color));break;
     case '/': Stroke(canvas,x+Step,0,x-Step,Height,color);break;
     case '\\': Stroke(canvas,x-Step,0,x+Step,Height,color);break;
     case '-': case '_': Stroke(canvas,x-Step,Height/2,x+Step,Height/2,color);break;
     case '+': Stroke(canvas,x,0,x,Height,color);Stroke(canvas,x-Step,Height/2,x+Step,Height/2,color);break;
    }
   }
   foreach(var point in nodes) {
    var node=new Ellipse { Width=9,Height=9,Fill=point.Item2,Stroke=Brushes.White,StrokeThickness=1 };
    Canvas.SetLeft(node,point.Item1-4.5);Canvas.SetTop(node,Height/2-4.5);canvas.Children.Add(node);
   }
   return canvas;
  }

  static void Stroke(Canvas canvas,double x1,double y1,double x2,double y2,Brush brush) {
   canvas.Children.Add(new Line { X1=x1,Y1=y1,X2=x2,Y2=y2,Stroke=brush,StrokeThickness=2,
    StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round });
  }
 }
}
