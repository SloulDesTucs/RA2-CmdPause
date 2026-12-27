using System;using System.Collections.Generic;using System.Runtime.InteropServices;
partial class CmdPause {
long pauseLabelSite;byte[] pauseLabelOriginal,pauseLabelPatch;
// Draw into the game's composite surface before its normal presentation step.
// The hook exists only for tactical pause and shares the overlay's lifetime counter.
void InstallPauseLabel(IntPtr remote){
 bool yr=patchAddress==0;long delta=overlayCallAddress-(yr?0x55d84f:0x5400b5);
 long site=(yr?0x4f455d:0x4e0c03)+delta,original=(yr?0x5d49a0:0x5b5b30)+delta;
 byte[] expected=CallBytes(site,original),found=ReadBytes(site,5);
 for(int i=0;i<5;i++)if(found[i]!=expected[i])throw new Exception("Pause label drawing code changed.");
 long root=remote.ToInt64(),start=root+0x800,data=root+0xc00;
 var b=new List<byte>();Action<byte[]> emit=x=>b.AddRange(x);Action<long> imm=x=>emit(BitConverter.GetBytes(checked((int)x)));
 Action<long> call=x=>emit(CallBytes(start+b.Count,x));
 if(yr){
  // The loaded paused scene can hide the cursor again after the input pass.
  // Restore it immediately before the game draws, on every paused frame.
  emit(new byte[]{0x9c,0x60});
  emit(new byte[]{0x83,0x3d});imm(menuRequest);emit(new byte[]{0,0x75});int menuSkip=b.Count;b.Add(0);
  emit(new byte[]{0x8b,0x0d});imm(0x887640+delta);
  emit(new byte[]{0x85,0xc9,0x74});int nullSkip=b.Count;b.Add(0);
  emit(new byte[]{0x83,0x79,0x0c,0x00,0x7d});int shownSkip=b.Count;b.Add(0);
  emit(new byte[]{0x8b,0x01,0xff,0x50,0x10});
  foreach(int at in new int[]{menuSkip,nullSkip,shownSkip})b[at]=(byte)(b.Count-at-1);
  emit(new byte[]{0x61,0x9d});
 }
 call(original);emit(new byte[]{0x9c,0x60,0xff,0x05});imm(root+32);
 emit(new byte[]{0x83,0x3d});imm(menuRequest);emit(new byte[]{0,0x0f,0x85});int skip=b.Count;imm(0);
 emit(new byte[]{0xa1});imm((yr?0x88731c:0x839964)+delta);
 emit(new byte[]{0x85,0xc0,0x0f,0x84});int noSurface=b.Count;imm(0);
 // Surface dimensions are native game pixels, independent of cnc-ddraw scaling.
 emit(new byte[]{0x8b,0x48,0x04,0x89,0x0d});imm(data+40);
 emit(new byte[]{0x81,0xe9});imm(56);emit(new byte[]{0x89,0x0d});imm(data+48);
 emit(new byte[]{0x8b,0x48,0x08,0x89,0x0d});imm(data+44);
 emit(new byte[]{0x6a,0x16,0x6a,0,0x68});imm(0xffe0);
 emit(new byte[]{0x68});imm(data+48);emit(new byte[]{0x68});imm(data+32);
 emit(new byte[]{0x50,0x68});imm(data);emit(new byte[]{0x68});imm(data+64);
 call((yr?0x4a60e0:0x497a60)+delta);emit(new byte[]{0x83,0xc4,0x20});
 foreach(int offset in new int[]{skip,noSurface}){byte[] rel=BitConverter.GetBytes(b.Count-offset-4);for(int j=0;j<4;j++)b[offset+j]=rel[j];}
 emit(new byte[]{0xff,0x0d});imm(root+32);emit(new byte[]{0x61,0x9d,0xc3});
 byte[] payload=new byte[80];Array.Copy(System.Text.Encoding.Unicode.GetBytes("Paused\0"),payload,14);Array.Copy(BitConverter.GetBytes(10),0,payload,52,4);
 IntPtr n;if(!WriteProcessMemory(process,new IntPtr(start),b.ToArray(),b.Count,out n)||n.ToInt64()!=b.Count||!WriteProcessMemory(process,new IntPtr(data),payload,payload.Length,out n)||n.ToInt64()!=payload.Length)throw new Exception("Cannot prepare pause label.");
 FlushInstructionCache(process,new IntPtr(start),(UIntPtr)b.Count);
 uint protection;if(!VirtualProtectEx(process,new IntPtr(site),(UIntPtr)5,0x40,out protection))throw new Exception("Cannot prepare label hook.");
 try{byte[] patch=CallBytes(site,start);if(!WriteProcessMemory(process,new IntPtr(site),patch,5,out n)||n.ToInt64()!=5)throw new Exception("Cannot install pause label.");pauseLabelSite=site;pauseLabelOriginal=expected;pauseLabelPatch=patch;FlushInstructionCache(process,new IntPtr(site),(UIntPtr)5);}
 finally{uint ignored;VirtualProtectEx(process,new IntPtr(site),(UIntPtr)5,protection,out ignored);}
}
void RemovePauseLabel(){
 if(pauseLabelSite==0)return;byte[] current=ReadBytes(pauseLabelSite,5);for(int i=0;i<5;i++)if(current[i]!=pauseLabelPatch[i])throw new Exception("Pause label hook changed.");
 uint protection;if(!VirtualProtectEx(process,new IntPtr(pauseLabelSite),(UIntPtr)5,0x40,out protection))throw new Exception("Cannot restore label hook.");
 try{IntPtr n;if(!WriteProcessMemory(process,new IntPtr(pauseLabelSite),pauseLabelOriginal,5,out n)||n.ToInt64()!=5)throw new Exception("Cannot restore label hook.");FlushInstructionCache(process,new IntPtr(pauseLabelSite),(UIntPtr)5);}
 finally{uint ignored;VirtualProtectEx(process,new IntPtr(pauseLabelSite),(UIntPtr)5,protection,out ignored);}
 pauseLabelSite=0;Write(mapObject+12,2);
}
}
