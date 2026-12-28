using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using U=UnityEngine.Object;
using V=UnityEngine.Vector3;
using C=UnityEngine.Color;
namespace FieldPack {
public partial class Inventory {
 static Type Interop(string n)=>Assembly.Load("Il2CppInterop.Runtime").GetType("Il2CppInterop.Runtime."+n,true);
 static object Native(Type t)=>Interop("Il2CppType").GetMethod("From",new[]{typeof(Type)})?.Invoke(null,new object[]{t})??Interop("Il2CppType").GetMethods().First(m=>m.Name=="Of"&&m.IsGenericMethod&&m.GetParameters().Length==0).MakeGenericMethod(t).Invoke(null,null);
 static object Cast(object o,Type t)=>o==null?null:o.GetType().GetMethods().First(m=>m.Name=="Cast"&&m.IsGenericMethod).MakeGenericMethod(t).Invoke(o,null);

 readonly HashSet<string> warnings=new HashSet<string>();
 void Warn(string part,Exception e){if(warnings.Add(part))Plugin.Logger.LogWarning(part+" / "+e.GetBaseException());}
 readonly HashSet<MethodInfo> unavailable=new HashSet<MethodInfo>();
 Component Locate(){
 foreach(string name in new[]{"PlayerAppearance","PlayerActions"}){
 try{
 var type=Native(Game(name));
 foreach(var m in typeof(U).GetMethods(BindingFlags.Static|BindingFlags.Public)
 .Where(x=>x.Name=="FindObjectsOfType"&&!x.IsGenericMethod).OrderBy(x=>x.GetParameters().Length)){
 var args=m.GetParameters();
 if(unavailable.Contains(m)||args.Length<1||args.Length>2||args[0].ParameterType.Name!="Type"||args.Length==2&&args[1].ParameterType!=typeof(bool))continue;
 try{
 var array=m.Invoke(null,args.Length==1?new object[]{type}:new object[]{type,false});
 if(array==null)continue;
 var at=array.GetType();
 var count=Convert.ToInt32((at.GetProperty("Length")??at.GetProperty("Count")).GetValue(array));
 var idx=at.GetProperties().First(p=>p.Name=="Item"&&p.GetIndexParameters().Length==1);
 for(int j=0;j<count;j++){
 var value=idx.GetValue(array,new object[]{Convert.ChangeType(j,idx.GetIndexParameters()[0].ParameterType)});
 var found=(Component)Cast(value,typeof(Component));if(found!=null)return found;
 }
 break;
 }catch(Exception e){if(e.GetBaseException() is NotSupportedException)unavailable.Add(m);Warn("Player lookup "+m,e);}
 }
 }catch(Exception e){Warn(name,e);}
 }
 return null;}
 static Transform Bone(Transform t,params string[] names){
 var n=t.name.ToLowerInvariant().Replace("_","").Replace(".","").Replace(" ","");
 if(names.Any(x=>n.EndsWith(x)))return t;
 for(int k=0;k<t.childCount;k++){var a=Bone(t.GetChild(k),names);if(a!=null)return a;}return null;}
 static T Add<T>(GameObject go) where T:Component{
 var m=typeof(GameObject).GetMethods().First(x=>x.Name=="AddComponent"&&!x.IsGenericMethod&&x.GetParameters().Length==1&&x.GetParameters()[0].ParameterType.Name=="Type");
 return (T)Cast(m.Invoke(go,new[]{Native(typeof(T))}),typeof(T));}
 static void ArraySet(Mesh m,string name,Array data){
 var p=typeof(Mesh).GetProperty(name);object v=data;
 if(!p.PropertyType.IsArray)v=Activator.CreateInstance(p.PropertyType,new object[]{data});p.SetValue(m,v);}
  Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>();
   Texture2D Picture(string n){
   if(textures.TryGetValue(n,out var tex)&&tex!=null)return tex;
   // ImageConversion.LoadImage is broken in this IL2CPP interop build: every
   // overload bottoms out in a missing ReadOnlySpan<T>.GetPinnableReference().
   // Load our pre-converted raw RGBA32 files through the non-generic
   // Texture2D.LoadRawTextureData(byte[]) path instead.  Files are written
   // bottom-up for Unity and carry a little-endian int32 width + height.
   var data=File.ReadAllBytes(root+"/"+n+".rgba");
   if(data.Length<8)throw new InvalidDataException("FieldPack texture is empty: "+n);
   int w=BitConverter.ToInt32(data,0),h=BitConverter.ToInt32(data,4);
   int count=w*h*4;
   if(w<=0||h<=0||data.Length<8+count)throw new InvalidDataException("FieldPack texture is truncated: "+n);
   var pixels=new byte[count];Buffer.BlockCopy(data,8,pixels,0,count);
   tex=new Texture2D(w,h,TextureFormat.RGBA32,false,false);
   // The Il2CppStructArray overload dies inside interop's temporary Span<T>
   // wrapper (ObjectCollectedException).  Pin the byte[] ourselves and use
   // the simple native-pointer overload instead.
   var pin=GCHandle.Alloc(pixels,GCHandleType.Pinned);
   try{tex.LoadRawTextureData(pin.AddrOfPinnedObject(),count);}finally{pin.Free();}
   tex.Apply(false,false);
   tex.wrapMode=TextureWrapMode.Clamp;
   tex.filterMode=FilterMode.Bilinear;
   textures[n]=tex;return tex;}
 Dictionary<int,List<(Mesh,Material)>> models=new Dictionary<int,List<(Mesh,Material)>>();
  GameObject cabinetRoot,aquariumRoot,panRoot;readonly List<Renderer> aquariumHiddenDecor=new List<Renderer>();readonly List<GameObject> displayShown=new List<GameObject>();string displaySig="";
  // Render every item stored in the two 3x3 showcase grids on the physical
  // shelves.  The upper grid uses the high chamber and the lower grid uses
  // the chamber directly above the wooden base.  Items keep their normal
  // model scale unless needed to fit their allocated cells/tier.
  void SyncDisplayCabinet(){
   if(cabinetRoot==null){var anchor=world.FirstOrDefault(g=>g.item!=null&&g.item.id==7);if(anchor==null)return;cabinetRoot=anchor.obj;}
   var sig=new System.Text.StringBuilder();
   foreach(var g in new[]{s.displayUpper,s.displayLower}){
    sig.Append('|');foreach(var it in g.items.OrderBy(q=>q.y).ThenBy(q=>q.x))sig.Append(it.id).Append(':').Append(it.x).Append(':').Append(it.y).Append(':').Append(it.rot?'1':'0').Append(',');
   }
   string ns=sig.ToString();if(ns==displaySig)return;
   foreach(var o in displayShown)if(o!=null)o.SetActive(false);
   foreach(var o in displayShown)if(o!=null)U.Destroy(o);
   displayShown.Clear();displaySig=ns;
   RenderDisplayTier(s.displayUpper,1.638f);
   RenderDisplayTier(s.displayLower,0.890f);
  }
  void RenderDisplayTier(Grid g,float baseY){
   const float pitchX=0.30f,pitchZ=0.19f,maxH=0.69f;
   foreach(var it in g.items){
    var go=Model(it.id);if(go==null)continue;
    float minX=1e9f,minY=1e9f,minZ=1e9f,maxX=-1e9f,maxY=-1e9f,maxZ=-1e9f;
    foreach(var part in models[it.id]){var bb=part.Item1.bounds;minX=Math.Min(minX,bb.min.x);minY=Math.Min(minY,bb.min.y);minZ=Math.Min(minZ,bb.min.z);maxX=Math.Max(maxX,bb.max.x);maxY=Math.Max(maxY,bb.max.y);maxZ=Math.Max(maxZ,bb.max.z);}
    float nw=Math.Max(.001f,maxX-minX),nh=Math.Max(.001f,maxY-minY),nd=Math.Max(.001f,maxZ-minZ);
    float sc=Math.Min(1f,Math.Min((it.W*pitchX-.02f)/nw,Math.Min((it.H*pitchZ-.008f)/nd,maxH/nh)));
    float cx=(it.x+(it.W-1)*.5f-1f)*pitchX,cz=(it.y+(it.H-1)*.5f-1f)*pitchZ;
    go.transform.SetParent(cabinetRoot.transform,false);
    go.transform.localRotation=Quaternion.identity;
    go.transform.localScale=new V(sc,sc,sc);
    go.transform.localPosition=new V(cx-(minX+maxX)*.5f*sc,baseY-minY*sc,cz-(minZ+maxZ)*.5f*sc);
    go.name="DisplayItem_"+Item.Names[it.id]+"_"+it.x+"_"+it.y;
    if(it.id==99){var fs=SnapOf(it);if(fs!=null)CreateFigurineRoot(go,fs);}
    displayShown.Add(go);
   }
  }
 GameObject Model(int id){
 if(!models.TryGetValue(id,out var list)||list[0].Item1==null){
 list=new List<(Mesh,Material)>();
 using(var r=new BinaryReader(File.OpenRead(root+"/"+id+".mesh"))){
 while(r.BaseStream.Position<r.BaseStream.Length){
 var c=new C(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
 var v=new V[r.ReadInt32()];var f=new int[r.ReadInt32()];var uv=new Vector2[r.ReadInt32()/2];
 for(int j=0;j<v.Length;j++)v[j]=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
 for(int j=0;j<f.Length;j++)f[j]=r.ReadInt32();
 for(int j=0;j<uv.Length;j++)uv[j]=new Vector2(r.ReadSingle(),r.ReadSingle());
 var mesh=new Mesh();ArraySet(mesh,"vertices",v);ArraySet(mesh,"triangles",f);if(uv.Length>0)ArraySet(mesh,"uv",uv);mesh.RecalculateNormals();mesh.RecalculateBounds();
    Shader sh=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard")??Shader.Find("Sprites/Default")??Shader.Find("UI/Default");
    var mat=new Material(sh);bool transparent=c.a<0.995f;bool tankWaterSurface=false;
   if(id==100){
    if(transparent){
     // Soften each transparent layer for real-time alpha blending; Cycles'
     // refraction look cannot be reproduced by stacking heavy alpha panes.
     // The room-facing glass pane was blending as a milky blue-white veil
     // from the in-game camera while the other viewing side looked clear.
     // Keep only a whisper of glass tint; retain more of the water surface /
     // bubbles so the tank still reads as wet without washing out the plants.
     // Part19 is the thin top water sheet: RGB(.53,.84,.94), alpha.32,
     // y=.352-.356 spanning the whole tank. Previously every translucent part
     // was made whisper-thin, which also erased this surface in the bright
     // room. Give ONLY that sheet a readable cool-aqua tint / highlight.
     tankWaterSurface=c.a>.30f&&c.a<.34f&&c.r>.45f&&c.g>.78f&&c.b>.88f;
     if(tankWaterSurface)c=new C(.23f,.69f,.81f,.54f);
     else c.a=c.a<.20f?.025f:c.a<.24f?.12f:c.a<.30f?.17f:c.a<.38f?.20f:.30f;
    }else{
     // The imported linear foliage colours are very dark under the apartment's
     // ambient light after alpha-water tinting. Lift plant/wood albedo only.
     float gain=1f;if(c.g>c.r*1.3f&&c.g>c.b*1.25f)gain=1.6f;else if(c.r>c.g*1.6f&&c.r>c.b*1.6f)gain=1.25f;
     c=new C(Math.Min(1f,c.r*gain),Math.Min(1f,c.g*gain),Math.Min(1f,c.b*gain),c.a);
    }
   }
   mat.color=c;
  // Some delivered meshes contain mixed triangle winding (open shells/caps).
  // Render both faces so no item disappears when a camera looks at its inside.
  if(mat.HasProperty("_Cull"))mat.SetFloat("_Cull",0f);
   if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",c);
   if(transparent){
    // URP/Lit transparent glass: alpha blend + no depth write.  The mesh is
    // rendered as separate panes so URP can sort them back-to-front.
    mat.SetOverrideTag("RenderType","Transparent");
    if(mat.HasProperty("_Surface"))mat.SetFloat("_Surface",1f);
    if(mat.HasProperty("_Blend"))mat.SetFloat("_Blend",0f);
    if(mat.HasProperty("_SrcBlend"))mat.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
    if(mat.HasProperty("_DstBlend"))mat.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
    if(mat.HasProperty("_SrcBlendAlpha"))mat.SetFloat("_SrcBlendAlpha",(float)UnityEngine.Rendering.BlendMode.One);
    if(mat.HasProperty("_DstBlendAlpha"))mat.SetFloat("_DstBlendAlpha",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
    if(mat.HasProperty("_ZWrite"))mat.SetFloat("_ZWrite",0f);
    // Closed glass panes are boxes: draw only front faces to avoid four
    // overlapping alpha layers (front+back panes, both faces) looking milky.
    if(mat.HasProperty("_Cull"))mat.SetFloat("_Cull",2f);
    if(mat.HasProperty("_Metallic"))mat.SetFloat("_Metallic",0f);
    if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",0.92f);
     mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
     mat.DisableKeyword("_ALPHATEST_ON");
     mat.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent;
     if(tankWaterSurface){
      // The top sheet may wind either way. Draw both faces, no depth write,
      // slightly later than glass/water volume so its bright meniscus-like
      // sheen is actually visible from the player's above-front viewpoint.
      if(mat.HasProperty("_Cull"))mat.SetFloat("_Cull",0f);
      if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",.96f);
      mat.EnableKeyword("_EMISSION");
      if(mat.HasProperty("_EmissionColor"))mat.SetColor("_EmissionColor",new C(.035f,.20f,.245f)*.85f);
      mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
      mat.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent+25;
      Plugin.Logger.LogInfo("FieldPack aquarium water surface highlighted: aqua, alpha .54, double-sided, emissive sheen");
     }
   }else if(id==100){
    // Aquarium preview: keep imported colours, recover a little dielectric /
    // anodised-metal sheen and make the LED diffuser and touch ring glow.
    if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",0.42f);
    if(c.r<.03f&&c.g<.04f&&c.b<.05f){if(mat.HasProperty("_Metallic"))mat.SetFloat("_Metallic",.45f);if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",.58f);}
    bool led=c.r>.75f&&c.g>.82f&&c.b>.90f;bool touch=c.r<.10f&&c.g>.55f&&c.b>.62f;
    if(led||touch){
     mat.EnableKeyword("_EMISSION");
     C ec=touch?new C(.04f,.85f,1f):new C(.85f,.92f,1f);if(mat.HasProperty("_EmissionColor"))mat.SetColor("_EmissionColor",ec*1.6f);mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
    }
   }else if(id==101){
    if(c.g>c.b*1.6f){ // oiled walnut grip: lift the nearly-black exported colour a little
     c=new C(Math.Min(1f,c.r*1.7f),Math.Min(1f,c.g*1.65f),Math.Min(1f,c.b*1.6f),1f);mat.color=c;if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",c);if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",.34f);if(mat.HasProperty("_Metallic"))mat.SetFloat("_Metallic",0f);
    }else if(c.r>c.g*1.3f){if(mat.HasProperty("_Metallic"))mat.SetFloat("_Metallic",.76f);if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",.56f);
    }else{if(mat.HasProperty("_Metallic"))mat.SetFloat("_Metallic",.58f);if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",.50f);}
   }else if(id==7&&c.r>0.55f&&c.g>0.38f&&c.b>0.14f&&c.g/c.r>0.68f){
    // Opaque brass frame/inlays on the showcase (warm yellow metal).
    if(mat.HasProperty("_Metallic"))mat.SetFloat("_Metallic",0.68f);
    if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",0.62f);
   }
  var n=id+"_"+list.Count;
  if(File.Exists(root+"/"+n+".rgba")){
   var tex=Picture(n);
   // Textured model parts use the real albedo/label PNG, untinted.
   mat.color=C.white;
   if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",C.white);
   mat.mainTexture=tex;
   if(mat.HasProperty("_BaseMap"))mat.SetTexture("_BaseMap",tex);
   if(mat.HasProperty("_MainTex"))mat.SetTexture("_MainTex",tex);
  }
  // Realtime shadow-proof colour: URP Lit can still dim these imported objects
  // when a character shadow crosses the tank even with receiveShadows off.
  // Bake a modest portion of each object's own colour into Emission. It is
  // unaffected by shadow attenuation, so the hue stays green/coloured instead
  // of collapsing to grey; the remaining Lit term still supplies shading.
  if((id==100||id==240)&&!tankWaterSurface){
   if(mat.HasProperty("_EmissionColor")){
    float selfLight=transparent?.08f:.10f;
    mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",new C(c.r*selfLight,c.g*selfLight,c.b*selfLight,1f));mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
   }
  }else if(id>=200&&id<=238){
   if(mat.HasProperty("_EmissionColor")){
    const float selfLight=.12f;mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",new C(c.r*selfLight,c.g*selfLight,c.b*selfLight,1f));mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
   }
  }
  list.Add((mesh,mat));}}
  models[id]=list;Plugin.Logger.LogInfo("FieldPack model ready id="+id+" parts="+list.Count+" shader="+list[0].Item2.shader.name);}
 var go=new GameObject("FieldPack_"+id);
 foreach(var part in list){
   var child=new GameObject("part");child.transform.SetParent(go.transform,false);Add<MeshFilter>(child).sharedMesh=part.Item1;
   var mr=Add<MeshRenderer>(child);mr.sharedMaterial=part.Item2;
   // Aquarium: never let a character shadow darken/tint the glass, water
   // sheets or the bright planted scene. URP Lit transparent panes receiving a
   // shadow blended a grey veil over every plant/fish seen through them; opaque
   // decor likewise turned grey when overlapped. Keep the tank self-lit by the
   // room lights and ignore realtime received shadows for all its renderers.
   // Fish views (ids 200..238) also disable both flags when spawned below.
   if(id==100||id==240)mr.receiveShadows=false;
   // Transparent panes must not cast opaque-looking shadows into the display
  // chamber; otherwise coloured collectibles inside looked grey and dull.
   if(part.Item2.color.a<0.995f)mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  }
  if(id==100)Plugin.Logger.LogInfo("FieldPack aquarium renderers ignore received shadows to prevent grey shadow tint");
  if(id==240)Plugin.Logger.LogInfo("FieldPack aquarium rockery self-colour ready parts="+list.Count+" tris="+list.Sum(p=>p.Item1.triangles.Length/3));
 return go;}
 void Place(Item i,V p){
 if(NavMesh.SamplePosition(p,out var hit,1.8f,-1))p=hit.position;
 var go=Model(i.id);go.transform.position=p;world.Add(new Ground{item=i,obj=go});if(i.id==99){var fs=SnapOf(i);if(fs!=null)CreateFigurineRoot(go,fs);}}
  // The built-in glass display cabinet sits against the bedroom window wall
  // between the floor lamp and the bed (the position marked in 玻璃柜子添加位置.png).
  // Coordinates are in the apartment's world space; floor surface y=1.084.
  void EnsureDisplayCabinet(){
   if(world.Any(g=>g.item!=null&&g.item.id==7))return;
   var go=Model(7);
   go.transform.position=new V(0.40f,1.086f,13.80f);
   go.transform.rotation=Quaternion.Euler(0f,180f,0f);
   world.Add(new Ground{item=new Item(7),obj=go});cabinetRoot=go;displaySig="";
   Plugin.Logger.LogInfo("FieldPack display cabinet placed at "+go.transform.position+" rotation="+go.transform.rotation.eulerAngles);
  }
  void RestoreAquariumDecor(){foreach(var r in aquariumHiddenDecor)if(r!=null)r.enabled=true;aquariumHiddenDecor.Clear();}
  // Preview-only static aquarium on the console table with the anthurium vase.
  // It is deliberately NOT a Ground item: no title prompt, pickup, sale or save entry.
  void EnsureAquarium(){
   if(aquariumRoot!=null)return;
   var go=Model(100);if(go==null)return;
   go.name="FieldPack_Aquarium_68x40x40";
   go.transform.position=new V(0.63f,2.241f,9.672f);
   // Source Blender +Y is the equipment side (LED rear clip/filter) and the
   // converter maps it to Unity -Z.  Keep the default rotation here so the
   // lamp bracket is on the low-Z wall side; 180° put the lamp toward the room.
   go.transform.rotation=Quaternion.identity;
   aquariumRoot=go;
   foreach(var r in Resources.FindObjectsOfTypeAll<Renderer>()){
    if(r==null||!r.enabled||!r.gameObject.activeInHierarchy)continue;string n=r.name;
    if(n.Contains("SM_Vase_Glass_01")||n.Contains("SM_Flower_Anthurium")||n.Contains("SM_Frames_20x30")){r.enabled=false;aquariumHiddenDecor.Add(r);}
   }
  Plugin.Logger.LogInfo("FieldPack aquarium preview placed at "+go.transform.position+" rotation="+go.transform.rotation.eulerAngles+" hiddenDecor="+aquariumHiddenDecor.Count);
  AttachAquariumRockery();
  }
  void AttachAquariumRockery(){
   try{
    var rock=Model(240);if(rock==null)return;
    rock.name="FieldPack_Aquarium_SlateRockery";rock.transform.SetParent(aquariumRoot.transform,false);rock.transform.localPosition=V.zero;rock.transform.localRotation=Quaternion.identity;rock.transform.localScale=V.one;
    Plugin.Logger.LogInfo("FieldPack miniature slate rockery attached inside aquarium: parts="+models[240].Count+" tris="+models[240].Sum(p=>p.Item1.triangles.Length/3));
   }catch(Exception e){Warn("Aquarium rockery",e);}
  }
  void EnsurePanOnStove(){
   if(panRoot!=null)return;
   try{
    var go=Model(101);if(go==null)return;go.name="FieldPack_Skillet_OnGasRange";
    go.transform.position=new V(-2.08f,2.352f,7.45f);go.transform.rotation=Quaternion.identity;
    panRoot=go;Plugin.Logger.LogInfo("FieldPack self-built skillet placed on gas range at "+go.transform.position);
   }catch(Exception e){Warn("Pan placement",e);}
  }
  // Restore the up-to-20 items left on the apartment floor.  They live in the
  // FieldPack save slot; dropping a 21st removes the earliest dropped one.
  void EnsureHomeDrops(){
   if(s.homeDrops==null)return;
   foreach(var d in s.homeDrops){
    if(d.item==null||world.Any(g=>object.ReferenceEquals(g.item,d.item)))continue;
    var go=Model(d.item.id);go.transform.position=new V(d.x,d.y,d.z);world.Add(new Ground{item=d.item,obj=go});if(d.item.id==99){var fs=SnapOf(d.item);if(fs!=null)CreateFigurineRoot(go,fs);}
   }
  }
  // The apartment already contains a native retro fridge and a microwave on
  // top of it.  One invisible interaction anchor in front opens both together.
  void EnsureAppliances(){
   if(world.Any(g=>g.item!=null&&g.item.id==36))return;
   var go=new GameObject("FieldPack_Appliances");
   go.transform.position=new V(-1.95f,1.084f,8.24f);
   world.Add(new Ground{item=new Item(36),obj=go});
   Plugin.Logger.LogInfo("FieldPack kitchen appliances anchor placed at "+go.transform.position);
  }
 void Spawn(){
 int count=rng.Next(15,46);V start=player.transform.position;
 if(!NavMesh.SamplePosition(start,out var origin,5,-1)){Say("未找到导航网格，未生成容器");return;}
 // Scan the whole map on a coarse horizontal grid and, at each column, probe
 // the full vertical range in 2.5m bands.  Sampling only at the player's y
 // found ground-floor spots but missed upper storeys and rooftops entirely.
 // Only actual NavMesh hits are collected, so a bin can never sit in mid-air.
 // A random order over the hit set gives area-shaped coverage across streets,
 // isolated rooms, second/third floors and rooftops without path restrictions.
 const float mapRadius=420f,gridStep=4f,verticalStep=2.5f,verticalMin=-2.5f,verticalMax=62.5f;
 var candidates=new List<V>();
 int cols=(int)(2f*mapRadius/gridStep)+1;
 for(int ix=0;ix<cols;ix++){
  float dx=-mapRadius+ix*gridStep;
  for(int iz=0;iz<cols;iz++){
   float dz=-mapRadius+iz*gridStep;
   for(float dy=verticalMin;dy<=verticalMax;dy+=verticalStep){
    V probe=new V(start.x+dx,start.y+dy,start.z+dz);
    if(NavMesh.SamplePosition(probe,out var h,1.5f,-1))candidates.Add(h.position);
   }
  }
 }
 for(int i=candidates.Count-1;i>0;i--){int j=rng.Next(i+1);var tmp=candidates[i];candidates[i]=candidates[j];candidates[j]=tmp;}
 foreach(V hp in candidates){
  if(world.Count>=count)break;
  if(V.Distance(hp,start)<1.4f||world.Any(g=>V.Distance(g.obj.transform.position,hp)<1.5f))continue;
  var bin=new Item(5);int n=RollLootCount();
  for(int q=0;q<n;q++){
   int lootId=RollLootId();
   var it=new Item(lootId){hidden=true};if(!bin.inside.Pack(it))bin.inside.Pack(new Item(0){hidden=true});
  }
  Place(bin,hp);
 }
 Plugin.Logger.LogInfo("FieldPack spawn bins="+world.Count+" target="+count+" candidates="+candidates.Count+" mapRadius="+mapRadius);
  Say("可搜索垃圾桶 × "+world.Count);}
  static readonly string[] TierNames={"白色","蓝色","紫色","金色","红色","彩色"};
  static readonly double[] TierWeights={60.5,30.75,5.5,1.75,1.3,.2};
  bool OwnsId(int target){
   if(OwnsIn(s.pocket,target)||OwnsIn(s.hand,target)||OwnsIn(s.gear,target)||OwnsIn(s.fridge,target)||OwnsIn(s.displayUpper,target)||OwnsIn(s.displayLower,target))return true;
   if(s.heating!=null&&(s.heating.id==target||OwnsIn(s.heating.inside,target)))return true;
   if(s.homeDrops!=null)foreach(var d in s.homeDrops)if(d.item!=null&&(d.item.id==target||OwnsIn(d.item.inside,target)))return true;
   return false;
  }
  bool OwnsIn(Grid g,int target){if(g==null)return false;foreach(var it in g.items){if(it.id==target||OwnsIn(it.inside,target))return true;}return false;}
  bool IsSearchItem(int id)=>id>=0&&id<Item.Names.Length&&(id<=35||(id>=42&&id<=48)||(id>=50&&id<=54)||(id>=56&&id<=63)||id==99);
  double LootWeight(int id){
   if(id==99)return .2; // figurine pedestal: one fifth of the weight of each other gold-tier item
   if(id==51&&inCinemaMap)return 3.0; // movie popcorn is substantially easier to find in the cinema map
   if(id!=17&&id!=18)return 1.0;
   bool hasPot=OwnsId(17),hasWater=OwnsId(18);
   if(hasPot&&hasWater)return .025;
   if(hasWater)return id==17?.09:.01; // owning the watering can shifts kettle weight to flowerpots
   if(hasPot)return id==18?.09:.01;
   return .05;
  }
  int RollLootId(){
   double tr=rng.NextDouble()*100,acc=0;string q=TierNames[TierNames.Length-1];
   for(int t=0;t<TierNames.Length;t++){acc+=TierWeights[t];if(tr<acc){q=TierNames[t];break;}}
   var pool=new List<int>();double total=0;
   for(int id=0;id<Item.Names.Length;id++)if(IsSearchItem(id)&&Item.Qualities[id]==q){pool.Add(id);total+=AdjustedLootWeight(id);}
   double rr=rng.NextDouble()*total;foreach(int id in pool){rr-=AdjustedLootWeight(id);if(rr<=0)return id;}return pool[pool.Count-1];
  }
  // Area-wide rarity rule: larger items are rarer even in the same quality tier.
  // A 1x1 keeps its base weight; 1x2 gets 1/2, 2x2 gets 1/4, 1x4 gets 1/4, 3x2 gets 1/6, 3x3 gets 1/9.
  double AdjustedLootWeight(int id)=>LootWeight(id)/Math.Max(1,Item.BaseW[id]*Item.BaseH[id]);
  int RollLootOfTier(string quality,int maxArea=999,int maxW=999,int maxH=999,int rotation=0,bool exactArea=false){
   var pool=new List<int>();double total=0;
   for(int id=0;id<Item.Names.Length;id++)if(IsSearchItem(id)&&Item.Qualities[id]==quality){int area=Item.BaseW[id]*Item.BaseH[id];int iw=rotation!=0?Item.BaseH[id]:Item.BaseW[id];int ih=rotation!=0?Item.BaseW[id]:Item.BaseH[id];if((exactArea?area!=maxArea:area>maxArea)||iw>maxW||ih>maxH)continue;pool.Add(id);total+=AdjustedLootWeight(id);}
   if(pool.Count==0)return -1;double rr=rng.NextDouble()*total;foreach(int id in pool){rr-=AdjustedLootWeight(id);if(rr<=0)return id;}return pool[pool.Count-1];
  }
  int RollLootCount(){
  // Exact requested distribution: 1:5%,2:5%,3:10%,4:30%,5:30%,6:10%,7:5%,8:5%.
  int roll=rng.Next(100),acc=0;int[] counts={1,2,3,4,5,6,7,8};int[] weights={5,5,10,30,30,10,5,5};
  for(int i=0;i<counts.Length;i++){acc+=weights[i];if(roll<acc)return counts[i];}
  return 4;}
 public void RenderModels(){
 if(!ready||player==null)return;
  if(home)SyncDisplayCabinet();
   var i=selectedHand?s.hand.items.FirstOrDefault():null;
   // Once the festive hat is actually worn on the head, do not also draw the
   // copy held in the hand (the item itself stays in the inventory).
   if(s.hatWorn&&i!=null&&i.id==31)i=null;
   // Same rule for the self-built butter hat: wearing it puts the copy on the
   // head, not simultaneously in the palm. The inventory item is unchanged.
   if(s.butterHatWorn&&i!=null&&i.id==55)i=null;
   if(i!=shown){if(held!=null)U.Destroy(held);held=i==null?null:Model(i.id);shown=i;loggedHeld=false;if(i!=null)Plugin.Logger.LogInfo("FieldPack held model id="+i.id+" palm="+(palm!=null?palm.name:"<none>")+" head="+(head!=null?head.name:"<none>"));}
  var t=player.transform;
  if(held!=null){
  // Use the palm BONE for position, but keep the prop upright in player space.
  // Humanoid bone rotations are arbitrary (Hand.R points its Y down the arm),
  // so copying palm.rotation laid bottles along the forearm and buried bags in
  // the body.  t.rotation also matches the existing drinking tilt animation.
  var anchor=palm!=null?palm.position:t.position+t.forward*.36f+new V(0,1.35f,0);
   float[] heights={.125f,.130f,.389f,.535f,.6885f,.902f,1.1013f,.6f,1.1013f,
    .61f,.40f,.1272f,.25f,.18f,.24f,.18f,.066f,.1719f,.2506f,.17f,.0566f,.123f,.0367f,.1104f,.0698f,.1008f,.0331f,.24f,.17f,.0983f,.52f,.2613f,.16f,.15f,.101f,.11f,.2f};
  // Horizontal offsets for carried bags/trash: ~half their widest span so
  // the top handle reaches the palm instead of floating a few cm outside it.
  float[] outs={.025f,.040f,.155f,.210f,.260f,.250f,.095f};
   int itemId=Math.Max(0,Math.Min(heights.Length-1,i.id));
  bool carried=i.inside!=null||i.id==5;
  float h=heights[itemId];
  var up=new V(0,1,0);
  V pos;Quaternion heldRot=t.rotation;
  if(carried){
   // Bags/trash are carried by their top handle, hanging below the hand.
   pos=anchor+t.right*outs[itemId]+t.forward*.045f-up*(h-.065f);
  }else{
   // Small props sit inside the curled fingers (not high on the wrist):
   // shift from wrist toward the fingers along the Hand.R bone, outward
   // enough to clear the long skirt, and a little toward the third-person camera.
   var center=anchor-t.right*.055f+t.forward*.015f;
   // Upright orientation looking toward the third-person camera.
   var uprightRot=t.rotation*Quaternion.Euler(0,180f,0);
   if(itemId==0&&palm!=null){
    // Cola is held sideways: its top end points along Hand.R toward the
    // thumb/index-finger grip.  The original upright label orientation is
    // kept as the roll reference before rotating the can axis onto the hand.
    var handAxis=palm.up.normalized;
    // Final nudge: one centimetre lower than the user-approved horizontal
    // pose to clear the slight wrist/cuff intersection.
    center=anchor-t.right*.055f+t.forward*.015f+handAxis*.040f-up*.012f;
    heldRot=Quaternion.FromToRotation(up,handAxis)*uprightRot;
    pos=center-heldRot*up*(h*.5f);
   }else if(itemId==6&&palm!=null){
    // The ultra-long carrot is held upright beside the hand.  Keep it just
    // outside the arm so the orange root and tall leafy crown stay visible.
    center=anchor+t.right*.105f+t.forward*.045f+up*.020f;
    heldRot=t.rotation*Quaternion.Euler(0,180f,0);
    pos=center-heldRot*up*(h*.50f);
   }else if(i.id==99&&palm!=null){
    // Hold the pedestal/figurine clearly beside the fingers so the original
    // character's hand/arm does not hide the walnut base.
    center=anchor+t.right*.165f+t.forward*.055f+up*.025f;
    heldRot=t.rotation*Quaternion.Euler(0,180f,0);
    pos=center-heldRot*up*(h*.50f);
   }else if(i.id==47&&palm!=null){
    // Horror-banana is a 38cm-wide U-shaped prop (model origin bottom-centre),
    // not an upright 20cm bottle. The generic upright-centre fit made it hover
    // across the hips. Grip its brown stalk (local +X end at about .170,.158,0)
    // directly in the right palm. Roll 45 degrees around the stem so its long
    // U-curve hangs vertically DOWN beside/outside the right thigh instead of
    // sticking sideways like a tail. A small forward nudge keeps the stalk at
    // the fingers/cuff rather than buried inside the skirt.
    heldRot=t.rotation*Quaternion.Euler(0f,180f,0f)*Quaternion.Euler(0f,0f,45f);
    var grip=anchor+t.forward*.045f+t.right*.025f+up*.006f;
    pos=grip-heldRot*new V(.170f,.158f,0f);
   }else{
    if(palm!=null)center+=palm.up*.115f;
    pos=center-up*(h*.5f);
    heldRot=uprightRot;
   }
  }
  held.transform.rotation=heldRot;
  held.transform.position=pos;
  FigSnapshot heldFig=i!=null&&i.id==99?SnapOf(i):null;
  if(heldFig!=null){string fuid=EnsureUid(i);if(figRoot==null||figBuiltUid!=fuid||figBuiltVersion!=heldFig.version)BuildFigurine(held,heldFig,fuid);}else if(figRoot!=null){U.Destroy(figRoot);figRoot=null;figBuiltUid=null;figBuiltVersion=-1;}
  if(!loggedHeld){loggedHeld=true;Plugin.Logger.LogInfo("FieldPack held attach id="+itemId+" heldPos="+held.transform.position+" palmPos="+(palm!=null?palm.position.ToString():"<none>")+" playerPos="+t.position+" playerFwd="+t.forward+" right="+t.right+" upright="+held.transform.up);}}
  var bag=s.gear.items.FirstOrDefault();var want=wornVisible?bag:null;if(want!=equipped){if(worn!=null)U.Destroy(worn);worn=want==null?null:Model(want.id);equipped=want;}
 // Backpacks were facing backwards on the character: turn them 180 degrees so
 // the shoulder-strap side touches the back and the zip/front faces outward.
 if(worn!=null){
  float dy=equipped.id==3?-.05f:equipped.id==4?-.11f:0f;
  worn.transform.position=t.position-t.forward*.22f+new V(0,1.02f+dy,0);
  worn.transform.rotation=t.rotation*Quaternion.Euler(0,180f,0);
 }
 }
}}
