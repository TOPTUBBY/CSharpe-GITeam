using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
namespace DqtGit.ProcessHost {
 internal static class Program {
  // This process owns the only handle to its Job. If the caller cancels/kills
  // this host, Windows closes that handle and terminates all descendant helpers.
  static IntPtr job;
  [StructLayout(LayoutKind.Sequential)] struct BasicLimits {
   public long ProcessUserTime;public long JobUserTime;public uint Flags;public UIntPtr MinimumWorkingSet;public UIntPtr MaximumWorkingSet;public uint ActiveProcessLimit;public UIntPtr Affinity;public uint PriorityClass;public uint SchedulingClass;
  }
  [StructLayout(LayoutKind.Sequential)] struct IoCounters {public ulong ReadOps;public ulong WriteOps;public ulong OtherOps;public ulong ReadBytes;public ulong WriteBytes;public ulong OtherBytes;}
  [StructLayout(LayoutKind.Sequential)] struct ExtendedLimits {public BasicLimits Basic;public IoCounters Io;public UIntPtr ProcessMemory;public UIntPtr JobMemory;public UIntPtr PeakProcessMemory;public UIntPtr PeakJobMemory;}
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr CreateJobObject(IntPtr attributes,string name);
  [DllImport("kernel32.dll",SetLastError=true)] static extern bool SetInformationJobObject(IntPtr handle,int infoClass,ref ExtendedLimits limits,uint length);
  [DllImport("kernel32.dll",SetLastError=true)] static extern bool AssignProcessToJobObject(IntPtr handle,IntPtr process);
  [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
  static string Quote(string value){
   var b=new StringBuilder("\"");int n=0;foreach(char c in value){if(c=='\\'){n++;continue;}b.Append('\\',c=='"'?n*2+1:n);n=0;b.Append(c);}b.Append('\\',n*2);return b.Append('"').ToString();
  }
  static int Main(string[] args){
   try{
    if(args.Length==0)throw new ArgumentException("Missing process executable.");
    job=CreateJobObject(IntPtr.Zero,null);if(job==IntPtr.Zero)throw new Win32Exception(Marshal.GetLastWin32Error());
    var limits=new ExtendedLimits();limits.Basic.Flags=0x2000;
    if(!SetInformationJobObject(job,9,ref limits,(uint)Marshal.SizeOf(typeof(ExtendedLimits))))throw new Win32Exception(Marshal.GetLastWin32Error());
    // Assign before starting Git: every child inherits membership, eliminating
    // the race that occurs when a parent attaches a Job after Process.Start.
    if(!AssignProcessToJobObject(job,GetCurrentProcess()))throw new Win32Exception(Marshal.GetLastWin32Error());
    using(var child=Process.Start(new ProcessStartInfo(args[0],string.Join(" ",args.Skip(1).Select(Quote))){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true})){
     var output=Task.Run(()=>child.StandardOutput.BaseStream.CopyTo(Console.OpenStandardOutput()));
     var error=Task.Run(()=>child.StandardError.BaseStream.CopyTo(Console.OpenStandardError()));
     var input=Task.Run(()=>{try{Console.OpenStandardInput().CopyTo(child.StandardInput.BaseStream);}finally{child.StandardInput.Close();}});
     child.WaitForExit();Task.WaitAll(output,error,input);return child.ExitCode;
    }
   }catch(Exception ex){Console.Error.WriteLine("Cannot start an owned Git process: "+ex.Message);return 125;}
   // job deliberately stays open for the lifetime of this short-lived process.
   // Closing it here would terminate the host before its exit code is returned.
  }
 }
}
