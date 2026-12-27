using System;using System.IO;using System.Runtime.InteropServices;using System.Text;
partial class CmdPause {
IntPtr saveUiThread=IntPtr.Zero,saveUiPath=IntPtr.Zero;long saveUiModule;int saveUiStage;long saveUiStartOffset,saveUiStopOffset;

void EnsureSaveUi(){
 if(game==null||saveUiStage==4||saveUiStage<0)return;
 try {
  if(saveUiThread!=IntPtr.Zero){if(WaitForSingleObject(saveUiThread,0)!=0)return;uint result;if(!GetExitCodeThread(saveUiThread,out result))throw new Exception("Cannot read saveUi helper result.");CloseHandle(saveUiThread);saveUiThread=IntPtr.Zero;
   if(saveUiStage==1){if(saveUiPath!=IntPtr.Zero){VirtualFreeEx(process,saveUiPath,UIntPtr.Zero,0x8000);saveUiPath=IntPtr.Zero;}if(result==0)throw new Exception("Cannot load saveUi helper.");saveUiModule=result;saveUiStage=2;}else{saveUiStage=result==1?4:result==2?2:-1;return;}
  }
  
  if(saveUiStage==0){string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"source","RA2-SaveUI.dll");if(!File.Exists(path)){saveUiStage=-1;return;}
   IntPtr local=LoadLibraryEx(path,IntPtr.Zero,1);if(local==IntPtr.Zero)throw new Exception("Cannot inspect saveUi helper.");try{IntPtr start=GetProcAddress(local,"SaveUiStart"),stop=GetProcAddress(local,"SaveUiStop");if(start==IntPtr.Zero||stop==IntPtr.Zero)throw new Exception("Invalid saveUi helper.");saveUiStartOffset=start.ToInt64()-local.ToInt64();saveUiStopOffset=stop.ToInt64()-local.ToInt64();}finally{FreeLibrary(local);}
   byte[] bytes=Encoding.Unicode.GetBytes(path+"\0");saveUiPath=VirtualAllocEx(process,IntPtr.Zero,(UIntPtr)bytes.Length,0x3000,4);IntPtr written;if(saveUiPath==IntPtr.Zero||!WriteProcessMemory(process,saveUiPath,bytes,bytes.Length,out written)||written.ToInt64()!=bytes.Length)throw new Exception("Cannot prepare saveUi helper.");saveUiThread=CameraThread(GetProcAddress(GetModuleHandle("kernel32.dll"),"LoadLibraryW").ToInt64(),saveUiPath);saveUiStage=1;return;
  }
  if(saveUiStage==2){saveUiThread=CameraThread(saveUiModule+saveUiStartOffset,IntPtr.Zero);saveUiStage=3;}
 }catch {saveUiStage=-1;}
}
void StopSaveUi(){
 try{if(game!=null&&!game.HasExited&&process!=IntPtr.Zero){
  if(saveUiThread!=IntPtr.Zero && WaitForSingleObject(saveUiThread,3000)==0){uint result;GetExitCodeThread(saveUiThread,out result);if(saveUiStage==1)saveUiModule=result;}
  if(saveUiModule!=0){IntPtr stop=CameraThread(saveUiModule+saveUiStopOffset,IntPtr.Zero);WaitForSingleObject(stop,3000);CloseHandle(stop);}
 }}catch{}finally{if(saveUiThread!=IntPtr.Zero)CloseHandle(saveUiThread);saveUiThread=IntPtr.Zero;saveUiPath=IntPtr.Zero;saveUiModule=0;saveUiStage=0;}
}
}

