using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using R=UnityEngine.Rect;
using C=UnityEngine.Color;
namespace FieldPack {
public partial class Inventory {
 CursorLockMode oldLock;bool oldVisible;
 Item pick,last,probing;Grid src;bool drag,orig,pressed;float since,lastTime,mx,my,scale=1,ox,oy;
 const int cell=56;
 // 0 = normal native shop, 1 = our native-styled Backpacks tab, 2 = Food tab.
 int storePage,foodPage;bool sellMode,cabinetMode,applianceMode,quickSell,panMode;readonly List<Item> quickPicks=new List<Item>();
 void Open(Ground g){if(g!=null&&g.item!=null&&g.item.id==5)ApplyBlessingOnOpen(g);search=g;open=true;probing=null;sellMode=false;cabinetMode=false;applianceMode=false;aquariumMode=false;panMode=false;quickSell=false;quickPicks.Clear();storePage=0;selectedHand=false;reveal=now;oldLock=Cursor.lockState;oldVisible=Cursor.visible;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;Forget();SyncInputBlock();}
 void OpenCabinet(){Open(null);cabinetMode=true;}
 void OpenAppliances(){Open(null);applianceMode=true;}
 void Close(){if(open){Cursor.lockState=oldLock;Cursor.visible=oldVisible;}open=bind=false;search=null;probing=null;sellMode=false;cabinetMode=false;applianceMode=false;aquariumMode=false;panMode=false;quickSell=false;quickPicks.Clear();storePage=0;Forget();SyncInputBlock();}
 // Native uGUI is paused safely by the EventSystem.Update Harmony prefix
 // (BlockVoid), not by disabling the EventSystem object itself.  This method
 // is kept as a harmless notification hook so the UI state changes stay clear.
 void SyncInputBlock(){}
 void Forget(){if(drag&&pick!=null)pick.rot=orig;drag=pressed=false;pick=null;src=null;}
 bool At(float x,float y,float w,float h)=>mx>=x&&my>=y&&mx<x+w&&my<y+h;
 IEnumerable<(Grid g,int x,int y)> Panels(){
 yield return(s.hand,48,154);yield return(s.gear,48,308);yield return(s.pocket,282,154);
 if(s.Bag!=null)yield return(s.Bag,382,154);
 if(search!=null)yield return(search.item.inside,682,154);
 if(cabinetMode){yield return(s.displayUpper,682,154);yield return(s.displayLower,682,356);}
 if(applianceMode)yield return(s.fridge,650,276);}
 bool Slot(Grid g)=>g==s.hand||g==s.gear;
 int Width(Grid g)=>Slot(g)?154:g.w*cell;
 int Height(Grid g)=>Slot(g)?106:g.h*cell;
 int right=>search!=null||shop||cabinetMode||applianceMode||aquariumMode||panMode?996:648;
 void Handle(){
  if(panMode){HandlePan();return;}
  if(aquariumMode){HandleAquarium();return;}
 if(press[1]){
   if(applianceMode&&At(806,104,144,124)){TryHeat();return;}
   if(applianceMode&&At(650,104,126,126)){
    if(s.heating==null)return;
    if(s.heatingActive){Say("正在加热，请稍候");return;}
    var done=s.heating;if(s.fridge.Pack(done)||s.Bag!=null&&s.Bag.Pack(done)||s.pocket.Pack(done)){s.heating=null;Save();Say("已取出 · "+Item.Names[done.id]);}else Say("没有空间取回，请先清空冰箱或背包");
    return;}
  if(At(right-66,35,45,40)){Close();return;}
  if(At(right-250,35,176,38)){wornVisible=!wornVisible;return;}
   if(At(46,540,156,38)){Array.Clear(press,0,press.Length);bind=true;return;}
   if(sellMode&&At(46,492,156,38)){quickSell=!quickSell;quickPicks.Clear();pick=null;return;}
   if(sellMode&&quickSell&&At(218,548,190,38)){QuickSellAll();return;}
  if(pick!=null){
   if(sellMode){if(At(278,554,122,38)){Sell();return;}}
   else{
    if(At(278,554,94,38)){Use(src,pick);return;}
    if(At(382,554,94,38)){Drop(src,pick);return;}}
  }
   Forget();
   if(sellMode&&quickSell){
    foreach(var p in Panels()){
     if(p.g==s.hand||p.g==s.gear)continue;
     if(!At(p.x,p.y,Width(p.g),Height(p.g)))continue;
     var qi=p.g.items.FirstOrDefault(j=>!j.hidden&&At(p.x+j.x*cell,p.y+j.y*cell,j.W*cell,j.H*cell));
     if(qi!=null){if(quickPicks.Contains(qi))quickPicks.Remove(qi);else quickPicks.Add(qi);}
     return;
    }
    return;
   }
   foreach(var p in Panels()){
  if(!At(p.x,p.y,Width(p.g),Height(p.g)))continue;
  var i=p.g.items.FirstOrDefault(j=>!j.hidden&&(Slot(p.g)||At(p.x+j.x*cell,p.y+j.y*cell,j.W*cell,j.H*cell)));
  if(i==null)return;
  if(!sellMode&&i==last&&now-lastTime<.32f){
   last=null;
   // Double-click: prefer the equipped backpack, but if it is unavailable or
   // full, a pocket that can fit the item is a valid quick-store destination.
   bool moved=false;
    if(applianceMode&&p.g!=s.fridge&&i.IsFridgeFood&&s.fridge.Pack(i))moved=true;
    else if(s.Bag!=null&&p.g!=s.Bag&&s.Bag.Pack(i))moved=true;
    else if(p.g!=s.pocket&&s.pocket.Pack(i))moved=true;
   if(!moved){Say("放不下");return;}
   p.g.items.Remove(i);Save();return;
  }
  last=pick=i;lastTime=since=now;src=p.g;orig=i.rot;pressed=true;return;}}
 if(!pressed||pick==null)return;
 if(down[1]&&now-since>.14f)drag=true;
 if(drag&&press[2])pick.rot=!pick.rot;
 if(down[1])return;pressed=false;if(!drag)return;
 if(applianceMode&&At(650,104,126,126)){
   if(s.heating!=null){Say("微波炉里已经有东西了");Forget();return;}
   if(Item.HeatSeconds(pick.id)<=0){Say("这个食物不能用微波炉加热");Forget();return;}
  src.items.Remove(pick);pick.x=pick.y=0;pick.rot=false;pick.hidden=false;s.heating=pick;drag=false;Forget();Save();Say("已放入微波炉");return;}
 if(!At(20,20,right-20,600)){pick.rot=orig;Drop(src,pick);return;}
 foreach(var p in Panels()){
  var g=p.g;if(!At(p.x-6,p.y-6,Width(g)+12,Height(g)+12)||pick.Contains(g))continue;
  if(Slot(g)){
   if(g==src||g==s.gear&&pick.inside==null)break;
    if(g==s.hand&&g.items.Count>0){
     // Swap a pocket/bag item into an occupied hand slot only if the source
     // grid has room for the previously held item.
     var oldHand=g.items[0];
     if(src==s.gear&&pick.IsBackpack&&oldHand.IsBackpack){
      // Quick bag-to-hand swap while both slots hold backpacks.
      g.items.Clear();src.items.Clear();g.Put(pick,0,0);src.Put(oldHand,0,0);
     }else{
      if((src!=s.pocket&&src!=s.Bag)||oldHand.Contains(src))break;
      int ox0=pick.x,oy0=pick.y;bool or0=pick.rot;
      src.items.Remove(pick);
      if(!src.Pack(oldHand)){pick.x=ox0;pick.y=oy0;pick.rot=or0;src.Put(pick,ox0,oy0);break;}
      g.items.Clear();g.Put(pick,0,0);
     }
    }else{
     if(g==s.gear&&s.Bag!=null){
      var old=g.items[0];
      if(src==s.hand&&pick.IsBackpack&&old.IsBackpack){
       // Quick bag-to-hand swap in the other drag direction.
       g.items.Clear();src.items.Clear();g.Put(pick,0,0);src.Put(old,0,0);
      }else{
       Place(old,player.transform.position+player.transform.forward);g.items.Clear();src.items.Remove(pick);g.Put(pick,0,0);
      }
     }else{src.items.Remove(pick);g.Put(pick,0,0);}
    }
  }else{
   int x=(int)Math.Round((mx-p.x)/cell-pick.W*.5),y=(int)Math.Round((my-p.y)/cell-pick.H*.5);
   x=Math.Max(0,Math.Min(g.w-pick.W,x));y=Math.Max(0,Math.Min(g.h-pick.H,y));
    if(g==s.fridge&&!pick.IsFridgeFood){Say("冰箱只能存放食物或料理");break;}
   if(!g.Fits(pick,x,y))break;src.items.Remove(pick);g.Put(pick,x,y);}
  drag=false;Forget();Save();return;}
 Forget();Say("放不下");}
 R Rect(float x,float y,float w,float h)=>new R(ox+x*scale,oy+y*scale,w*scale,h*scale);

 GUIStyle boxStyle,iconStyle,style,gridStyle,storeIconStyle;
 bool simpleBoxes,noIcons,failedUI,noRotation;
 public void Paint(){
 if(!ready||failedUI)return;
 try{DrawInventory();}
 catch(Exception e){Warn("UI repaint",e);failedUI=true;Close();}
 }
 void Box(float x,float y,float w,float h,C color){
 var rect=Rect(x,y,w,h);
 if(!simpleBoxes)try{
 if(boxStyle==null){boxStyle=new GUIStyle();boxStyle.normal.background=Texture2D.whiteTexture;}
 var old=GUI.backgroundColor;
 try{GUI.backgroundColor=color;GUI.Box(rect,GUIContent.none,boxStyle);}finally{GUI.backgroundColor=old;}
 return;
 }catch(Exception e){simpleBoxes=true;Warn("Box fallback",e);}
 if(boxStyle!=null)try{var saved=GUI.backgroundColor;try{GUI.backgroundColor=color;GUI.Label(rect,"",boxStyle);}finally{GUI.backgroundColor=saved;}return;}catch(Exception e){Warn("Label background",e);boxStyle=null;} GUI.Label(rect,"[     ]",GUI.skin.label);
 }
 // Every pocket / backpack / container cell uses the user-supplied grid texture.
 void Tile(float x,float y,float w,float h){
 if(!noIcons&&w>0&&h>0){
  try{if(gridStyle==null)gridStyle=new GUIStyle();gridStyle.normal.background=Picture("grid");
   var old=GUI.backgroundColor;try{GUI.backgroundColor=C.white;GUI.Box(Rect(x,y,w,h),GUIContent.none,gridStyle);}finally{GUI.backgroundColor=old;}
   return;
  }catch(Exception e){Warn("Grid texture",e);}
 }
 Box(x,y,w,h,tile);
 }
 void Text(float x,float y,string t,int size=16,float w=310){style.fontSize=Math.Max(10,(int)(size*scale));GUI.Label(Rect(x,y,w,size+16),t,style);}
 // A toast can contain a full item effect sentence. Estimate its width in UI
 // units and grow (then wrap) instead of clipping a long Chinese message at
 // the old fixed 332px box. This is plain IMGUI and allocates nothing per frame.
 void DrawToast(){
  if(now>=msgEnd||string.IsNullOrEmpty(msg))return;
  float units=0f;foreach(char c in msg)units+=c>=0x2E80?1f:.56f;
  float maxW=Math.Max(300f,right-40f);float need=units*16f+30f;float w=Math.Min(maxW,Math.Max(332f,need));float inner=w-28f;int lines=Math.Max(1,(int)Math.Ceiling(units*16f/Math.Max(1f,inner)));float h=lines<=1?38f:28f+lines*22f;
  float x=right*.5f-w*.5f;Box(x,70,w,h,accent);
  bool oldWrap=style.wordWrap;TextAnchor oldAlign=style.alignment;C oldCol=style.normal.textColor;int oldSize=style.fontSize;
  try{style.wordWrap=true;style.alignment=TextAnchor.UpperLeft;style.normal.textColor=C.white;style.fontSize=Math.Max(10,(int)(16*scale));GUI.Label(Rect(x+14,76,w-28,h-8),msg,style);}
  finally{style.wordWrap=oldWrap;style.alignment=oldAlign;style.normal.textColor=oldCol;style.fontSize=oldSize;}
 }
 string KeyName(int k){return k==27?"Esc":k==32?"Space":k>=65&&k<=90?((char)k).ToString():k==13?"Enter":"VK "+k;}
 void TextColor(float x,float y,string t,int size,float w,C color){var old=style.normal.textColor;try{style.normal.textColor=color;Text(x,y,t,size,w);}finally{style.normal.textColor=old;}}
 void Centered(float x,float y,float w,string t,int size,C color){var old=style.normal.textColor;var oldAlign=style.alignment;try{style.normal.textColor=color;style.alignment=TextAnchor.MiddleCenter;style.fontSize=Math.Max(10,(int)(size*scale));GUI.Label(Rect(x,y,w,size+16),t,style);}finally{style.normal.textColor=old;style.alignment=oldAlign;}}
 C bg=new C(.045f,.074f,.096f,.97f),tile=new C(.18f,.25f,.29f,.74f),accent=new C(.08f,.44f,.42f,.94f);
 C nativeBg=new C(.035f,.048f,.075f,.985f),nativeCard=new C(.080f,.105f,.145f,.96f),gold=new C(.95f,.68f,.22f,1f),muted=new C(.70f,.74f,.80f,1f),rose=new C(1f,.36f,.32f,1f);
 void Button(int x,int y,int w,string t,int h=38){Box(x,y,w,h,At(x,y,w,h)?accent:tile);Text(x+10,y+(h-26)/2,t,15,w-12);}
 void Icon(Item i,float x,float y,float w,float h){
 if(!i.hidden&&Item.Qualities[i.id]=="彩色")RainbowFrame(x+1,y+1,w-2,h-2);
 else Box(x+1,y+1,w-2,h-2,(i==pick||(quickSell&&quickPicks.Contains(i)))?accent:!i.hidden?QColor(i.id):new C(.8f,.87f,.9f,.72f));
 Box(x+3,y+3,w-6,h-6,i.hidden?bg:new C(.025f,.035f,.05f,.80f));
  if(i.hidden){
   float jx=0f,jy=0f;
   if(search!=null&&object.ReferenceEquals(i,probing)){float ph=Time.unscaledTime*9f;jx=(float)Math.Sin(ph)*3.2f;jy=(float)Math.Sin(ph*1.7f)*1.35f;}
   Text(x+w/2-6+jx,y+h/2-14+jy,"?",20);return;
  }
 if(!noIcons)try{
  if(iconStyle==null)iconStyle=new GUIStyle();
  iconStyle.normal.background=Picture(i.id.ToString());
  bool rotated=false;
  var center=new Vector2(ox+(x+w/2)*scale,oy+(y+h/2)*scale);
   if(i.rot&&!noRotation)try{GUIUtility.RotateAroundPivot(90,center);rotated=true;}catch(Exception ex){noRotation=true;Warn("Rotation",ex);}
  float a=rotated?h:w,b=rotated?w:h;
   if(i.id==2||i.id==3||i.id==4){
    // Original backpack icons are also square RGBA canvases.  The large
    // backpack occupies a 2x3 slot, so draw it as a centered square instead
    // of stretching the sprite to the tall rectangular cell.
    float bagSide=Math.Min(w,h)-8f;
    GUI.Label(Rect(x+(w-bagSide)/2f,y+(h-bagSide)/2f,bagSide,bagSide),GUIContent.none,iconStyle);
   }else if(i.id>=9){
    // New GPT icons are square RGBA canvases.  Draw them as a centred square
    // so rectangular inventory cells never stretch the artwork.
    float side=Math.Min(w,h)-8f;
    GUI.Label(Rect(x+(w-side)/2f,y+(h-side)/2f,side,side),GUIContent.none,iconStyle);
   }else if(i.id==6||i.id==8){
   // The carrot sprite is square with transparent padding; display it as a
   // square at full slot height so its tall silhouette spans the 1x3 cell.
   float side=b-8f;
    GUI.Label(Rect(x+(w-side)/2f,y+(h-side)/2f,side,side),GUIContent.none,iconStyle);
  }else GUI.Label(Rect(x+(w-a)/2+4,y+(h-b)/2+4,a-8,b-8),GUIContent.none,iconStyle);
  if(rotated)GUIUtility.RotateAroundPivot(-90,center);
 }catch(Exception e){noIcons=true;Warn("Icon fallback",e);}
 if(w>=50){
   if(i.id==6||i.id==8){
   var oldc=style.normal.textColor;var oldF=style.fontSize;var oldA=style.alignment;
   try{
    style.normal.textColor=rose;style.alignment=TextAnchor.UpperCenter;
    if(i.rot&&!noRotation){
     Box(x+3,y+h-24,w-6,22,bg);style.fontSize=Math.Max(10,(int)(10*scale));GUI.Label(Rect(x+4,y+h-23,w-8,21),Item.Names[i.id],style);
    }else{
     float lab=i.id==8?54:42;Box(x+3,y+h-lab,w-6,lab-3,bg);style.fontSize=Math.Max(9,(int)((i.id==8?8:9)*scale));GUI.Label(Rect(x+3,y+h-lab+1,w-6,lab-4),i.id==8?"烤熟的\n超级可怕的\n胡萝卜":"超级可怕\n的胡萝卜",style);
    }
   }finally{style.normal.textColor=oldc;style.fontSize=oldF;style.alignment=oldA;}
 }else{Box(x+3,y+h-23,w-6,20,bg);int fs=i.id>=9?Math.Max(7,Math.Min(10,(int)((w-9f)/Math.Max(1,Item.Names[i.id].Length)))):12;Text(x+5,y+h-23+(10-fs)/2,Item.Names[i.id],fs,w-4);}
 if(i.id==17&&!i.hidden){float m=Math.Max(0,Math.Min(100,i.moisture<0?100:i.moisture));Box(x+4,y+4,w-8,7,new C(.05f,.10f,.18f,.92f));if(m>0)Box(x+4,y+4,(w-8)*m/100f,7,new C(.16f,.55f,1f,.98f));}
 }}

 int HitStoreTabs(){
 if(At(455,97,80,36))return 1;
 if(At(542,97,80,36))return 2;
 if(At(629,97,80,36))return 3;
 return 0;
 }
 void OpenStore(int page){
  if(page==3){Open(null);sellMode=true;return;}
  storePage=page;if(page==2)foodPage=0;SyncInputBlock();Plugin.Logger.LogInfo("FieldPack native store page "+page);
 }
 void StoreTab(float x,string t,int page){
 bool on=storePage==page,hover=At(x,97,80,36);
 Box(x-1,96,82,38,on?gold:hover?new C(.55f,.42f,.20f,.96f):new C(.17f,.20f,.25f,.92f));
 Box(x,97,80,36,on?new C(.19f,.16f,.10f,.98f):new C(.045f,.065f,.09f,.98f));
 Centered(x,103,80,t,15,on?gold:new C(.84f,.86f,.89f,1f));
 }
 void ActionButton(float x,float y,float w,float h,string text){
 bool hover=At(x,y,w,h);
 Box(x,y,w,h,hover?gold:new C(.72f,.49f,.15f,.98f));
 Centered(x,y+(h-27)/2f,w,text,15,new C(.05f,.065f,.09f,1f));
 }
 void DrawStoreTabs(){
 // Placed after the native 服装/发型/姿势/物品/地图 tab row; the artwork
 // deliberately matches the native dark-navy + warm-gold store palette.
 StoreTab(455,"背包",1);StoreTab(542,"食物",2);StoreTab(629,"出售",3);
 }
 void DrawPicture(int id,float x,float y,float side){
 if(storeIconStyle==null)storeIconStyle=new GUIStyle();
 storeIconStyle.normal.background=Picture(id.ToString());
 GUI.Label(Rect(x,y,side,side),GUIContent.none,storeIconStyle);
 }
  int[] UnlockedFoods()=>Enumerable.Range(0,Item.Names.Length).Where(id=>Item.IsShopFoodId(id)&&Item.Buy[id]>0&&FoodUnlocked(id)).ToArray();
 C QColor(int id){
  switch(Item.Qualities[id]){
   case "白色":return new C(.90f,.93f,.96f,.90f);
   case "蓝色":return new C(.20f,.57f,1f,.94f);
   case "紫色":return new C(.68f,.40f,.96f,.96f);
   case "金色":return new C(1f,.72f,.24f,.98f);
   case "红色":return new C(.96f,.25f,.25f,.96f);
   case "彩色":return new C(1f,.42f,.76f,.98f);
   default:return new C(.8f,.87f,.9f,.72f);
   }
 }
 void RainbowFrame(float x,float y,float w,float h){
  int n=18;float t=2.8f;
  for(int k=0;k<n;k++){
   float hue=(k/(float)n*.80f+Time.unscaledTime*.45f)%1f;
   var cc=C.HSVToRGB(hue,.82f,1f);cc.a=.98f;
   float a=k*w/n,b=(k+1)*w/n;
   Box(x+a,y,b-a+1f,t,cc);Box(x+a,y+h-t,b-a+1f,t,C.HSVToRGB((hue+.10f)%1f,.82f,1f));
   float c=k*h/n,d=(k+1)*h/n;
   Box(x,y+c,t,d-c+1f,C.HSVToRGB((hue+.05f)%1f,.82f,1f));
   Box(x+w-t,y+c,t,d-c+1f,C.HSVToRGB((hue+.15f)%1f,.82f,1f));
  }
 }
 void DrawNamedPicture(string name,float x,float y,float w,float h){
  if(storeIconStyle==null)storeIconStyle=new GUIStyle();
  storeIconStyle.normal.background=Picture(name);
  GUI.Label(Rect(x,y,w,h),GUIContent.none,storeIconStyle);
 }
 void TryHeat(){
  if(s.heating==null){Say("请先把可加热的食物拖进左侧加热格");return;}
  if(s.heatingActive)return;
  float sec=Item.HeatSeconds(s.heating.id);
  if(sec<=0){Say("这个食物不能用微波炉加热");return;}
  s.heatDuration=sec;s.heatLeft=sec;s.heatingActive=true;Save();
  Say("开始加热 · 还需 "+sec.ToString("0.0")+" 秒");
 }
 void DrawStorePage(){
 // Cover native shop content below the tab strip while our store tab is
 // selected. Input is intercepted by disabling the native EventSystem.
 Box(-20,137,right+35,494,nativeBg);
 Box(-20,137,right+35,3,gold);
 int held=0;try{held=Convert.ToInt32(Read(profile,"HeldPoints"));}catch{}
 if(storePage==1){
  TextColor(54,160,"背包  /  FIELD PACK",23,460,gold);
  Text(54,194,"选择一款背包，使用持有点数购买。已装备背包时会放入手持栏。",13,760);
  TextColor(right-222,174,"持有 "+held+" Pt",16,210,gold);
  for(int k=2;k<=4;k++){
   int idx=k-2;float x=52,y=229+idx*99,w=right-104,h=82;
   bool hover=At(x,y,w,h);
   Box(x-1,y-1,w+2,h+2,hover?new C(.56f,.43f,.20f,.85f):new C(.18f,.24f,.32f,.92f));
   Box(x,y,w,h,nativeCard);
   DrawPicture(k,x+14,y+8,66);
   TextColor(x+100,y+10,Item.Names[k],21,300,C.white);
   string[] sub={"小背包 · 容量 3 × 4 格 · 3000 Pt","中书包 · 容量 4 × 5 格 · 5000 Pt","大书包 · 容量 4 × 6 格 · 8000 Pt"};
   TextColor(x+100,y+42,sub[idx],13,560,muted);
   ActionButton(right-270,y+19,190,44,"购买  "+Item.Buy[k]+" Pt");
  }
  TextColor(54,540,"点击“购买”直接使用游戏内持有点数；背包已装备时会拿在右手。",12,820,muted);
 }else{
  TextColor(54,160,"食物  /  FOOD",23,460,gold);
  Text(54,194,"所有食物道具必须先出售一次，才会解锁对应食物的购买权限。",13,830);
  TextColor(right-222,174,"持有 "+held+" Pt",16,210,gold);
    var allFoods=UnlockedFoods();int pages=Math.Max(1,(allFoods.Length+11)/12);if(foodPage>=pages)foodPage=0;var foods=allFoods.Skip(foodPage*12).Take(12).ToArray();
   for(int fi=0;fi<foods.Length;fi++){
    int id=foods[fi];int col=fi%2,row=fi/2;float w=(right-116)/2f,h=50;float x=52+col*(w+12),y=224+row*54;
    Box(x-1,y-1,w+2,h+2,QColor(id));Box(x,y,w,h,nativeCard);
    DrawPicture(id,x+3,y+2,46);
    TextColor(x+54,y+4,Item.Names[id],18,w-190,C.white);
    TextColor(x+54,y+25,"品质："+Item.Qualities[id]+"   "+Item.BaseW[id]+"×"+Item.BaseH[id]+"   "+Item.Buy[id]+" Pt",11,w-190,gold);
    ActionButton(x+w-128,y+7,120,36,"购买 "+Item.Buy[id]+" Pt");
   }
    if(foods.Length==0)TextColor(54,232,"暂无可购买的食物。搜索到食物并带回家出售一次后才会解锁。",17,850,gold);
    if(pages>1){Button(right-334,572,94,"上一页",30);Button(right-228,572,94,"下一页",30);Centered(right-212,577,70,(foodPage+1)+" / "+pages,13,C.white);}
 }
 Box(right-63,156,38,32,new C(.15f,.19f,.26f,.96f));Centered(right-63,160,38,"×",20,C.white);
  TextColor(54,580,"点 × 或按 "+KeyName(key)+" 返回原商店",12,400,muted);
 DrawToast();
 }
 bool HitBuy(int id){
 if(storePage==1&&id>=2&&id<=4){int idx=id-2;float x=52,y=229+idx*99,w=right-104,h=82;return At(x,y,w,h);}
   if(storePage==2&&FoodUnlocked(id)){int fi=Array.IndexOf(UnlockedFoods().Skip(foodPage*12).Take(12).ToArray(),id);if(fi<0)return false;float w=(right-116)/2f;return At(52+(fi%2)*(w+12),224+(fi/2)*54,w,50);}
 return false;
 }
 bool HandleStoreClick(){
 int tab=HitStoreTabs();if(tab>0){OpenStore(tab);return true;}
  if(At(right-63,156,38,32)){storePage=0;SyncInputBlock();return true;}
  if(storePage==2){int pages=Math.Max(1,(UnlockedFoods().Length+11)/12);if(pages>1){if(At(right-334,572,94,30)){foodPage=(foodPage+pages-1)%pages;return true;}if(At(right-228,572,94,30)){foodPage=(foodPage+1)%pages;return true;}}}
 for(int k=2;k<=4;k++)if(HitBuy(k)){BuyBag(k);return true;}
  if(storePage==2){foreach(int id in UnlockedFoods()){if(HitBuy(id)){BuyFood(id);return true;}}}
 // A click elsewhere consumes the click and closes our page; the next click
 // then reaches the native shop normally.
 storePage=0;SyncInputBlock();return true;
 }
 void QuickSellAll(){
  if(!sellMode||quickPicks.Count==0){Say("请先点击要出售的物品进行勾选");return;}
  int total=0,count=0;var unlockedNow=new List<int>();
  foreach(var it in quickPicks.ToArray()){
   if(it==null)continue;Grid g=s.pocket.items.Contains(it)?s.pocket:(s.Bag!=null&&s.Bag.items.Contains(it)?s.Bag:null);
   if(g==null||it.inside!=null&&it.inside.items.Count>0)continue;
   g.items.Remove(it);total+=it.Price;count++;int id=it.id;
   if(home&&it.found&&Item.IsShopFoodId(id)&&Item.Buy[id]>0&&unlockedFood.Add(id)){unlockedNow.Add(id);}
  }
  quickPicks.Clear();
  if(count==0){Say("没有可快捷出售的物品（非空背包或手持/装备栏不可出售）");return;}
  Call(profile,"AddTotalPoints",total);
  if(unlockedNow.Count>0)Plugin.FoodUnlockedIds.Value=string.Join(",",unlockedFood.OrderBy(x=>x));
  Save();Say("快捷出售 "+count+" 件 · 获得 "+total+" Pt"+(unlockedNow.Count>0?" · 解锁了新的食物购买权":""));Plugin.Logger.LogInfo("FieldPack quick sold "+count+" items for "+total+" Pt");
 }
 void DrawHandHint(){
 float hc=right/2f+2f,hy=624f;
 string label=selectedHand?"左键使用，右键丢弃":"按H切换到"+Item.Names[s.hand.items[0].id];
 float hw=Math.Max(170f,label.Length*15f+20f);
 var oldAlign=style.alignment;var oldColor=style.normal.textColor;
 try{
  style.alignment=TextAnchor.MiddleCenter;
  style.normal.textColor=new C(0f,0f,0f,.88f);style.fontSize=Math.Max(10,(int)(14*scale));GUI.Label(Rect(hc-hw/2f+1,hy+1,hw,24)," "+label+" ",style);
  style.normal.textColor=new C(1f,1f,1f,.93f);GUI.Label(Rect(hc-hw/2f,hy,hw,24),label,style);
 }finally{style.alignment=oldAlign;style.normal.textColor=oldColor;}
 }
 public void DrawInventory(){
 if(!open&&near==null&&!panNear&&!aquariumNear&&!shop&&s.hand.items.Count==0&&now>=msgEnd)return;
 if(!ready||Event.current.type!=EventType.Repaint)return;
 scale=Math.Min(Screen.width/1040f,Screen.height/688f);ox=(Screen.width-right*scale)/2;oy=(Screen.height-640*scale)/2;
 var m=Event.current.mousePosition;mx=(m.x-ox)/scale;my=(m.y-oy)/scale;
  if(style==null){style=new GUIStyle(GUI.skin.label);style.normal.textColor=C.white;}
  if(open){
      if(panMode){DrawPan();return;}
      if(aquariumMode){DrawAquarium();return;}
   Box(20,20,right-20,600,bg);Box(20,20,6,600,accent);
    Text(46,38,sellMode?"出售商店     /     SELL ITEMS":cabinetMode?"玻璃展示柜     /     SHOWCASE":applianceMode?"厨房家电     /     FRIDGE & MICROWAVE":"随身装备     /     FIELD PACK",22,520);
   Button(right-250,35,176,(wornVisible?"隐藏背包  [":"显示背包  [")+KeyName(backpackKey)+"]");Button(right-66,35,45,"×");
    if(sellMode)TextColor(46,74,"出售物品获得 Pt。解锁对应食物购买权：搜索到该食物并成功带回家出售一次（每种分别计算）。",13,850,gold);
  Text(48,115,"手持栏");Text(48,270,"装备栏");Text(282,115,"口袋");Text(382,115,s.Bag==null?"未装备背包":"背包    "+s.Bag.w+" × "+s.Bag.h);
   if(search!=null)Text(682,115,"搜索    /    "+Item.Names[search.item.id]);
   if(cabinetMode){Text(682,115,"展示柜 · 上层    3 × 3");Text(682,324,"展示柜 · 下层    3 × 3");TextColor(682,538,"把物品拖到展示格里；从格里拖回即可取走。",12,304,gold);}
    foreach(var p in Panels()){
   if(Slot(p.g))Box(p.x,p.y,154,106,tile);
   else for(int j=0;j<p.g.w;j++)for(int k=0;k<p.g.h;k++)Tile(p.x+cell*j,p.y+cell*k,54,54);
   foreach(var i in p.g.items)if(i!=pick||!drag)Icon(i,p.x+(Slot(p.g)?0:i.x*cell),p.y+(Slot(p.g)?0:i.y*cell),Slot(p.g)?154:i.W*cell,Slot(p.g)?106:i.H*cell);}
    if(applianceMode){
     Text(650,78,"微波炉",17,120);
     float ratio=s.heatingActive&&s.heatDuration>0?1f-Math.Max(0,s.heatLeft)/s.heatDuration:(s.heating!=null&&s.heating.id==8&&s.heatDuration>0?1f:0f);
     ratio=Math.Max(0,Math.Min(1,ratio));
     Box(806,78,144,16,new C(.11f,.15f,.19f,.98f));
     if(ratio>0)Box(806,78,144*ratio,16,new C(1f,.55f,.12f,1f));
     Centered(806,77,144,ratio>=1?"加热完成":s.heatingActive?"正在加热":"加热进度",10,C.white);
     Box(650,104,126,126,tile);
     if(s.heating!=null){Icon(s.heating,650,104,126,126);if(s.heatingActive)Box(650,104,126,126,new C(1f,.43f,.04f,.32f));}
     else Centered(650,146,126,"放入食物",14,muted);
     Box(806,104,144,124,s.heatingActive?new C(.75f,.38f,.10f,.95f):new C(.16f,.20f,.25f,.98f));
     DrawNamedPicture(s.heatingActive?"heat_on":"heat_off",830,112,96,96);
      Text(650,240,"冰箱 · 5 × 5    可存食物与料理",16,300);
      TextColor(650,566,"双击食物/料理收纳 · 拖进加热格 · 点加热格可取回",11,304,gold);
    }
    else if(sellMode){
     Text(46,462,quickSell?"快捷出售：点击口袋/背包物品勾选，手持与装备栏不可选":"左键选择物品 · 查看价格后点击出售",14,360);
     Button(46,492,156,quickSell?"退出快捷出售":"快捷出售");
     if(quickSell){int sum=0;foreach(var qi in quickPicks)if(qi!=null)sum+=qi.Price;TextColor(218,504,"已选 "+quickPicks.Count+" 件 · 合计 "+sum+" Pt",14,330,gold);Button(218,548,190,"一键出售");}
    }
   else{Text(46,462,"长按拖动 · 右键旋转",14);Text(46,488,"双击收纳 · 拖出丢弃",14);}
   Button(46,540,156,bind?"请按新键…":"设置按键  "+(key==27?"Esc":"VK "+key));
  if(shop&&search==null)TextColor(684,115,"PC 商店    持有点数 "+Read(profile,"HeldPoints")+" Pt",16,300,gold);
   if(pick!=null){
    if(sellMode){
     Text(278,486,Item.Names[pick.id],16,310);
     TextColor(278,516,"物品价格："+pick.Price+" Pt",18,310,gold);
     Button(278,554,122,"出售");
    }else{
     Text(278,504,Item.Descriptions[pick.id],16,310);
     if(Item.Kinds[pick.id].Length>0)TextColor(278,530,Item.Kinds[pick.id]+" · "+Item.Qualities[pick.id]+"品质",12,300,rose);
     Button(278,554,94,"使用");Button(382,554,94,"丢弃");
    }
   if(drag)Icon(pick,mx-pick.W*28,my-pick.H*28,pick.W*56,pick.H*56);}
 }else{
  if(shop){
   DrawStoreTabs();
   if(storePage>0)DrawStorePage();
  }
   if(storePage==0){
     if(panNear&&panRoot!=null){Box(right/2-132,448,264,40,bg);Text(right/2-120,454,"F  平底锅 · 烹饪");}
     else if(aquariumNear&&aquariumRoot!=null){Box(right/2-132,448,264,40,bg);Text(right/2-120,454,"F  观赏鱼缸 · 打开");}
     else if(near!=null){string np=near.item.id==7?"F  玻璃展示柜 · 打开":near.item.id==36?"F  冰箱 & 微波炉 · 打开":"F  "+Item.Names[near.item.id]+(near.item.id==5?" · 搜索":near.item.inside!=null?" · 拾取 / 长按查看":" · 拾取");if(near.item.id==30)np+="      F7 "+(s.musicMuted?"开启音乐":"关闭音乐");float nw=near.item.id==30?430:312;Box(right/2-nw/2,448,nw,40,bg);Text(right/2-nw/2+10,454,np);}
   if(!shop&&s.hand.items.Count>0)DrawHandHint();
  }
 }
 if(!open)DrawToast();
 }
}}
