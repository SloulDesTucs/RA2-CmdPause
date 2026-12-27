using System;using System.IO;using System.Drawing;using System.Diagnostics;using System.Linq;using System.Windows.Forms;using System.Runtime.InteropServices;
partial class CmdPause:Form{
[DllImport("kernel32.dll",SetLastError=true)]static extern bool VirtualProtectEx(IntPtr h,IntPtr a,UIntPtr n,uint protect,out uint old);
[DllImport("kernel32.dll",SetLastError=true)]static extern IntPtr VirtualAllocEx(IntPtr h,IntPtr a,UIntPtr n,uint type,uint protect);
[DllImport("kernel32.dll",SetLastError=true)]static extern bool VirtualFreeEx(IntPtr h,IntPtr a,UIntPtr n,uint type);
[DllImport("kernel32.dll")]static extern bool FlushInstructionCache(IntPtr h,IntPtr a,UIntPtr n);
long patchAddress,overlayCallAddress,overlayFunction,wrappedFunction;bool patchApplied,overlayCallApplied;IntPtr overlayStub=IntPtr.Zero;byte[] overlayCallOriginal,overlayCallPatched;
long panSleep,panWaitFunction;long panFlags,panFunction,panClock;long inputFunction,inputDispatch,mapObject,commandTransfer,recordingFlags; long frameAddress;uint previousFrame;bool trackedBattle;long trackedScenario;long outgoingQueue; int optionsKey=27;bool menuKeyDown;uint menuKeyCode;long menuRequest;
// Options normally enters the simulation event queue. During tactical pause,
// request the existing modal menu directly so no simulation tick is needed.
bool HasConfirmedQuit(){uint count=Read(outgoingQueue),tail=Read(outgoingQueue+8);if(count>128||tail>127)return false;for(uint i=0;i<count;i++){uint slot=(tail+128-count+i)&127;uint kind=Read(outgoingQueue+12+slot*111)&255;if(kind==8||kind==0x13)return true;}return false;}
bool OpenPausedMenu(){try{if(!paused||game==null||!SinglePlayer()||Read(scenario)!=pausedPtr||(Read(active)&255)!=1||Read(menuRequest)!=0)return false;return Write(menuRequest,1);}catch{return false;}}
int ReadOptionsKey(string folder,bool yr){string path=Path.Combine(folder,yr?"KeyboardMD.ini":"Keyboard.ini");if(!File.Exists(path)&&yr)path=Path.Combine(folder,"Keyboard.ini");if(!File.Exists(path))return 27;bool section=false;foreach(string line in File.ReadAllLines(path)){string x=line.Trim();if(x.StartsWith("[")){section=x.Equals("[Hotkey]",StringComparison.OrdinalIgnoreCase);continue;}int eq=x.IndexOf('=');if(section&&eq>0&&x.Substring(0,eq).Trim().Equals("Options",StringComparison.OrdinalIgnoreCase)){int value;if(Int32.TryParse(x.Substring(eq+1).Trim(),out value))return value;}}return 27;}
byte[] originalBranch=new byte[]{0x0f,0x85,0x9f,0,0,0};
void Patch(bool enable){
 if(patchAddress==0)return;
 if(enable==patchApplied)return;
 byte[] expected=enable?originalBranch:new byte[]{0x90,0x90,0x90,0x90,0x90,0x90};
 byte[] current=new byte[6];IntPtr count;
 if(!ReadProcessMemory(process,new IntPtr(patchAddress),current,6,out count)||count.ToInt64()!=6)throw new Exception("Cannot inspect pause code.");
 for(int i=0;i<6;i++)if(current[i]!=expected[i])throw new Exception("Pause code changed; refusing to overwrite.");
 uint prior;if(!VirtualProtectEx(process,new IntPtr(patchAddress),(UIntPtr)6,0x40,out prior))throw new Exception("Cannot prepare pause patch.");
 try{byte[] bytes=enable?new byte[]{0x90,0x90,0x90,0x90,0x90,0x90}:originalBranch;
 if(!WriteProcessMemory(process,new IntPtr(patchAddress),bytes,6,out count)||count.ToInt64()!=6)throw new Exception("Cannot apply pause patch.");
 patchApplied=enable;FlushInstructionCache(process,new IntPtr(patchAddress),(UIntPtr)6);
 }finally{uint ignored;VirtualProtectEx(process,new IntPtr(patchAddress),(UIntPtr)6,prior,out ignored);}
}
byte[] ReadBytes(long a,int n){byte[] b=new byte[n];IntPtr count;if(!ReadProcessMemory(process,new IntPtr(a),b,n,out count)||count.ToInt64()!=n)throw new Exception("Cannot inspect game code.");return b;}
byte[] CallBytes(long at,long target){byte[] b=new byte[5];b[0]=0xe8;int rel=checked((int)(target-(at+5)));Array.Copy(BitConverter.GetBytes(rel),0,b,1,4);return b;}
byte[] BuildOverlayStub(IntPtr remote){
 long baseAddress=remote.ToInt64();
 var bytes=new System.Collections.Generic.List<byte>();
 Action<byte[]> emit=x=>bytes.AddRange(x);
 Action<long> imm=x=>emit(BitConverter.GetBytes(checked((int)x)));
 Action<long> call=x=>emit(CallBytes(baseAddress+bytes.Count,x));
 // Keep the counters away from executable instructions; body starts at +64.
 emit(new byte[]{0xeb,0x3e});while(bytes.Count<64)bytes.Add(0);
 emit(new byte[]{0xff,0x05});imm(baseAddress+32);
 emit(new byte[]{0xff,0x05});imm(baseAddress+36);
 emit(new byte[]{0x60}); // preserve render-loop registers around paused input
 if(patchAddress==0){
  // A loaded paused scenario skips the normal first-tick cursor restore.
  // Perform it once on the game thread, without advancing the simulation.
  emit(new byte[]{0x83,0x3d});imm(baseAddress+56);emit(new byte[]{0,0x74});int done=bytes.Count;bytes.Add(0);
  emit(new byte[]{0xc7,0x05});imm(baseAddress+56);imm(0);
  emit(new byte[]{0x8b,0x0d});imm(0x887640+(overlayCallAddress-0x55d84f));
  emit(new byte[]{0x85,0xc9,0x74});int missing=bytes.Count;bytes.Add(0);
  emit(new byte[]{0x83,0x79,0x0c,0x00,0x7d});int visible=bytes.Count;bytes.Add(0);
  emit(new byte[]{0x8b,0x01,0xff,0x50,0x10});
  foreach(int at in new int[]{done,missing,visible})bytes[at]=(byte)(bytes.Count-at-1);
 }

 emit(new byte[]{0x8d,0x44,0x24,0x5c}); // caller local at [esp+0x3c]
 emit(new byte[]{0x8d,0x4c,0x24,0x60}); // caller local at [esp+0x40]
 emit(new byte[]{0x50});
 emit(new byte[]{0x8d,0x54,0x24,0x5c}); // caller local at [esp+0x38], after first push
 emit(new byte[]{0x51,0x52});
 emit(new byte[]{0xb9});imm(mapObject);call(inputFunction);
 emit(new byte[]{0x8d,0x4c,0x24,0x58}); // event local consumed by the normal dispatcher
 call(inputDispatch);
 // Move every render pass, carrying fractional distance between passes.
 // Cap stale elapsed time (first frame/modal menus) to prevent camera jumps.
 emit(new byte[]{0xff,0x15});imm(panClock);
 emit(new byte[]{0x8b,0xd0,0x2b,0x05});imm(baseAddress+40);
 emit(new byte[]{0x89,0x15});imm(baseAddress+40);
 emit(new byte[]{0x83,0xf8,0x32,0x76,0x05,0xb8});imm(16);
 // The menu stores 0 for fastest through 6 for slowest. Keep the
 // previous 21-pixel reference at rate 4 and retain fractional motion.
 long scrollRate=patchAddress==0
  ?0xa8eb70+(overlayCallAddress-0x55d84f)
  :0xa40b24+(overlayCallAddress-0x5400b5);
 emit(new byte[]{0x8b,0x0d});imm(scrollRate);
 emit(new byte[]{0x83,0xf9,0x06,0x76,0x05,0xb9});imm(4);
 emit(new byte[]{0xba});imm(7);
 emit(new byte[]{0x2b,0xd1,0x6b,0xd2,0x07,0x0f,0xaf,0xc2,0x03,0x05});imm(baseAddress+44);
 if(patchAddress==0){
  // Yuri's normal pan advances 21 pixels per simulation tick. Its timer
  // duration is in 16 ms units; preserve that speed with fractional steps.
  emit(new byte[]{0x8b,0x0d});imm(0x887350+(overlayCallAddress-0x55d84f));
  emit(new byte[]{0x83,0xf9,0x01,0x73,0x05,0xb9});imm(1);
  emit(new byte[]{0x83,0xf9,0x06,0x76,0x05,0xb9});imm(2);
  emit(new byte[]{0xc1,0xe1,0x04,0x33,0xd2,0xf7,0xf1});
 }else{emit(new byte[]{0x33,0xd2,0xb9});imm(33);emit(new byte[]{0xf7,0xf1});}
 emit(new byte[]{0x89,0x15});imm(baseAddress+44);
 emit(new byte[]{0xa3});imm(baseAddress+48);
 emit(new byte[]{0x85,0xc0,0x0f,0x84});int panSkip=bytes.Count;imm(0);
 int[] panMasks={1,16,256,4096},panDirections={0,4,6,2};
 for(int i=0;i<4;i++){
  emit(new byte[]{0xf7,0x05});imm(panFlags);imm(panMasks[i]);
  emit(new byte[]{0x0f,0x84});int skip=bytes.Count;imm(0);
  emit(new byte[]{0xff,0x35});imm(baseAddress+48);
  emit(new byte[]{0x8b,0xc4,0x6a,0x01,0x50,0x6a,(byte)panDirections[i],0xb9});imm(mapObject);call(panFunction);
  emit(new byte[]{0x83,0xc4,0x04});
  byte[] rel=BitConverter.GetBytes(bytes.Count-(skip+4));for(int j=0;j<4;j++)bytes[skip+j]=rel[j];
 }
 byte[] panRel=BitConverter.GetBytes(bytes.Count-(panSkip+4));for(int j=0;j<4;j++)bytes[panSkip+j]=panRel[j];
 // Yuri's native camera update precedes this hook. Apply newly queued pan
 // movement before this frame is drawn instead of waiting for the next loop.
 if(patchAddress==0){
  emit(new byte[]{0xf7,0x05});imm(panFlags);imm(0x1111);
  emit(new byte[]{0x74,0x0b,0x8b,0x0d});imm(0x887324+(overlayCallAddress-0x55d84f));
  emit(new byte[]{0x8b,0x01,0xff,0x50,0x5c});
 }
   // Commit pending single-player orders without running simulation or advancing time.
   // Replay and network event processing must never run from this paused UI path.
   emit(new byte[]{0xf7,0x05});imm(recordingFlags);imm(3);
   emit(new byte[]{0x0f,0x85});int replayOrSession1=bytes.Count;imm(0);
   emit(new byte[]{0x83,0x3d});imm(session);emit(new byte[]{0x00});
   emit(new byte[]{0x74,0x0d});
   emit(new byte[]{0x83,0x3d});imm(session);emit(new byte[]{0x05});
   emit(new byte[]{0x0f,0x85});int replayOrSession2=bytes.Count;imm(0);
   call(commandTransfer);
 // Keep the tech-tree flag set so
 // the normal house update still runs its full prerequisite pass on resume.
 // Mirror the local house's native production availability pass.
 bool yr=patchAddress==0;
 long delta=overlayCallAddress-(yr?0x55d84f:0x5400b5);
 int dirtyOffset=yr?0x1fc:0x144;
 var finish=new System.Collections.Generic.List<int>();
 var nextBuilding=new System.Collections.Generic.List<int>();
 Action<byte,System.Collections.Generic.List<int>> branch=(op,list)=>{emit(new byte[]{op});list.Add(bytes.Count);bytes.Add(0);};
 Action<System.Collections.Generic.List<int>> resolve=list=>{foreach(int at in list)bytes[at]=unchecked((byte)checked((sbyte)(bytes.Count-at-1)));};
 emit(new byte[]{0x83,0x3d});imm(menuRequest);emit(new byte[]{0});branch(0x75,finish);
 emit(new byte[]{0x8b,0x35});imm((yr?0xa83d4c:0xa35db4)+delta);
 emit(new byte[]{0x85,0xf6});branch(0x74,finish);
 emit(new byte[]{0x80,0xbe});imm(dirtyOffset);emit(new byte[]{0});branch(0x74,finish);
 emit(new byte[]{0x8b,0x6e,0x78,0x33,0xdb,0x85,0xed});
 var prune=new System.Collections.Generic.List<int>();branch(0x7e,prune);
 int loop=bytes.Count;
 emit(new byte[]{0x8b,0x46,0x6c,0x8b,0x3c,0x98,0x85,0xff});branch(0x74,nextBuilding);
 emit(new byte[]{0x80,0xbf});imm(yr?0x90:0x7d);emit(new byte[]{0});branch(0x74,nextBuilding);
 emit(new byte[]{0x83,0x7f,0x6c,0});branch(0x7e,nextBuilding);
 emit(new byte[]{0x8b,0x17,0x8b,0xcf,0xff,0x92});imm(yr?0x184:0x16c);
 emit(new byte[]{0x83,0xf8,0x13});branch(0x74,nextBuilding);
 emit(new byte[]{0x83,0xbf});imm(yr?0xb4:0xa0);emit(new byte[]{0x13});branch(0x74,nextBuilding);
 emit(new byte[]{0x39,0xb7});imm(yr?0x21c:0x1b4);branch(0x75,nextBuilding);
 emit(new byte[]{0x8b,0x17,0x8b,0xcf,0xff,0x92});imm(yr?0x4e0:0x46c);
 resolve(nextBuilding);
 emit(new byte[]{0x43,0x3b,0xdd,0x7c});bytes.Add(unchecked((byte)checked((sbyte)(loop-bytes.Count-1))));
 resolve(prune);
 emit(new byte[]{0xb9});imm(mapObject);call((yr?0x6a7d20:0x67e1c0)+delta);
 resolve(finish);
   foreach(int at in new int[]{replayOrSession1,replayOrSession2})for(int j=0;j<4;j++)bytes[at+j]=BitConverter.GetBytes(bytes.Count-at-4)[j];
 emit(new byte[]{0x61});
 call(overlayFunction);
 emit(new byte[]{0xb9});imm(mapObject); // restore the original renderer's ECX argument
 call(wrappedFunction);
 // The native pause exit waits for a simulation tick (often 33 ms). Give
 // paused input/rendering its own 8 ms budget, independent of simulation speed.
 emit(new byte[]{0x60,0xff,0x15});imm(panClock);
 emit(new byte[]{0x2b,0x05});imm(baseAddress+40);
 int cameraBudget=patchAddress==0?4:8;
 emit(new byte[]{0x83,0xf8,(byte)cameraBudget,0x73,0x0e,0xb9});imm(cameraBudget);
 emit(new byte[]{0x2b,0xc8,0x51,0xff,0x15});imm(panSleep);
 emit(new byte[]{0x61,0x83,0x04,0x24,0x05}); // skip verified native wait call
 emit(new byte[]{0xff,0x0d});imm(baseAddress+32);bytes.Add(0xc3);
 return bytes.ToArray();
}
void OverlayPatch(bool enable,bool restoreLoadedCursor=false){
 if(enable){
  if(overlayCallApplied)return;
  byte[] current=ReadBytes(overlayCallAddress,5);for(int i=0;i<5;i++)if(current[i]!=overlayCallOriginal[i])throw new Exception("Game loop changed; refusing overlay hook.");
  byte[] waitCall=ReadBytes(overlayCallAddress+5,5),expectedWait=CallBytes(overlayCallAddress+5,panWaitFunction);
  for(int i=0;i<5;i++)if(waitCall[i]!=expectedWait[i])throw new Exception("Pause timing code changed; refusing overlay hook.");
  IntPtr remote=VirtualAllocEx(process,IntPtr.Zero,(UIntPtr)0x1000,0x3000,0x40);if(remote==IntPtr.Zero)throw new Exception("Cannot allocate the overlay refresh stub.");
  bool patchAttempted=false;
  try{
   byte[] code=BuildOverlayStub(remote);if(restoreLoadedCursor)Array.Copy(BitConverter.GetBytes(1),0,code,56,4);IntPtr count;
   if(!WriteProcessMemory(process,remote,code,code.Length,out count)||count.ToInt64()!=code.Length)throw new Exception("Cannot write the overlay refresh stub.");
   FlushInstructionCache(process,remote,(UIntPtr)code.Length);
   InstallPauseLabel(remote);
   byte[] patch=CallBytes(overlayCallAddress,remote.ToInt64());uint oldProtect;
   if(!VirtualProtectEx(process,new IntPtr(overlayCallAddress),(UIntPtr)5,0x40,out oldProtect))throw new Exception("Cannot prepare the overlay hook.");
   try{patchAttempted=true;if(!WriteProcessMemory(process,new IntPtr(overlayCallAddress),patch,5,out count)||count.ToInt64()!=5)throw new Exception("Cannot install the overlay hook.");FlushInstructionCache(process,new IntPtr(overlayCallAddress),(UIntPtr)5);overlayCallPatched=patch;overlayStub=remote;overlayCallApplied=true;}
   finally{uint ignored;VirtualProtectEx(process,new IntPtr(overlayCallAddress),(UIntPtr)5,oldProtect,out ignored);}
  }catch{RemovePauseLabel();if(patchAttempted){try{uint protect;if(VirtualProtectEx(process,new IntPtr(overlayCallAddress),(UIntPtr)5,0x40,out protect)){IntPtr n;WriteProcessMemory(process,new IntPtr(overlayCallAddress),overlayCallOriginal,5,out n);FlushInstructionCache(process,new IntPtr(overlayCallAddress),(UIntPtr)5);uint ignored;VirtualProtectEx(process,new IntPtr(overlayCallAddress),(UIntPtr)5,protect,out ignored);}}catch{}}VirtualFreeEx(process,remote,UIntPtr.Zero,0x8000);throw;}
  return;
 }
 RemovePauseLabel();
 if(overlayCallApplied){
  byte[] current=ReadBytes(overlayCallAddress,5);for(int i=0;i<5;i++)if(current[i]!=overlayCallPatched[i])throw new Exception("Overlay hook changed; refusing to overwrite.");
  uint oldProtect;if(!VirtualProtectEx(process,new IntPtr(overlayCallAddress),(UIntPtr)5,0x40,out oldProtect))throw new Exception("Cannot restore overlay hook protection.");
  try{IntPtr count;if(!WriteProcessMemory(process,new IntPtr(overlayCallAddress),overlayCallOriginal,5,out count)||count.ToInt64()!=5)throw new Exception("Cannot restore overlay hook.");FlushInstructionCache(process,new IntPtr(overlayCallAddress),(UIntPtr)5);overlayCallApplied=false;}
  finally{uint ignored;VirtualProtectEx(process,new IntPtr(overlayCallAddress),(UIntPtr)5,oldProtect,out ignored);}
 }
 if(overlayStub!=IntPtr.Zero){long counter=overlayStub.ToInt64()+32;int started=Environment.TickCount;while(Read(counter)!=0&&unchecked(Environment.TickCount-started)<250)System.Threading.Thread.Sleep(1);if(Read(counter)==0)VirtualFreeEx(process,overlayStub,UIntPtr.Zero,0x8000);overlayStub=IntPtr.Zero;}
}
bool SinglePlayer(){uint mode=Read(session);return mode==0||mode==5;}

[DllImport("kernel32.dll",SetLastError=true)]static extern IntPtr OpenProcess(int a,bool b,int id);
[DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr h);
[DllImport("kernel32.dll",SetLastError=true)]static extern bool ReadProcessMemory(IntPtr h,IntPtr a,byte[] b,int n,out IntPtr read);
[DllImport("kernel32.dll",SetLastError=true)]static extern bool WriteProcessMemory(IntPtr h,IntPtr a,byte[] b,int n,out IntPtr wrote);
[DllImport("user32.dll",SetLastError=true)]static extern IntPtr SetWindowsHookEx(int id,LowLevelKeyboardProc proc,IntPtr module,uint thread);
[DllImport("user32.dll",SetLastError=true)]static extern bool UnhookWindowsHookEx(IntPtr hook);
[DllImport("user32.dll")]static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr wParam,IntPtr lParam);
[DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
[DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
[DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
[DllImport("kernel32.dll",CharSet=CharSet.Auto,SetLastError=true)]static extern IntPtr GetModuleHandle(string name);
[DllImport("user32.dll",SetLastError=true)]static extern uint SendInput(uint count,INPUT[] inputs,int size);
delegate IntPtr LowLevelKeyboardProc(int code,IntPtr wParam,IntPtr lParam);
[StructLayout(LayoutKind.Sequential)]struct KBDLLHOOKSTRUCT{public uint vkCode;public uint scanCode;public uint flags;public uint time;public UIntPtr extraInfo;}
[StructLayout(LayoutKind.Sequential)]struct KEYBDINPUT{public ushort wVk;public ushort wScan;public uint dwFlags;public uint time;public IntPtr dwExtraInfo;}
[StructLayout(LayoutKind.Sequential)]struct MOUSEINPUT{public int dx;public int dy;public uint mouseData;public uint dwFlags;public uint time;public IntPtr dwExtraInfo;}
[StructLayout(LayoutKind.Explicit)]struct INPUTUNION{[FieldOffset(0)]public KEYBDINPUT ki;[FieldOffset(0)]public MOUSEINPUT mi;}
[StructLayout(LayoutKind.Sequential)]struct INPUT{public uint type;public INPUTUNION U;}
Label status=new Label(), detail=new Label(), shortcut=new Label(), executable=new Label();TextBox gameFolder=new TextBox();ComboBox gameEdition=new ComboBox();ComboBox displayMode=new ComboBox(),renderer=new ComboBox(),injectedResolution=new ComboBox(),childWindows=new ComboBox();CheckBox cncDdraw=new CheckBox(),skipLogos=new CheckBox();Button advancedDisplay=new Button(),resetDisplay=new Button();Button about=new Button();Timer timer=new Timer();IntPtr process=IntPtr.Zero,keyboardHook=IntPtr.Zero;LowLevelKeyboardProc keyboardCallback;Process game;GameHotkeyEditor hotkeys;long scenario,session,active,pausedPtr;int old;bool paused,pauseDown,forceMoveDown,forceMoveAltInjected;uint pauseDownCode,forceMoveDownCode;bool[] panDown=new bool[4];uint[] panDownCode=new uint[4];int[] panValues=new int[]{38,40,37,39};Keys key=Keys.Space;uint mods;int forceMoveShortcut=(int)Keys.Menu;string config=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RA2-CmdPause","shortcut.txt");string gameFolderConfig=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RA2-CmdPause","game-folder.txt");string gameEditionConfig=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RA2-CmdPause","game-edition.txt");string panConfig=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RA2-CmdPause","pan-shortcuts.txt");string forceMoveConfig=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RA2-CmdPause","force-move-shortcut.txt");string forceMoveRa2Config=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RA2-CmdPause","force-move-ra2.txt");string forceMoveYuriConfig=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RA2-CmdPause","force-move-yuri.txt");string cncDdrawConfig=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RA2-CmdPause","cnc-ddraw-enabled.txt");
[STAThread]static void Main(){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new CmdPause());}
CmdPause(){Text="RA2 - CmdPause";ClientSize=new Size(1000,865);MinimumSize=new Size(1000,865);MaximumSize=new Size(1000,865);FormBorderStyle=FormBorderStyle.FixedSingle;StartPosition=FormStartPosition.CenterScreen;MaximizeBox=false;BackColor=Color.FromArgb(35,36,40);ForeColor=Color.FromArgb(255,224,70);Font=new Font("Segoe UI",10);KeyPreview=true;
Panel header=new Panel{Bounds=new Rectangle(0,0,1000,145),BackColor=Color.FromArgb(17,17,19)};Controls.Add(header);
Label eyebrow=new Label{Text="Command & Conquer",UseMnemonic=false,Font=new Font("Segoe UI",10,FontStyle.Bold),ForeColor=Color.Silver,AutoSize=true,Location=new Point(28,4)};header.Controls.Add(eyebrow);
Label title=new Label{Text="RED ALERT 2",Font=new Font("Segoe UI",27,FontStyle.Bold),ForeColor=Color.FromArgb(230,52,34),AutoSize=true,Location=new Point(26,38)};header.Controls.Add(title);
Label modTitle=new Label{Text="CmdPause",Font=new Font("Segoe UI",18,FontStyle.Bold),ForeColor=Color.FromArgb(255,224,70),AutoSize=true,Location=new Point(30,88)};header.Controls.Add(modTitle);

RadarPanel radar=new RadarPanel();radar.SetBounds(650,10,245,125);header.Controls.Add(radar);
about.Text="About";about.SetBounds(906,27,78,36);StyleButton(about,false);about.Click+=(s,e)=>ShowAbout();header.Controls.Add(about);
executable.Text="Game Install Folder";executable.SetBounds(28,155,300,22);executable.Font=new Font(Font.FontFamily,Font.Size+2,FontStyle.Bold);executable.ForeColor=Color.Silver;Controls.Add(executable);
Panel gameFolderBar=new Panel{Bounds=new Rectangle(28,179,655,26),BackColor=Color.FromArgb(23,24,27),BorderStyle=BorderStyle.FixedSingle};Controls.Add(gameFolderBar);gameFolder.SetBounds(0,0,615,24);gameFolder.BackColor=Color.FromArgb(23,24,27);gameFolder.ForeColor=Color.White;gameFolder.BorderStyle=BorderStyle.None;gameFolder.ReadOnly=true;gameFolder.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;gameFolderBar.Controls.Add(gameFolder);
gameEdition.DropDownStyle=ComboBoxStyle.DropDownList;gameEdition.Items.Add("Red Alert 2");gameEdition.Items.Add("Yuri’s Revenge");gameEdition.SetBounds(692,179,230,34);gameEdition.BackColor=Color.FromArgb(23,24,27);gameEdition.ForeColor=Color.White;gameEdition.SelectedIndexChanged+=(s,e)=>{if(gameEdition.SelectedIndex<0)return;if(hotkeys!=null){int targetEdition=gameEdition.SelectedIndex;if(!hotkeys.SetGameFolder(gameFolder.Text,targetEdition==1,delegate{LoadForceMoveShortcut(targetEdition==1);})){gameEdition.SelectedIndex=hotkeys.CurrentYuri?1:0;return;}}else LoadForceMoveShortcut(gameEdition.SelectedIndex==1);LoadEditionDisplay();try{Directory.CreateDirectory(Path.GetDirectoryName(gameEditionConfig));File.WriteAllText(gameEditionConfig,gameEdition.SelectedIndex.ToString());}catch{}};Controls.Add(gameEdition);
Button browse=new Button{Text="…",TabStop=false};browse.SetBounds(615,0,38,24);StyleButton(browse,false);browse.Click+=(s,e)=>BrowseGameFolder();gameFolderBar.Controls.Add(browse);
// Connection and game-status labels intentionally stay out of the interface.
Label displayModeLabel=new Label{Text="Display",Font=new Font(Font.FontFamily,Font.Size+2,FontStyle.Bold),AutoSize=true,ForeColor=Color.Silver,Location=new Point(28,228)};Controls.Add(displayModeLabel);
cncDdraw.Text="cnc-ddraw";cncDdraw.SetBounds(28,254,180,24);cncDdraw.ForeColor=Color.Silver;cncDdraw.BackColor=BackColor;cncDdraw.Checked=true;try{if(File.Exists(cncDdrawConfig))cncDdraw.Checked=File.ReadAllText(cncDdrawConfig).Trim()!="0";}catch{}cncDdraw.CheckedChanged+=(s,e)=>{try{Directory.CreateDirectory(Path.GetDirectoryName(cncDdrawConfig));File.WriteAllText(cncDdrawConfig,cncDdraw.Checked?"1":"0");}catch{}SetDisplayControlsEnabled();};Controls.Add(cncDdraw);skipLogos.Text="Skip startup logos";skipLogos.SetBounds(220,254,230,24);skipLogos.ForeColor=Color.Silver;skipLogos.Checked=true;string logoConfig=Path.Combine(Path.GetDirectoryName(config),"skip-logos.txt");try{if(File.Exists(logoConfig))skipLogos.Checked=File.ReadAllText(logoConfig).Trim()!="0";}catch{}skipLogos.CheckedChanged+=(s,e)=>{try{Directory.CreateDirectory(Path.GetDirectoryName(logoConfig));File.WriteAllText(logoConfig,skipLogos.Checked?"1":"0");}catch{}};Controls.Add(skipLogos);
displayMode.DropDownStyle=ComboBoxStyle.DropDownList;displayMode.Items.AddRange(new object[]{"Fullscreen","Borderless fullscreen","Windowed"});displayMode.SetBounds(28,282,190,28);displayMode.BackColor=Color.FromArgb(23,24,27);displayMode.ForeColor=Color.White;Controls.Add(displayMode);
renderer.DropDownStyle=ComboBoxStyle.DropDownList;renderer.Items.AddRange(new object[]{"Automatic renderer","OpenGL","Direct3D 9","GDI"});renderer.SetBounds(226,282,180,28);renderer.BackColor=Color.FromArgb(23,24,27);renderer.ForeColor=Color.White;Controls.Add(renderer);
injectedResolution.DropDownStyle=ComboBoxStyle.DropDownList;injectedResolution.SetBounds(394,282,350,28);injectedResolution.BackColor=Color.FromArgb(23,24,27);injectedResolution.ForeColor=Color.White;Controls.Add(injectedResolution);
childWindows.DropDownStyle=ComboBoxStyle.DropDownList;childWindows.Items.AddRange(new object[]{"Disabled","Show top left","Show + repaint","Hide","Show + hide","Scale RA2 menus"});childWindows.SetBounds(28,315,250,32);childWindows.BackColor=Color.FromArgb(23,24,27);childWindows.ForeColor=Color.White;Controls.Add(childWindows);
advancedDisplay.Text="Advanced display settings";advancedDisplay.SetBounds(28,315,230,32);StyleButton(advancedDisplay,false);advancedDisplay.Font=new Font("Segoe UI",9,FontStyle.Bold);advancedDisplay.Click+=(s,e)=>OpenAdvancedDisplay();Controls.Add(advancedDisplay);
resetDisplay.Text="Reset display settings";resetDisplay.SetBounds(268,315,190,32);StyleButton(resetDisplay,false);resetDisplay.Font=new Font("Segoe UI",9,FontStyle.Bold);resetDisplay.Click+=(s,e)=>ResetDisplaySettings();Controls.Add(resetDisplay);
string monitorResolution=System.Windows.Forms.Screen.PrimaryScreen.Bounds.Width+"x"+System.Windows.Forms.Screen.PrimaryScreen.Bounds.Height;injectedResolution.Items.Add("Monitor resolution ("+monitorResolution+")");string[] knownResolutions={"800x600","1024x768","1280x720","1366x768","1600x900","1920x1080","2560x1440","3840x2160"};foreach(string res in knownResolutions)if(!String.Equals(res,monitorResolution,StringComparison.OrdinalIgnoreCase))injectedResolution.Items.Add(res);
try{int[] ds=CncDdrawManager.ReadDisplaySettings(AppDomain.CurrentDomain.BaseDirectory);displayMode.SelectedIndex=ds[0];renderer.SelectedIndex=ds[1];childWindows.SelectedIndex=ds[2];string savedResolution=CncDdrawManager.ReadInjectedResolution(AppDomain.CurrentDomain.BaseDirectory);injectedResolution.SelectedIndex=String.IsNullOrWhiteSpace(savedResolution)?0:FindResolution(savedResolution);}catch{displayMode.SelectedIndex=1;renderer.SelectedIndex=0;childWindows.SelectedIndex=5;injectedResolution.SelectedIndex=0;}
displayMode.SelectedIndexChanged+=(s,e)=>SaveDisplaySettings();renderer.SelectedIndexChanged+=(s,e)=>SaveDisplaySettings();childWindows.SelectedIndexChanged+=(s,e)=>SaveDisplaySettings();injectedResolution.SelectedIndexChanged+=(s,e)=>SaveDisplaySettings();ArrangeDisplayMenus();SetDisplayControlsEnabled();
try{string[] c=File.ReadAllText(config).Split(',');key=(Keys)int.Parse(c[0]);mods=uint.Parse(c[1]);if(c.Length<3||c[2]!="2"){if(key==Keys.None)key=Keys.Space;Directory.CreateDirectory(Path.GetDirectoryName(config));File.WriteAllText(config,((int)key)+","+mods+",2");}}catch{}try{if(File.Exists(panConfig)){string[] p=File.ReadAllText(panConfig).Split(',');for(int i=0;i<4&&i<p.Length;i++)panValues[i]=int.Parse(p[i]);}}catch{}try{if(File.Exists(gameFolderConfig))gameFolder.Text=File.ReadAllText(gameFolderConfig).Trim();else if(File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RA2-CmdPause","game-executable.txt"))){string oldExe=File.ReadAllText(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RA2-CmdPause","game-executable.txt")).Trim();gameFolder.Text=Path.GetDirectoryName(oldExe);if(String.Equals(Path.GetFileName(oldExe),"gamemd.exe",StringComparison.OrdinalIgnoreCase))gameEdition.SelectedIndex=1;}}catch{}if(String.IsNullOrWhiteSpace(gameFolder.Text))gameFolder.Text=@"C:\Program Files (x86)\Steam\steamapps\common\Command & Conquer Red Alert II";try{if(File.Exists(gameEditionConfig))gameEdition.SelectedIndex=int.Parse(File.ReadAllText(gameEditionConfig).Trim());}catch{}if(gameEdition.SelectedIndex<0)gameEdition.SelectedIndex=1;LoadForceMoveShortcut(gameEdition.SelectedIndex==1);Panel listPanel=new Panel{Bounds=new Rectangle(25,378,950,470),BackColor=BackColor};Controls.Add(listPanel);
string root=gameFolder.Text.Trim();bool yr=gameEdition.SelectedIndex==1;
hotkeys=new GameHotkeyEditor(root,yr,GetPauseShortcutValue,SetPauseShortcutValue,GetPanShortcutValue,SetPanShortcutValue,GetForceMoveShortcutValue,SetForceMoveShortcutValue,SaveAndPlay);listPanel.Controls.Add(hotkeys);KeyDown+=(s,e)=>{if(hotkeys!=null&&hotkeys.CaptureKey(e.KeyData)){e.Handled=true;e.SuppressKeyPress=true;}else if(e.KeyCode==Keys.Enter){e.Handled=true;e.SuppressKeyPress=true;}};

panFocusTimer.Interval=33;panFocusTimer.Tick+=(s,e)=>{if(!IsGameForeground()){ReleasePanKeys();ReleaseForceMove();}};panFocusTimer.Start();Shown+=(s,e)=>InstallKeyboardHook();timer.Interval=700;timer.Tick+=(s,e)=>Poll();timer.Start();FormClosing+=(s,e)=>{if(paused&&!Resume()){e.Cancel=true;MessageBox.Show("Could not resume the game. Resume or exit the game before closing this tool.");return;}if(CncDdrawManager.HasPendingRestore&&CncDdrawManager.IsGameRunning()){e.Cancel=true;MessageBox.Show("Keep CmdPause open until the game exits. It will restore the original display wrapper afterward.");return;}CncDdrawManager.RestoreIfInactive(gameFolder.Text);if(keyboardHook!=IntPtr.Zero){UnhookWindowsHookEx(keyboardHook);keyboardHook=IntPtr.Zero;}Detach();};}
protected override bool ProcessCmdKey(ref Message msg,Keys data){if(hotkeys!=null&&hotkeys.CaptureKey(data))return true;if((data&Keys.KeyCode)==Keys.Enter)return true;return base.ProcessCmdKey(ref msg,data);}void StyleButton(Button b,bool accent){b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderColor=accent?Color.FromArgb(215,55,35):Color.FromArgb(130,130,130);b.FlatAppearance.BorderSize=1;b.BackColor=accent?Color.FromArgb(203,43,28):Color.FromArgb(55,55,58);b.ForeColor=accent?Color.FromArgb(255,225,86):Color.White;b.Font=new Font("Segoe UI",10,FontStyle.Bold);}
int FindResolution(string value){if(String.IsNullOrWhiteSpace(value))return 0;for(int i=0;i<injectedResolution.Items.Count;i++){string item=injectedResolution.Items[i].ToString();if(String.Equals(item,value,StringComparison.OrdinalIgnoreCase)||item.StartsWith("Monitor resolution (",StringComparison.OrdinalIgnoreCase)&&String.Equals(monitorResolutionValue(),value,StringComparison.OrdinalIgnoreCase))return i;}int at=Math.Max(1,injectedResolution.Items.Count-1);injectedResolution.Items.Insert(at,value);return at;}string monitorResolutionValue(){return System.Windows.Forms.Screen.PrimaryScreen.Bounds.Width+"x"+System.Windows.Forms.Screen.PrimaryScreen.Bounds.Height;}
void ArrangeDisplayMenus(){ComboBox[] menus={displayMode,renderer,injectedResolution,childWindows};int x=28,gap=12;foreach(ComboBox menu in menus){int widest=0;foreach(object item in menu.Items)widest=Math.Max(widest,TextRenderer.MeasureText(item.ToString(),menu.Font).Width);menu.Width=widest+38;menu.Height=28;menu.Location=new Point(x,282);menu.DropDownWidth=menu.Width;x+=menu.Width+gap;}}
void SetDisplayControlsEnabled(){bool on=cncDdraw.Checked;displayMode.Enabled=on;renderer.Enabled=on;injectedResolution.Enabled=on;childWindows.Enabled=on;advancedDisplay.Enabled=on;resetDisplay.Enabled=on;Color bg=on?Color.FromArgb(23,24,27):Color.FromArgb(48,49,52);Color fg=on?Color.White:Color.Gray;foreach(ComboBox c in new ComboBox[]{displayMode,renderer,injectedResolution,childWindows}){c.BackColor=bg;c.ForeColor=fg;}advancedDisplay.BackColor=on?Color.FromArgb(55,55,58):Color.FromArgb(48,49,52);resetDisplay.BackColor=advancedDisplay.BackColor;advancedDisplay.ForeColor=fg;resetDisplay.ForeColor=fg;advancedDisplay.FlatAppearance.BorderColor=on?Color.FromArgb(130,130,130):Color.FromArgb(80,80,80);resetDisplay.FlatAppearance.BorderColor=advancedDisplay.FlatAppearance.BorderColor;}
bool loadingEditionDisplay;
void LoadEditionDisplay(){CncDdrawManager.SelectedYuri=gameEdition.SelectedIndex==1;if(injectedResolution.Items.Count==0)return;loadingEditionDisplay=true;try{int[] ds=CncDdrawManager.ReadDisplaySettings(AppDomain.CurrentDomain.BaseDirectory);displayMode.SelectedIndex=ds[0];renderer.SelectedIndex=ds[1];childWindows.SelectedIndex=ds[2];string res=CncDdrawManager.ReadInjectedResolution(AppDomain.CurrentDomain.BaseDirectory);injectedResolution.SelectedIndex=String.IsNullOrWhiteSpace(res)?0:FindResolution(res);}finally{loadingEditionDisplay=false;}}
void SaveDisplaySettings(){if(loadingEditionDisplay)return;if(displayMode.SelectedIndex<0||renderer.SelectedIndex<0||childWindows.SelectedIndex<0||injectedResolution.SelectedIndex<0)return;try{string res=injectedResolution.SelectedIndex==0?"":injectedResolution.SelectedItem.ToString();CncDdrawManager.ApplyDisplaySettings(displayMode.SelectedIndex,renderer.SelectedIndex,childWindows.SelectedIndex,res);}catch{}}
void ResetDisplaySettings(){if(CncDdrawManager.IsGameRunning()){MessageBox.Show(this,"Close the game before resetting display settings.","Display settings",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}try{CncDdrawManager.ResetAdvancedSettings(AppDomain.CurrentDomain.BaseDirectory);}catch(Exception ex){MessageBox.Show(this,"Could not reset the advanced display settings: "+ex.Message,"Display settings",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}displayMode.SelectedIndex=0;renderer.SelectedIndex=0;childWindows.SelectedIndex=5;injectedResolution.SelectedIndex=0;SaveDisplaySettings();}
void OpenAdvancedDisplay(){try{CncDdrawManager.EnsureAdvancedSettings(AppDomain.CurrentDomain.BaseDirectory);System.Diagnostics.Process.Start(new ProcessStartInfo{FileName=CncDdrawManager.GetAdvancedSettingsPath(AppDomain.CurrentDomain.BaseDirectory),UseShellExecute=true});}catch(Exception ex){MessageBox.Show(this,"Could not open advanced display settings: "+ex.Message,"Display settings",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}void BrowseGameFolder(){using(FolderBrowserDialog d=new FolderBrowserDialog()){d.Description="Select the folder containing game.exe and gamemd.exe.";d.SelectedPath=Directory.Exists(gameFolder.Text)?gameFolder.Text:Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);if(d.ShowDialog(this)==DialogResult.OK){if(hotkeys==null||hotkeys.SetGameFolder(d.SelectedPath,gameEdition.SelectedIndex==1)){gameFolder.Text=d.SelectedPath;try{Directory.CreateDirectory(Path.GetDirectoryName(gameFolderConfig));File.WriteAllText(gameFolderConfig,d.SelectedPath);}catch{}}}}}
int GetPauseShortcutValue(){return key==Keys.None?0:(int)key|((mods&2)!=0?0x200:0)|((mods&1)!=0?0x400:0)|((mods&4)!=0?0x100:0);}
int GetPanShortcutValue(int index){return panValues[index];}int GetForceMoveShortcutValue(){return forceMoveShortcut;}string ForceMoveConfigPath(bool yuri){return yuri?forceMoveYuriConfig:forceMoveRa2Config;}void LoadForceMoveShortcut(bool yuri){string target=ForceMoveConfigPath(yuri);try{if(File.Exists(target)){forceMoveShortcut=int.Parse(File.ReadAllText(target).Trim());return;}if(!yuri&&File.Exists(forceMoveConfig)){forceMoveShortcut=int.Parse(File.ReadAllText(forceMoveConfig).Trim());}else forceMoveShortcut=(int)Keys.Menu;Directory.CreateDirectory(Path.GetDirectoryName(target));File.WriteAllText(target,forceMoveShortcut.ToString());}catch{forceMoveShortcut=(int)Keys.Menu;}}bool SetForceMoveShortcutValue(int value){forceMoveShortcut=value;try{string target=ForceMoveConfigPath(gameEdition.SelectedIndex==1);Directory.CreateDirectory(Path.GetDirectoryName(target));File.WriteAllText(target,value.ToString());}catch{detail.Text="Force Move keybind works for this session; settings could not be saved.";}return true;}
bool SetPauseShortcutValue(int value){key=(Keys)(value&0xff);mods=((value&0x200)!=0?2u:0)|((value&0x400)!=0?1u:0)|((value&0x100)!=0?4u:0);if(key==Keys.None)mods=0;try{Directory.CreateDirectory(Path.GetDirectoryName(config));File.WriteAllText(config,((int)key)+","+mods+",2");}catch{detail.Text="Shortcut works for this session; settings could not be saved.";}return true;}
bool SetPanShortcutValue(int index,int value){if(index<0||index>=4)return false;if(value!=0&&((value&0x7ff)==(GetPauseShortcutValue()&0x7ff)||panValues.Where((v,i)=>i!=index).Any(v=>v!=0&&(v&0x7ff)==(value&0x7ff))))return false;panValues[index]=value;try{Directory.CreateDirectory(Path.GetDirectoryName(panConfig));File.WriteAllText(panConfig,String.Join(",",panValues));}catch{detail.Text="Pan keybinds work for this session; settings could not be saved.";}return true;}
bool IsGameForeground(){if(game==null||game.HasExited)return false;uint pid;GetWindowThreadProcessId(GetForegroundWindow(),out pid);return pid==(uint)game.Id;}
bool[] panInjected=new bool[4];Timer panFocusTimer=new Timer();
void PanKey(int index,bool down){if(index<0||index>=4)return;if(down&&!IsGameForeground())return;if(panInjected[index]==down)return;INPUT[] events=new INPUT[1];events[0].type=1;events[0].U.ki.wVk=(ushort)new int[]{38,40,37,39}[index];events[0].U.ki.dwFlags=(down?0u:2u)|1u;if(SendInput(1,events,Marshal.SizeOf(typeof(INPUT)))==1)panInjected[index]=down;}
void ReleasePanKeys(){for(int i=0;i<4;i++){PanKey(i,false);panDown[i]=false;}}bool ForceMoveAlt(bool down){if(down&&!IsGameForeground())return false;if(forceMoveAltInjected==down)return true;INPUT[] events=new INPUT[1];events[0].type=1;events[0].U.ki.wVk=0x12;events[0].U.ki.dwFlags=down?0u:2u;if(SendInput(1,events,Marshal.SizeOf(typeof(INPUT)))==1){forceMoveAltInjected=down;return true;}return false;}void ReleaseForceMove(){if(forceMoveAltInjected)ForceMoveAlt(false);forceMoveDown=false;}

[StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct STARTUPINFO{public int cb;public string reserved,desktop,title;public int x,y,cx,cy,charsX,charsY,fill,flags;public short show,reserved2;public IntPtr reservedPtr,input,output,error;}
[StructLayout(LayoutKind.Sequential)]struct PROCESS_INFORMATION{public IntPtr process,thread;public uint pid,tid;}
[DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool CreateProcess(string app,System.Text.StringBuilder command,IntPtr pa,IntPtr ta,bool inherit,uint flags,IntPtr env,string cwd,ref STARTUPINFO si,out PROCESS_INFORMATION pi);
[DllImport("kernel32.dll")]static extern uint ResumeThread(IntPtr thread);
[DllImport("kernel32.dll")]static extern bool TerminateProcess(IntPtr process,uint code);
void StartWithoutLogos(string path,string folder,bool yr){
 string expected=yr?"3E81A61775D2745D1DABE397325EF663CD994FFC194DA4E998E3BF5D2D308600":"73288C03B58D370BE268CA6D156B4E33BFDB2066DC980359467D8852FF3B00DF";
 using(var sha=System.Security.Cryptography.SHA256.Create())using(var f=File.OpenRead(path))if(BitConverter.ToString(sha.ComputeHash(f)).Replace("-","")!=expected)throw new Exception("Startup logo skipping requires the supported game executable.");
 STARTUPINFO si=new STARTUPINFO();si.cb=Marshal.SizeOf(si);PROCESS_INFORMATION pi;
 if(!CreateProcess(path,new System.Text.StringBuilder("\""+path+"\""),IntPtr.Zero,IntPtr.Zero,false,4,IntPtr.Zero,folder,ref si,out pi))throw new System.ComponentModel.Win32Exception();
 bool started=false;try{
 // Change only the startup logo asset name in this new process; no game files are edited.
 long address=yr?0x825f20:0x7db604;byte[] expectedName=System.Text.Encoding.ASCII.GetBytes(yr?"EA_WWLOGO":"WESTLOGO");byte[] actual=new byte[expectedName.Length];IntPtr n;
 if(!ReadProcessMemory(pi.process,new IntPtr(address),actual,actual.Length,out n)||!actual.SequenceEqual(expectedName))throw new Exception("Startup logo location did not match.");
 uint protect;if(!VirtualProtectEx(pi.process,new IntPtr(address),(UIntPtr)1,0x40,out protect))throw new System.ComponentModel.Win32Exception();
 try{if(!WriteProcessMemory(pi.process,new IntPtr(address),new byte[]{0},1,out n)||n.ToInt64()!=1)throw new System.ComponentModel.Win32Exception();}finally{uint ignored;VirtualProtectEx(pi.process,new IntPtr(address),(UIntPtr)1,protect,out ignored);}
 if(ResumeThread(pi.thread)==0xffffffff)throw new System.ComponentModel.Win32Exception();started=true;
 }finally{if(!started)TerminateProcess(pi.process,1);CloseHandle(pi.thread);CloseHandle(pi.process);}
}
void SaveAndPlay(){string root=gameFolder.Text.Trim();if(!Directory.Exists(root)){MessageBox.Show(this,"Choose an existing game installation folder first.","Game folder",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}string exe=gameEdition.SelectedIndex==1?"gamemd.exe":"game.exe";string p=Path.Combine(root,exe);if(!File.Exists(p)){MessageBox.Show(this,"The selected edition’s executable was not found in this folder: "+exe,"Game executable not found",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}try{Directory.CreateDirectory(Path.GetDirectoryName(gameFolderConfig));File.WriteAllText(gameFolderConfig,root);File.WriteAllText(gameEditionConfig,gameEdition.SelectedIndex.ToString());Process[] ra=Process.GetProcessesByName("game"),yrp=Process.GetProcessesByName("gamemd");bool already=ra.Length+yrp.Length>0;foreach(Process q in ra)q.Dispose();foreach(Process q in yrp)q.Dispose();if(already){detail.Text="A game session is already running. CmdPause will connect automatically; no second copy was launched.";return;}if(cncDdraw.Checked)CncDdrawManager.Prepare(root,gameEdition.SelectedIndex==1,AppDomain.CurrentDomain.BaseDirectory);else CncDdrawManager.RestoreIfInactive(root);if(skipLogos.Checked)StartWithoutLogos(p,root,gameEdition.SelectedIndex==1);else Process.Start(new ProcessStartInfo{FileName=p,WorkingDirectory=root,UseShellExecute=true});detail.Text="Game launched. Keep this window open; pause control becomes available in a single-player battle.";}catch(Exception ex){CncDdrawManager.RestoreIfInactive(root);MessageBox.Show(this,"Could not save settings or launch the game: "+ex.Message,"Launch failed",MessageBoxButtons.OK,MessageBoxIcon.Error);}}void ShowAbout(){using(AboutDialog d=new AboutDialog())d.ShowDialog(this);}void InstallKeyboardHook(){keyboardCallback=KeyboardHook;keyboardHook=SetWindowsHookEx(13,keyboardCallback,GetModuleHandle(null),0);if(keyboardHook==IntPtr.Zero){status.Text="Keyboard shortcuts unavailable";detail.Text="Windows could not start the game-only keyboard listener.";}}
bool ModifierMatch(int value){int actual=0;if((GetAsyncKeyState(0x11)&0x8000)!=0)actual|=0x200;if((GetAsyncKeyState(0x12)&0x8000)!=0)actual|=0x400;if((GetAsyncKeyState(0x10)&0x8000)!=0)actual|=0x100;return (value&0x700)==actual;}
bool IgnoreSyntheticKey(uint flags,uint vk){
#if PAUSE_TEST_INPUT
 return (flags&0x10)!=0 && vk!=(uint)key;
#else
 return (flags&0x10)!=0;
#endif
}
IntPtr KeyboardHook(int code,IntPtr wParam,IntPtr lParam){
 if(code<0)return CallNextHookEx(keyboardHook,code,wParam,lParam);
 int message=wParam.ToInt32();KBDLLHOOKSTRUCT input=(KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam,typeof(KBDLLHOOKSTRUCT));
 bool down=message==0x100||message==0x104;bool up=message==0x101||message==0x105;
 if(up&&menuKeyDown&&input.vkCode==menuKeyCode){menuKeyDown=false;return new IntPtr(1);}
 if(down&&paused&&optionsKey!=0&&input.vkCode==(uint)(optionsKey&255)&&ModifierMatch(optionsKey)&&IsGameForeground()){if(menuKeyDown)return new IntPtr(1);if(OpenPausedMenu()){menuKeyDown=true;menuKeyCode=input.vkCode;return new IntPtr(1);}}
 if(IgnoreSyntheticKey(input.flags,input.vkCode))return CallNextHookEx(keyboardHook,code,wParam,lParam);
 if(up){
  if(pauseDown&&input.vkCode==pauseDownCode){pauseDown=false;return new IntPtr(1);}
  for(int i=0;i<4;i++)if(panDown[i]&&input.vkCode==panDownCode[i]){panDown[i]=false;PanKey(i,false);return new IntPtr(1);}
  if(forceMoveDown&&input.vkCode==forceMoveDownCode){ReleaseForceMove();return new IntPtr(1);}
  return CallNextHookEx(keyboardHook,code,wParam,lParam);
 }
 if(!down||!IsGameForeground())return CallNextHookEx(keyboardHook,code,wParam,lParam);
 int pauseValue=GetPauseShortcutValue();
 if(pauseValue!=0&&input.vkCode==(uint)key&&ModifierMatch(pauseValue)){if(!pauseDown){pauseDown=true;pauseDownCode=input.vkCode;BeginInvoke((MethodInvoker)delegate{if(IsGameForeground())Toggle();});}return new IntPtr(1);}
 int forceVk=forceMoveShortcut&0xff;
 if(forceVk!=0&&forceVk!=(int)Keys.Menu&&input.vkCode==(uint)forceVk&&ModifierMatch(forceMoveShortcut)){if(ForceMoveAlt(true)){forceMoveDown=true;forceMoveDownCode=input.vkCode;return new IntPtr(1);}}
 for(int i=0;i<4;i++){int pan=panValues[i];if(pan!=0&&input.vkCode==(uint)(pan&0xff)&&ModifierMatch(pan)){if(pan==new int[]{38,40,37,39}[i])return CallNextHookEx(keyboardHook,code,wParam,lParam);panDown[i]=true;panDownCode[i]=input.vkCode;PanKey(i,true);return new IntPtr(1);}}
 return CallNextHookEx(keyboardHook,code,wParam,lParam);
}uint Read(long a){byte[] b=new byte[4];IntPtr n;if(!ReadProcessMemory(process,new IntPtr(a),b,4,out n)||n.ToInt64()!=4)throw new Exception("Cannot read game memory.");return BitConverter.ToUInt32(b,0);}
bool Write(long a,int v){IntPtr n;return WriteProcessMemory(process,new IntPtr(a),BitConverter.GetBytes(v),4,out n)&&n.ToInt64()==4;}
void Detach(){pauseLabelSite=0;StopSaveUi();StopRunningCamera();ReleasePanKeys();ReleaseForceMove();trackedBattle=false;trackedScenario=0;previousFrame=0;pauseDown=false;menuKeyDown=false;menuKeyCode=0;menuRequest=0;patchAddress=0;patchApplied=false;overlayCallAddress=0;overlayCallApplied=false;overlayStub=IntPtr.Zero;if(process!=IntPtr.Zero)CloseHandle(process);process=IntPtr.Zero;if(game!=null)game.Dispose();game=null;paused=false;}
void ReconcileBattle(){
 long current=Read(scenario);bool battle=(Read(active)&255)==1&&current!=0;
 uint frame=Read(frameAddress);
 bool changed=trackedBattle&&(!battle||current!=trackedScenario||frame<previousFrame);
 if(changed){
  if(paused){OverlayPatch(false);Patch(false);paused=false;}
  pauseDown=false;menuKeyDown=false;ReleasePanKeys();
  if(keyboardHook!=IntPtr.Zero){UnhookWindowsHookEx(keyboardHook);keyboardHook=IntPtr.Zero;}
  InstallKeyboardHook();
 }
 // Loading can restore the scenario in place, overwriting its pause flag.
 if(paused&&battle&&current==pausedPtr&&Read(current+0x62c)!=1){OverlayPatch(false);Patch(false);paused=false;}
 // A save made while paused must resume when loaded so either game can initialize
 // its cursor and camera normally. The player can pause again afterward.
 if(!paused&&battle&&SinglePlayer()&&Read(menuRequest)==0&&
    (Read(recordingFlags)&3)==0&&Read(current+0x62c)==1)
  Write(current+0x62c,0);
 trackedBattle=battle;trackedScenario=current;previousFrame=frame;
}
void Poll(){try{if(game!=null&&game.HasExited)Detach();if(game==null){if(CncDdrawManager.HasPendingRestore)CncDdrawManager.RestoreIfInactive(gameFolder.Text);Process[] a=Process.GetProcessesByName("game"),b=Process.GetProcessesByName("gamemd");if(a.Length+b.Length!=1){status.Text="";detail.Text="";foreach(Process p in a)p.Dispose();foreach(Process p in b)p.Dispose();return;}game=a.Length==1?a[0]:b[0];bool yr=b.Length==1;string path=game.MainModule.FileName;string expected=yr?"3E81A61775D2745D1DABE397325EF663CD994FFC194DA4E998E3BF5D2D308600":"73288C03B58D370BE268CA6D156B4E33BFDB2066DC980359467D8852FF3B00DF";string hash;using(var sha=System.Security.Cryptography.SHA256.Create())using(var f=File.OpenRead(path))hash=BitConverter.ToString(sha.ComputeHash(f)).Replace("-","");if(hash!=expected){Detach();status.Text="Unsupported game build";detail.Text="This prototype requires the original inspected Steam executables.";return;}process=OpenProcess(0x43a,false,game.Id);if(process==IntPtr.Zero)throw new Exception("Access denied. Run the game and this tool with matching permissions.");long d=game.MainModule.BaseAddress.ToInt64()-0x400000;panSleep=(yr?0x7e11f0:0x79a1e4)+d;panWaitFunction=(yr?0x55e160:0x540960)+d;panFlags=(yr?0xabce14:0xa6ebdc)+d;panFunction=(yr?0x4a9840:0x499b60)+d;panClock=(yr?0x7e1530:0x79a524)+d;frameAddress=(yr?0xa8ed84:0xa40d2c)+d;inputFunction=(yr?0x4f4320:0x4e09d0)+d;inputDispatch=(yr?0x55dee0:0x5406e0)+d;commandTransfer=(yr?0x647260:0x623770)+d;recordingFlags=(yr?0xa8d5f8:0xa3f600)+d;mapObject=(yr?0x87f7e8:0x8324e0)+d;outgoingQueue=(yr?0xa802c8:0xa32338)+d;optionsKey=ReadOptionsKey(Path.GetDirectoryName(path),yr);menuRequest=(yr?0xa8eda0:0xa40d48)+d;patchAddress=yr?0:0x540039+d;overlayCallAddress=(yr?0x55d84f:0x5400b5)+d;overlayFunction=(yr?0x4d2370:0x4c1ae0)+d;wrappedFunction=(yr?0x4f4480:0x4e0b30)+d;overlayCallOriginal=yr?new byte[]{0xe8,0x2c,0x6c,0xf9,0xff}:new byte[]{0xe8,0x76,0x0a,0xfa,0xff};scenario=(yr?0xa8b230:0xa3d290)+d;session=(yr?0xa8b238:0xa3d298)+d;active=(yr?0xa8e9a0:0xa40958)+d;}
EnsureSaveUi();EnsureRunningCamera();ReconcileBattle();if(paused&&Read(scenario)!=pausedPtr){OverlayPatch(false);Patch(false);paused=false;detail.Text="Scenario changed; pause state cleared.";}if(paused&&SinglePlayer()&&Read(menuRequest)==0&&HasConfirmedQuit())Resume();bool ready=SinglePlayer()&&(Read(active)&255)==1&&Read(scenario)!=0;status.Text=paused?(overlayCallApplied?"Tactical pause active":"Tactical pause active - overlay hook unavailable"):ready?"Ready to pause":"Game connected • load a single-player battle";detail.Text=paused?"Action lines refresh while paused. Updates: "+(overlayStub!=IntPtr.Zero?Read(overlayStub.ToInt64()+36).ToString():"0"):"Connected: "+(game.ProcessName=="game"?"Red Alert 2":"Yuri’s Revenge");}catch(Exception ex){if(!paused)Detach();status.Text="Connection needs attention";detail.Text=ex.Message;}}
bool Resume(){try{if(game==null||game.HasExited){paused=false;return true;}if(Read(scenario)!=pausedPtr){OverlayPatch(false);Patch(false);paused=false;return true;}OverlayPatch(false);uint value=Read(pausedPtr+0x62c);if(value!=1){Patch(false);paused=false;return true;}if(!Write(pausedPtr+0x62c,old))return false;Patch(false);paused=false;return true;}catch{return false;}}
void Toggle(){try{if(game!=null)ReconcileBattle();if(paused){if(!Resume())throw new Exception("Unable to resume. Keep this tool open.");}else{if(game==null||!SinglePlayer()||(Read(active)&255)!=1)return;long ptr=Read(scenario);if(ptr==0)return;old=(int)Read(ptr+0x62c);if(old!=0&&!(patchAddress!=0&&Read(session)==5))throw new Exception("The scenario is already paused by the game.");Patch(true);try{OverlayPatch(true);}catch{OverlayPatch(false);Patch(false);throw;}if(!Write(ptr+0x62c,1)){OverlayPatch(false);Patch(false);throw new Exception("Could not enable pause.");}pausedPtr=ptr;paused=true;}Poll();}catch(Exception e){detail.Text=e.Message;}}

}






