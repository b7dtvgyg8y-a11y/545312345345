using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;
using C=UnityEngine.Color;
using U=UnityEngine.Object;

namespace FieldPack {
// Two fixed miniature display pedestals on the clear front sand. The slots live
// outside every inventory Grid: each stores one complete Item object, so even a
// 3x3 item fits. The real item is moved here (not copied), rendered inside the
// aquarium at 4cm max dimension, saved with State, and returned normally later.
public partial class Inventory {
 GameObject aquariumDisplayLayer;
 readonly GameObject[] aquariumDisplayViews=new GameObject[2];
 readonly List<Material>[] aquariumDisplayMats={new List<Material>(),new List<Material>()};
 readonly int[] aquariumDisplayShown={-1,-1};
 int aquariumDisplayPickSlot=-1,aquariumDisplayPage;
 const float AquariumDisplayMaxDim=.040f;
 const int AquariumDisplayCols=6,AquariumDisplayRows=4,AquariumDisplayPerPage=24;
 const float AquariumDisplayTileW=134f,AquariumDisplayTileH=96f;
 static readonly V[] AquariumDisplayAnchors={
  new V(.095f,.031f,.145f),   // slot 0: front-left patch of open sand
  new V(-.095f,.029f,.145f),  // slot 1: front-right patch of open sand
 };
 static string AquariumDisplaySlotTitle(int slot)=>slot==0?"展位一 · 左前浅滩":"展位二 · 右前浅滩";
 Item AquariumDisplayItem(int slot)=>slot==0?s.tankDisplayA:s.tankDisplayB;
 void SetAquariumDisplayItem(int slot,Item it){if(slot==0)s.tankDisplayA=it;else s.tankDisplayB=it;}
 bool CanAquariumDisplay(Item it){
  if(it==null||it.id<0||it.id>=Item.Names.Length||string.IsNullOrEmpty(Item.Names[it.id]))return false;
  // Only ordinary physical things. Containers/backpacks could duplicate or
  // expose their contents; the figurine base is a dynamically built special.
  if(it.inside!=null||it.IsBackpack||it.id==99||it.id==36)return false;
  return File.Exists(root+"/"+it.id+".mesh");
 }
 void ResetAquariumDisplayRuntime(){
  for(int i=0;i<2;i++)DestroyAquariumDisplayView(i);
  if(aquariumDisplayLayer!=null){U.Destroy(aquariumDisplayLayer);aquariumDisplayLayer=null;}
  aquariumDisplayPickSlot=-1;aquariumDisplayPage=0;
 }
 void DestroyAquariumDisplayView(int slot){
  if(aquariumDisplayViews[slot]!=null){U.Destroy(aquariumDisplayViews[slot]);aquariumDisplayViews[slot]=null;}
  foreach(var mat in aquariumDisplayMats[slot])if(mat!=null)U.Destroy(mat);
  aquariumDisplayMats[slot].Clear();aquariumDisplayShown[slot]=-1;
 }
 void EnsureAquariumDisplays(){
  if(!home||aquariumRoot==null)return;
  if(aquariumDisplayLayer==null){aquariumDisplayLayer=new GameObject("FieldPack_AquariumDisplays");aquariumDisplayLayer.transform.SetParent(aquariumRoot.transform,false);}
  if(aquariumDisplayLayer.transform.parent!=aquariumRoot.transform)aquariumDisplayLayer.transform.SetParent(aquariumRoot.transform,false);
  for(int slot=0;slot<2;slot++){
   var it=AquariumDisplayItem(slot);
   if(it==null||!CanAquariumDisplay(it)){if(aquariumDisplayViews[slot]!=null)DestroyAquariumDisplayView(slot);continue;}
   if(aquariumDisplayViews[slot]!=null&&aquariumDisplayShown[slot]==it.id)continue;
   if(aquariumDisplayViews[slot]!=null)DestroyAquariumDisplayView(slot);
   try{
    int id=it.id;var go=Model(id);if(go==null)continue;
    float minX=1e9f,minY=1e9f,minZ=1e9f,maxX=-1e9f,maxY=-1e9f,maxZ=-1e9f;
    foreach(var part in models[id]){var bb=part.Item1.bounds;minX=Math.Min(minX,bb.min.x);minY=Math.Min(minY,bb.min.y);minZ=Math.Min(minZ,bb.min.z);maxX=Math.Max(maxX,bb.max.x);maxY=Math.Max(maxY,bb.max.y);maxZ=Math.Max(maxZ,bb.max.z);}
    float largest=Math.Max(maxX-minX,Math.Max(maxY-minY,maxZ-minZ));if(largest<1e-6f)throw new Exception("empty bounds");
    float sc=AquariumDisplayMaxDim/largest;
    var anchor=AquariumDisplayAnchors[slot];
    go.name="FieldPack_AquariumDisplay_"+(slot+1)+"_"+id;
    go.transform.SetParent(aquariumDisplayLayer.transform,false);
    go.transform.localRotation=Quaternion.identity;
    go.transform.localScale=V.one*sc;
    go.transform.localPosition=new V(anchor.x-(minX+maxX)*.5f*sc,anchor.y-minY*sc,anchor.z-(minZ+maxZ)*.5f*sc);
    foreach(var mr in go.GetComponentsInChildren<MeshRenderer>(true)){
     mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;mr.receiveShadows=false;
     var orig=mr.sharedMaterial;if(orig==null)continue;
     var mat=new Material(orig);mr.sharedMaterial=mat;aquariumDisplayMats[slot].Add(mat);
     // Same shadow-proof colour treatment as the tank, only on this private
     // material copy, so shared inventory/world item materials stay untouched.
     if(mat.HasProperty("_EmissionColor")){
      C baseCol=mat.HasProperty("_BaseColor")?mat.GetColor("_BaseColor"):mat.color;
      C old=mat.GetColor("_EmissionColor");
      mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",old+baseCol*.10f);mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
     }
    }
    aquariumDisplayViews[slot]=go;aquariumDisplayShown[slot]=id;
    Plugin.Logger.LogInfo("FieldPack aquarium mini display slot="+(slot+1)+" item="+id+" name="+Item.Names[id]+" maxDim=.040m scale="+sc.ToString("0.0000")+" anchor="+anchor.x.ToString("0.000")+","+anchor.y.ToString("0.000")+","+anchor.z.ToString("0.000"));
   }catch(Exception e){Warn("Aquarium display "+slot+" item "+it.id,e);DestroyAquariumDisplayView(slot);}
  }
 }
 List<(int id,int count)> AquariumDisplayCandidates(){
  var counts=new Dictionary<int,int>();
  foreach(var g in new[]{s.hand,s.Bag,s.pocket,s.fridge})if(g!=null)foreach(var it in g.items)if(it!=null&&!it.hidden&&CanAquariumDisplay(it)){counts.TryGetValue(it.id,out int n);counts[it.id]=n+1;}
  return counts.OrderBy(kv=>kv.Key).Select(kv=>(kv.Key,kv.Value)).ToList();
 }
 void ClickAquariumDisplaySlot(int slot){
  if(AquariumDisplayItem(slot)!=null){TakeAquariumDisplayItem(slot);return;}
  aquariumTrashMode=false;aquariumDisplayPickSlot=slot;aquariumDisplayPage=0;
 }
 bool PlaceAquariumDisplayItem(int slot,int id){
  if(slot<0||slot>1||AquariumDisplayItem(slot)!=null)return false;
  Grid source=null;Item found=null;
  foreach(var g in new[]{s.hand,s.Bag,s.pocket,s.fridge}){if(g==null)continue;found=g.items.FirstOrDefault(it=>it!=null&&!it.hidden&&it.id==id&&CanAquariumDisplay(it));if(found!=null){source=g;break;}}
  if(found==null){aquariumNotice="背包、口袋和冰箱里已经没有可以陈列的「"+Item.Names[id]+"」了。";return false;}
  source.items.Remove(found);found.x=found.y=0;found.rot=false;found.hidden=false;
  SetAquariumDisplayItem(slot,found);aquariumDisplayPickSlot=-1;aquariumDisplayPage=0;
  aquariumNotice="已陈列："+Item.Names[id]+" → "+(slot==0?"左前浅滩":"右前浅滩");
  Save();try{EnsureAquariumDisplays();}catch(Exception e){Warn("Aquarium display place",e);}
  Plugin.Logger.LogInfo("FieldPack aquarium display placed slot="+(slot+1)+" item="+id+" name="+Item.Names[id]);
  return true;
 }
 bool TakeAquariumDisplayItem(int slot){
  var it=AquariumDisplayItem(slot);if(it==null)return false;
  bool stored=false;
  if(s.Bag!=null&&s.Bag.Pack(it))stored=true;
  else if(s.pocket.Pack(it))stored=true;
  else if(s.hand.Pack(it))stored=true;
   else if(it.IsFridgeFood&&s.fridge.Pack(it))stored=true;
  if(!stored){aquariumNotice="背包里没有能放下「"+Item.Names[it.id]+"」的空位，陈列品先留在鱼缸里。";return false;}
  SetAquariumDisplayItem(slot,null);DestroyAquariumDisplayView(slot);
  aquariumNotice="已取回："+Item.Names[it.id]+"。";
  Save();Plugin.Logger.LogInfo("FieldPack aquarium display taken slot="+(slot+1)+" item="+it.id+" name="+Item.Names[it.id]);
  return true;
 }
 void HandleAquariumDisplayPicker(){
  if(!press[1])return;
  if(At(right-66,35,45,40)){Close();return;}
  if(At(right-194,35,110,40)){aquariumDisplayPickSlot=-1;return;}
  var cands=AquariumDisplayCandidates();
  if(cands.Count==0)return;
  int pages=Math.Max(1,(cands.Count+AquariumDisplayPerPage-1)/AquariumDisplayPerPage);
  aquariumDisplayPage=Math.Max(0,Math.Min(pages-1,aquariumDisplayPage));
  if(At(64,548,112,40)){aquariumDisplayPage=(aquariumDisplayPage+pages-1)%pages;return;}
  if(At(right-176,548,112,40)){aquariumDisplayPage=(aquariumDisplayPage+1)%pages;return;}
  for(int j=0;j<AquariumDisplayPerPage;j++){
   int k=aquariumDisplayPage*AquariumDisplayPerPage+j;if(k>=cands.Count)break;
   int col=j%AquariumDisplayCols,row=j/AquariumDisplayCols;
   float x=67f+col*145f,y=122f+row*102f;
   if(At(x,y,AquariumDisplayTileW,AquariumDisplayTileH)){PlaceAquariumDisplayItem(aquariumDisplayPickSlot,cands[k].id);return;}
  }
 }
 void DrawAquariumDisplayPicker(){
  Box(20,20,right-20,600,bg);Box(20,20,6,600,accent);
  int slot=aquariumDisplayPickSlot;
  TextColor(46,35,"鱼缸迷你展位   /   NANO DISPLAY",24,650,gold);
  TextColor(48,78,"正在为「"+AquariumDisplaySlotTitle(slot)+"」挑一件物品。原尺寸不限，只占一个展位；放入后从原处移进鱼缸。",13,825,muted);
  Button(right-194,35,110,"返回",40);Button(right-66,35,45,"×");
  var cands=AquariumDisplayCandidates();int pages=Math.Max(1,(cands.Count+AquariumDisplayPerPage-1)/AquariumDisplayPerPage);aquariumDisplayPage=Math.Max(0,Math.Min(pages-1,aquariumDisplayPage));
  if(cands.Count==0){
   Centered(60,238,876,"背包、口袋和冰箱里没有可以陈列的普通物品。",19,new C(.82f,.86f,.9f,1f));
   Centered(60,282,876,"带一件实物回来，再打开鱼缸点空展位即可放入。",13,muted);
  }else{
   for(int j=0;j<AquariumDisplayPerPage;j++){
    int k=aquariumDisplayPage*AquariumDisplayPerPage+j;if(k>=cands.Count)break;
    int col=j%AquariumDisplayCols,row=j/AquariumDisplayCols;float x=67f+col*145f,y=122f+row*102f;
    bool hov=At(x,y,AquariumDisplayTileW,AquariumDisplayTileH);int id=cands[k].id;
    if(hov){Box(x-1,y-1,AquariumDisplayTileW+2,AquariumDisplayTileH+2,gold);Box(x,y,AquariumDisplayTileW,AquariumDisplayTileH,new C(.13f,.18f,.22f,.99f));}
    else{Box(x,y,AquariumDisplayTileW,AquariumDisplayTileH,new C(.26f,.34f,.38f,.92f));Box(x+1,y+1,AquariumDisplayTileW-2,AquariumDisplayTileH-2,new C(.040f,.063f,.085f,.98f));}
    try{DrawPicture(id,x+(AquariumDisplayTileW-76f)*.5f,y+3f,76f);}catch(Exception e){Warn("Aquarium display picker icon "+id,e);}
    string nm=Item.Names[id];if(nm.Length>9)nm=nm.Substring(0,8)+"…";
    Centered(x,y+73f,AquariumDisplayTileW,nm,12,hov?C.white:new C(.84f,.88f,.92f,1f));
    if(cands[k].count>1)TextColor(x+AquariumDisplayTileW-40f,y+3f,"×"+cands[k].count,12,38,gold);
   }
  }
  Button(64,548,112,"上一页",40);Button(right-176,548,112,"下一页",40);
  Centered(204,554,560,"第 "+(aquariumDisplayPage+1)+" / "+pages+" 页 · 共 "+cands.Count+" 种可陈列物品",12,muted);
  TextColor(64,584,"图例：点击物品即放入对应展位 · Esc / 返回取消",11,500,muted);
 }
 void DrawAquariumDisplaySlots(){
  for(int i=0;i<2;i++){
   float x=532f+i*218f,y=526f,w=56f,h=56f;var it=AquariumDisplayItem(i);bool hov=At(x,y,w+162f,h);
   C edge=it!=null?gold:new C(.32f,.57f,.62f,.95f);
   if(hov)Box(x-1.5f,y-1.5f,w+3,h+3,gold);
   Box(x,y,w,h,hov?gold:edge);
   Box(x+1.5f,y+1.5f,w-3,h-3,it!=null?new C(.060f,.092f,.115f,.99f):new C(.028f,.048f,.066f,.99f));
   if(it!=null){try{DrawPicture(it.id,x+5,y+5,46f);}catch(Exception e){Warn("Aquarium display icon",e);}}
   else Centered(x,y+10,w,"＋",25,hov?gold:edge);
   TextColor(x+64,y-1,"展位"+(i==0?"一 · 左前":"二 · 右前"),11,160,hov?gold:new C(.56f,.76f,.8f,1f));
   if(it!=null){string nm=Item.Names[it.id];if(nm.Length>9)nm=nm.Substring(0,8)+"…";TextColor(x+64,y+15,nm,14,156,C.white);TextColor(x+64,y+34,"点击取回",10,150,muted);}
   else{TextColor(x+64,y+15,hov?"空位 · 可放入":"空位",14,156,hov?gold:C.white);TextColor(x+64,y+34,"点此选择物品",10,150,muted);}
  }
 }
}
}
