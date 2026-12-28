using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;
using C=UnityEngine.Color;
using U=UnityEngine.Object;

namespace FieldPack {
// One purchased resident. Fields are public for the field-based
// System.Text.Json options already used by State. Old saves had no skin
// field: deserialization leaves it 0 = original colors.
public class FishInstance {
 public string uid;
 public int species;
 public int skin;                 // 0 original, 1 inverted, 2 golden
 public float lengthMm;
 public float phase,speed,centerX,centerZ,radiusX,radiusZ,yBase,bobAmp;
 public float liftAmp,liftRate;   // vertical wandering: amplitude (m) and relative frequency
 public int dir=1;
}

public class FishDef {
 public string Name,English,Note,Stem;
 public bool Bottom,Stationary;
}

// Final aquarium: the 13 real mesh assets (8 GPT fish + 5 self-built novelties),
// each in original / inverted / golden materials. No procedural placeholder
// fish geometry is used. Runtime meshes are baked from the delivered tri-color
// GLBs as ids 200..238: id = 200 + species*3 + skin.
public partial class Inventory {
 const int FishPrice=1000,FishCapacity=20,FishAssetBase=200;
 const float FishDefaultMinMm=7.0f,FishDefaultMaxMm=9.5f;
 // Local +Z is the room/front side of the shelf (the lamp bracket is on -Z
 // against the wall). Move every resident toward the cabinet front so the
 // small swimmers no longer clip or hug the invisible rear wall.
 const float FishTowardCabinet=.075f;
 const float FishSwimDepthMin=-.105f,FishSwimDepthMax=.180f;
 const float FishSwimHeightMin=.178f,FishSwimHeightMax=.338f;
 // Horizontal reach from the player's capsule to the tank centre. The old
 // 3-D radius of 2.15 m effectively allowed an interaction from ~1.8 m away
 // because the tank origin is 1.16 m above the floor. Keep it arm's-length.
 const float FishAquariumReach=.86f;
 // The user corrected the colour roll to original49.5% / inverted49.5% / gold1%.
 const double FishOriginalPct=49.5,FishInvertedPct=49.5,FishGoldenPct=1.0;
 static readonly FishDef[] FishTypes={
  new FishDef{Name="霓虹灯鱼",English="Neon Tetra",Stem="neon_tetra",Note="蓝绿色的电光沿着脊背一闪一闪。"},
  new FishDef{Name="红莲灯鱼",English="Cardinal Tetra",Stem="cardinal_tetra",Note="像一小截燃烧的红线，鳍尖带一点电蓝。"},
  new FishDef{Name="孔雀鱼·橘缎",English="Orange Guppy",Stem="orange_guppy",Note="尾鳍像一匹很小的橘色缎带。"},
  new FishDef{Name="黄金斑马鱼",English="Golden Zebra",Stem="golden_zebra",Note="细长、勤快，全身泛着蜂蜜一样的光。"},
  new FishDef{Name="白云山金丝鱼",English="White Cloud Minnow",Stem="white_cloud_minnow",Note="银绿色的身体，鳍边染着橘红。"},
  new FishDef{Name="火翅金钻灯",English="Chili Rasbora",Stem="chili_rasbora",Note="深红的小火苗，游动时一闪而过。"},
  new FishDef{Name="樱桃灯鱼",English="Cherry Barb",Stem="cherry_barb",Note="圆润的樱桃红小鱼，性格温吞。"},
  new FishDef{Name="蓝眼青鳉",English="Blue-eye Medaka",Stem="blue_eye_medaka",Note="浅银蓝的身体，眼睛像两颗小蓝宝石。"},
  new FishDef{Name="汽水蓝迷你鲨",English="Mini Soda Shark",Stem="mini_soda_shark",Note="很小很凶？不，只有汽水糖那么大，尾巴可会摆了。"},
  new FishDef{Name="草莓珊瑚小海星",English="Strawberry Starfish",Stem="strawberry_starfish",Note="几乎不动，只是安静地趴在缸底的小海星。",Bottom=true,Stationary=true},
  new FishDef{Name="小小潜艇",English="Little Sunbeam Submarine",Stem="little_sunbeam_submarine",Note="不是鱼，是迷了路的迷你玩具潜艇。"},
  new FishDef{Name="橘子糖小小螃蟹",English="Mandarin Candy Crab",Stem="mandarin_candy_crab",Note="贴着缸底横着走的小家伙。",Bottom=true},
  new FishDef{Name="草莓牛奶小虾",English="Strawberry Milk Shrimp",Stem="strawberry_milk_shrimp",Note="草莓牛奶配色的小虾，触须像丝带。"},
 };
 bool aquariumMode,aquariumNear,aquariumTrashMode;
 int aquariumLastSpecies=-1,aquariumLastSkin=0;
 float aquariumLastSize;
 string aquariumNotice="";
 GameObject fishLayer;
 readonly Dictionary<string,Transform> fishViews=new Dictionary<string,Transform>();
 readonly Dictionary<int,float> fishSpanCache=new Dictionary<int,float>();

 static int FishAssetId(int species,int skin)=>FishAssetBase+Math.Max(0,Math.Min(FishTypes.Length-1,species))*3+Math.Max(0,Math.Min(2,skin));
 static string FishIconName(int species,int skin)=>"fish_"+species.ToString("00")+"_"+skin;
 static string FishColorName(int skin)=>skin==1?"反色":skin==2?"黄金":skin==0?"原色":"原色";
 static C FishAccent(int skin)=>skin==1?new C(.68f,.50f,.94f,.96f):skin==2?new C(1f,.72f,.24f,.98f):new C(.25f,.72f,.82f,.92f);
 static C FishTint(int skin)=>skin==1?new C(.085f,.070f,.155f,.97f):skin==2?new C(.145f,.100f,.045f,.97f):new C(.045f,.085f,.105f,.97f);

 void ResetAquariumFishRuntime(){fishLayer=null;fishViews.Clear();}
 void OpenAquarium(){Open(null);aquariumMode=true;aquariumTrashMode=false;aquariumNotice="";aquariumDisplayPickSlot=-1;aquariumDisplayPage=0;}

 void InitFishMotion(FishInstance f,int sp){
  var d=FishTypes[sp];
  if(d.Stationary){
   // Sea star: lives at the substrate and stays there. Zero orbit radius,
   // zero speed, zero bob. Only the random yaw gives a natural orientation.
   f.radiusX=0;f.radiusZ=0;f.centerX=((float)rng.NextDouble()*2-1)*.220f;f.centerZ=((float)rng.NextDouble()*2-1)*.105f;
   f.yBase=.084f;f.bobAmp=0;f.speed=0;f.liftAmp=0;f.liftRate=0;f.dir=1;return;
  }
  if(d.Bottom){
   // Little crab: a very flat, low scuttle along the tank floor.
   f.radiusX=.026f+(float)rng.NextDouble()*.028f;f.radiusZ=.009f+(float)rng.NextDouble()*.014f;
   f.centerX=((float)rng.NextDouble()*2-1)*(.252f-f.radiusX);f.centerZ=((float)rng.NextDouble()*2-1)*(.125f-f.radiusZ);
   f.yBase=.083f;f.bobAmp=.0012f;f.speed=.30f+(float)rng.NextDouble()*.22f;f.liftAmp=0;f.liftRate=0;return;
  }
  // Free swimmers keep the original little orbital paths in the clear water.
  f.radiusX=.085f+(float)rng.NextDouble()*.150f;f.radiusZ=.030f+(float)rng.NextDouble()*.075f;
  f.centerX=((float)rng.NextDouble()*2-1)*(.300f-f.radiusX);f.centerZ=((float)rng.NextDouble()*2-1)*(.155f-f.radiusZ);
  f.bobAmp=.004f+(float)rng.NextDouble()*.008f;
  f.speed=.32f+(float)rng.NextDouble()*.42f;
  // Swimmers no longer hold one altitude. Each gets a slow primary rise/dive
  // plus a smaller overlapping float, with its own period. Centre the vertical
  // travel inside clear water so they neither enter the substrate nor breach
  // the water surface.
  f.liftAmp=.030f+(float)rng.NextDouble()*.032f;
  f.liftRate=.68f+(float)rng.NextDouble()*.65f;
  float liftTotal=f.liftAmp*1.17f;
  float lowCentre=FishSwimHeightMin+liftTotal,highCentre=FishSwimHeightMax-liftTotal;
  f.yBase=Mathf.Lerp(lowCentre,highCentre,(float)rng.NextDouble());
 }
 int RollFishSkin(){
  double roll=rng.NextDouble()*100.0;
  if(roll<FishGoldenPct)return 2; // test golden first: exactly 1% in the corrected distribution
  if(roll<FishGoldenPct+FishOriginalPct)return 0;
  return 1;
 }
 bool BuyAquariumFish(){
  if(s.aquariumFish.Count>=FishCapacity){aquariumNotice="鱼缸已经住满 "+FishCapacity+" 条小鱼啦。";Say("鱼缸已满 · "+FishCapacity+"/"+FishCapacity);return false;}
  int paidPrice=s.fishFreeNext?0:FishPrice;
  if(paidPrice>0&&Call(profile,"TrySpendPoints",paidPrice) is not true){aquariumNotice="Pt 不足：抽一次需要 "+FishPrice+" Pt。";Say("Pt 不足，需要 "+FishPrice+" Pt");return false;}
  // Step1: species first, all 13 kinds exactly equally likely.
  int sp=rng.Next(FishTypes.Length);
  // Step2: colour independently of species: original49.5% / inverted49.5% / gold1%.
  int skin=RollFishSkin();
  float length=FishDefaultMinMm+(float)rng.NextDouble()*(FishDefaultMaxMm-FishDefaultMinMm);
  double a=rng.NextDouble()*Math.PI*2;
  var f=new FishInstance{uid=Guid.NewGuid().ToString("N"),species=sp,skin=skin,lengthMm=length,phase=(float)a,dir=rng.Next(2)==0?1:-1};
  InitFishMotion(f,sp);
  if(s.fishFreeNext)s.fishFreeNext=false;
  s.aquariumFish.Add(f);aquariumLastSpecies=sp;aquariumLastSkin=skin;aquariumLastSize=length;
  string colorName=FishColorName(skin);
  aquariumNotice=(paidPrice==0?"章鱼烧免单 · 本次0 Pt · ":"")+"第"+s.aquariumFish.Count+"位居民："+FishTypes[sp].Name+"·"+colorName;
  Save();try{EnsureAquariumFish();}catch(Exception e){Warn("Aquarium fish add",e);}
  Plugin.Logger.LogInfo("FieldPack fish drawn species="+sp+" name="+FishTypes[sp].Name+" skin="+skin+" ("+colorName+") lengthMm="+length.ToString("0.00")+" paid="+paidPrice+" owned="+s.aquariumFish.Count+" uid="+f.uid.Substring(0,8));
  return true;
 }
 void RemoveAquariumFish(int index){
  if(index<0||index>=s.aquariumFish.Count)return;
  var f=s.aquariumFish[index];int sp=Math.Max(0,Math.Min(FishTypes.Length-1,f.species));int sk=Math.Max(0,Math.Min(2,f.skin));
  string removedName=FishTypes[sp].Name+"·"+FishColorName(sk);
  s.aquariumFish.RemoveAt(index);
  if(fishViews.TryGetValue(f.uid,out var tr)&&tr!=null)U.Destroy(tr.gameObject);
  fishViews.Remove(f.uid);
  if(s.aquariumFish.Count>0){var last=s.aquariumFish[s.aquariumFish.Count-1];aquariumLastSpecies=last.species;aquariumLastSkin=last.skin;aquariumLastSize=last.lengthMm;}
  else{aquariumLastSpecies=-1;aquariumLastSkin=0;aquariumLastSize=0;aquariumTrashMode=false;}
  aquariumNotice="已移除："+removedName+" · 当前 "+s.aquariumFish.Count+" / "+FishCapacity;
  Save();Plugin.Logger.LogInfo("FieldPack fish removed name="+removedName+" species="+sp+" skin="+sk+" owned="+s.aquariumFish.Count);
 }
 void HandleAquarium(){
  if(press[1]){
   if(aquariumDisplayPickSlot>=0){HandleAquariumDisplayPicker();return;}
   if(At(right-66,35,45,40)){Close();return;}
   if(At(right-124,127,44,42)){
    if(aquariumTrashMode){aquariumTrashMode=false;aquariumNotice="已关闭垃圾桶模式。";}
    else if(s.aquariumFish.Count==0){aquariumNotice="鱼缸里没有可以移除的鱼。";}
    else{aquariumTrashMode=true;aquariumNotice="垃圾桶模式：点击左侧的一条鱼移除（不返还Pt）。";}
    return;
   }
   if(aquariumTrashMode){
    int cw=94,ch=72,startX=64,startY=190;
    for(int i=0;i<Math.Min(s.aquariumFish.Count,FishCapacity);i++){
     int x=startX+(i%4)*(cw+10),y=startY+(i/4)*(ch+6);
     if(At(x,y,cw,ch)){RemoveAquariumFish(i);return;}
    }
    return;
   }
   if(!aquariumTrashMode){
    if(At(532,526,218,56)){ClickAquariumDisplaySlot(0);return;}
    if(At(750,526,218,56)){ClickAquariumDisplaySlot(1);return;}
   }
   if(s.aquariumFish.Count<FishCapacity&&At(532,360,412,58)){BuyAquariumFish();return;}
  }
 }
 void DrawAquarium(){
  if(aquariumDisplayPickSlot>=0){DrawAquariumDisplayPicker();return;}
  Box(20,20,right-20,600,bg);Box(20,20,6,600,accent);
  TextColor(46,35,"观赏鱼缸   /   NANO AQUARIUM",24,650,gold);
  TextColor(48,78,"桌上那台68cm迷你缸。点一次抽一条，小鱼直接住进去；鱼缸最多20条。",13,690,muted);
  Button(right-66,35,45,"×");
  int held=0;try{held=Convert.ToInt32(Read(profile,"HeldPoints"));}catch{}
  TextColor(right-338,46,"持有点数  "+held+" Pt",16,250,gold);
  bool trashHover=At(right-124,127,44,42);
  // Left: twenty individual slots. Each occupied slot is the actual colour icon
  // of that particular fish, in acquired order.
  Box(48,118,438,486,nativeCard);Box(48,118,438,3,gold);
  int residentCount=Math.Min(s.aquariumFish.Count,FishCapacity);
  TextColor(64,132,"鱼缸居民  "+residentCount+" / "+FishCapacity,20,360,C.white);
  int hover=-1;int cw=94,ch=72,startX=64,startY=190;
  for(int hi=0;hi<residentCount;hi++){int hx=startX+(hi%4)*(cw+10),hy=startY+(hi/4)*(ch+6);if(At(hx,hy,cw,ch))hover=hi;}
  string hoverInfo=hover>=0&&hover<s.aquariumFish.Count?("第"+(hover+1)+"格 · "+FishTypes[Math.Max(0,Math.Min(FishTypes.Length-1,s.aquariumFish[hover].species))].Name+" · "+FishColorName(s.aquariumFish[hover].skin)+" · "+s.aquariumFish[hover].lengthMm.ToString("0.0")+" mm"):"";
  string sub=aquariumTrashMode?(hover>=0?("点击移除 "+hoverInfo):"垃圾桶模式 · 点击左侧一条鱼移除 · 不返还Pt"):(hover>=0?hoverInfo:"每格一条 · 蓝边 原色 / 紫边 反色 / 金边 黄金");
  TextColor(64,160,sub,12,405,aquariumTrashMode&&hover>=0?new C(1f,.55f,.48f,1f):hover>=0?gold:muted);
  for(int i=0;i<FishCapacity;i++){
   int x=startX+(i%4)*(cw+10),y=startY+(i/4)*(ch+6);
   if(i>=residentCount){
    Box(x,y,cw,ch,new C(.105f,.14f,.165f,.78f));Box(x+1,y+1,cw-2,ch-2,new C(.028f,.048f,.064f,.86f));
    Centered(x,y+25,cw,"·",15,new C(.32f,.42f,.48f,.8f));continue;
   }
   var fi=s.aquariumFish[i];int sp=Math.Max(0,Math.Min(FishTypes.Length-1,fi.species));int sk=Math.Max(0,Math.Min(2,fi.skin));
   C edge=FishAccent(sk);C inner=FishTint(sk);
   if(i==hover){Box(x-1,y-1,cw+2,ch+2,aquariumTrashMode?new C(1f,.42f,.36f,.98f):new C(1f,.84f,.46f,.95f));Box(x,y,cw,ch,inner);}
   else{Box(x,y,cw,ch,edge);Box(x+1.5f,y+1.5f,cw-3,ch-3,inner);}
   try{DrawNamedPicture(FishIconName(sp,sk),x+(cw-66)*.5f,y+3f,66,66);}catch(Exception e){Warn("Fish icon",e);}
  }
  // Right: gacha card.
  Box(500,118,470,486,nativeCard);Box(500,118,470,3,gold);
  // Trash-bin button sits ON TOP of the right card (draw it after the card).
  if(aquariumTrashMode)Box(right-124,127,44,42,new C(.72f,.27f,.27f,.99f));
  else{Box(right-125,126,46,44,trashHover?new C(1f,.61f,.50f,.98f):new C(.64f,.35f,.35f,.94f));Box(right-124,127,44,42,trashHover?new C(.36f,.21f,.24f,.99f):new C(.105f,.080f,.12f,.99f));}
  try{DrawNamedPicture("aquarium_trash",right-119,131,34,34);}catch(Exception e){Warn("Aquarium trash icon",e);}
  TextColor(520,132,"观赏鱼店   /   NANO FISH DRAW",22,435,gold);
  TextColor(520,166,"1000 Pt抽一次 · 先抽种类，再抽颜色 · 抽到直接进鱼缸。",13,428,new C(.86f,.89f,.93f,1f));
  TextColor(520,188,"不抽空奖 · 不占背包 · 13种等概率，每一种都是迷你体型。",12,428,muted);
  Box(520,212,430,132,new C(.035f,.058f,.085f,.95f));Box(520,212,4,132,FishAccent(aquariumLastSkin));
  int showSpecies=aquariumLastSpecies,showSkin=aquariumLastSkin;float showSize=aquariumLastSize;
  if((showSpecies<0||showSpecies>=FishTypes.Length)&&s.aquariumFish.Count>0){var latest=s.aquariumFish[s.aquariumFish.Count-1];showSpecies=latest.species;showSkin=latest.skin;showSize=latest.lengthMm;}
  if(showSpecies>=0&&showSpecies<FishTypes.Length){
   int lsp=showSpecies,lsk=Math.Max(0,Math.Min(2,showSkin));var d=FishTypes[lsp];
   DrawNamedPicture(FishIconName(lsp,lsk),528,218,120,120);
   TextColor(656,223,"鱼缸最新居民  /  LATEST RESIDENT",11,285,gold);
   TextColor(656,246,d.Name+" · "+FishColorName(lsk),21,288,C.white);
   TextColor(656,279,d.English,12,285,new C(.71f,.81f,.88f,1f));
   TextColor(656,302,"体长 "+showSize.ToString("0.0")+" mm · 当前第 "+s.aquariumFish.Count+" 位居民",12,285,new C(.90f,.86f,.72f,1f));
  }else{
   Centered(520,246,430,"鱼缸里正缺一位小小居民……",17,new C(.72f,.81f,.88f,1f));
   Centered(520,280,430,"点击下方按钮，1000 Pt抽一条。",12,muted);
  }
  bool full=s.aquariumFish.Count>=FishCapacity;
  if(aquariumTrashMode){Box(532,360,412,58,new C(.38f,.15f,.17f,.99f));Centered(532,376,412,"垃圾桶模式 · 点击左侧的鱼移除",17,new C(1f,.78f,.70f,1f));}
  else if(full){Box(532,360,412,58,new C(.24f,.22f,.22f,.98f));Centered(532,376,412,"鱼缸已满  "+FishCapacity+" / "+FishCapacity,18,new C(.90f,.77f,.62f,1f));}
  else ActionButton(532,360,412,58,s.fishFreeNext?"抽一条观赏鱼  ·  0 Pt（章鱼烧折扣）":"抽一条观赏鱼  ·  1000 Pt");
  string defaultNote=aquariumTrashMode?"点选左侧的鱼移除；再点垃圾桶图标退出。":s.fishFreeNext?"章鱼烧折扣已生效：下一次抽鱼 0 Pt，仅一次。":"抽到的鱼会直接住进左边对应的格子里。";
  TextColor(532,430,aquariumNotice.Length>0?aquariumNotice:defaultNote,12,420,aquariumTrashMode?new C(1f,.55f,.48f,1f):gold);
  TextColor(532,460,"种类：13种均等，每种约 7.692%",12,420,muted);
  TextColor(532,480,"颜色：原色49.5% · 反色49.5% · 黄金1%",12,420,gold);
  TextColor(532,500,"体型：7.0–9.5 mm · 很小很小 · 鱼缸上限20条",12,420,muted);
  DrawAquariumDisplaySlots();
 }
 float FishMeshSpan(int assetId,GameObject go){
  if(fishSpanCache.TryGetValue(assetId,out var s0)&&s0>.0001f)return s0;
  float span=.001f;foreach(var mf in go.GetComponentsInChildren<MeshFilter>())if(mf!=null&&mf.sharedMesh!=null)span=Mathf.Max(span,mf.sharedMesh.bounds.size.z);
  fishSpanCache[assetId]=span;return span;
 }
 void EnsureAquariumFish(){
  if(aquariumRoot==null)return;
  if(fishLayer==null){fishLayer=new GameObject("FieldPack_AquariumFish");fishLayer.transform.SetParent(aquariumRoot.transform,false);fishViews.Clear();}
  if(fishLayer.transform.parent!=aquariumRoot.transform)fishLayer.transform.SetParent(aquariumRoot.transform,false);
  int added=0;
  foreach(var f in s.aquariumFish){
   if(f==null||string.IsNullOrEmpty(f.uid)||fishViews.ContainsKey(f.uid))continue;
   int sp=Math.Max(0,Math.Min(FishTypes.Length-1,f.species));int sk=Math.Max(0,Math.Min(2,f.skin));int aid=FishAssetId(sp,sk);
   try{
    var go=Model(aid);if(go==null)continue;
    go.name="FieldPack_MiniFish_"+sp+"_"+f.uid.Substring(0,Math.Min(6,f.uid.Length));
    go.transform.SetParent(fishLayer.transform,false);
    float span=FishMeshSpan(aid,go);float mm=Mathf.Clamp(f.lengthMm,FishDefaultMinMm,FishDefaultMaxMm);
    go.transform.localScale=V.one*(mm/1000f/span);
    foreach(var mr in go.GetComponentsInChildren<MeshRenderer>()){mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;mr.receiveShadows=false;}
    fishViews[f.uid]=go.transform;added++;
   }catch(Exception e){Warn("Aquarium fish view "+f.uid+" asset "+aid,e);}
  }
  if(added>0)Plugin.Logger.LogInfo("FieldPack aquarium fish views ready added="+added+" total="+fishViews.Count+" species="+FishTypes.Length+" meshes=39");
 }
 void TickAquariumFish(){
  if(!home||aquariumRoot==null)return;
  EnsureAquariumFish();
  EnsureAquariumDisplays();
  foreach(var f in s.aquariumFish){
   if(f==null||!fishViews.TryGetValue(f.uid,out var tr)||tr==null)continue;
   int sp=Math.Max(0,Math.Min(FishTypes.Length-1,f.species));var def=FishTypes[sp];
   // Toward the cabinet/room is local +Z. Clamp the centre so the complete
   // orbit envelope stays in [rearSafe,frontSafe], biased towards the front.
   float zCentre=Mathf.Clamp(f.centerZ+FishTowardCabinet,FishSwimDepthMin+f.radiusZ,FishSwimDepthMax-f.radiusZ);
   if(def.Stationary){
    // Little strawberry sea star: planted on the substrate. It doesn't swim
    // away and doesn't bob into the sand.
    tr.localPosition=new V(f.centerX,f.yBase,zCentre);
    tr.localRotation=Quaternion.Euler(0f,f.phase*Mathf.Rad2Deg,0f);
    continue;
   }
   float t=now*f.speed*f.dir+f.phase;float c=Mathf.Cos(t),sn=Mathf.Sin(t);
   if(def.Bottom){
    // Crab: the same shallow floor-level ellipse, now biased to the room side.
    tr.localPosition=new V(f.centerX+f.radiusX*c,f.yBase+f.bobAmp*Mathf.Sin(t*2.1f+f.phase*.7f),zCentre+f.radiusZ*sn);
    V crabVelocity=new V(-f.radiusX*sn*f.dir,0f,f.radiusZ*c*f.dir);
    if(crabVelocity.sqrMagnitude>.000001f){Quaternion q=Quaternion.LookRotation(crabVelocity.normalized,V.up);q=q*Quaternion.Euler(0f,90f,0f);tr.localRotation=q;} // crab sidesteps sideways
    continue;
   }
   // Free swimmers: three-dimensional wandering. Horizontal orbit speed gently
   // breathes, the vertical component has its own slower period + secondary
   // float, and pitch follows the climb/dive tangent. Old saves have liftAmp=0:
   // derive a safe amplitude from their legacy bobAmp and keep their uid.
   float liftAmp=f.liftAmp>0f?f.liftAmp:Mathf.Clamp(f.bobAmp*7f,.026f,.060f);
   float liftRate=f.liftRate>0f?f.liftRate:.72f+.50f*(.5f+.5f*Mathf.Sin(f.phase*2.37f));
   float liftTotal=liftAmp*1.17f;
   float yMid=f.liftAmp>0f?f.yBase:Mathf.Clamp(f.yBase,FishSwimHeightMin+liftTotal,FishSwimHeightMax-liftTotal);
   float warp=.24f*Mathf.Sin(t*.47f+f.phase*.61f);
   float a=t+warp;
   float sway=t*liftRate+f.phase*.73f;
   float y=Mathf.Clamp(yMid+liftAmp*(Mathf.Sin(sway)+.17f*Mathf.Sin(2.17f*sway+f.phase*.41f)),FishSwimHeightMin,FishSwimHeightMax);
   float x=f.centerX+f.radiusX*Mathf.Cos(a);
   float z=zCentre+f.radiusZ*(.93f*Mathf.Sin(a)+.10f*Mathf.Sin(2f*a+f.phase));
   tr.localPosition=new V(x,y,z);
   // Finite-difference tangent at t+dt gives a true 3-D heading (including
   // nose-up when rising and nose-down when sinking).
   float dt=.065f,tn=t+dt;
   float an=tn+.24f*Mathf.Sin(tn*.47f+f.phase*.61f);
   float swn=tn*liftRate+f.phase*.73f;
   float yn=Mathf.Clamp(yMid+liftAmp*(Mathf.Sin(swn)+.17f*Mathf.Sin(2.17f*swn+f.phase*.41f)),FishSwimHeightMin,FishSwimHeightMax);
   float xn=f.centerX+f.radiusX*Mathf.Cos(an);
   float zn=zCentre+f.radiusZ*(.93f*Mathf.Sin(an)+.10f*Mathf.Sin(2f*an+f.phase));
   // tn=t+dt is always increasing t. Real travel direction reverses for
   // dir=-1 (t decreases with time), so the forward tangent MUST also carry
   // the direction sign. Without this, every dir=-1 fish was steered tail-first.
   V velocity=new V((xn-x)*f.dir,(yn-y)*f.dir,(zn-z)*f.dir);
   if(velocity.sqrMagnitude>.000001f){
    Quaternion q=Quaternion.LookRotation(velocity.normalized,V.up);
    tr.localRotation=q;
   }
  }
 }
}
}
