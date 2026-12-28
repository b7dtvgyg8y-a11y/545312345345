using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Text.Json;
using System.Runtime.InteropServices;

using UnityEngine;
using U=UnityEngine.Object;
using V=UnityEngine.Vector3;
using R=UnityEngine.Rect;
using C=UnityEngine.Color;
using SystemRandom=System.Random;

namespace FieldPack {
public partial class Inventory {
 static Inventory self;
 static string root=>Plugin.Assets;
 static Type Game(string n){var a=Assembly.Load("Assembly-CSharp");return a.GetType("Il2CppRosyutsuH."+n)??a.GetType("RosyutsuH."+n,true);}
 const BindingFlags flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
 static object Read(object t,string n)=>t==null?null:(t as Type??t.GetType()).GetProperty(n,flags)?.GetValue(t is Type?null:t);
 static bool Yes(object t,string n)=>Read(t,n) is true;
 static object Call(Type t,string n,params object[] a){
 var m=t.GetMethods(flags).First(x=>x.Name==n&&x.GetParameters().Length==a.Length);
 return m.Invoke(null,a.Select((v,i)=>Convert.ChangeType(v,m.GetParameters()[i].ParameterType)).ToArray());}
 Type profile,travel,act,manager;
 State s=new State(); string file; bool ready,home,shop,open,arrested,selectedHand,bind;
 float loss,now,reveal,msgEnd,heldSince=-1,swallowEscUntil;bool loggedHeld,nativeCursorWasFree;
 string msg=""; int key=66; int backpackKey=71; bool wornVisible=true;HashSet<int> unlockedFood=new HashSet<int>();bool swallowNativeClick,swallowNativeReleaseSeen;
 SystemRandom rng=new SystemRandom();
 class Ground { public Item item;public GameObject obj; }
 List<Ground> world=new List<Ground>();Ground near,search,target;
 Component player;Transform palm,head;GameObject held,worn;Item shown,equipped;
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
 bool[] down=new bool[256],press=new bool[256];
 static bool Guard(ref bool __result,MethodBase __originalMethod){
 var m=self;if(m==null||!m.ready)return true;
 string name=__originalMethod.Name;
 bool menu=name.Contains("Menu")||name.Contains("Cancel")||name.Contains("CloseOverlay");
    if(m.swallowNativeClick||m.open||m.storePage>0||menu&&m.swallowEscUntil>Time.unscaledTime&&GetAsyncKeyState(27)<0||name.Contains("Interact")&&m.near!=null||!menu&&!name.Contains("Interact")&&m.selectedHand){__result=false;return false;}return true;}
    static bool GuardOpen(ref bool __result){var m=self;if(m!=null&&m.ready&&(m.swallowNativeClick||m.open||m.storePage>0)){__result=false;return false;}return true;}
    static bool GuardNumber(out int number){number=0;var m=self;return m==null||!(m.ready&&(m.swallowNativeClick||m.open||m.storePage>0||m.selectedHand));}
  static void ShopOn(){self.shop=true;self.storePage=0;self.SyncInputBlock();Plugin.Logger.LogInfo("FieldPack native shop opened");}
  static void ShopOff(){self.shop=false;self.storePage=0;self.SyncInputBlock();}
 bool NativeInputBlocked=>swallowNativeClick||open||storePage>0||selectedHand;
 static bool BlockVoid(){return self==null||!self.NativeInputBlocked;}
 static bool CameraBlock(){return self==null||!(self.swallowNativeClick||self.open||self.storePage>0);}
 static void Arrest(){if(self.ready)self.Clear();}
 void Hook(Type t,string n,string fn,bool pre=false){
 try{var orig=t.GetMethod(n,flags);if(orig==null)return;
 var h=new HarmonyLib.HarmonyMethod(typeof(Inventory).GetMethod(fn,flags));
 Plugin.Patches.Patch(orig,pre?h:null,pre?null:h);}
 catch(Exception e){Plugin.Logger.LogWarning(n+" "+e.Message);}}
 public void Initialize(){
 self=this;

 profile=Game("PlayerProfile");travel=Game("SceneTravel");act=Game("HActController");manager=Game("GameManager");
   var input=Game("GameInput");foreach(string n in "UseDown UseHeld AimDown AimHeld ThrowDown InteractDown InteractHeld InteractUp ToggleMenuDown CancelDown CloseOverlayDown".Split(' '))Hook(input,"get_"+n,"Guard",true);
   // The native bottom menu also polls lower-level GameInput helpers directly
   // (not just the Use/interact properties above).  While a FieldPack panel is
   // open, suppress every boolean input query and number shortcuts so dragging
   // an item out of a container cannot click "handcuffs"/other native actions.
   try{
    var gOpen=new HarmonyLib.HarmonyMethod(typeof(Inventory).GetMethod("GuardOpen",flags));
    foreach(var m in input.GetMethods(flags).Where(x=>x.IsStatic&&x.ReturnType==typeof(bool)&&x.GetParameters().Length==0&&!x.Name.StartsWith("get__")))Plugin.Patches.Patch(m,gOpen,null);
    var gNum=new HarmonyLib.HarmonyMethod(typeof(Inventory).GetMethod("GuardNumber",flags));
    foreach(var m in input.GetMethods(flags).Where(x=>x.IsStatic&&x.Name=="NumberShortcutDown"))Plugin.Patches.Patch(m,gNum,null);
   }catch(Exception e){Warn("GameInput low-level guard",e);}
   Hook(Game("ShopPanel"),"OnOpened","ShopOn");Hook(Game("ShopPanel"),"OnClosing","ShopOff");Hook(manager,"ArrestPlayer","Arrest");
   try{var asm=Assembly.Load("Assembly-CSharp");var ep=new HarmonyLib.HarmonyMethod(typeof(Inventory).GetMethod("EmergencyPenalty",flags));int eh=0;foreach(var t in asm.GetTypes()){var m=t.GetMethod("EmergencyEscape",flags,null,Type.EmptyTypes,null);if(m!=null){Plugin.Patches.Patch(m,ep,null);eh++;}}Plugin.Logger.LogInfo("FieldPack emergency-escape failure hook targets="+eh);}catch(Exception e){Warn("Emergency escape hook",e);}
  // Native camera look uses raw mouse deltas while our IMGUI has the cursor.
  // Skip the third-person camera-rotation update for the frames the backpack
  // UI is open; closing the UI restores it immediately.
  // Camera rotation is frozen only while a FieldPack panel is modal.  It must
  // stay active while merely holding a selected item (H mode), otherwise the
  // character can spin with WASD because movement is camera-relative.
  try{var tpc=Assembly.Load("Assembly-CSharp").GetType("StarterAssets.ThirdPersonController");if(tpc!=null)Hook(tpc,"CameraRotation","CameraBlock",true);}catch(Exception e){Warn("CameraRotation hook",e);}
  try{Hook(typeof(UnityEngine.EventSystems.EventSystem),"Update","BlockVoid",true);}catch(Exception e){Warn("EventSystem hook",e);}
  int k=Plugin.Toggle.Value;if(k>=8&&k<256&&k!=70&&k!=72&&k!=119)key=k;
  backpackKey=Plugin.BackpackToggle.Value;
  unlockedFood.Clear();foreach(string s in (Plugin.FoodUnlockedIds.Value??"").Split(',')){if(int.TryParse(s.Trim(),out int id)&&id>=0&&id<Item.Names.Length&&Item.Buy[id]>0&&Item.IsShopFoodId(id))unlockedFood.Add(id);}
 }
 static JsonSerializerOptions opts=new JsonSerializerOptions{IncludeFields=true,IgnoreReadOnlyProperties=true,MaxDepth=256};
 void Save(){if(file==null)return;File.WriteAllText(file+".new",JsonSerializer.Serialize(s,opts));File.Move(file+".new",file,true);}
 void Say(string t){msg=t;msgEnd=now+3;}
 void ClearCarried(string notice){
  Close();
  // Arrest only confiscates items kept on the character: pocket, hand and
  // equipment/backpack (including everything nested in those containers).
  // Keep all home-side state: fridge, heating slot/progress, showcase tiers
  // and dropped items on the apartment floor.
  s.pocket.items.Clear();s.hand.items.Clear();s.gear.items.Clear();
   if(s.hatWorn){s.hatWorn=false;RemoveHat();}if(s.butterHatWorn){s.butterHatWorn=false;RemoveButterHat();}
  selectedHand=false;
  Save();Say(notice);
 }
 void Clear(){ClearCarried("被捕 · 已清空随身物品");arrested=true;}
 static void EmergencyPenalty(){if(self!=null&&self.ready)self.ClearCarried("紧急逃脱 · 撤离失败，已失去随身物品");}
  void ResetMap(){Close();storePage=0;sellMode=false;selectedHand=false;foreach(var g in world)if(g.obj!=null)U.Destroy(g.obj);world.Clear();RestoreAquariumDecor();ResetAquariumFishRuntime();ResetAquariumDisplayRuntime();if(aquariumRoot!=null)U.Destroy(aquariumRoot);aquariumRoot=null;DropFigMemory();if(butterHatObj!=null)U.Destroy(butterHatObj);butterHatObj=null;ResetFoodUpdateRuntime();if(panRoot!=null)U.Destroy(panRoot);panRoot=null;cabinetRoot=null;displaySig="";displayShown.Clear();near=target=null;heldSince=-1;shop=false;ready=false;player=null;loss=0;arrested=false;shown=equipped=null;if(held!=null)U.Destroy(held);if(worn!=null)U.Destroy(worn);held=worn=null;if(hatObj!=null)U.Destroy(hatObj);hatObj=null;if(xmasAudioRoot!=null)U.Destroy(xmasAudioRoot);xmasAudioRoot=null;xmasSource=null;textures.Clear();gridStyle=null;iconStyle=null;storeIconStyle=null;SyncInputBlock();}
 public void SceneChanged(){ResetMap();}
 float nextCheck;
 void Check(){
 if(Yes(travel,"InTitle")||Yes(travel,"IsLoading")||!Yes(profile,"Loaded")){if(ready)ResetMap();return;}
 string path=Plugin.Data+"/slot-"+Read(profile,"CurrentSlot")+".json";
 if(file!=path){bool inShop=shop;ResetMap();DropFigMemory();shop=inShop;s=File.Exists(path)?JsonSerializer.Deserialize<State>(File.ReadAllText(path),opts):new State();file=path;}
  if(s.displayUpper==null)s.displayUpper=new Grid(3,3);if(s.displayLower==null)s.displayLower=new Grid(3,3);if(s.homeDrops==null)s.homeDrops=new List<HomeDrop>();if(s.fridge==null)s.fridge=new Grid(5,5);if(s.aquariumFish==null)s.aquariumFish=new List<FishInstance>();InitializePanState();
  if(PurgeLegacyGhosts()){Save();for(int wi=world.Count-1;wi>=0;wi--)if(IsLegacyGhost(world[wi].item)){if(world[wi].obj!=null)U.Destroy(world[wi].obj);world.RemoveAt(wi);}if(IsLegacyGhost(near?.item))near=null;if(IsLegacyGhost(target?.item))target=null;}
 home=Yes(travel,"InHome");RefreshFoodContext();
 if(player==null){
 player=Locate();if(player==null)return;
 palm=Bone(player.transform,"righthand","handr","右手");head=Bone(player.transform,"head","頭");
  if(!figRestored){figRestored=true;LoadAllFigSnapshots();}
  ready=true;failedUI=false;Plugin.Logger.LogInfo("FieldPack player ready, key="+key);if(home){EnsureDisplayCabinet();EnsureHomeDrops();EnsureAppliances();EnsureAquarium();EnsurePanOnStove();}else if(world.Count==0)Spawn();}
 bool jail=Yes(Read(manager,"Instance"),"GameOverIsArrest");if(jail&&!arrested)Clear();arrested=jail;
 }
 public void Tick(){
 now=Time.unscaledTime;
 if(now>=nextCheck){nextCheck=now+.6f;Check();}
 if(!ready||player==null||failedUI)return;
 if(now>=nextFigCleanup){nextFigCleanup=now+1f;CleanupFigurines();}
 if(!loggedFigProbe){loggedFigProbe=true;try{var ps=Resources.FindObjectsOfTypeAll<SkinnedMeshRenderer>();var pm=Resources.FindObjectsOfTypeAll<MeshRenderer>();string rn="";if(ps!=null&&ps.Length>0)rn=ps[0].transform.root.name;Plugin.Logger.LogInfo("FieldPack figurine probe player="+player.GetType().Name+" root="+player.transform.root.name+" skinned="+(ps==null?0:ps.Length)+" mesh="+(pm==null?0:pm.Length)+" firstRoot="+rn);}catch(Exception e){Warn("Figurine probe",e);}}
 SyncChristmasMusic();
   TickFoodUpdates();
   try{TickAquariumFish();}catch(Exception e){Warn("Aquarium tick",e);}
 if(!Application.isFocused)return;
 bool nativeCursorNow=!open&&(Cursor.visible||Cursor.lockState!=CursorLockMode.Locked);
 bool nativeUiWasOpen=shop||nativeCursorWasFree||nativeCursorNow;
 nativeCursorWasFree=nativeCursorNow;
  if(s.heatingActive&&s.heating!=null){
  s.heatLeft-=Time.unscaledDeltaTime;
  if(s.heatLeft<=0){
   s.heatingActive=false;s.heatLeft=0;
   int result=Item.HeatResult(s.heating.id);
   if(result>0){s.heating.id=result;s.heating.rot=false;s.heating.x=s.heating.y=0;}
   if(home){Ding();Say("叮！加热完成 · "+Item.Names[s.heating.id]);}
   Save();
  }
  {float dt=Time.unscaledDeltaTime;bool hasPot=false;
   if(s.homeDrops!=null)foreach(var d in s.homeDrops)if(d.item!=null&&d.item.id==17){hasPot=true;if(d.item.moisture<0)d.item.moisture=100f;d.item.moisture=Math.Max(0f,d.item.moisture-dt/30f);}
   if(hasPot&&now>=nextMoistureSave){nextMoistureSave=now+30f;Save();}
  }
  if(s.hatWorn&&hatObj==null)ShowHat();else if(!s.hatWorn&&hatObj!=null)RemoveHat();
 }
 for(int i=1;i<256;i++){if(!bind&&i!=key&&i!=backpackKey&&i!=1&&i!=2&&i!=70&&i!=72&&i!=119&&i!=118)continue;bool d=GetAsyncKeyState(i)<0;press[i]=d&&!down[i];down[i]=d;}
 // A click that uses an item may close our panel on mouse-down. Keep every
 // native input getter suppressed through that press AND the following
 // release frame, otherwise the still-held click falls through to the game's
 // own bottom menu (for example "take off top") after Close().
 if(swallowNativeClick){if(down[1]||down[2])swallowNativeReleaseSeen=false;else if(swallowNativeReleaseSeen)swallowNativeClick=false;else swallowNativeReleaseSeen=true;}
 if(press[118]&&world.Any(g=>g.obj!=null&&g.item!=null&&g.item.id==30)){s.musicMuted=!s.musicMuted;Save();Say(s.musicMuted?"圣诞音乐已关闭（F7）":"圣诞音乐已开启（F7）");}
 object a=Read(act,"Instance");
 if(Yes(a,"IsActive")&&Yes(a,"IsBeingAttacked")){
 loss+=Time.deltaTime;if(loss>=15){loss-=15;if(rng.Next(5)!=0){
 var choices=new[]{s.pocket,s.hand,s.gear,s.Bag}.Where(g=>g!=null).SelectMany(g=>g.items.Select(i=>(g,i))).ToList();
 if(choices.Count>0){var p=choices[rng.Next(choices.Count)];p.g.items.Remove(p.i);Close();Save();Say("遗失了"+Item.Names[p.i.id]);}}}
 }else loss=0;
 if(bind){for(int i=8;i<256;i++)if(press[i]&&i!=70&&i!=72&&i!=119){key=i;Plugin.Toggle.Value=i;bind=false;break;}return;}
  if(storePage>0){
  if(press[1]&&HandleStoreClick())return;
  if(press[key]){storePage=0;SyncInputBlock();Open(null);return;}
  if(shop)return;
  storePage=0;SyncInputBlock();
  }
  if(shop&&!open&&press[1]){int tab=HitStoreTabs();if(tab>0){OpenStore(tab);return;}}
  if(!open&&!shop&&press[backpackKey])wornVisible=!wornVisible;
   if(press[key]){if(open){if(key==27)swallowEscUntil=now+.25f;Close();return;}if(nativeUiWasOpen)return;Open(null);return;}
 if(open){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
  if(press[1]||press[2]){swallowNativeClick=true;swallowNativeReleaseSeen=false;}
 if(search!=null){
  if(probing==null||!probing.hidden||!search.item.inside.items.Contains(probing)){
   probing=search.item.inside.items.Where(j=>j.hidden).OrderBy(j=>j.y).ThenBy(j=>j.x).FirstOrDefault();
   if(probing!=null){int qrank=Array.IndexOf(new[]{"白色","蓝色","紫色","金色","红色","彩色"},Item.Qualities[probing.id]);reveal=now+1f+Math.Max(0,qrank)*.25f;}
  }
  if(probing!=null&&now>=reveal){probing.hidden=false;probing.found=true;probing=null;}
 }
    if(aquariumMode){HandleAquarium();return;}Handle();return;}
  if(press[72]){selectedHand=!selectedHand;SyncInputBlock();}
  if(selectedHand&&s.hand.items.Count==0){selectedHand=false;SyncInputBlock();}
 if(selectedHand&&s.hand.items.Count>0){if(press[1])Use(s.hand,s.hand.items[0]);else if(press[2])Drop(s.hand,s.hand.items[0]);}
  V pos=player.transform.position;
 near=world.Where(g=>g.obj!=null&&!IsLegacyGhost(g.item)&&V.Distance(g.obj.transform.position,pos)<(g.item.id==7?1.55f:g.item.id==36?1.2f:2.2f)).OrderBy(g=>V.Distance(g.obj.transform.position,pos)).FirstOrDefault();
  try{float tankDx=aquariumRoot!=null?aquariumRoot.transform.position.x-pos.x:999f;float tankDz=aquariumRoot!=null?aquariumRoot.transform.position.z-pos.z:999f;float tankReach=Mathf.Sqrt(tankDx*tankDx+tankDz*tankDz);aquariumNear=home&&aquariumRoot!=null&&tankReach<FishAquariumReach&&(near==null||tankReach<V.Distance(near.obj.transform.position,pos));if(press[70]&&aquariumNear){OpenAquarium();return;}}catch(Exception e){aquariumNear=false;Warn("Aquarium proximity",e);}
  try{float panDx=panRoot!=null?panRoot.transform.position.x-pos.x:999f;float panDz=panRoot!=null?panRoot.transform.position.z-pos.z:999f;panNear=home&&panRoot!=null&&Mathf.Sqrt(panDx*panDx+panDz*panDz)<PanReach;if(press[70]&&panNear){OpenPan();return;}}catch(Exception e){panNear=false;Warn("Pan proximity",e);}
  if(press[70]&&near!=null){target=near;heldSince=now;}
  if(target!=null){
 if(target!=near){target=null;return;}
  var i=target.item;
   if(i.id==7){OpenCabinet();target=null;near=null;return;}
   if(i.id==36){OpenAppliances();target=null;near=null;return;}
  if(i.id==5||i.inside!=null&&down[70]&&now-heldSince>=.45f){Open(target);target=null;}
 else if(!down[70]){if(i.inside!=null&&s.Bag==null)s.gear.items.Add(i);else if(s.hand.items.Count==0)s.hand.items.Add(i);else if(!(s.Bag?.Pack(i)??false)&&!s.pocket.Pack(i)){Say("拿不下");target=null;return;}
  if(home)s.homeDrops.RemoveAll(d=>object.ReferenceEquals(d.item,i));U.Destroy(target.obj);world.Remove(target);near=target=null;Save();}
 }}
   void Ding(){
    try{
     if(dingClip==null){int rate=44100;int n=rate*3/4;var data=new float[n];for(int k=0;k<n;k++){float t=(float)k/rate;float env=(float)Math.Exp(-t*7.5)*(1f-(float)Math.Exp(-t*180));data[k]=env*(.62f*(float)Math.Sin(2*Math.PI*1320*t)+.25f*(float)Math.Sin(2*Math.PI*2640*t)+.09f*(float)Math.Sin(2*Math.PI*1980*t));}
      dingClip=AudioClip.Create("FieldPack_Microwave_Ding",n,1,rate,false);dingClip.SetData(data,0);}
     AudioSource.PlayClipAtPoint(dingClip,player.transform.position,.9f);
    }catch(Exception e){Warn("Microwave ding",e);Say("叮！");}
   }
   AudioClip dingClip;
   GameObject hatObj,xmasAudioRoot;AudioSource xmasSource;AudioClip xmasClip;float nextMoistureSave;bool loggedFigProbe;
   class FigPart{public Mesh mesh;public Material[] mats;public MaterialPropertyBlock block;public V pos;public Quaternion rot;public V scale;public bool baked;public string name;public string sourcePath;}
   class FigSnapshot{public List<FigPart> parts=new List<FigPart>();public V bmin,bmax;public float factor=.25f;public int version;}
   readonly Dictionary<string,FigSnapshot> figSnaps=new Dictionary<string,FigSnapshot>();GameObject figRoot;string figBuiltUid;int figBuiltVersion=-1,figNextVersion=1;float nextFigCleanup;bool figRestored;
   string EnsureUid(Item it){if(it==null)return null;if(string.IsNullOrEmpty(it.uid))it.uid=Guid.NewGuid().ToString("N");return it.uid;}
   FigSnapshot SnapOf(Item it){if(it==null||it.id!=99)return null;var uid=EnsureUid(it);return uid!=null&&figSnaps.TryGetValue(uid,out var sn)?sn:null;}
   string FigSourcePath(Transform t){string p=t.name;while(t!=null&&t.parent!=null){t=t.parent;p=t.name+"/"+p;}return p;}
   string FigFile(string uid)=>Plugin.Data+"/figurines/"+uid+".bin";
   void DestroyFigSnapshot(FigSnapshot sn){if(sn==null)return;foreach(var p in sn.parts)if(p.baked&&p.mesh!=null)U.Destroy(p.mesh);sn.parts.Clear();}
   void VisitFigGrid(Grid g,HashSet<string> alive){if(g==null)return;foreach(var it in g.items){if(it==null)continue;if(it.id==99)alive.Add(EnsureUid(it));VisitFigGrid(it.inside,alive);}}
   void CleanupFigurines(){try{var alive=new HashSet<string>();VisitFigGrid(s.pocket,alive);VisitFigGrid(s.hand,alive);VisitFigGrid(s.gear,alive);VisitFigGrid(s.fridge,alive);VisitFigGrid(s.displayUpper,alive);VisitFigGrid(s.displayLower,alive);if(s.heating!=null){if(s.heating.id==99)alive.Add(EnsureUid(s.heating));VisitFigGrid(s.heating.inside,alive);}if(s.homeDrops!=null)foreach(var d in s.homeDrops)if(d.item!=null){if(d.item.id==99)alive.Add(EnsureUid(d.item));VisitFigGrid(d.item.inside,alive);}foreach(var g in world)if(g.item!=null&&g.item.id==99)alive.Add(EnsureUid(g.item));List<string> dead=null;foreach(var uid in figSnaps.Keys)if(!alive.Contains(uid)){if(dead==null)dead=new List<string>();dead.Add(uid);}if(dead!=null)foreach(var uid in dead){DestroyFigSnapshot(figSnaps[uid]);figSnaps.Remove(uid);try{if(File.Exists(FigFile(uid)))File.Delete(FigFile(uid));}catch{}Plugin.Logger.LogInfo("FieldPack figurine snapshot released uid="+uid);}}catch(Exception e){Warn("Figurine cleanup",e);}}
   Mesh TrimShoesMesh(Mesh src){
    var vs=src.vertices;var ns=src.normals;var ts=src.tangents;var uv=src.uv;int nv=vs.Length;var va=new Vector3[nv];var na=new Vector3[ns.Length];var ta=new Vector4[ts.Length];var ua=new Vector2[uv.Length];for(int i=0;i<nv;i++)va[i]=vs[i];for(int i=0;i<ns.Length;i++)na[i]=ns[i];for(int i=0;i<ts.Length;i++)ta[i]=ts[i];for(int i=0;i<uv.Length;i++)ua[i]=uv[i];
    var m=new Mesh();if(nv>0)ArraySet(m,"vertices",va);if(na.Length>0)ArraySet(m,"normals",na);if(ta.Length>0)ArraySet(m,"tangents",ta);if(ua.Length>0)ArraySet(m,"uv",ua);int subs=src.subMeshCount;m.subMeshCount=subs;
    for(int sbi=0;sbi<subs;sbi++){var tr=src.GetTriangles(sbi);var keep=new List<int>();for(int i=0;i+2<tr.Length;i+=3){int a=tr[i],b=tr[i+1],c=tr[i+2];if(va[a].z<.25f&&va[b].z<.25f&&va[c].z<.25f){keep.Add(a);keep.Add(b);keep.Add(c);}}m.SetTriangles(keep.ToArray(),sbi);}
    m.RecalculateBounds();U.Destroy(src);return m;
   }
   void SaveFigSnapshot(string uid,FigSnapshot sn){
    Directory.CreateDirectory(Plugin.Data+"/figurines");using(var w=new BinaryWriter(File.Create(FigFile(uid)))){
     w.Write(20261226);w.Write(sn.parts.Count);w.Write(sn.bmin.x);w.Write(sn.bmin.y);w.Write(sn.bmin.z);w.Write(sn.bmax.x);w.Write(sn.bmax.y);w.Write(sn.bmax.z);w.Write(sn.factor);
     foreach(var p in sn.parts){
      w.Write(p.name??"");w.Write(p.sourcePath??"");foreach(var f in new[]{p.pos.x,p.pos.y,p.pos.z,p.rot.x,p.rot.y,p.rot.z,p.rot.w,p.scale.x,p.scale.y,p.scale.z})w.Write(f);
      var m=p.mesh;var vs=m.vertices;var ns=m.normals;var ts=m.tangents;var uvs=m.uv;int subs=m.subMeshCount;w.Write(vs.Length);w.Write(ns.Length);w.Write(ts.Length);w.Write(uvs.Length);w.Write(subs);
      for(int i=0;i<vs.Length;i++){var v=vs[i];w.Write(v.x);w.Write(v.y);w.Write(v.z);}for(int i=0;i<ns.Length;i++){var v=ns[i];w.Write(v.x);w.Write(v.y);w.Write(v.z);}for(int i=0;i<ts.Length;i++){var v=ts[i];w.Write(v.x);w.Write(v.y);w.Write(v.z);w.Write(v.w);}for(int i=0;i<uvs.Length;i++){var v=uvs[i];w.Write(v.x);w.Write(v.y);}for(int s=0;s<subs;s++){var tr=m.GetTriangles(s);w.Write(tr.Length);foreach(int t in tr)w.Write(t);}
     }
    }
   }
   Material[] ResolveFigMaterials(string sourcePath){
    try{foreach(var r in Resources.FindObjectsOfTypeAll<SkinnedMeshRenderer>())if(r!=null&&FigSourcePath(r.transform)==sourcePath)return r.sharedMaterials;}catch{}return null;
   }
   MaterialPropertyBlock ResolveFigBlock(string sourcePath){try{foreach(var r in Resources.FindObjectsOfTypeAll<SkinnedMeshRenderer>())if(r!=null&&FigSourcePath(r.transform)==sourcePath){var b=new MaterialPropertyBlock();r.GetPropertyBlock(b);return b;}}catch{}return null;}
   void DropFigMemory(){foreach(var sn in figSnaps.Values)DestroyFigSnapshot(sn);figSnaps.Clear();figRoot=null;figBuiltUid=null;figBuiltVersion=-1;figRestored=false;}
   void LoadAllFigSnapshots(){
    string dir=Plugin.Data+"/figurines";if(!Directory.Exists(dir))return;
    var wanted=new HashSet<string>();VisitFigGrid(s.pocket,wanted);VisitFigGrid(s.hand,wanted);VisitFigGrid(s.gear,wanted);VisitFigGrid(s.fridge,wanted);VisitFigGrid(s.displayUpper,wanted);VisitFigGrid(s.displayLower,wanted);if(s.heating!=null){if(s.heating.id==99)wanted.Add(EnsureUid(s.heating));VisitFigGrid(s.heating.inside,wanted);}if(s.homeDrops!=null)foreach(var d in s.homeDrops)if(d.item!=null){if(d.item.id==99)wanted.Add(EnsureUid(d.item));VisitFigGrid(d.item.inside,wanted);}
    foreach(string f in Directory.GetFiles(dir,"*.bin")){
     string uid=Path.GetFileNameWithoutExtension(f);if(!wanted.Contains(uid))continue;try{
      using(var r=new BinaryReader(File.OpenRead(f))){if(r.ReadInt32()!=20261226)continue;var sn=new FigSnapshot();int n=r.ReadInt32();sn.bmin=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());sn.bmax=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());sn.factor=r.ReadSingle();
       for(int pi=0;pi<n;pi++){
        string pname=r.ReadString(),sourcePath=r.ReadString();V pp=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());Quaternion pr=new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());V ps=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());int nv=r.ReadInt32(),nn=r.ReadInt32(),nt=r.ReadInt32(),nu=r.ReadInt32(),subs=r.ReadInt32();
        var vs=new Vector3[nv];var ns=new Vector3[nn];var ts=new Vector4[nt];var uv=new Vector2[nu];for(int i=0;i<nv;i++)vs[i]=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());for(int i=0;i<nn;i++)ns[i]=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());for(int i=0;i<nt;i++)ts[i]=new Vector4(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());for(int i=0;i<nu;i++)uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
        var trisBySub=new int[subs][];for(int sbi=0;sbi<subs;sbi++){int c=r.ReadInt32();var tr=new int[c];for(int i=0;i<c;i++)tr[i]=r.ReadInt32();if(pname=="Shoes"){var keep=new List<int>();for(int i=0;i+2<c;i+=3){int a=tr[i],b=tr[i+1],cc=tr[i+2];if(vs[a].z<.25f&&vs[b].z<.25f&&vs[cc].z<.25f){keep.Add(a);keep.Add(b);keep.Add(cc);}}tr=keep.ToArray();}trisBySub[sbi]=tr;}
        var srcMats=ResolveFigMaterials(sourcePath);var block=ResolveFigBlock(sourcePath);if(srcMats==null)continue;
        for(int sbi=0;sbi<subs;sbi++){
         var m=new Mesh();if(nv>0)ArraySet(m,"vertices",vs);if(nn>0)ArraySet(m,"normals",ns);if(nt>0)ArraySet(m,"tangents",ts);if(nu>0)ArraySet(m,"uv",uv);ArraySet(m,"triangles",trisBySub[sbi]);m.RecalculateBounds();
         sn.parts.Add(new FigPart{name=pname,sourcePath=sourcePath,pos=pp,rot=pr,scale=ps,mesh=m,baked=true,block=block,mats=new Material[]{srcMats[Math.Min(sbi,srcMats.Length-1)]}});
        }
       }
       if(sn.parts.Count>0){sn.version=figNextVersion++;figSnaps[uid]=sn;Plugin.Logger.LogInfo("FieldPack figurine restored uid="+uid.Substring(0,Math.Min(8,uid.Length))+" parts="+sn.parts.Count+" factor="+sn.factor.ToString("0.000"));}
      }
     }catch(Exception e){Plugin.Logger.LogWarning("FieldPack figurine restore failed "+Path.GetFileName(f)+" "+e.Message);}
    }
   }
   void CaptureFigurine(Item target){
    try{
     string uid=EnsureUid(target);if(uid==null)return;var snap=new FigSnapshot();var all=new List<Renderer>();var skinnedAll=Resources.FindObjectsOfTypeAll<SkinnedMeshRenderer>();if(skinnedAll!=null)all.AddRange(skinnedAll);int count=0;V bmin=new V(999,999,999),bmax=new V(-999,-999,-999);Quaternion invRot=Quaternion.Inverse(player.transform.rotation);V invScale=player.transform.lossyScale;var dbg=new System.Text.StringBuilder();
     foreach(var r in all){
      if(r==null||!r.enabled||!r.gameObject.activeInHierarchy)continue;
      bool wornHere=V.Distance(r.transform.position,player.transform.position)<.5f;
      if(!wornHere&&hatObj!=null&&r.transform.IsChildOf(hatObj.transform))wornHere=true;
      if(!wornHere)continue;
      if(held!=null&&r.transform.IsChildOf(held.transform))continue;
      if(!(r is SkinnedMeshRenderer smr))continue;
      Mesh mesh=new Mesh();try{smr.BakeMesh(mesh,false);}catch{try{smr.BakeMesh(mesh);}catch{U.Destroy(mesh);continue;}}if(r.name=="Shoes")mesh=TrimShoesMesh(mesh);var srcMats=smr.sharedMaterials;
      if(mesh==null||mesh.vertexCount==0){U.Destroy(mesh);continue;}
      dbg.Append(r.name).Append(':').Append(mesh.vertexCount).Append(';');
      MaterialPropertyBlock block=null;try{block=new MaterialPropertyBlock();r.GetPropertyBlock(block);}catch{}
      var part=new FigPart{name=r.name,sourcePath=FigSourcePath(r.transform),mesh=mesh,mats=srcMats,block=block,baked=true,pos=player.transform.InverseTransformPoint(r.transform.position),rot=invRot*r.transform.rotation};V sc=r.transform.lossyScale;part.scale=new V(sc.x/(invScale.x==0?1:invScale.x),sc.y/(invScale.y==0?1:invScale.y),sc.z/(invScale.z==0?1:invScale.z));snap.parts.Add(part);count++;
      var bb=r.bounds;for(int c=0;c<8;c++){var q=player.transform.InverseTransformPoint(new V((c&1)==0?bb.min.x:bb.max.x,(c&2)==0?bb.min.y:bb.max.y,(c&4)==0?bb.min.z:bb.max.z));bmin=new V(Math.Min(bmin.x,q.x),Math.Min(bmin.y,q.y),Math.Min(bmin.z,q.z));bmax=new V(Math.Max(bmax.x,q.x),Math.Max(bmax.y,q.y),Math.Max(bmax.z,q.z));}
     }
     if(count==0){foreach(var p in snap.parts)if(p.baked)U.Destroy(p.mesh);Plugin.Logger.LogWarning("FieldPack figurine capture found no visible character renderers");return;}
     snap.bmin=bmin;snap.bmax=bmax;float hgt=Math.Max(.2f,bmax.y-bmin.y);snap.factor=.42f/hgt;snap.version=figNextVersion++;
     if(figSnaps.TryGetValue(uid,out var old))DestroyFigSnapshot(old);figSnaps[uid]=snap;try{SaveFigSnapshot(uid,snap);}catch(Exception e){Warn("Figurine save",e);}displaySig="";
     Plugin.Logger.LogInfo("FieldPack figurine captured uid="+uid.Substring(0,8)+" parts="+count+" height="+hgt.ToString("0.00")+" scale="+snap.factor.ToString("0.000")+" total="+figSnaps.Count+" list="+dbg);
    }catch(Exception e){Warn("Figurine capture",e);}
   }
   GameObject CreateFigurineRoot(GameObject parent,FigSnapshot snap){
    if(snap==null||snap.parts.Count==0)return null;var root=new GameObject("FieldPack_FigurineSnapshot");root.transform.SetParent(parent.transform,false);
    float f=snap.factor;float cx=(snap.bmin.x+snap.bmax.x)*.5f,cz=(snap.bmin.z+snap.bmax.z)*.5f;root.transform.localPosition=new V(-cx*f,.079f-snap.bmin.y*f,-cz*f);root.transform.localRotation=Quaternion.identity;root.transform.localScale=V.one;
    foreach(var p in snap.parts){var go=new GameObject("part");go.transform.SetParent(root.transform,false);V extra=V.zero;if(p.name!=null&&p.name.StartsWith("H14"))extra.y=.025f;else if(p.name=="ribon")extra.y=-.075f;go.transform.localPosition=p.pos*f+extra;go.transform.localRotation=p.rot;go.transform.localScale=p.scale*f;Add<MeshFilter>(go).sharedMesh=p.mesh;var mr=Add<MeshRenderer>(go);mr.sharedMaterials=p.mats;if(p.block!=null)try{mr.SetPropertyBlock(p.block);}catch{}}
    return root;
   }
   void BuildFigurine(GameObject parent,FigSnapshot snap,string uid){
    if(figRoot!=null)U.Destroy(figRoot);
    figRoot=CreateFigurineRoot(parent,snap);figBuiltUid=uid;figBuiltVersion=snap.version;Plugin.Logger.LogInfo("FieldPack figurine displayed uid="+uid.Substring(0,8)+" parts="+snap.parts.Count+" total="+figSnaps.Count);
   }
   // id36 is the live kitchen anchor while in world; it is only invalid when
   // found inside saved inventory/state.  Scene ghosts are the old id9 marker.
   bool IsLegacyGhost(Item it)=>it!=null&&it.id==9&&!it.found;
   bool PurgeLegacyGhosts(){
    bool removed=false;
    foreach(var g in new[]{s.pocket,s.hand,s.gear,s.fridge,s.displayUpper,s.displayLower}){
     if(g==null)continue;
     int n=g.items.RemoveAll(it=>it==null||it.id==36||(it.id==9&&!it.found));
     if(n>0)removed=true;foreach(var it in g.items)if(PurgeGrid(it.inside))removed=true;
    }
    if(s.homeDrops!=null){int n=s.homeDrops.RemoveAll(d=>d.item==null||d.item.id==36||(d.item.id==9&&!d.item.found));if(n>0)removed=true;}
    if(s.heating!=null&&(s.heating.id==36||(s.heating.id==9&&!s.heating.found))){s.heating=null;s.heatingActive=false;s.heatLeft=0;removed=true;}
    return removed;
   }
   bool PurgeGrid(Grid g){if(g==null)return false;int n=g.items.RemoveAll(it=>it==null||it.id==36||(it.id==9&&!it.found));bool any=n>0;foreach(var it in g.items)if(PurgeGrid(it.inside))any=true;return any;}
   void ShowHat(){try{if(hatObj!=null)return;hatObj=Model(31);hatObj.transform.SetParent(head,false);hatObj.transform.localPosition=new V(0f,.145f,.01f);hatObj.transform.localRotation=Quaternion.Euler(-6f,180f,0f);hatObj.transform.localScale=new V(.62f,.62f,.62f);}catch(Exception e){Warn("Christmas hat",e);}}
   void RemoveHat(){if(hatObj!=null)U.Destroy(hatObj);hatObj=null;}
   AudioClip BuildCheerfulChristmasSong(int rate){
    int[] melody={64,64,64,64,64,64,64,67,60,62,64,65,65,65,65,65,64,64,64,64,64,62,62,64,62,67,65,65,65,65,65,64,64,64,64,64,62,62,64,62,67};
    double[] md={.25,.25,.5,.25,.25,.5,.25,.25,.25,.25,.75,.25,.25,.5,.25,.25,.5,.25,.25,.25,.25,.25,.25,.5,.25,.25,.25,.25,.5,.25,.25,.5,.25,.25,.25,.25,.25,.25,.5,.25,.55};
    double beat=.34;double totalBeats=md.Sum()/.25;int total=(int)(rate*(totalBeats*beat+.18));float[] buf=new float[total];
    double Hz(int m)=>440.0*Math.Pow(2,(m-69)/12.0);
    // Bright glockenspiel melody, with a quiet octave sparkle on each attack.
    double pos=.04;for(int i=0;i<melody.Length;i++){double secs=md[i]/.25*beat;for(int oct=0;oct<2;oct++){float f=(float)Hz(melody[i]+oct*12);double ring=(oct==0?secs*2.4:secs*1.15);int st=(int)(pos*rate),n=Math.Min((int)(ring*rate),total-st);float gain=oct==0?.43f:.10f;for(int k=0;k<n;k++){double t=k/(double)rate;double env=Math.Min(1,t*260)*Math.Exp(-t*(oct==0?3.8:7.5));double w=Math.Sin(2*Math.PI*f*t)+.36*Math.Sin(4*Math.PI*f*t)+.15*Math.Sin(6*Math.PI*f*t)+.06*Math.Sin(8*Math.PI*f*t);buf[st+k]+=(float)(gain*env*w*(1+.028*Math.Sin(2*Math.PI*5.9*t)));}}pos+=secs;}
    // Oom-pah: walking bass on every beat, warm major chord stabs on 2 and 4.
    int[] prog={0,0,0,0,1,0,2,0,0,0,0,1,2};int[] roots={48,41,43};
    for(int bi=0;bi<(int)Math.Ceiling(totalBeats);bi++){
     int root=roots[prog[Math.Min(12,bi/4)]];
     double st=pos*0+bi*beat;float bf=(float)Hz(bi%2==0?root:root+7);int n=Math.Min((int)(beat*.92*rate),total-(int)(st*rate));
     for(int k=0;k<n;k++){double t=k/(double)rate;double env=Math.Min(1,t*140)*Math.Exp(-t*5.2);double w=Math.Sin(2*Math.PI*bf*t)+.26*Math.Sin(4*Math.PI*bf*t)+.07*Math.Sin(6*Math.PI*bf*t);buf[(int)(st*rate)+k]+=(float)(.17*env*w);}
     if(bi%2==1){int[] chord={root+12,root+16,root+19};foreach(int cn in chord){float f=(float)Hz(cn);for(int k=0;k<n;k++){double t=k/(double)rate;double env=Math.Min(1,t*180)*Math.Exp(-t*6.5);buf[(int)(st*rate)+k]+=(float)(.060*env*(Math.Sin(2*Math.PI*f*t)+.24*Math.Sin(4*Math.PI*f*t)));}}}
    }
    // Sparkling sleigh bells on eighth notes.
    uint seed=20261225u;int ticks=(int)(totalBeats*2);for(int tk=0;tk<ticks;tk++){int st=(int)(tk*beat*.5*rate);int n=Math.Min((int)(.085*rate),total-st);double phase=0;for(int k=0;k<n;k++){seed^=seed<<13;seed^=seed>>17;seed^=seed<<5;double noise=(seed&65535)/32767.5-1.0;double t=k/(double)rate;double env=Math.Exp(-t*52)*(tk%2==0?1.0:.68);buf[st+k]+=(float)(.070*env*noise*(.60+.40*Math.Sin(2*Math.PI*6100*t+phase)));}}
    float peak=0;for(int k=0;k<total;k++)peak=Math.Max(peak,Math.Abs(buf[k]));if(peak>.88f)for(int k=0;k<total;k++)buf[k]*=.88f/peak;
    var clip=AudioClip.Create("FieldPack_Happy_Instrumental_Bells",total,1,rate,false);clip.SetData(buf,0);return clip;
   }
   void SyncChristmasMusic(){
    try{
     var tree=world.FirstOrDefault(g=>g.obj!=null&&g.item!=null&&g.item.id==30);
     float dist=tree==null?9999f:V.Distance(player.transform.position,tree.obj.transform.position);
     bool carriedTree=selectedHand&&s.hand.items.Any(it=>it!=null&&it.id==30);bool want=!s.musicMuted&&(carriedTree||(tree!=null&&dist<=12f));
     if(!want){if(xmasSource!=null&&xmasSource.isPlaying)xmasSource.Stop();return;}
     if(xmasAudioRoot==null){
      xmasAudioRoot=new GameObject("FieldPack_ChristmasAudio");xmasSource=Add<AudioSource>(xmasAudioRoot);
      xmasClip=BuildCheerfulChristmasSong(44100);
      xmasSource.clip=xmasClip;xmasSource.loop=true;xmasSource.playOnAwake=false;xmasSource.volume=.85f;xmasSource.spatialBlend=carriedTree?0f:1f;xmasSource.rolloffMode=AudioRolloffMode.Linear;xmasSource.minDistance=2f;xmasSource.maxDistance=12f;
     }
     xmasSource.transform.position=carriedTree?player.transform.position+player.transform.forward*.5f:tree.obj.transform.position;
     if(!xmasSource.isPlaying){xmasSource.Play();Plugin.Logger.LogInfo("FieldPack Christmas music UnityAudio PLAY requested length="+xmasClip.length.ToString("0.00")+" carried="+carriedTree+" dist="+dist.ToString("0.0"));}
    }catch(Exception e){Warn("Christmas music",e);}
   }
    void Use(Grid g,Item i){
     if(UseNewFood(g,i))return;
    if(i.id==1){
     g.items.Remove(i);Close();Save();bool cleaned=false;
     try{RosyutsuH.PlayerBodySemen.Ensure(player.gameObject).Clear();cleaned=true;}catch(Exception e){Warn("Toilet paper semen",e);}
     try{RosyutsuH.ClothingUrineStain.Clear();cleaned=true;}catch(Exception e){Warn("Toilet paper urine",e);}
     try{foreach(var ov in Resources.FindObjectsOfTypeAll<RosyutsuH.ClothingStainOverlay>())if(ov!=null)ov.Clear();cleaned=true;}catch(Exception e){Warn("Toilet paper overlays",e);}
     Say(cleaned?"用卫生纸擦干净了身上的尿液和精液痕迹。":Item.UseTexts[i.id]);return;
    }
    if(i.id==8){Close();Say(Item.UseTexts[i.id]);return;}
    if(i.id==16){
     Close();
     if(home){Say("坏了");return;}
     try{var gc=Read(Game("GameClock"),"Instance");if(gc!=null){float hour=Convert.ToSingle(Read(gc,"ClockHour24"));int mins=((int)Math.Floor(hour*60f+.01f))%1440;if(mins<0)mins+=1440;Say(string.Format("现在是 {0:00}:{1:00}",mins/60,mins%60));return;}}catch(Exception e){Warn("Watch clock",e);}
     Say("现在是 "+DateTime.Now.ToString("HH:mm"));return;
    }
    if(i.id==32){
     g.items.Remove(i);Close();Save();bool brickApplied=false;
     try{var inv=Read(Game("PlayerInventory"),"Current");var m=inv?.GetType().GetMethod("ConsumeEffect",flags);var eff=Enum.ToObject(Game("ItemEffect"),10);if(m!=null){var rr=m.Invoke(inv,new object[]{eff});brickApplied=rr is true;}}catch(Exception e){Warn("Christmas star brick",e);}
     bool protectedNow=false;
     try{var toys=Read(Game("PlayerToys"),"Instance");var exp=toys?.GetType().GetField("_exposure",flags)?.GetValue(toys);if(exp!=null){foreach(var f in exp.GetType().GetFields(flags)){if(f.Name.ToLowerInvariant().Contains("invincible")&&f.FieldType==typeof(float)){f.SetValue(exp,Time.time+10f);protectedNow=true;}}}if(!protectedNow&&player!=null){foreach(var f in player.GetType().GetFields(flags)){if(f.Name.ToLowerInvariant().Contains("invincible")&&f.FieldType==typeof(float)){f.SetValue(player,Time.time+10f);protectedNow=true;}}}}catch(Exception e){Warn("Christmas star protection",e);}
     Say("完全胜利！"+(protectedNow?" · 10秒无敌":""));Plugin.Logger.LogInfo("FieldPack Christmas star used brick="+brickApplied+" invincible10="+protectedNow);return;
    }
    if(i.id==17){Drop(g,i);Close();Say("花盆已放在地上，靠近按 F 可以回收");return;}
    if(i.id==18){
     Item pot=null;float best=2.8f;
     if(home&&s.homeDrops!=null)foreach(var d in s.homeDrops){if(d.item==null||d.item.id!=17)continue;float dist=V.Distance(new V(d.x,d.y,d.z),player.transform.position);if(dist<best){best=dist;pot=d.item;}}
     if(pot==null){Say("附近没有可以浇水的花盆");return;}
     if(pot.moisture<0)pot.moisture=0;pot.moisture=Math.Min(100f,pot.moisture+25f);Close();Save();Say("浇水成功 · 湿润度 "+Math.Round(pot.moisture).ToString("0")+" / 100");return;
    }
    if(i.id==22){string[] fortune={"早上起来，射到脸上的不一定是阳光","别以为这样你就赢了..","小心背后通过来的！","美丽！库里希马斯！","qipipi，qiapaqiapa","塞建国是谁啊~","42","这下惨了","系统与宿主绑定中，绑定失败","双膝跪地，不一定是为了祭拜"};g.items.Remove(i);Close();Save();Say(fortune[rng.Next(fortune.Length)]);return;}
    if(i.id==29){try{Call(profile,"AddTotalPoints",50);}catch(Exception e){Warn("Burger points",e);}g.items.Remove(i);Close();Save();Say("vivo！获得了 50 Pt。");return;}
    if(i.id==30){Drop(g,i);Close();Say("圣诞树已放置，周围响起了圣诞音乐。");return;}
     if(i.id==31){Close();if(s.hatWorn){RemoveHat();s.hatWorn=false;Say("摘下了圣诞帽");}else{if(s.butterHatWorn){RemoveButterHat();s.butterHatWorn=false;}s.hatWorn=true;ShowHat();Say("戴上了圣诞帽");}Save();return;}
    if(i.id==99){Close();CaptureFigurine(i);if(SnapOf(i)!=null){Save();Say("手办已记录当前的角色与装扮。");}else Say("没有捕捉到角色外观。");return;}
    string text=Item.UseTexts[i.id];if(text==null){Say("暂无使用方式");return;}
    if(Item.UseKept[i.id]){Close();Say(text);return;}
    g.items.Remove(i);Close();Save();Say(text);}
   void Drop(Grid g,Item i){
   Place(i,player.transform.position+player.transform.forward*1.1f);
   if(home&&world.Count>0){
    var added=world[world.Count-1];var p=added.obj.transform.position;
    s.homeDrops.Add(new HomeDrop{item=i,x=p.x,y=p.y,z=p.z});
    while(s.homeDrops.Count>20){
     var oldest=s.homeDrops[0];s.homeDrops.RemoveAt(0);
     var oldGround=world.FirstOrDefault(w=>object.ReferenceEquals(w.item,oldest.item));
     if(oldGround!=null){U.Destroy(oldGround.obj);world.Remove(oldGround);}
    }
   }
   g.items.Remove(i);Forget();Save();}
  void BuyBag(int id){
  if(id<2||id>4)return;
  if(s.Bag!=null&&s.hand.items.Count!=0){Say("请先腾出手持栏");return;}
  if(Call(profile,"TrySpendPoints",Item.Buy[id]) is true){(s.Bag==null?s.gear:s.hand).items.Add(new Item(id));Save();Say("购买成功 · "+Item.Names[id]);}else Say("Pt 不足");Plugin.Logger.LogInfo("FieldPack buy bag "+id+" -> "+Item.Names[id]);}
  bool FoodUnlocked(int id)=>id>=0&&id<Item.Names.Length&&Item.Buy[id]>0&&Item.IsShopFoodId(id)&&unlockedFood.Contains(id);
  void BuyFood(int id){
  if(id<0||id>=Item.Names.Length||Item.Buy[id]<=0||!Item.IsShopFoodId(id))return;
  if(!FoodUnlocked(id)){Say(Item.Names[id]+"尚未解锁：搜索/取得并在家出售一次后开放购买");return;}
  var food=new Item(id);
  if(s.pocket.Pack(food)||(s.Bag?.Pack(food)??false)){if(Call(profile,"TrySpendPoints",Item.Buy[id]) is true){Save();Say("购买成功 · "+Item.Names[id]);}else{s.pocket.items.Remove(food);if(s.Bag!=null)s.Bag.items.Remove(food);Say("Pt 不足");}return;}
  if(s.hand.items.Count==0){if(Call(profile,"TrySpendPoints",Item.Buy[id]) is true){s.hand.items.Add(food);Save();Say("购买成功 · "+Item.Names[id]);}else Say("Pt 不足");return;}
  Say("背包或手持栏已满");}
   void Sell(){if(!shop||pick==null)return;if(src!=s.pocket&&src!=s.Bag&&src!=s.hand)return;if(pick.inside?.items.Count>0){Say("请先清空背包");return;}int price=pick.Price,id=pick.id;bool unlock=home&&pick.found&&Item.IsShopFoodId(id)&&Item.Buy[id]>0;bool newly=false;Call(profile,"AddTotalPoints",price);src.items.Remove(pick);Forget();if(unlock&&unlockedFood.Add(id)){Plugin.FoodUnlockedIds.Value=string.Join(",",unlockedFood.OrderBy(x=>x));newly=true;}Save();if(newly)Say("出售获得 "+price+" Pt · "+Item.Names[id]+"已解锁购买权限！");else Say("出售获得 "+price+" Pt");}
}}
