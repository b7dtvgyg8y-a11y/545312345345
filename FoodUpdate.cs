using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;
using U=UnityEngine.Object;

namespace FieldPack {
public partial class Inventory {
 // New dishes 37..63. Runtime-only container reference set prevents reopening
 // the same trash bin from consuming several "next containers" charges.
 readonly HashSet<Item> blessedContainers=new HashSet<Item>();
 bool inCinemaMap;string lastFoodMapName="<unset>";Type foodTrip;
 GameObject butterHatObj;
 void ResetFoodUpdateRuntime(){blessedContainers.Clear();inCinemaMap=false;}

 void RefreshFoodContext(){
 bool cinema=false;string map="";
  try{
   if(foodTrip==null)foodTrip=Game("RunTrip");
   map=Read(foodTrip,"CurrentMap") as string??"";
   if(map.Length==0){try{map=Call(foodTrip,"SceneMapName") as string??"";}catch{}}
   var low=map.ToLowerInvariant();cinema=low.Contains("cinema")||low.Contains("movie")||low.Contains("theater")||map.Contains("影院")||map.Contains("映画")||map.Contains("シネマ");
  }catch(Exception e){Warn("Cinema map name",e);}
  inCinemaMap=cinema;if(map!=lastFoodMapName){lastFoodMapName=map;Plugin.Logger.LogInfo("FieldPack map context name='"+map+"' cinema="+cinema);}
 }
 bool GiveFoodReward(Item it){
  if(s.pocket.Pack(it)||(s.Bag?.Pack(it)??false))return true;
  if(s.hand.items.Count==0){s.hand.items.Add(it);return true;}
  V p=player!=null?player.transform.position+player.transform.forward*1.1f:new V(0,0,0);
  Place(it,p);
  if(home&&world.Count>0){
   var added=world[world.Count-1];var pp=added.obj.transform.position;s.homeDrops.Add(new HomeDrop{item=it,x=pp.x,y=pp.y,z=pp.z});
   while(s.homeDrops.Count>20){var oldest=s.homeDrops[0];s.homeDrops.RemoveAt(0);var oldGround=world.FirstOrDefault(w=>object.ReferenceEquals(w.item,oldest.item));if(oldGround!=null){U.Destroy(oldGround.obj);world.Remove(oldGround);}}
  }
  return true;
 }
 int RandomPurplePlusTier(){
  int roll=rng.Next(1000);if(roll<800)return 0;if(roll<950)return 1;if(roll<999)return 2;return 3; // purple80 gold15 red4.9 rainbow0.1
 }
  void SpawnMatchaRewards(){
  string[] tiers={"紫色","金色","红色","彩色"};int[] got=new int[4];
  for(int k=-1;k<=1;k++){
   string q=tiers[RandomPurplePlusTier()];int id=RollLootOfTier(q);if(id<0)continue;
   var it=new Item(id){found=true,hidden=false};V p=player.transform.position+player.transform.forward*1.1f+player.transform.right*(k*.34f);
   Place(it,p);
   if(home&&world.Count>0){var added=world[world.Count-1];var pp=added.obj.transform.position;s.homeDrops.Add(new HomeDrop{item=it,x=pp.x,y=pp.y,z=pp.z});while(s.homeDrops.Count>20){var oldest=s.homeDrops[0];s.homeDrops.RemoveAt(0);var old=world.FirstOrDefault(w=>object.ReferenceEquals(w.item,oldest.item));if(old!=null){U.Destroy(old.obj);world.Remove(old);}}}
   Plugin.Logger.LogInfo("FieldPack matcha spawned "+Item.Names[id]+" quality="+q);
   }
  }
  int SpawnOmuriceReward(){
   string[] tiers={"紫色","金色","红色","彩色"};string q=tiers[RandomPurplePlusTier()];int id=RollLootOfTier(q);if(id<0)return -1;
   var it=new Item(id){found=true,hidden=false};V p=player.transform.position+player.transform.forward*1.1f;
   Place(it,p);
   if(home&&world.Count>0){
    var added=world[world.Count-1];var pp=added.obj.transform.position;s.homeDrops.Add(new HomeDrop{item=it,x=pp.x,y=pp.y,z=pp.z});
    while(s.homeDrops.Count>20){var oldest=s.homeDrops[0];s.homeDrops.RemoveAt(0);var old=world.FirstOrDefault(g=>object.ReferenceEquals(g.item,oldest.item));if(old!=null){U.Destroy(old.obj);world.Remove(old);}}
   }
   return id;
  }
  void ApplyBlessingOnOpen(Ground g){
  if(g==null||g.item==null||g.item.id!=5||g.item.inside==null)return;
  if(!blessedContainers.Add(g.item))return;
  var hidden=g.item.inside.items.Where(x=>x!=null&&x.hidden).ToList();
  if(hidden.Count==0)return;
  bool changed=false;string log="";
  if(s.blueBlessCount>0){
   int replaced=0;
   foreach(var it in hidden){
    if(Item.Qualities[it.id]!="白色")continue;
    int nid=ReplacementInSameSlot(it,"蓝色");if(nid>0){it.id=nid;replaced++;}
   }
    s.blueBlessCount--;changed=true;log+=" blueBless→"+replaced+" white→blue;";
   }
   if(s.purpleBlessCount>0){
    bool hasPurplePlus=hidden.Any(x=>{string q=Item.Qualities[x.id];return q=="紫色"||q=="金色"||q=="红色"||q=="彩色";});
    if(!hasPurplePlus){
     var candidates=hidden.OrderBy(x=>Math.Max(1,x.W*x.H)).ToList();
     foreach(var it in candidates){
      int tier=RandomPurplePlusTier();string[] tiers={"紫色","金色","红色","彩色"};int nid=ReplacementInSameSlot(it,tiers[tier]);
      if(nid<0&&tier>0)nid=ReplacementInSameSlot(it,"紫色");
      if(nid>0){it.id=nid;log+=" purpleBless→"+Item.Names[nid]+"/"+Item.Qualities[nid]+";";break;}
     }
    }
    s.purpleBlessCount--;changed=true;log+=" purpleBless remain="+s.purpleBlessCount+";";
   }
   if(s.goldBlessCount>0){
   bool hasGold=hidden.Any(x=>Item.Qualities[x.id]=="金色");
   if(!hasGold){
    var candidates=hidden.OrderBy(x=>Math.Max(1,x.W*x.H)).ToList();
    foreach(var it in candidates){int nid=ReplacementInSameSlot(it,"金色");if(nid>0){it.id=nid;log+=" goldPromise→"+Item.Names[nid]+";";break;}}
   }
    s.goldBlessCount--;changed=true;log+=" goldBless remain="+s.goldBlessCount+";";
   }
   if(s.extraLootCount>0){
    int extraId=-1;
    for(int attempt=0;attempt<8;attempt++){int nid=RollLootId();if(g.item.inside.Pack(new Item(nid){hidden=true})){extraId=nid;break;}}
    if(extraId<0&&g.item.inside.Pack(new Item(0){hidden=true}))extraId=0;
    if(extraId>=0){s.extraLootCount--;changed=true;log+=" extraLoot→"+Item.Names[extraId]+"; extraLoot remain="+s.extraLootCount+";";}
   }
  if(changed){Save();Plugin.Logger.LogInfo("FieldPack search buffs applied"+log+" blueRemain="+s.blueBlessCount+" goldRemain="+s.goldBlessCount+" purpleRemain="+s.purpleBlessCount+" extraLootRemain="+s.extraLootCount);}
 }
 // Replace a blessed loot item IN PLACE. Keep x/y and rotation: resetting them
 // to 0/0 (the old bug) stacked the new item on top of the top-left item and
 // left a ghost hole where the original one used to be. Prefer an equal-area
 // and fitting item so the original footprint stays fully used.
 int ReplacementInSameSlot(Item it,string quality){
  int area=Math.Max(1,it.W*it.H),rot=it.rot?1:0;int nid=RollLootOfTier(quality,area,it.W,it.H,rot,true);
  if(nid<0)nid=RollLootOfTier(quality,area,it.W,it.H,rot,false);return nid;
 }
 void ShowButterHat(){
  try{if(butterHatObj!=null)return;var go=Model(55);if(go==null)return;butterHatObj=go;butterHatObj.transform.SetParent(head,false);butterHatObj.transform.localPosition=new V(0f,.158f,.012f);butterHatObj.transform.localRotation=Quaternion.Euler(-5f,180f,0f);butterHatObj.transform.localScale=new V(.70f,.70f,.70f);Plugin.Logger.LogInfo("FieldPack butter hat shown");}catch(Exception e){Warn("Butter hat show",e);}
 }
 void RemoveButterHat(){if(butterHatObj!=null)U.Destroy(butterHatObj);butterHatObj=null;}
 void TickFoodUpdates(){
  if(s.butterHatWorn&&butterHatObj==null)ShowButterHat();
  else if(!s.butterHatWorn&&butterHatObj!=null)RemoveButterHat();
  TickPanCooking();
 }
 // Returns true when this Use was fully handled here.
 bool UseNewFood(Grid g,Item i){
  if(i==null||i.id<37||i.id>63)return false;
  if(i.id==46){
   g.items.Remove(i);Close();bool got=rng.NextDouble()<.05;
   if(got){GiveFoodReward(new Item(55){found=true});Save();Say("玉米里有5%的奇迹……你得到了一块黄油（可以戴在头上）！");}else{Save();Say("好像能吃…嚼完了，这次没有开出黄油。");}
   return true;
  }
  if(i.id==51){
   g.items.Remove(i);Close();bool got=rng.NextDouble()<.20;
   if(got){GiveFoodReward(new Item(55){found=true});Save();Say("看电影的快乐加成：你从爆米花里吃出了黄油（可以戴在头上）！");}else{Save();Say("爆米花吃完了，这次没有开出黄油。");}
   return true;
  }
  if(i.id==50){g.items.Remove(i);s.goldBlessCount+=5;Close();Save();Say("奶油蛋糕带来好运！接下来5个搜索容器都至少有1件金色物品。");return true;}
  if(i.id==52){g.items.Remove(i);s.blueBlessCount+=5;Close();Save();Say("水果圣代气势十足！接下来5个搜索容器的白色物品将变成随机蓝色物品。");return true;}
  if(i.id==53){g.items.Remove(i);s.fishFreeNext=true;Close();Save();Say("已打折！下一次购买观赏鱼只需0 Pt，购买一次后恢复。");return true;}
  if(i.id==54){g.items.Remove(i);Close();SpawnMatchaRewards();Save();Say("暴雪降临！3件随机紫色以上品质的物品落在了面前。");return true;}
  if(i.id==55){
   Close();
   if(s.butterHatWorn){RemoveButterHat();s.butterHatWorn=false;Say("摘下了黄油帽");}
   else{if(s.hatWorn){RemoveHat();s.hatWorn=false;}s.butterHatWorn=true;ShowButterHat();Say("和圣诞帽一样，黄油也可以戴在头上。");}
   Save();return true;
  }
  if(i.id==56){g.items.Remove(i);s.blueBlessCount++;Close();Save();Say(Item.UseTexts[i.id]);return true;}
  if(i.id==57){g.items.Remove(i);s.goldBlessCount++;Close();Save();Say(Item.UseTexts[i.id]);return true;}
  if(i.id==58){g.items.Remove(i);s.blueBlessCount+=3;s.goldBlessCount++;Close();Save();Say(Item.UseTexts[i.id]);return true;}
  if(i.id==59){g.items.Remove(i);s.purpleBlessCount+=3;Close();Save();Say(Item.UseTexts[i.id]);return true;}
  if(i.id==60){g.items.Remove(i);s.extraLootCount+=3;Close();Save();Say(Item.UseTexts[i.id]);return true;}
  if(i.id==61){
   g.items.Remove(i);Close();bool got=rng.NextDouble()<.35;
   if(got){GiveFoodReward(new Item(55){found=true});Save();Say("黄油给你加油！你得到了一块黄油（可以戴在头上）！");}
   else{Save();Say("黄油给你加油！可惜这次黄油没有剩下。");}
   return true;
  }
  if(i.id==62){
   g.items.Remove(i);Close();int won=SpawnOmuriceReward();Save();
   if(won>=0){Say(Item.UseTexts[i.id]);Plugin.Logger.LogInfo("FieldPack omurice spawned "+Item.Names[won]+" quality="+Item.Qualities[won]);}
   else Say("切开有惊喜……但这次惊喜没赶上。");
   return true;
  }
  if(i.id==63){g.items.Remove(i);s.goldBlessCount+=2;Close();Save();Say(Item.UseTexts[i.id]);return true;}
  return false;
 }
}
}
