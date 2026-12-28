using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using BepInEx.Logging;
using UnityEngine;
using System;
using System.IO;
using HarmonyLib;

namespace FieldPack {
[BepInPlugin(Id,"FieldPack","0.9.2.3")]
 public sealed class Plugin:BasePlugin {
  public const string Id="org.fieldpack.roshutsuh.inventory";
  internal static ManualLogSource Logger;
  internal static ConfigEntry<int> Toggle;
  internal static ConfigEntry<int> BackpackToggle;
   internal static ConfigEntry<string> FoodUnlockedIds;
  internal static Harmony Patches;
  internal static string Assets,Data;
  public override void Load(){
   Logger=Log;
   Assets=Path.GetDirectoryName(typeof(Plugin).Assembly.Location);
   if(string.IsNullOrEmpty(Assets)) Assets=Path.Combine(Paths.PluginPath,"FieldPack");
   Data=Path.Combine(Paths.ConfigPath,"FieldPack");
   Directory.CreateDirectory(Data);
   for(int i=0;i<7;i++)if(!File.Exists(Path.Combine(Assets,i+".mesh")))throw new FileNotFoundException("Missing FieldPack mesh "+i);
   for(int i=0;i<7;i++)if(!File.Exists(Path.Combine(Assets,i+".rgba")))throw new FileNotFoundException("Missing FieldPack UI texture "+i);
   if(!File.Exists(Path.Combine(Assets,"grid.rgba")))throw new FileNotFoundException("Missing FieldPack grid texture");
   if(!File.Exists(Path.Combine(Assets,"7.mesh")))throw new FileNotFoundException("Missing FieldPack display cabinet mesh");
   Toggle=Config.Bind("Controls","InventoryKey",27,"Windows virtual key. Default Esc = 27.");
   if(Toggle.Value==66){Toggle.Value=27;Config.Save();}
   BackpackToggle=Config.Bind("Controls","BackpackVisibleKey",71,"Windows virtual key to show/hide the equipped backpack model. G = 71.");
   FoodUnlockedIds=Config.Bind("Progress","FoodUnlockedIds","","Comma-separated food item ids unlocked by selling one found item of that kind at home.");
   Patches=new Harmony(Id);
   AddComponent<PackDriver>();
   Log.LogInfo("FieldPack IL2CPP driver registered");
  }
  public override bool Unload(){Patches.UnpatchSelf();if(PackDriver.Active!=null)UnityEngine.Object.Destroy(PackDriver.Active);return true;}
 }
 public sealed class PackDriver:MonoBehaviour {
  public PackDriver(IntPtr pointer):base(pointer){}
  internal static PackDriver Active;
  static Inventory session;
  int scene;
  public void Awake(){
   Active=this;
   try{session=new Inventory();session.Initialize();}catch(Exception ex){session=null;Plugin.Logger.LogError(ex);}
  }
  public void Update(){
   if(session==null)return;
   var current=UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex;
   if(current!=scene){scene=current;session.SceneChanged();}
   session.Tick();
  }
  public void LateUpdate(){session?.RenderModels();}
  public void OnGUI(){session?.Paint();}
  public void OnDestroy(){session?.SceneChanged();session=null;Active=null;}
 }
}
