#include <windows.h>
#include <mmsystem.h>
#include <stdint.h>
#include <string.h>
/* RA2 Steam 1.006 only. Camera interpolation never advances simulation. */
typedef int (__attribute__((thiscall)) *PanFn)(void*,int,int*,int);
typedef void (__attribute__((thiscall)) *DrawFn)(void*);
static PanFn pan=(PanFn)0x499b60;
static DrawFn draw=(DrawFn)0x4e0b30;
static int pending[8]; static volatile LONG enabled=0; static BOOL installed=FALSE;
static DWORD sites[]={0x5405a8,0x5405c5,0x5405e0,0x5405fc,0x54069d};
static BYTE originals[5][5];
__declspec(dllexport) volatile LONG draw_count, wait_count, queued_distance, applied_distance;
static BOOL running(void){DWORD p=*(DWORD*)0xa3d290,s=*(DWORD*)0xa3d298;return enabled && p && (s==0||s==5) && *(BYTE*)0xa40958==1 && !*(DWORD*)(p+0x62c) && !*(DWORD*)0xa40d48 && !(*(DWORD*)0xa3f600&3);}
static int __attribute__((thiscall)) queue_pan(void *self,int direction,int *distance,int apply){
 if(running() && apply && direction>=0 && direction<8 && *distance>0 && *distance<=256){pending[direction]+=*distance;queued_distance+=*distance;return 1;}
 return pan(self,direction,distance,apply);
}
static void redraw(void){void *camera=*(void**)0x83996c;((DrawFn)(*(void***)camera)[0x5c/4])(camera);((void(*)(void))0x4c1ae0)();draw((void*)0x8324e0);draw_count++;}
static void camera_wait(void){
 wait_count++;
 if(!enabled){memset(pending,0,sizeof(pending));((void(*)(void))0x540960)();return;} DWORD scenario=*(DWORD*)0xa3d290; int total=0;for(int i=0;i<8;i++)total+=pending[i];
 if(total){
  DWORD start=*(DWORD*)0x839990, ticks=*(DWORD*)0x839998;
  DWORD deadline=(start+ticks)<<4;
  int remaining=(int)(deadline-timeGetTime());
  if(start==0xffffffff || remaining<0 || remaining>128)remaining=0;
  int slices=(remaining+7)/8;if(slices<1)slices=1;
  while(slices){if(*(DWORD*)0xa3d290!=scenario || !*(BYTE*)0xa40958){memset(pending,0,sizeof(pending));break;}
   BOOL moved=FALSE;
   for(int i=0;i<8;i++){int amount=pending[i]/slices;pending[i]-=amount;if(amount){pan((void*)0x8324e0,i,&amount,1);applied_distance+=amount;moved=TRUE;}}
   if(moved)redraw();
   slices--;
   if(slices){int left=(int)(deadline-timeGetTime());if(left<=0 || !running())slices=1;else Sleep(left<8?left:8);}
  }
 }
 ((void(*)(void))0x540960)();
}
static BOOL patch(DWORD at,void *fn){DWORD old;BYTE b[5]={0xe8};*(int*)(b+1)=(int)((BYTE*)fn-(BYTE*)(at+5));if(!VirtualProtect((void*)at,5,PAGE_EXECUTE_READWRITE,&old))return FALSE;memcpy((void*)at,b,5);FlushInstructionCache(GetCurrentProcess(),(void*)at,5);DWORD ignored;VirtualProtect((void*)at,5,old,&ignored);return TRUE;}
static BOOL install(void){
 if((DWORD)GetModuleHandleA(NULL)!=0x400000)return FALSE;
 for(int i=0;i<5;i++){BYTE *p=(BYTE*)sites[i];DWORD target=i==4?0x540960:0x499b60;if(p[0]!=0xe8 || (DWORD)(p+5+*(int*)(p+1))!=target)return FALSE;memcpy(originals[i],p,5);}
 for(int i=0;i<5;i++)if(!patch(sites[i],i==4?(void*)camera_wait:(void*)queue_pan)){for(int j=0;j<i;j++){DWORD old,z;VirtualProtect((void*)sites[j],5,PAGE_EXECUTE_READWRITE,&old);memcpy((void*)sites[j],originals[j],5);FlushInstructionCache(GetCurrentProcess(),(void*)sites[j],5);VirtualProtect((void*)sites[j],5,old,&z);}return FALSE;}
 return TRUE;
}
__declspec(dllexport) DWORD WINAPI CameraStart(LPVOID arg){if(!installed){if(!install())return 0;installed=TRUE;}InterlockedExchange(&enabled,1);return 1;}
__declspec(dllexport) DWORD WINAPI CameraStop(LPVOID arg){InterlockedExchange(&enabled,0);return 1;}
BOOL WINAPI DllMain(HINSTANCE h,DWORD reason,LPVOID reserved){if(reason==DLL_PROCESS_ATTACH)DisableThreadLibraryCalls(h);return TRUE;}
