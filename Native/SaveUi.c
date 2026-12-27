#include <windows.h>
#include <stdint.h>
#include <stdio.h>
#include <string.h>
 static HWND host,dialog,hint; static DWORD threadId,vt; static LONG enabled,busy;
typedef int (__stdcall *MessageFn)(const WCHAR*,const WCHAR*,const WCHAR*,const WCHAR*,int);
static MessageFn gameMessage;
static BOOL readable(const void *p,SIZE_T n){MEMORY_BASIC_INFORMATION m;return p&&VirtualQuery(p,&m,sizeof m)&&m.State==MEM_COMMIT&&!(m.Protect&(PAGE_NOACCESS|PAGE_GUARD))&&(uintptr_t)p+n<=(uintptr_t)m.BaseAddress+m.RegionSize;}
static DWORD *object(HWND w){DWORD *p=(DWORD*)GetWindowLongA(w,8);if(!readable(p,0x38)||p[0]!=vt||(p[1]!=1&&p[1]!=2)||p[6]!=0xffffffff)return NULL;return p;}
static HWND list(HWND w,DWORD *p){return GetDlgItem(w,p[1]==1?0x525:0x527);}
static BOOL CALLBACK findDialog(HWND w,LPARAM unused){(void)unused;if(IsWindowVisible(w)&&object(w)&&list(w,object(w))){dialog=w;return FALSE;}return TRUE;}
static void updateHint(void){HWND old=dialog;dialog=NULL;EnumThreadWindows(threadId,findDialog,0);if(!dialog)EnumChildWindows(host,findDialog,0);if(old!=dialog||!IsWindow(hint)){hint=NULL;if(dialog){hint=GetDlgItem(dialog,0x40c);if(hint){SendMessageA(hint,0x4b2,0,(LPARAM)L"Press Del to delete a save.");ShowWindow(hint,SW_SHOW);InvalidateRect(hint,NULL,TRUE);}}}}
static void deleteSelected(void){DWORD *p=object(dialog);if(!p)return;HWND lb=list(dialog,p);int row=(int)SendMessageA(lb,LB_GETCURSEL,0,0);if(row<0)return;BYTE *entry=(BYTE*)SendMessageA(lb,LB_GETITEMDATA,row,0);if(!readable(entry,0x1bc)||!entry[0x1b4]||entry[0x1b5])return;
// Validate against the owning vector before trusting list item data.
if(p[12]>100000||!readable((void*)p[9],p[12]*4))return;
BOOL owned=FALSE;for(DWORD i=0;i<p[12];i++)if(((DWORD*)p[9])[i]==(DWORD)entry){owned=TRUE;break;}if(!owned)return;
char name[33];memcpy(name,entry+0x100,32);name[32]=0;if(!memchr(entry+0x100,0,32)||!name[0]||strpbrk(name,"/\\:"))return;
WCHAR title[129],prompt[256];memcpy(title,entry,256);title[128]=0;_snwprintf(prompt,255,L"Delete this save?\n\n%s",title);prompt[255]=0;
busy=1;int answer=gameMessage(prompt,L"Delete",L"Cancel",NULL,0);
if(enabled&&answer==0&&object(dialog)==p&&(BYTE*)SendMessageA(lb,LB_GETITEMDATA,row,0)==entry){typedef unsigned char (__attribute__((thiscall))*DeleteFn)(void*,const char*);DeleteFn fn=(DeleteFn)((DWORD*)p[0])[3];if(fn(p,name)){SendMessageA(lb,LB_DELETESTRING,row,0);int count=(int)SendMessageA(lb,LB_GETCOUNT,0,0);if(count>0)SendMessageA(lb,LB_SETCURSEL,row<count?row:count-1,0);if(p[1]==2)SendMessageA(dialog,WM_COMMAND,MAKEWPARAM(0x527,LBN_SELCHANGE),(LPARAM)lb);if(p[1]==1)EnableWindow(GetDlgItem(dialog,0x40f),count>0);InvalidateRect(lb,NULL,TRUE);}else gameMessage(L"The save could not be deleted.",L"OK",NULL,NULL,0);}
busy=0;if(IsWindow(hint)){ShowWindow(hint,SW_SHOW);InvalidateRect(hint,NULL,TRUE);}RedrawWindow(dialog,NULL,NULL,RDW_INVALIDATE|RDW_ALLCHILDREN|RDW_UPDATENOW);}
static BYTE *site;static BOOL installed;static unsigned char (*pump)(void);static int keyDown;
static unsigned char savePump(void){unsigned char result=pump();if(enabled&&!busy){updateHint();BOOL down=(GetAsyncKeyState(VK_DELETE)&0x8000)!=0;DWORD pid=0;GetWindowThreadProcessId(GetForegroundWindow(),&pid);if(down&&!keyDown&&pid==GetCurrentProcessId()&&dialog){keyDown=1;deleteSelected();}keyDown=down;}else if(!enabled&&IsWindow(hint)){ShowWindow(hint,SW_HIDE);hint=NULL;}return result;}static BOOL CALLBACK findHost(HWND w,LPARAM data){(void)data;DWORD pid;DWORD t=GetWindowThreadProcessId(w,&pid);char cls[80];GetClassNameA(w,cls,80);if(pid==GetCurrentProcessId()&&(!strcmp(cls,"Red Alert 2")||!strcmp(cls,"Yuri's Revenge"))){host=w;threadId=t;return FALSE;}return TRUE;}
__declspec(dllexport) DWORD WINAPI SaveUiStart(void *unused){(void)unused;if(enabled)return 1;if(installed){enabled=1;return 1;}DWORD base=(DWORD)GetModuleHandleW(NULL);if(base!=0x400000)return 0;char path[MAX_PATH];GetModuleFileNameA(NULL,path,MAX_PATH);char *n=strrchr(path,'\\');n=n?n+1:path;BOOL yr=!lstrcmpiA(n,"gamemd.exe");if(!yr&&lstrcmpiA(n,"game.exe"))return 0;vt=yr?0x7ed2e4:0x7a581c;gameMessage=(MessageFn)(yr?0x5d3490:0x5b46b0);EnumWindows(findHost,0);if(!host)return 2;site=(BYTE*)(yr?0x559002:0x53b9a9);pump=(void*)(yr?0x623120:0x6000d0);if(site[0]!=0xe8||(DWORD)(site+5+*(int*)(site+1))!=(DWORD)pump)return 0;DWORD protect;if(!VirtualProtect(site,5,PAGE_EXECUTE_READWRITE,&protect))return 0;site[0]=0xe8;*(int*)(site+1)=(BYTE*)savePump-site-5;FlushInstructionCache(GetCurrentProcess(),site,5);DWORD ignored;VirtualProtect(site,5,protect,&ignored);installed=TRUE;enabled=1;return 1;}
__declspec(dllexport) DWORD WINAPI SaveUiStop(void *unused){(void)unused;enabled=0;return 1;}
BOOL WINAPI DllMain(HINSTANCE h,DWORD why,LPVOID reserved){(void)reserved;if(why==DLL_PROCESS_ATTACH){DisableThreadLibraryCalls(h);}return TRUE;}




