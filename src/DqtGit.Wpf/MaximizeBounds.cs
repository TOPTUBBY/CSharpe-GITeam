using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace DqtGit.Wpf {
 // Use the working area of the monitor containing the window, including its taskbar.
 internal static class MaximizeBounds {
  const int GetMinMaxInfo=0x0024;
  const int NearestMonitor=2;
  [StructLayout(LayoutKind.Sequential)]struct Point {public int X,Y;}
  [StructLayout(LayoutKind.Sequential)]struct Rect {public int Left,Top,Right,Bottom;}
  [StructLayout(LayoutKind.Sequential)]struct MinMaxInfo {
   public Point Reserved,MaxSize,MaxPosition,MinTrackSize,MaxTrackSize;
  }
  [StructLayout(LayoutKind.Sequential)]struct MonitorInfo {
   public int Size;public Rect Monitor,Work;public uint Flags;
  }
  [DllImport("user32.dll")]static extern IntPtr MonitorFromWindow(IntPtr window,int flags);
  [DllImport("user32.dll",CharSet=CharSet.Auto)]static extern bool GetMonitorInfo(IntPtr monitor,ref MonitorInfo info);
  public static void Install(Window window){
   window.SourceInitialized+=(s,e)=>{
    var source=HwndSource.FromHwnd(new WindowInteropHelper(window).Handle);
    if(source!=null)source.AddHook(Hook);
   };
  }
  static IntPtr Hook(IntPtr hwnd,int message,IntPtr wParam,IntPtr lParam,ref bool handled){
     if(message!=GetMinMaxInfo||lParam==IntPtr.Zero)return IntPtr.Zero;
     var monitor=MonitorFromWindow(hwnd,NearestMonitor);
     var info=new MonitorInfo {Size=Marshal.SizeOf(typeof(MonitorInfo))};
     if(monitor==IntPtr.Zero||!GetMonitorInfo(monitor,ref info))return IntPtr.Zero;
     var limits=(MinMaxInfo)Marshal.PtrToStructure(lParam,typeof(MinMaxInfo));
     limits.MaxPosition.X=info.Work.Left-info.Monitor.Left;
     limits.MaxPosition.Y=info.Work.Top-info.Monitor.Top;
     limits.MaxSize.X=info.Work.Right-info.Work.Left;
     // Allow for the non-client edge while keeping the status bar close to the taskbar.
     limits.MaxSize.Y=Math.Max(0,info.Work.Bottom-info.Work.Top-4);
     Marshal.StructureToPtr(limits,lParam,false);handled=true;return IntPtr.Zero;
  }
 }
}
