using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using C=UnityEngine.Color;

namespace FieldPack {
// Three-slot, order-independent fixed-recipe skillet. Raw ingredients and the
// finished output are real Item instances stored in State so closing the panel
// or reloading cannot eat them. A failed combination changes nothing at all.
public partial class Inventory {
 sealed class PanRecipeDef {
  public int Result;public int[] Ingredients;public float Seconds;public bool Starter;
 }
 static readonly PanRecipeDef[] PanRecipes={
  new PanRecipeDef{Result=49,Ingredients=new[]{48},Seconds=20f,Starter=true},
  new PanRecipeDef{Result=52,Ingredients=new[]{43,44,42},Seconds=8f},
  new PanRecipeDef{Result=50,Ingredients=new[]{42,45,56},Seconds=14f},
  new PanRecipeDef{Result=57,Ingredients=new[]{45},Seconds=5f,Starter=true},
  new PanRecipeDef{Result=58,Ingredients=new[]{45,56},Seconds=7f},
  new PanRecipeDef{Result=59,Ingredients=new[]{42,56},Seconds=5f},
  new PanRecipeDef{Result=60,Ingredients=new[]{42,45},Seconds=10f},
  new PanRecipeDef{Result=61,Ingredients=new[]{45,55},Seconds=6f},
  new PanRecipeDef{Result=62,Ingredients=new[]{25,45},Seconds=12f},
  new PanRecipeDef{Result=63,Ingredients=new[]{34,35,55},Seconds=18f},
 };
 static readonly int[] PanIngredientIds={25,34,35,42,43,44,45,48,55,56};
 // Horizontal-only reach from the stove-top skillet. The first 1.12m radius
 // let the prompt grab the whole kitchen aisle; 0.72m keeps it an arm's-reach
 // interaction at the stove without requiring pixel-perfect positioning.
 const float PanReach=0.72f;
 bool panNear,panRecipesTab;string panNotice="";float panNextSave;

 void InitializePanState(){
  if(s==null)return;
  if(s.panSlots==null||s.panSlots.Length!=3){var fixedSlots=new Item[3];if(s.panSlots!=null)Array.Copy(s.panSlots,fixedSlots,Math.Min(3,s.panSlots.Length));s.panSlots=fixedSlots;}
  if(s.panMastered==null)s.panMastered=new List<int>();
  if(s.panKnown==null)s.panKnown=new List<int>();
  s.panMastered=s.panMastered.Where(id=>PanRecipeIndexForResult(id)>=0).Distinct().ToList();
  s.panKnown=s.panKnown.Where(id=>PanIngredientIds.Contains(id)).Distinct().ToList();
  if(s.panOutput!=null&&PanRecipeIndexForResult(s.panOutput.id)<0)s.panOutput=null;
  if(s.panCooking){
   int matched=FindPanRecipe(s.panSlots);
   if(s.panRecipe>=0&&s.panRecipe<PanRecipes.Length&&matched==s.panRecipe&&s.panCookDuration>0f){s.panCookLeft=Math.Max(0f,s.panCookLeft);}
   else{s.panCooking=false;s.panCookLeft=0f;s.panCookDuration=0f;s.panRecipe=-1;}
  }else{s.panRecipe=-1;s.panCookLeft=0f;}
 }
 int PanRecipeIndexForResult(int id){for(int i=0;i<PanRecipes.Length;i++)if(PanRecipes[i].Result==id)return i;return -1;}
 bool PanStarter(int idx)=>idx>=0&&idx<PanRecipes.Length&&PanRecipes[idx].Starter;
 bool PanMastered(int result)=>s.panMastered.Contains(result);
 bool PanIngredientPublic(int id)=>id==45||id==48;
 bool PanIngredientKnown(int id)=>PanIngredientPublic(id)||s.panKnown.Contains(id);
 bool PanRecipeRevealed(int idx){
  if(idx<0||idx>=PanRecipes.Length)return false;
  if(PanStarter(idx)||PanMastered(PanRecipes[idx].Result))return true;
  return PanRecipes[idx].Ingredients.All(PanIngredientKnown);
 }
 void PanNotify(string msg,bool toast=false){panNotice=msg;if(toast)Say(msg);}

 void RefreshPanKnown(){
  if(s==null||s.panKnown==null)return;bool changed=false;var got=new System.Text.StringBuilder();
  foreach(int id in PanIngredientIds){
   if(PanIngredientKnown(id))continue;
   bool have=OwnsId(id);
   if(!have&&s.panSlots!=null)have=s.panSlots.Any(it=>it!=null&&it.id==id);
   if(have){s.panKnown.Add(id);changed=true;got.Append(Item.Names[id]).Append(',');}
  }
  if(changed){Save();Plugin.Logger.LogInfo("FieldPack pan ingredients revealed: "+got.ToString().TrimEnd(','));}
 }
 int PanStorageCount(int id){
  int n=0;foreach(var g in PanStorageGrids())if(g!=null&&g.items!=null)foreach(var it in g.items)if(it!=null&&!it.hidden&&it.id==id)n++;
  return n;
 }
 IEnumerable<Grid> PanStorageGrids(){
  if(s.pocket!=null)yield return s.pocket;
  if(s.Bag!=null)yield return s.Bag;
  if(s.fridge!=null)yield return s.fridge;
 }
 bool PanTakeFromStorage(int id,out Item got){
  foreach(var g in PanStorageGrids()){
   if(g==null||g.items==null)continue;
   var it=g.items.FirstOrDefault(x=>x!=null&&!x.hidden&&x.id==id);
   if(it!=null){g.items.Remove(it);got=it;return true;}
  }
  got=null;return false;
 }
 List<int> PanAvailableIds(){
  var ids=new List<int>();foreach(int id in PanIngredientIds)if(PanStorageCount(id)>0)ids.Add(id);return ids;
 }
 bool PanHasAnySlot(){return s.panSlots!=null&&s.panSlots.Any(it=>it!=null);}
 int FindPanRecipe(Item[] slots){
  var have=new Dictionary<int,int>();if(slots!=null)foreach(var it in slots)if(it!=null){int n;have.TryGetValue(it.id,out n);have[it.id]=n+1;}
  if(have.Count==0)return -1;
  for(int r=0;r<PanRecipes.Length;r++){
   var rec=PanRecipes[r];if(rec.Ingredients.Length!=slots.Count(it=>it!=null))continue;
   var need=new Dictionary<int,int>();foreach(int id in rec.Ingredients){int n;need.TryGetValue(id,out n);need[id]=n+1;}
   if(need.Count!=have.Count)continue;bool ok=true;foreach(var kv in need){int n;if(!have.TryGetValue(kv.Key,out n)||n!=kv.Value){ok=false;break;}}if(ok)return r;
  }
  return -1;
 }
 void PanAddIngredient(int id){
  if(s.panCooking){PanNotify("正在烹饪，三槽已锁定。");return;}
  int slot=Array.FindIndex(s.panSlots,it=>it==null);
  if(slot<0){PanNotify("锅已经放满三个槽了，先取回或点击“按配方装锅”。");return;}
  Item got;if(!PanTakeFromStorage(id,out got)){PanNotify("口袋、背包和冰箱里没有可用的"+Item.Names[id]+"。");return;}
  s.panSlots[slot]=got;panNotice="放入了 "+Item.Names[id]+"。";Save();
  Plugin.Logger.LogInfo("FieldPack pan slot put id="+id+" slot="+slot+" slots="+PanSlotSummary());
 }
 void PanReturnSlot(int index){
  if(s.panCooking){PanNotify("正在烹饪，三槽已锁定。");return;}
  if(index<0||index>=3||s.panSlots[index]==null)return;
  var it=s.panSlots[index];s.panSlots[index]=null;GiveFoodReward(it);Save();
  panNotice="已取回 "+Item.Names[it.id]+"。";Plugin.Logger.LogInfo("FieldPack pan slot returned id="+it.id+" slot="+index);
 }
 void PanReturnAll(){
  if(s.panCooking){PanNotify("正在烹饪，三槽已锁定。");return;}
  int n=0;for(int i=0;i<3;i++)if(s.panSlots[i]!=null){GiveFoodReward(s.panSlots[i]);s.panSlots[i]=null;n++;}
  if(n>0){Save();PanNotify("已取回锅里的 "+n+" 份食材。");}else PanNotify("锅里没有食材。");
 }
 string PanSlotSummary(){return "["+string.Join(",",s.panSlots.Select(it=>it==null?"空":it.id.ToString()))+"]";}
 bool PanAutoFill(int idx){
  if(idx<0||idx>=PanRecipes.Length||!PanRecipeRevealed(idx))return false;
  var rec=PanRecipes[idx];
  if(s.panCooking){PanNotify("正在烹饪，三槽已锁定。");return false;}
  if(s.panOutput!=null){PanNotify("请先取出右侧做好的 "+Item.Names[s.panOutput.id]+"。");return false;}
  var keep=new HashSet<int>();var missing=new List<string>();
  foreach(int id in rec.Ingredients.Distinct()){
   int need=rec.Ingredients.Count(x=>x==id),kept=0;
   for(int i=0;i<3;i++)if(s.panSlots[i]!=null&&s.panSlots[i].id==id&&kept<need){keep.Add(i);kept++;}
   int avail=kept+PanStorageCount(id);
   if(avail<need)missing.Add(Item.Names[id]+"×"+(need-avail));
  }
  if(missing.Count>0){
   string text="材料不足，缺少："+string.Join("、",missing);
   PanNotify(text,true);Plugin.Logger.LogInfo("FieldPack pan autofill missing recipe="+rec.Result+" "+string.Join(";",missing));return false;
  }
  for(int i=0;i<3;i++)if(s.panSlots[i]!=null&&!keep.Contains(i)){GiveFoodReward(s.panSlots[i]);s.panSlots[i]=null;}
  foreach(int id in rec.Ingredients.Distinct()){
   int need=rec.Ingredients.Count(x=>x==id),have=s.panSlots.Count(it=>it!=null&&it.id==id);
   for(int k=have;k<need;k++){
    Item got;if(!PanTakeFromStorage(id,out got)){PanNotify("材料不足，缺少："+Item.Names[id]+"×"+(need-k),true);return false;}
    int slot=Array.FindIndex(s.panSlots,it=>it==null);if(slot<0)break;s.panSlots[slot]=got;
   }
  }
  s.panRecipe=-1;panRecipesTab=false;PanNotify("已按配方装锅 · "+Item.Names[rec.Result]+"。点“开始烹饪”即可。");Save();
  Plugin.Logger.LogInfo("FieldPack pan autofill recipe="+rec.Result+" slots="+PanSlotSummary());return true;
 }
 void PanTryStart(){
  if(s.panCooking){PanNotify("正在烹饪，请稍候。");return;}
  if(s.panOutput!=null){PanNotify("请先取出右侧做好的 "+Item.Names[s.panOutput.id]+"。",true);return;}
  if(!PanHasAnySlot()){PanNotify("请先放入至少一种食材。");return;}
  int idx=FindPanRecipe(s.panSlots);
  if(idx<0){const string fail="这几种食材现在做不出料理";PanNotify(fail,true);Plugin.Logger.LogInfo("FieldPack pan failed slots="+PanSlotSummary()+" (nothing consumed)");return;}
  var rec=PanRecipes[idx];s.panRecipe=idx;s.panCookDuration=rec.Seconds;s.panCookLeft=rec.Seconds;s.panCooking=true;
  PanNotify("开火了！"+Item.Names[rec.Result]+"需要 "+rec.Seconds.ToString("0")+" 秒。");Save();
  Plugin.Logger.LogInfo("FieldPack pan start recipe="+rec.Result+" seconds="+rec.Seconds+" slots="+PanSlotSummary());
 }
 void PanCompleteCooking(){
  int idx=s.panRecipe;if(idx<0||idx>=PanRecipes.Length){s.panCooking=false;s.panCookLeft=0f;s.panRecipe=-1;Save();return;}
  var rec=PanRecipes[idx];for(int i=0;i<3;i++)s.panSlots[i]=null;
  s.panCooking=false;s.panCookLeft=0f;s.panCookDuration=0f;s.panRecipe=-1;
  s.panOutput=new Item(rec.Result){found=true};
  bool first=!s.panMastered.Contains(rec.Result);if(first)s.panMastered.Add(rec.Result);
  PanNotify("叮！"+Item.Names[rec.Result]+"出锅了，点击“取出成品”。");
  Save();Ding();Say("叮！"+Item.Names[rec.Result]+"已经出锅，记得取出来。");
  Plugin.Logger.LogInfo("FieldPack pan finished result="+rec.Result+" name="+Item.Names[rec.Result]+" mastered="+s.panMastered.Count+" new="+first);
 }
 void PanCollectOutput(){
  var it=s.panOutput;if(it==null)return;string name=Item.Names[it.id];GiveFoodReward(it);s.panOutput=null;Save();
  PanNotify("已取出成品 · "+name);Say("已取出成品 · "+name+"（"+Item.Prices[it.id]+" Pt）");
  Plugin.Logger.LogInfo("FieldPack pan output collected id="+it.id+" name="+name);
 }
 void TickPanCooking(){
  if(s==null)return;RefreshPanKnown();if(!home||!s.panCooking)return;
  s.panCookLeft-=Time.unscaledDeltaTime;
  if(s.panCookLeft<=0f){s.panCookLeft=0f;PanCompleteCooking();}
  else if(now>=panNextSave){panNextSave=now+1f;Save();}
 }

 void OpenPan(){Open(null);panMode=true;panRecipesTab=false;panNotice="";RefreshPanKnown();}
 void DrawPanTab(float x,string label,bool active){
  bool hover=At(x,80,170,36);
  Box(x-1,79,172,38,active?gold:hover?new C(.45f,.42f,.28f,.96f):new C(.14f,.21f,.25f,.96f));
  Box(x,80,170,36,active?new C(.17f,.16f,.105f,.99f):new C(.05f,.075f,.095f,.98f));
  Centered(x,86,170,label,15,active?gold:C.white);
 }
 void HandlePan(){
  if(!press[1])return;
  if(At(right-66,35,45,40)){Close();return;}
  if(At(46,80,170,36)){panRecipesTab=false;panNotice="";return;}
  if(At(228,80,170,36)){panRecipesTab=true;panNotice="";return;}
  if(panRecipesTab){
   for(int i=0;i<PanRecipes.Length;i++){
    if(!PanRecipeRevealed(i))continue;float x=48+(i%2)*468,y=125+(i/2)*94;
    if(At(x+456-138,y+49,126,34)){PanAutoFill(i);return;}
   }
   return;
  }
  if(s.panOutput!=null&&At(720,318,185,42)){PanCollectOutput();return;}
  for(int i=0;i<3;i++){float x=84+i*138;if(At(x,218,120,120)){
    if(s.panSlots[i]!=null){if(s.panCooking)PanNotify("正在烹饪，三槽已锁定。");else PanReturnSlot(i);}
    return;
  }}
  if(At(72,445,190,46)){PanTryStart();return;}
  if(At(278,445,150,46)){PanReturnAll();return;}
  var available=PanAvailableIds();
  for(int k=0;k<available.Count;k++){
   float x=550+(k%5)*80,y=408+(k/5)*78;
   if(At(x,y,75,75)){PanAddIngredient(available[k]);return;}
  }
 }
 string PanEffectBrief(int id){
  switch(id){
   case 49:return "好撑！没有额外数值效果";
   case 50:return "之后5个搜索箱各保底1金";
   case 52:return "之后5个搜索箱白物变蓝";
   case 57:return "下1个搜索箱保底1件金色物品";
   case 58:return "3箱白物变蓝，下1箱保底金";
   case 59:return "3个搜索箱各保底1紫以上";
   case 60:return "3个搜索箱各多出1件物品";
   case 61:return "35%概率得到黄油帽55";
   case 62:return "立刻得1件随机紫以上物品";
   case 63:return "下2个搜索箱各保底1金";
   default:return Item.UseTexts[id]??"";
  }
 }
 void DrawPan(){
  Box(20,20,right-20,600,bg);Box(20,20,6,600,accent);
  TextColor(46,34,"灶台平底锅   /   SKILLET",24,650,gold);
  Button(right-66,35,45,"×");
  DrawPanTab(46,"烹饪台",!panRecipesTab);DrawPanTab(228,"食谱图鉴",panRecipesTab);
  TextColor(right-280,45,"已收录食谱 "+(int)s.panMastered.Count+" / "+PanRecipes.Length,16,238,gold);
  if(panRecipesTab){DrawPanRecipes();return;}
  // Left: the three actual cooking slots.
  Box(48,128,470,474,nativeCard);Box(48,128,470,3,gold);
  TextColor(68,143,"锅里有三格，最多放三种食材",20,420,C.white);
  TextColor(68,172,"点右侧食材放入 · 再点槽里的食材可取回 · 不看顺序",12,430,muted);
  for(int i=0;i<3;i++){
   float x=84+i*138,y=218;Item it=s.panSlots[i];
   if(it==null){Box(x,y,120,120,new C(.20f,.28f,.32f,.85f));Box(x+2,y+2,116,116,new C(.035f,.055f,.070f,.96f));Centered(x,y+47,120,"空槽",15,muted);}
   else{Icon(it,x,y,120,120);if(s.panCooking)Box(x+2,y+2,116,116,new C(.9f,.42f,.12f,.22f));}
  }
  if(s.panCooking){
   float ratio=s.panCookDuration>0f?Mathf.Clamp01(1f-s.panCookLeft/s.panCookDuration):0f;
   TextColor(72,356,"正在烹饪 · "+Math.Max(0f,s.panCookLeft).ToString("0.0")+" 秒",17,430,gold);
   Box(72,391,410,22,new C(.10f,.15f,.19f,.98f));if(ratio>0)Box(72,391,410*ratio,22,new C(1f,.55f,.16f,.98f));
   Centered(72,393,410,panelCookingLabel(),11,C.white);
  }else if(s.panOutput!=null){
   TextColor(72,356,"右侧已有成品，先取出来再开下一锅。",17,430,gold);
   Box(72,398,410,10,new C(.12f,.19f,.22f,.9f));
  }else{
   TextColor(72,356,"锅是空的，先挑食材；也可以去“食谱图鉴”按配方装锅。",15,430,muted);
   Box(72,398,410,10,new C(.12f,.19f,.22f,.9f));
  }
  ActionButton(72,445,190,46,s.panCooking?"正在烹饪…":"开始烹饪");
  Button(278,445,150,"取回全部",46);
  TextColor(72,505,panNotice.Length>0?panNotice:"错误组合不会扣食材，也不会消耗时间。",14,430,panNotice==PanFailText?new C(1f,.52f,.44f,.98f):gold);
  TextColor(72,552,"食谱图鉴：开局显示全部10道轮廓，食材单独揭示。",12,430,muted);
  TextColor(72,574,"成功率不会因为图鉴未点亮而降低——组合对，就能出锅。",12,430,muted);
  // Right: finished output and the ingredients currently held in accessible storage.
  Box(530,128,440,474,nativeCard);Box(530,128,440,3,gold);
  TextColor(552,143,"灶台右侧 · 出锅区",20,380,gold);
  if(s.panOutput!=null){
   var o=s.panOutput;Box(550,179,154,154,QColor(o.id));Box(553,182,148,148,new C(.035f,.055f,.07f,.98f));
   var oldG=GUI.color;try{GUI.color=C.white;DrawNamedPicture(o.id.ToString(),557,186,140,140);}finally{GUI.color=oldG;}
   TextColor(720,185,Item.Names[o.id],19,225,C.white);
   TextColor(720,212,Item.Qualities[o.id]+"品质 · 售价 "+Item.Prices[o.id]+" Pt",12,230,gold);
   TextColor(720,237,"效果",11,225,muted);TextColor(720,254,PanEffectBrief(o.id),12,225,gold);
   ActionButton(720,318,185,42,"取出成品");
  }else{
   Box(550,179,154,154,new C(.13f,.19f,.22f,.82f));Box(553,182,148,148,new C(.035f,.055f,.07f,.96f));
   Centered(553,235,148,s.panCooking?"烹饪中…":"等待出锅",16,muted);
   if(s.panCooking){TextColor(720,185,"正在加热",17,225,gold);TextColor(720,212,Math.Max(0f,s.panCookLeft).ToString("0.0")+" 秒后完成",13,225,C.white);}
  }
  var ids=PanAvailableIds();TextColor(552,376,"可放入的食材 · 点一下加入空槽",14,400,C.white);
  if(ids.Count==0)TextColor(552,413,"口袋、背包、冰箱里暂时没有可用食材。",13,400,muted);
  else for(int k=0;k<ids.Count;k++){
   float x=550+(k%5)*80,y=408+(k/5)*78;var tmp=new Item(ids[k]);Icon(tmp,x,y,75,75);
   Box(x+49,y+3,24,19,new C(.025f,.045f,.065f,.94f));Centered(x+49,y+4,24,"×"+PanStorageCount(ids[k]).ToString(),11,gold);
  }
  TextColor(552,571,"按钮“按配方装锅”只从口袋、背包、冰箱取料。",11,400,muted);
 }
 const string PanFailText="这几种食材现在做不出料理";
 string panelCookingLabel(){if(s.panRecipe<0||s.panRecipe>=PanRecipes.Length)return "烹饪中";return "烹饪中 · 完成后会永久点亮图鉴";}
 void DrawPanRecipes(){
  int mastered=0;for(int i=0;i<PanRecipes.Length;i++)if(PanMastered(PanRecipes[i].Result))mastered++;
  for(int i=0;i<PanRecipes.Length;i++){
   var rec=PanRecipes[i];int id=rec.Result;bool done=PanMastered(id),revealed=PanRecipeRevealed(i);float x=48+(i%2)*468,y=125+(i/2)*94,w=456,h=90;
   C edge=done?QColor(id):revealed?new C(.35f,.62f,.78f,.88f):new C(.20f,.27f,.31f,.82f);
   Box(x-1,y-1,w+2,h+2,edge);Box(x,y,w,h,done?new C(.052f,.105f,.112f,.98f):nativeCard);
   var oldG=GUI.color;try{
    GUI.color=revealed?C.white:new C(.22f,.27f,.31f,.72f);
    DrawNamedPicture(id.ToString(),x+8,y+11,68,68);
   }finally{GUI.color=oldG;}
   TextColor(x+82,y+4,(revealed?Item.Names[id]:"？？？"),17,220,revealed?C.white:new C(.55f,.62f,.67f,1f));
   int knownCount=rec.Ingredients.Count(id0=>PanIngredientKnown(id0));
   string status=done?"已掌握":revealed?"已揭示":"线索 "+knownCount+" / "+rec.Ingredients.Length;
   TextColor(x+w-116,y+7,status,13,110,done?new C(.42f,.88f,.60f,1f):revealed?new C(.49f,.80f,.96f,1f):muted);
   string ingr=string.Join(" ＋ ",rec.Ingredients.Select(q=>revealed||done||PanIngredientKnown(q)?Item.Names[q]:"？？？"));
   TextColor(x+82,y+27,ingr,12,230,revealed?new C(.93f,.90f,.78f,1f):new C(.62f,.68f,.72f,1f));
   if(revealed){
    TextColor(x+82,y+45,"时间 "+rec.Seconds.ToString("0")+" 秒 · 售价 "+Item.Prices[id]+" Pt",12,230,gold);
    TextColor(x+82,y+63,PanEffectBrief(id),11,230,new C(.84f,.87f,.88f,1f));
    bool missing=PanMissingForRecipe(i).Count>0;
    bool hov=At(x+w-138,y+49,126,34);
    Box(x+w-139,y+48,128,36,hov?gold:missing?new C(.48f,.27f,.24f,.96f):new C(.72f,.49f,.15f,.98f));
    Box(x+w-138,y+49,126,34,hov?accent:missing?new C(.16f,.10f,.115f,.98f):tile);
    Centered(x+w-138,y+55,126,missing?"缺少材料":"按配方装锅",14,missing?new C(1f,.58f,.52f,1f):C.white);
   }else TextColor(x+82,y+47,"单独揭示你见过的每种食材；也可直接试做。",11,230,muted);
   if(revealed){
    TextColor(x+82,y+77,"",10,1,C.white); // keeps the compact card metrics stable
   }
  }
  TextColor(52,595,panNotice.Length>0?panNotice:(mastered>=PanRecipes.Length?"全部食谱已掌握！":"成功烹饪会永久标记“已掌握”；已揭示的配方可在右侧装锅。"),12,900,panNotice.Length>0?gold:muted);
 }
 List<string> PanMissingForRecipe(int idx){
  var missing=new List<string>();if(idx<0||idx>=PanRecipes.Length)return missing;var rec=PanRecipes[idx];
  foreach(int id in rec.Ingredients.Distinct()){
   int need=rec.Ingredients.Count(x=>x==id),kept=0;
   for(int i=0;i<3;i++)if(s.panSlots[i]!=null&&s.panSlots[i].id==id&&kept<need)kept++;
   int have=kept+PanStorageCount(id);if(have<need)missing.Add(Item.Names[id]+"×"+(need-have));
  }
  return missing;
 }
}
}
