using System;using System.IO;using System.Runtime.InteropServices;using System.Text;
partial class CmdPause {
[DllImport("kernel32.dll",CharSet=CharSet.Ansi)]static extern IntPtr GetProcAddress(IntPtr h,string name);
[DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr LoadLibraryEx(string path,IntPtr file,uint flags);
[DllImport("kernel32.dll")]static extern bool FreeLibrary(IntPtr h);
[DllImport("kernel32.dll")]static extern IntPtr CreateRemoteThread(IntPtr p,IntPtr a,UIntPtr n,IntPtr fn,IntPtr arg,uint flags,out uint id);
[DllImport("kernel32.dll")]static extern uint WaitForSingleObject(IntPtr h,uint ms);
[DllImport("kernel32.dll")]static extern bool GetExitCodeThread(IntPtr h,out uint code);
IntPtr cameraThread=IntPtr.Zero,cameraPath=IntPtr.Zero;long cameraModule;int cameraStage;long cameraStartOffset,cameraStopOffset;
bool CameraSafeToInstall(){long p=Read(scenario);return (Read(active)&255)==0||p==0||Read(p+0x62c)!=0;}
IntPtr CameraThread(long function,IntPtr argument){uint id;IntPtr t=CreateRemoteThread(process,IntPtr.Zero,UIntPtr.Zero,new IntPtr(function),argument,0,out id);if(t==IntPtr.Zero)throw new Exception("Cannot start camera helper.");return t;}
void EnsureRunningCamera(){
 if(game==null||game.ProcessName!="game"||cameraStage==4||cameraStage<0)return;
 try {
  if(cameraThread!=IntPtr.Zero){if(WaitForSingleObject(cameraThread,0)!=0)return;uint result;if(!GetExitCodeThread(cameraThread,out result))throw new Exception("Cannot read camera helper result.");CloseHandle(cameraThread);cameraThread=IntPtr.Zero;
   if(cameraStage==1){if(cameraPath!=IntPtr.Zero){VirtualFreeEx(process,cameraPath,UIntPtr.Zero,0x8000);cameraPath=IntPtr.Zero;}if(result==0)throw new Exception("Cannot load camera helper.");cameraModule=result;cameraStage=2;}else{cameraStage=result==1?4:-1;return;}
  }
  if(!CameraSafeToInstall())return;
  if(cameraStage==0){string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"source","RA2-Camera.dll");if(!File.Exists(path)){cameraStage=-1;return;}
   IntPtr local=LoadLibraryEx(path,IntPtr.Zero,1);if(local==IntPtr.Zero)throw new Exception("Cannot inspect camera helper.");try{IntPtr start=GetProcAddress(local,"CameraStart"),stop=GetProcAddress(local,"CameraStop");if(start==IntPtr.Zero||stop==IntPtr.Zero)throw new Exception("Invalid camera helper.");cameraStartOffset=start.ToInt64()-local.ToInt64();cameraStopOffset=stop.ToInt64()-local.ToInt64();}finally{FreeLibrary(local);}
   byte[] bytes=Encoding.Unicode.GetBytes(path+"\0");cameraPath=VirtualAllocEx(process,IntPtr.Zero,(UIntPtr)bytes.Length,0x3000,4);IntPtr written;if(cameraPath==IntPtr.Zero||!WriteProcessMemory(process,cameraPath,bytes,bytes.Length,out written)||written.ToInt64()!=bytes.Length)throw new Exception("Cannot prepare camera helper.");cameraThread=CameraThread(GetProcAddress(GetModuleHandle("kernel32.dll"),"LoadLibraryW").ToInt64(),cameraPath);cameraStage=1;return;
  }
  if(cameraStage==2){cameraThread=CameraThread(cameraModule+cameraStartOffset,IntPtr.Zero);cameraStage=3;}
 }catch {cameraStage=-1;}
}
void StopRunningCamera(){
 try{if(game!=null&&!game.HasExited&&process!=IntPtr.Zero){
  if(cameraThread!=IntPtr.Zero && WaitForSingleObject(cameraThread,3000)==0){uint result;GetExitCodeThread(cameraThread,out result);if(cameraStage==1)cameraModule=result;}
  if(cameraModule!=0){IntPtr stop=CameraThread(cameraModule+cameraStopOffset,IntPtr.Zero);WaitForSingleObject(stop,3000);CloseHandle(stop);}
 }}catch{}finally{if(cameraThread!=IntPtr.Zero)CloseHandle(cameraThread);cameraThread=IntPtr.Zero;cameraPath=IntPtr.Zero;cameraModule=0;cameraStage=0;}
}
}
