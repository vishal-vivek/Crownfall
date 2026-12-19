using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Crownfall.Presentation;
using UnityEngine.Playables;
public static partial class MedievalFinalIntegration {
 const string Root="Assets/_Crownfall/Art/Medieval";
 const string Output="Assets/_Crownfall/GeneratedMedieval24";
 static string[] paths;
 static List<string> notes=new List<string>();
 static readonly System.Text.RegularExpressions.Regex Stage = new System.Text.RegularExpressions.Regex(@"_Stage\d+$");
 static bool NativeSet(string path) => path.Contains("/AnimalsCavalry/") || path.Contains("/RestrictedLocal/");
 static string Category(string path){
 if(path.Contains("/CivilianActivities/"))return "Civilian activities";
 if(path.Contains("/Cavalry/"))return "Mounted cavalry";
 if(NativeSet(path))return "Animals";
 if(path.Contains("/Characters/"))return path.Contains("Villager")?"Villagers":"Military";
 if(Path.GetFileName(path).StartsWith("ACC_"))return "Accessories";
 if(Path.GetFileName(path).StartsWith("CF_Reusable_"))return "Banners";
 return path.Substring(Root.Length+1).Replace("BulkLibrary/","").Split('/')[0];
 }
 static string Find(string part){return paths.FirstOrDefault(x=>x.EndsWith("/"+part+".fbx",StringComparison.OrdinalIgnoreCase));}
 static AnimationClip[] Clips(string p){return AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToArray();}
 static void Attach(GameObject o,string id,bool left){
 var p=Find(id); if(p==null){notes.Add("Missing equipment "+id);return;}
 var a=o.GetComponentInChildren<Animator>();if(a==null||!a.isHuman)return;
 if(!a.avatar||!a.avatar.isValid)return;
 var hand=a.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);if(hand==null)return;
 var socketName=left?"Equipment_Left":"Equipment_Right";
 var socket=hand.Find(socketName);
 if(!socket){socket=new GameObject(socketName).transform;socket.SetParent(hand,false);}
 var item=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(p));
 item.transform.SetParent(socket,false);item.transform.localPosition=Vector3.zero;item.transform.localRotation=Quaternion.identity;
 }
 static string[] Controller(GameObject o,string id,IEnumerable<(string name,AnimationClip clip)> clips){
 var list=clips.Where(c=>c.clip&&!c.clip.legacy).Distinct().ToArray();if(list.Length==0)return Array.Empty<string>();
 var a=o.GetComponent<Animator>();if(a==null)a=o.AddComponent<Animator>();
 var path=Output+"/Controllers/"+id+".controller";
 var c=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
 if(!c)c=AnimatorController.CreateAnimatorControllerAtPath(path);
 var sm=c.layers[0].stateMachine;
 var states=new Dictionary<string,AnimatorState>();
 foreach(var (label,clip) in list){
 if(clip.humanMotion&&!a.isHuman){notes.Add("Missing humanoid avatar: "+id+"/"+label);continue;}
 if(!clip.humanMotion){
 var missing=AnimationUtility.GetCurveBindings(clip).Concat(AnimationUtility.GetObjectReferenceCurveBindings(clip))
 .Select(b=>b.path).Distinct().Where(p=>p.Length>0&&a.transform.Find(p)==null).ToArray();
 if(missing.Length>0){notes.Add("Incompatible animation paths: "+id+"/"+label+" "+string.Join(", ",missing.Take(4)));continue;}
 }
 var stem=System.Text.RegularExpressions.Regex.Replace(label, @"[^a-zA-Z0-9_]", "_");
 if(string.IsNullOrEmpty(stem))stem="Animation";
 var name=stem;
 for(int i=2;states.ContainsKey(name);i++)name=stem+"_"+i;
 var st=sm.states.Select(s=>s.state).FirstOrDefault(s=>s.name==name);
 if(!st)st=sm.AddState(name);
 st.motion=clip;EditorUtility.SetDirty(st);states.Add(name,st);
 }
 foreach(var child in sm.states.Where(s=>!states.ContainsValue(s.state)).ToArray()){
 sm.RemoveState(child.state);UnityEngine.Object.DestroyImmediate(child.state,true);
 }
 sm.defaultState=states.TryGetValue("Idle",out var idle)||states.TryGetValue("Packed_Idle",out idle)?idle:states.Values.FirstOrDefault();
 EditorUtility.SetDirty(sm);EditorUtility.SetDirty(c);
 a.runtimeAnimatorController=states.Count>0?c:null;a.applyRootMotion=false;
 return states.Keys.ToArray();
 }
 static string MilitaryFamily(string id){if(id.Contains("Spearman"))return "Spearman";if(id.Contains("Archer")||id.Contains("Longbow"))return "Archer";if(id.Contains("RoyalGuard"))return "RoyalGuard";if(id.Contains("Swordsman")||id.Contains("Militia"))return "Swordsman";return null;}
 static void Equipment(GameObject o,string id){
 if(id.Contains("Villager"))return;
 if(id.Contains("Crossbow"))Attach(o,"WPN_009_Crossbow",true);
 else if(id.Contains("Longbow"))Attach(o,"WPN_008_LongBow",true);
 else if(id.Contains("Archer"))Attach(o,"WPN_007_ShortBow",true);
 else if(id.Contains("Pikeman"))Attach(o,"WPN_005_Pike",false);
 else if(id.Contains("Spearman"))Attach(o,"WPN_004_Spear",false);
 else if(id.Contains("RoyalGuard"))Attach(o,"WPN_003_GreatSword",false);
 else if(id.Contains("Cavalry"))Attach(o,"WPN_006_Lance",false);
 else {Attach(o,"WPN_001_ShortSword",false);Attach(o,"SHD_001_RoundShield",true);}
 }

 const string Production=@"D:\Projects\Crownfall_Assets\Production";
 const string HorseFolder=Root+"/RestrictedLocal/RecoveredHorse";
 [Serializable] class SiegeProfile {public int source_frame_start,source_frame_end;public SiegeClip[] clips;}
 [Serializable] class SiegeClip {public string name;public int start,end;public bool loop;}
 [Serializable] class Glb {public GlbImage[] images;public GlbView[] bufferViews;}
 [Serializable] class GlbImage {public int bufferView;public string name,mimeType;}
 [Serializable] class GlbView {public int byteOffset,byteLength;}
 [Serializable] class ActivityProfiles {public ActivityProfile[] activities;}
 [Serializable] class ActivityProfile {public string activity,equipment,attachment;}

 static Dictionary<string,ActivityProfile> LoadActivities(){
 const string path=Production+@"/MasterLibrary/Crownfall_MedievalAssets_Expanded_20261217_135742/Dependencies/CivilianActivities/ActivityAnimationProfiles.json";
 if(!File.Exists(path))return new Dictionary<string,ActivityProfile>();
 return JsonUtility.FromJson<ActivityProfiles>("{\"activities\":"+File.ReadAllText(path)+"}").activities
 .ToDictionary(p=>p.activity,StringComparer.Ordinal);
 }

 static void RebindBasket(GameObject visual,AnimationClip clip,string id){
 if(!clip)return;
 var original=visual.GetComponentsInChildren<MeshRenderer>(true)
 .SingleOrDefault(r=>r.name.StartsWith("ACC_003_Basket",StringComparison.Ordinal));
 var left=visual.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name.Split(':').Last()=="LeftHand");
 if(!original||!left){notes.Add("Missing basket socket or left hand: "+id);return;}
 var probe=UnityEngine.Object.Instantiate(visual);
 try{
 var propPath=AnimationUtility.CalculateTransformPath(original.transform,visual.transform);
 var handPath=AnimationUtility.CalculateTransformPath(left,visual.transform);
 clip.SampleAnimation(probe,0);
 var sampledHand=probe.transform.Find(handPath);
 var sampledProp=probe.transform.Find(propPath);
 var relative=sampledHand.worldToLocalMatrix*sampledProp.localToWorldMatrix;
 var attached=UnityEngine.Object.Instantiate(original.gameObject,left,false);
 attached.name=original.name+"_HandAttachment";
 attached.transform.localPosition=relative.GetColumn(3);
 attached.transform.localRotation=Quaternion.LookRotation(relative.GetColumn(2),relative.GetColumn(1));
 attached.transform.localScale=new Vector3(relative.GetColumn(0).magnitude,relative.GetColumn(1).magnitude,relative.GetColumn(2).magnitude);
 original.enabled=false;
 notes.Add("Bound basket to profiled left hand: "+id);
 }finally{UnityEngine.Object.DestroyImmediate(probe);}
 }

 static IEnumerable<(string name,AnimationClip clip)> MountedMotions(GameObject visual,string idlePath){
 const string clipFolder=Output+"/Controllers/MountedMotions";
 var weapons=new Dictionary<string,GameObject>();
 foreach(var (state,gripName) in new[]{("LanceAttack","CF_MountedLance_Grip"),("SwordAttack","CF_MountedSword_Grip")}){
 var path=paths.FirstOrDefault(p=>p==Path.GetDirectoryName(idlePath).Replace('\\','/')+"/"+state+".fbx");
 var model=path==null?null:AssetDatabase.LoadAssetAtPath<GameObject>(path);
 var source=model?model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==gripName):null;
 var hand=source?visual.transform.Find(AnimationUtility.CalculateTransformPath(source.parent,model.transform)):null;
 if(!hand){notes.Add("Mounted attack grip not found: "+state);continue;}
 var weapon=UnityEngine.Object.Instantiate(source.gameObject,hand,false);
 weapon.name=gripName;weapons.Add(state,weapon);
 foreach(var renderer in weapon.GetComponentsInChildren<MeshRenderer>(true))renderer.enabled=false;
 }
 Directory.CreateDirectory(clipFolder);
 AssetDatabase.Refresh();
 var directory=Path.GetDirectoryName(idlePath);
 foreach(var sourcePath in paths.Where(p=>Path.GetDirectoryName(p)==directory)){
 var state=Path.GetFileNameWithoutExtension(sourcePath);
 if(state.EndsWith("Attack")&&!weapons.ContainsKey(state))continue;
 var source=Clips(sourcePath).FirstOrDefault();
 if(!source)continue;
 var path=clipFolder+"/"+state+".anim";
 var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
 if(!clip){clip=UnityEngine.Object.Instantiate(source);AssetDatabase.CreateAsset(clip,path);}
 else EditorUtility.CopySerialized(source,clip);
 clip.name=state;
 foreach(var weapon in weapons){
 foreach(var renderer in weapon.Value.GetComponentsInChildren<MeshRenderer>(true)){
 var binding=EditorCurveBinding.FloatCurve(
 AnimationUtility.CalculateTransformPath(renderer.transform,visual.transform),typeof(MeshRenderer),"m_Enabled");
 AnimationUtility.SetEditorCurve(clip,binding,AnimationCurve.Constant(0,clip.length,state==weapon.Key?1:0));
 }
 }
 EditorUtility.SetDirty(clip);
 yield return (state,clip);
 }
 }

 static void PrepareImports(){
 foreach(var path in paths){
 bool native=NativeSet(path)||path.Contains("/CivilianActivities/")||path.Contains("/NativeAnimations/");
 bool trebuchet=Path.GetFileNameWithoutExtension(path)=="SGE_004_Trebuchet";
 if(!native&&!trebuchet)continue;
 var importer=(ModelImporter)AssetImporter.GetAtPath(path);
 bool changed=false;
 if(importer.animationType!=ModelImporterAnimationType.Generic||!importer.importAnimation||importer.optimizeGameObjects){
 importer.animationType=ModelImporterAnimationType.Generic;importer.importAnimation=true;importer.optimizeGameObjects=false;
 importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;changed=true;
 }
 if(trebuchet){
 const string profilePath=Production+@"/MasterLibrary/Crownfall_MedievalAssets_Expanded_20261217_135742/Dependencies/SiegeNaval/FBX/SGE_004_Trebuchet/AnimationProfile.json";
 var take=importer.defaultClipAnimations.OrderByDescending(c=>c.lastFrame-c.firstFrame).FirstOrDefault();
 if(take!=null&&File.Exists(profilePath)){
 var profile=JsonUtility.FromJson<SiegeProfile>(File.ReadAllText(profilePath));
 float scale=(take.lastFrame-take.firstFrame)/(profile.source_frame_end-profile.source_frame_start);
 var clips=profile.clips.Select(c=>new ModelImporterClipAnimation{
 name=c.name,takeName=take.takeName,loopTime=c.loop,
 firstFrame=take.firstFrame+(c.start-profile.source_frame_start)*scale,
 lastFrame=take.firstFrame+(Mathf.Max(c.start+1,c.end)-profile.source_frame_start)*scale
 }).ToArray();
 if(!importer.clipAnimations.Select(c=>(c.name,c.firstFrame,c.lastFrame,c.loopTime))
 .SequenceEqual(clips.Select(c=>(c.name,c.firstFrame,c.lastFrame,c.loopTime)))){
 importer.clipAnimations=clips;changed=true;
 }
 }else notes.Add("Trebuchet take or source profile missing.");
 }
 if(changed)importer.SaveAndReimport();
 }
 }

 static bool HasAlbedo(Material m)=>m&&m.HasProperty("_BaseMap")&&m.GetTexture("_BaseMap");

 static Material RecoverHorse(){
 const string source=Production+@"/Animals/Sources/ANI_001_Warhorse/Warhorse_Lite/Warhorse_Lite.glb";
 if(!File.Exists(source)||!AssetDatabase.IsValidFolder(Root+"/RestrictedLocal")){
 notes.Add("Local licensed horse source unavailable.");return null;
 }
 try{
 var bytes=File.ReadAllBytes(source);
 int jsonLength=BitConverter.ToInt32(bytes,12), binStart=28+jsonLength;
 var glb=JsonUtility.FromJson<Glb>(System.Text.Encoding.UTF8.GetString(bytes,20,jsonLength));
 Directory.CreateDirectory(HorseFolder);
 string Extract(string name){
 var image=glb.images.Single(i=>i.name==name);var view=glb.bufferViews[image.bufferView];
 var data=new byte[view.byteLength];Buffer.BlockCopy(bytes,binStart+view.byteOffset,data,0,data.Length);
 var path=HorseFolder+"/"+name+(image.mimeType=="image/png"?".png":".jpg");
 WriteIfChanged(path,data);return path;
 }
 var albedoPath=Extract("Warhorse_BaseColor");
 var normalPath=Extract("Warhorse_Normal");
 var packedPath=HorseFolder+"/Warhorse_MetallicSmoothness.png";
 var roughness=glb.images.Single(i=>i.name=="Warhorse_MetalRough");
 var roughView=glb.bufferViews[roughness.bufferView];
 var roughBytes=new byte[roughView.byteLength];Buffer.BlockCopy(bytes,binStart+roughView.byteOffset,roughBytes,0,roughBytes.Length);
 var texture=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
 try{
 if(!texture.LoadImage(roughBytes))throw new InvalidDataException("Unable to decode original metallic/roughness.");
 // glTF stores metallic in blue and roughness in green; URP uses red and smoothness in alpha.
 var pixels=texture.GetPixels32();
 for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(pixels[i].b,0,0,(byte)(255-pixels[i].g));
 texture.SetPixels32(pixels);texture.Apply();
 WriteIfChanged(packedPath,texture.EncodeToPNG());
 }finally{UnityEngine.Object.DestroyImmediate(texture);}
 AssetDatabase.Refresh();
 var normal=(TextureImporter)AssetImporter.GetAtPath(normalPath);
 if(normal.textureType!=TextureImporterType.NormalMap){normal.textureType=TextureImporterType.NormalMap;normal.SaveAndReimport();}
 var packed=(TextureImporter)AssetImporter.GetAtPath(packedPath);
 if(packed.sRGBTexture){packed.sRGBTexture=false;packed.SaveAndReimport();}
 var materialPath=HorseFolder+"/Warhorse.mat";
 var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
 if(!material){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,materialPath);}
 material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath));
 material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
 material.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(packedPath));
 material.SetFloat("_Smoothness",1);material.SetFloat("_Cull",0);
 material.EnableKeyword("_NORMALMAP");material.EnableKeyword("_METALLICSPECGLOSSMAP");
 EditorUtility.SetDirty(material);return material;
 }catch(Exception e){notes.Add("Horse texture recovery failed: "+e);return null;}
 }

 static void WriteIfChanged(string path,byte[] bytes){
 if(!File.Exists(path)||!File.ReadAllBytes(path).SequenceEqual(bytes))File.WriteAllBytes(path,bytes);
 }

 static void RepairVisual(GameObject visual,Transform grounding,string path,string id,string category,
 Dictionary<string,Material> shared,Material horse,Material rider){
 var renderers=visual.GetComponentsInChildren<Renderer>(true);
 foreach(var renderer in renderers){
 var materials=renderer.sharedMaterials;
 for(int i=0;i<materials.Length;i++){
 var material=materials[i];
 if(!material){notes.Add("Empty material slot: "+id+"/"+renderer.name);continue;}
 var name=System.Text.RegularExpressions.Regex.Replace(material.name,@"\.\d{3}$","");
 if(shared.TryGetValue(name,out var canonical))materials[i]=canonical;
 else if(path.Contains("/RestrictedLocal/")&&name=="Warhorse"&&horse)materials[i]=horse;
 else if(category=="Mounted cavalry"&&name=="CHR_012_LightCavalryRider_Material"&&rider)materials[i]=rider;
 else if(!HasAlbedo(material)&&(!material.HasProperty("_BaseColor")||
 material.GetColor("_BaseColor").maxColorComponent>=.98f))
 notes.Add("Review untextured material: "+id+"/"+renderer.name+"/"+material.name);
 }
 if(!materials.SequenceEqual(renderer.sharedMaterials))renderer.sharedMaterials=materials;
 }
 var skins=renderers.OfType<SkinnedMeshRenderer>().Where(r=>r.enabled&&r.sharedMesh).ToArray();
 // The mounted source contains a retained unrigged copy named Warhorse_Lite.
 var mountedSkin=skins.FirstOrDefault(r=>r.name=="Warhorse_Lite.001"&&r.bones.Length>0);
 if(path.Contains("/RestrictedLocal/")&&mountedSkin){
 foreach(var copy in renderers.Where(r=>r.name=="Warhorse_Lite"&&r!=mountedSkin&&
 (!(r is SkinnedMeshRenderer s)||s.bones.Length==0))){
 copy.enabled=false;notes.Add("Disabled unrigged horse copy: "+id+"/"+copy.name);
 }
 }
 for(int i=0;i<skins.Length;i++)
 for(int j=0;j<i;j++){
 var a=skins[i];var b=skins[j];
 if(!a.enabled||!b.enabled||a.sharedMesh!=b.sharedMesh||a.rootBone!=b.rootBone||
 a.transform.localToWorldMatrix!=b.transform.localToWorldMatrix||!a.bones.SequenceEqual(b.bones)||
 !a.sharedMaterials.SequenceEqual(b.sharedMaterials))continue;
 a.enabled=false;notes.Add("Disabled exact skinned overlap: "+id+"/"+a.name);break;
 }
 if(category=="Naval"||id.StartsWith("CF_Reusable_")||id.Contains("FreshwaterFish"))return;
 // Sample a disposable instance so the FBX bind pose and prefab hierarchy stay untouched.
 // Some authored takes bake a different vertical origin than the static model.
 var animator=visual.GetComponent<Animator>();
 var controller=animator?animator.runtimeAnimatorController as AnimatorController:null;
 var reference=controller?controller.layers[0].stateMachine.defaultState?.motion as AnimationClip:null;
 if(reference){
 var probe=UnityEngine.Object.Instantiate(visual);
 try{
 var heights=new List<float>();
 foreach(float phase in new[]{0f,.25f,.5f,.75f}){
 reference.SampleAnimation(probe,reference.length*phase);
 var ground=GroundHeight(probe,UseSkinContact(category));
 if(!float.IsInfinity(ground)&&!float.IsNaN(ground))heights.Add(ground);
 }
 if(heights.Count>0){
 heights.Sort();
 float contact=heights[0];
 grounding.localPosition-=Vector3.up*contact;
 if(Mathf.Abs(contact)>.5f)notes.Add($"Corrected baked ground origin: {id} ({contact:F3} m)");
 if(heights[heights.Count-1]-contact>.65f)notes.Add($"Review animated vertical travel: {id} ({heights[heights.Count-1]-contact:F3} m)");
 return;
 }
 }finally{UnityEngine.Object.DestroyImmediate(probe);}
 }
 float staticFloor=GroundHeight(visual,UseSkinContact(category));
 if(!float.IsInfinity(staticFloor)&&!float.IsNaN(staticFloor))grounding.localPosition-=Vector3.up*staticFloor;
 }

 static bool UseSkinContact(string category)=>category=="Civilian activities"||category=="Military"||
 category=="Villagers"||category=="Animals"||category=="Mounted cavalry"||category=="Infantry";

 static float GroundHeight(GameObject visual,bool bodyOnly){
 var renderers=visual.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();
 var body=renderers.OfType<SkinnedMeshRenderer>().Where(r=>r.sharedMesh).Cast<Renderer>().ToArray();
 return PoseBounds(bodyOnly&&body.Length>0?body:renderers)?.min.y??float.PositiveInfinity;
 }

 static Bounds? PoseBounds(IEnumerable<Renderer> renderers){
 Bounds? result=null;
 foreach(var renderer in renderers){
 Bounds bounds=renderer.bounds;
 if(renderer is SkinnedMeshRenderer skin&&skin.sharedMesh){
 var mesh=skin.sharedMesh;
 var vertices=mesh.vertices;
 var weights=mesh.boneWeights;
 var bones=skin.bones;
 var bind=mesh.bindposes;
 if(vertices.Length>0&&weights.Length==vertices.Length&&bones.Length==bind.Length&&bones.All(b=>b)){
 var matrices=bones.Select((bone,index)=>bone.localToWorldMatrix*bind[index]).ToArray();
 Vector3 Vertex(int i){
 var w=weights[i];var p=vertices[i];var world=Vector3.zero;
 if(w.weight0>0)world+=matrices[w.boneIndex0].MultiplyPoint3x4(p)*w.weight0;
 if(w.weight1>0)world+=matrices[w.boneIndex1].MultiplyPoint3x4(p)*w.weight1;
 if(w.weight2>0)world+=matrices[w.boneIndex2].MultiplyPoint3x4(p)*w.weight2;
 if(w.weight3>0)world+=matrices[w.boneIndex3].MultiplyPoint3x4(p)*w.weight3;
 return world;
 }
 bounds=new Bounds(Vertex(0),Vector3.zero);
 for(int i=1;i<vertices.Length;i++)bounds.Encapsulate(Vertex(i));
 }
 }
 else if(renderer.TryGetComponent<MeshFilter>(out var filter)&&filter.sharedMesh){
 var local=filter.sharedMesh.bounds;
 bounds=new Bounds(renderer.transform.TransformPoint(local.center),Vector3.zero);
 for(int x=-1;x<=1;x+=2)
 for(int y=-1;y<=1;y+=2)
 for(int z=-1;z<=1;z+=2)
 bounds.Encapsulate(renderer.transform.TransformPoint(local.center+Vector3.Scale(local.extents,new Vector3(x,y,z))));
 }
 var combined=result??bounds;combined.Encapsulate(bounds);result=combined;
 }
 return result;
 }

 public static void BuildAndSmoke(){
 Build();
 SmokeTest();
 }

 public static void SmokeTest(){
 const string destination="Library/MedievalSmoke";
 Directory.CreateDirectory(destination);
 var catalog=AssetDatabase.LoadAssetAtPath<MedievalAssetCatalog>(Output+"/Catalog.asset");
 if(!catalog)throw new InvalidOperationException("Missing generated catalog");
 var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
 var camera=new GameObject("Smoke camera").AddComponent<Camera>();
 camera.orthographic=true;camera.clearFlags=CameraClearFlags.SolidColor;
 camera.backgroundColor=new Color(.20f,.24f,.28f);
 var light=new GameObject("Key light").AddComponent<Light>();
 light.type=LightType.Directional;light.intensity=1.5f;light.shadows=LightShadows.Soft;light.transform.rotation=Quaternion.Euler(44,32,0);
 var fill=new GameObject("Fill light").AddComponent<Light>();
 fill.type=LightType.Directional;fill.intensity=.5f;fill.transform.rotation=Quaternion.Euler(25,210,0);
 var plane=GameObject.CreatePrimitive(PrimitiveType.Plane);
 plane.name="Ground contact reference";
 plane.transform.localScale=Vector3.one*15;
 var groundMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit"));
 plane.GetComponent<Renderer>().sharedMaterial=groundMaterial;
 var target=new RenderTexture(360,280,24);
 var pixels=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
 var results=new List<string>();
 var activities=LoadActivities();
 var representatives=new HashSet<string>(catalog.entries.GroupBy(e=>e.category).Select(g=>g.First().id)){
 "Cavalry_Walk","Cavalry_Canter","Cavalry_Idle","Cavalry_LanceAttack","Cavalry_SwordAttack","Warhorse_Idle",
 "ANI_002_RedDeer_Idle","ANI_005_Sheep_Idle","ANI_008_FreshwaterFish_Idle","Male_Woodcutting","Female_GoldMining",
 "Male_BasketGathering","Female_Fishing","Female_Shepherding","Male_Harvesting",
 "CHR_005_RoyalSwordsman_Rigged","CHR_009_LightArcher_Rigged","SGE_004_Trebuchet","NAV_003_Warship"};
 int sampled=0,captured=0,checkedAttachments=0,mountedChecks=0;
 try{
 foreach(var entry in catalog.entries){
 if(!entry.prefab){results.Add("MISSING PREFAB "+entry.id);continue;}
 if(!string.IsNullOrEmpty(entry.finishedBuildingId)&&!catalog.Find(entry.finishedBuildingId))
 results.Add("MISSING FINISHED "+entry.id+" -> "+entry.finishedBuildingId);
 var item=(GameObject)PrefabUtility.InstantiatePrefab(entry.prefab,scene);
 try{
 var animator=item.GetComponentsInChildren<Animator>().FirstOrDefault(a=>a.runtimeAnimatorController);
 var controller=animator?animator.runtimeAnimatorController as AnimatorController:null;
 var authoredRenderers=item.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled).ToArray();
 if(!authoredRenderers.Any(r=>r.gameObject.activeInHierarchy))results.Add("NO ENABLED RENDERERS "+entry.id);
 foreach(var r in authoredRenderers)
 if(r.sharedMaterials.Any(m=>!m||!m.shader||m.shader.name=="Hidden/InternalErrorShader"))
 results.Add("MISSING OR BROKEN MATERIAL "+entry.id+"/"+r.name);
 if(controller){
 foreach(var group in controller.layers[0].stateMachine.states.GroupBy(s=>s.state.name).Where(g=>g.Count()>1))
 results.Add("DUPLICATE STATE "+entry.id+"/"+group.Key);
 foreach(var child in controller.layers[0].stateMachine.states){
 if(!(child.state.motion is AnimationClip clip))continue;
 clip.SampleAnimation(animator.gameObject,clip.length*.47f);
 sampled++;
 if(entry.id=="Cavalry_Idle"){
 var held=item.GetComponentsInChildren<Transform>().Where(t=>(t.name=="CF_MountedLance_Grip"||t.name=="CF_MountedSword_Grip")&&
 t.GetComponentsInChildren<MeshRenderer>().Any(r=>r.enabled))
 .Select(t=>t.name).ToArray();
 var expected=child.state.name=="LanceAttack"?"CF_MountedLance_Grip":child.state.name=="SwordAttack"?"CF_MountedSword_Grip":"";
 if(held.Length!=(expected.Length>0?1:0)||expected.Length>0&&!held.Contains(expected))
 results.Add("MOUNTED WEAPON STATE MISMATCH "+child.state.name);
 else mountedChecks++;
 }
 }
 }
 if(entry.category=="Civilian activities"&&activities.TryGetValue(entry.id.Substring(entry.id.IndexOf('_')+1),out var profile)){
 var props=authoredRenderers.Where(r=>r.name.StartsWith(profile.equipment,StringComparison.Ordinal)).ToArray();
 checkedAttachments++;
 if(props.Length!=1)results.Add($"REVIEW ACTIVITY PROPS {entry.id} ({profile.equipment}, {profile.attachment}): {props.Length}");
 else if(controller&&controller.layers[0].stateMachine.defaultState?.motion is AnimationClip activity){
 activity.SampleAnimation(animator.gameObject,0);
 var first=props[0].transform.localToWorldMatrix;
 bool animated=false;
 foreach(float phase in new[]{.2f,.4f,.6f,.8f}){
 activity.SampleAnimation(animator.gameObject,activity.length*phase);
 animated|=props[0].transform.localToWorldMatrix!=first;
 }
 if(!animated&&!props[0].name.EndsWith("_HandAttachment",StringComparison.Ordinal))
 results.Add("STATIC CIVILIAN PROP "+entry.id+"/"+profile.equipment);
 }
 }
 if(!representatives.Contains(entry.id))continue;
 if(controller&&controller.layers[0].stateMachine.defaultState.motion is AnimationClip pose)
 pose.SampleAnimation(animator.gameObject,pose.length*.28f);
 var renderers=item.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();
 if(renderers.Length==0){results.Add("NO RENDERERS "+entry.id);continue;}
 var bounds=PoseBounds(renderers)??new Bounds(Vector3.zero,Vector3.one);
 foreach(var renderer in renderers){
 if(entry.category=="Mounted cavalry"||entry.category=="Civilian activities"||entry.category=="Animals"){
 var node=AnimationUtility.CalculateTransformPath(renderer.transform,item.transform);
 results.Add($"{entry.id} | {node} | {renderer.GetType().Name} | {renderer.bounds.center:F3} | "+
 string.Join(", ",renderer.sharedMaterials.Select(m=>m?m.name+":"+(HasAlbedo(m)?"texture":"flat"):"NULL")));
 }
 }
 results.Add($"{entry.id} | bounds center={bounds.center:F3}, size={bounds.size:F3}, contact={GroundHeight(item,UseSkinContact(entry.category)):F3}");
 if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)continue;
 bool naval=entry.category=="Naval";
 plane.SetActive(!entry.id.Contains("FreshwaterFish")&&entry.category!="Banners");
 groundMaterial.SetColor("_BaseColor",naval?new Color(.14f,.26f,.32f):new Color(.24f,.26f,.23f));
 float size=Mathf.Max(.2f,bounds.extents.magnitude);
 camera.orthographicSize=size*1.08f;
 camera.transform.position=bounds.center+new Vector3(1,.55f,1).normalized*(size*4+3);
 camera.transform.LookAt(bounds.center);
 var request=new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination=target };
 if(!UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(camera,request))
 throw new InvalidOperationException("Render pipeline does not support smoke render requests.");
 UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,request);
 var previous=RenderTexture.active;
 try{
 RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();
 File.WriteAllBytes(destination+"/"+entry.id+".png",pixels.EncodeToPNG());captured++;
 }finally{RenderTexture.active=previous;}
 }finally{UnityEngine.Object.DestroyImmediate(item);}
 }
 }finally{
 UnityEngine.Object.DestroyImmediate(pixels);UnityEngine.Object.DestroyImmediate(target);
 UnityEngine.Object.DestroyImmediate(groundMaterial);
 var summary=$"Catalog={catalog.entries.Count}; Clip samples={sampled}; Activity attachment checks={checkedAttachments}; Mounted state checks={mountedChecks}; Captures={captured}; Renderer={SystemInfo.graphicsDeviceType}";
 File.WriteAllLines(destination+"/Report.txt",new[]{summary}.Concat(results));Debug.Log(summary);
 }
 }
 const string CombatOutput=Output+"/CombatAndFaction";
 const string MixedArmy="CHR_003_Militia_Rigged,CHR_007_RoyalPikeman_Rigged,CHR_011_Crossbowman_Rigged,CHR_012_LightCavalryRider_Rigged,CHR_001_MaleVillager_Rigged,CHR_002_FemaleVillager_Rigged,CHR_005_RoyalSwordsman_Rigged,CHR_009_LightArcher_Rigged";

 struct Arm
 {
  public Transform Upper, Lower, Hand;
  public Arm(Animator animator,bool left)
  {
   Upper=animator.GetBoneTransform(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
   Lower=animator.GetBoneTransform(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
   Hand=animator.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
  }

  public void Reach(Vector3 target,Vector3 elbowDirection)
  {
   var shoulder=Upper.position;
   float a=Vector3.Distance(shoulder,Lower.position),b=Vector3.Distance(Lower.position,Hand.position);
   var direction=(target-shoulder).normalized;
   float length=Mathf.Clamp(Vector3.Distance(target,shoulder),Mathf.Abs(a-b)+.001f,a+b-.002f);
   float along=(a*a-b*b+length*length)/(2*length);
   var bend=Vector3.ProjectOnPlane(elbowDirection,direction).normalized;
   var elbow=shoulder+direction*along+bend*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
   Upper.rotation=Quaternion.FromToRotation(Lower.position-shoulder,elbow-shoulder)*Upper.rotation;
   Lower.rotation=Quaternion.FromToRotation(Hand.position-Lower.position,shoulder+direction*length-Lower.position)*Lower.rotation;
  }
 }

 static Bounds EquipmentBounds(Transform equipment)
 {
  Bounds? bounds=null;
  var bolt=equipment.Find("Loaded Bolt");
  foreach(var filter in equipment.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh))
  {
   if(bolt&&filter.transform.IsChildOf(bolt))continue;
   var matrix=equipment.worldToLocalMatrix*filter.transform.localToWorldMatrix;
   var local=filter.sharedMesh.bounds;
   for(int x=-1;x<=1;x+=2)
   for(int y=-1;y<=1;y+=2)
   for(int z=-1;z<=1;z+=2)
   {
    var point=matrix.MultiplyPoint3x4(local.center+Vector3.Scale(local.extents,new Vector3(x,y,z)));
    var joined=bounds??new Bounds(point,Vector3.zero);joined.Encapsulate(point);bounds=joined;
   }
  }
  return bounds??throw new InvalidOperationException("No weapon geometry to fit: "+equipment.name);
 }

 static Vector3 CrossbowHandle(Transform weapon,Bounds bounds,Vector3 axis)
 {
  return MaterialCenter(weapon,"Leather")??bounds.center-axis*bounds.extents.magnitude*.34f;
 }

 static Vector3? MaterialCenter(Transform root,string materialName)
 {
  var picks=new List<Vector3>();
  foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))
  {
   if(!r.TryGetComponent<MeshFilter>(out var filter)||!filter.sharedMesh)continue;
   var mesh=filter.sharedMesh;
   var vertices=mesh.vertices;
   var materials=r.sharedMaterials;
   for(int i=0;i<Math.Min(mesh.subMeshCount,materials.Length);i++)
   {
    if(!materials[i]||!materials[i].name.Contains(materialName))continue;
    var unique=mesh.GetTriangles(i).Distinct();
    picks.AddRange(unique.Select(v=>root.InverseTransformPoint(filter.transform.TransformPoint(vertices[v]))));
   }
  }
  if(picks.Count==0)return null;
  return picks.Aggregate(Vector3.zero,(sum,p)=>sum+p)/picks.Count;
 }

 static void FitShield(GameObject root)
 {
  var animator=root.GetComponentsInChildren<Animator>().FirstOrDefault(a=>a.isHuman&&a.runtimeAnimatorController);
  if(!animator)return;
  var shield=animator.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name.StartsWith("SHD_00",StringComparison.Ordinal));
  if(!shield)return;
  var controller=animator.runtimeAnimatorController as AnimatorController;
  var ready=controller?.layers[0].stateMachine.defaultState?.motion as AnimationClip;
  var face=MaterialCenter(shield,"TeamColor");
  var grip=MaterialCenter(shield,"Leather");
  if(!ready||!face.HasValue||!grip.HasValue)return;
  var probe=UnityEngine.Object.Instantiate(animator.gameObject);
  try
  {
   var pose=probe.GetComponent<Animator>();
   var sampled=probe.transform.Find(AnimationUtility.CalculateTransformPath(shield,animator.transform));
   ready.SampleAnimation(probe,ready.length*.22f);
   var left=pose.GetBoneTransform(HumanBodyBones.LeftHand);
   var across=pose.GetBoneTransform(HumanBodyBones.RightUpperArm).position-pose.GetBoneTransform(HumanBodyBones.LeftUpperArm).position;
   var forward=Vector3.Cross(across,Vector3.up).normalized;
   var localNormal=(face.Value-grip.Value).normalized;
   var localUp=Vector3.ProjectOnPlane(Vector3.up,localNormal).normalized;
   if(localUp.sqrMagnitude<.1f)localUp=Vector3.ProjectOnPlane(Vector3.forward,localNormal).normalized;
   sampled.rotation=Quaternion.LookRotation(forward-across.normalized*.2f,Vector3.up)*
    Quaternion.Inverse(Quaternion.LookRotation(localNormal,localUp));
   sampled.position=left.position-sampled.TransformVector(grip.Value);
   shield.localRotation=sampled.localRotation;
   shield.localPosition=sampled.localPosition;
  }
  finally{UnityEngine.Object.DestroyImmediate(probe);}
 }

 static AnimationClip BakeWeaponAttack(Animator animator,Transform weapon,bool crossbow,AnimationClip ready,GameObject bolt)
 {
  var left=new Arm(animator,true);
  var right=new Arm(animator,false);
  var hips=animator.GetBoneTransform(HumanBodyBones.Hips);
  var avatarBones=Enumerable.Range(0,(int)HumanBodyBones.LastBone)
   .Select(i=>animator.GetBoneTransform((HumanBodyBones)i)).Where(t=>t).Distinct().ToArray();
  var original=avatarBones.Select(t=>(t.localPosition,t.localRotation)).ToArray();
  var weaponPosition=weapon.localPosition;
  var weaponRotation=weapon.localRotation;
  var rotations=new List<(float time,Quaternion value)>();
  var positions=new List<(float time,Vector3 value)>();
  var muscles=new List<(float time,float[] values)>();
  using var poseHandler=new HumanPoseHandler(animator.avatar,animator.transform);
  var pose=new HumanPose();
  var geometry=EquipmentBounds(weapon);
  var localAim=geometry.size.y>=geometry.size.z?Vector3.up:Vector3.forward;
  if(!crossbow&&geometry.size.x>Mathf.Max(geometry.size.y,geometry.size.z))localAim=Vector3.right;
  var grip=crossbow?CrossbowHandle(weapon,geometry,localAim):geometry.center-localAim*geometry.extents.magnitude*.18f;
  if(Vector3.Dot(geometry.center-grip,localAim)<0)localAim=-localAim;
  var localUp=crossbow?Vector3.ProjectOnPlane(geometry.center-grip,localAim).normalized:Vector3.ProjectOnPlane(Vector3.forward,localAim).normalized;
  if(localUp.sqrMagnitude<.1f)localUp=localAim==Vector3.up?Vector3.forward:Vector3.up;
  var assetFrame=Quaternion.LookRotation(localAim,localUp);
  var frames=crossbow?
   new[]{(0f,.13f,-.45f,0f),(.34f,.29f,0f,0f),(.62f,.33f,.025f,0f),
    (.70f,.24f,.15f,0f),(.95f,.18f,-.42f,0f),(1.24f,.22f,-.44f,.29f),
    (1.64f,.21f,-.40f,.11f),(1.95f,.23f,-.25f,0f),(2.18f,.13f,-.45f,0f)}:
   new[]{(0f,.06f,.42f,0f),(.28f,.01f,.17f,0f),(.49f,.36f,.02f,0f),
    (.61f,.38f,.01f,0f),(.92f,.10f,.38f,0f),(1.09f,.06f,.42f,0f)};
  try
  {
   foreach(var (time,advance,pitch,reload) in frames)
   {
    for(int i=0;i<avatarBones.Length;i++)
    {
     avatarBones[i].localPosition=original[i].localPosition;
     avatarBones[i].localRotation=original[i].localRotation;
    }
    if(ready)ready.SampleAnimation(animator.gameObject,ready.length*.22f);
    var shoulder=(left.Upper.position+right.Upper.position)*.5f;
    var lateral=(right.Upper.position-left.Upper.position).normalized;
    var up=Vector3.ProjectOnPlane(shoulder-hips.position,lateral).normalized;
    var forward=Vector3.ProjectOnPlane(Vector3.Cross(lateral,up),Vector3.up).normalized;
    float width=Vector3.Distance(left.Upper.position,right.Upper.position);
    var axis=(forward+pitch*up).normalized;
    var gunUp=Vector3.ProjectOnPlane(up,axis).normalized;
    var weaponRotationWorld=Quaternion.LookRotation(axis,gunUp)*Quaternion.Inverse(assetFrame);
    if(crossbow)
    {
     left.Reach(shoulder+forward*(advance+width*.41f)-up*(width*.32f),-up-lateral*.35f);
     weapon.rotation=weaponRotationWorld;
     var foregrip=Vector3.ProjectOnPlane(geometry.center-grip,localUp)+grip;
     weapon.position=left.Hand.position-weapon.TransformVector(foregrip);
     var rear=weapon.TransformPoint(grip)+axis*reload;
     right.Reach(rear,-up+lateral*.5f);
    }
    else
    {
     right.Reach(shoulder+lateral*(width*.52f)+forward*advance-up*(width*.46f),-up+lateral*.45f);
     weapon.rotation=weaponRotationWorld;
     weapon.position=right.Hand.position-weapon.TransformVector(grip);
     left.Reach(right.Hand.position+axis*(width*.75f)-lateral*.08f,-up-lateral*.4f);
    }
    poseHandler.GetHumanPose(ref pose);
    muscles.Add((time,(float[])pose.muscles.Clone()));
    rotations.Add((time,weapon.localRotation));
    positions.Add((time,weapon.localPosition));
   }
  }
  finally
  {
   for(int i=0;i<avatarBones.Length;i++)
   {
    avatarBones[i].localPosition=original[i].localPosition;
    avatarBones[i].localRotation=original[i].localRotation;
   }
   weapon.localPosition=weaponPosition;
   weapon.localRotation=weaponRotation;
  }

  if(!ready||!ready.humanMotion)throw new InvalidOperationException("A humanoid reference pose is required for "+animator.name);
  var clip=UnityEngine.Object.Instantiate(ready);
  clip.name=crossbow?"Attack_Crossbow":"Attack_PikeThrust";
  var settings=AnimationUtility.GetAnimationClipSettings(clip);
  settings.loopTime=false;
  settings.loopBlend=false;
  settings.startTime=0;
  settings.stopTime=frames.Last().Item1;
  AnimationUtility.SetAnimationClipSettings(clip,settings);
  foreach(var binding in AnimationUtility.GetCurveBindings(ready).Where(b=>b.type==typeof(Animator)))
  {
   int muscle=Array.IndexOf(HumanTrait.MuscleName,binding.propertyName);
   if(muscle>=0)
    AnimationUtility.SetEditorCurve(clip,binding,new AnimationCurve(muscles.Select(k=>new Keyframe(k.time,k.values[muscle])).ToArray()));
   else
   {
    var curve=AnimationUtility.GetEditorCurve(ready,binding);
    AnimationUtility.SetEditorCurve(clip,binding,AnimationCurve.Constant(0,frames.Last().Item1,curve.Evaluate(ready.length*.22f)));
   }
  }
  var weaponPath=AnimationUtility.CalculateTransformPath(weapon,animator.transform);
  SetCurve(weaponPath,"m_LocalRotation.x",rotations.Select(k=>new Keyframe(k.time,k.value.x)));
  SetCurve(weaponPath,"m_LocalRotation.y",rotations.Select(k=>new Keyframe(k.time,k.value.y)));
  SetCurve(weaponPath,"m_LocalRotation.z",rotations.Select(k=>new Keyframe(k.time,k.value.z)));
  SetCurve(weaponPath,"m_LocalRotation.w",rotations.Select(k=>new Keyframe(k.time,k.value.w)));
  SetCurve(weaponPath,"m_LocalPosition.x",positions.Select(k=>new Keyframe(k.time,k.value.x)));
  SetCurve(weaponPath,"m_LocalPosition.y",positions.Select(k=>new Keyframe(k.time,k.value.y)));
  SetCurve(weaponPath,"m_LocalPosition.z",positions.Select(k=>new Keyframe(k.time,k.value.z)));
  if(bolt)
  {
   var boltPath=AnimationUtility.CalculateTransformPath(bolt.transform,animator.transform);
   var seated=bolt.transform.localPosition;
   var launched=seated+localAim*(1.15f/Mathf.Max(.001f,weapon.TransformVector(localAim).magnitude));
   SetCurve(boltPath,"m_LocalPosition.x",BoltKeys(seated.x,launched.x));
   SetCurve(boltPath,"m_LocalPosition.y",BoltKeys(seated.y,launched.y));
   SetCurve(boltPath,"m_LocalPosition.z",BoltKeys(seated.z,launched.z));
   foreach(var renderer in bolt.GetComponentsInChildren<MeshRenderer>())
   {
    var path=AnimationUtility.CalculateTransformPath(renderer.transform,animator.transform);
    var curve=new AnimationCurve(new Keyframe(0,1,0,0),new Keyframe(.69f,0,float.PositiveInfinity,0),
     new Keyframe(1.87f,1,float.PositiveInfinity,0),new Keyframe(2.18f,1,0,0));
    AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(MeshRenderer),"m_Enabled"),curve);
   }
  }
  clip.EnsureQuaternionContinuity();
  return clip;

  void SetCurve(string path,string property,IEnumerable<Keyframe> keys)
  {
   AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),property),new AnimationCurve(keys.ToArray()));
  }
  Keyframe[] BoltKeys(float seated,float launched)=>new[]{
   new Keyframe(0,seated),new Keyframe(.62f,seated),new Keyframe(.69f,launched),
   new Keyframe(1.84f,seated),new Keyframe(2.18f,seated)
  };
 }

 static void ExtendWeaponAttack(MedievalAssetCatalog.Entry entry,GameObject root)
 {
  bool crossbow=entry.id.Contains("Crossbowman");
  var animator=root.GetComponentsInChildren<Animator>().First(a=>a.isHuman&&a.runtimeAnimatorController);
  var controller=(AnimatorController)animator.runtimeAnimatorController;
  var machine=controller.layers[0].stateMachine;
  var idle=machine.states.Select(s=>s.state).First(s=>s.name=="Idle");
  var weapon=animator.GetComponentsInChildren<Transform>(true)
   .First(t=>t.name==(crossbow?"WPN_009_Crossbow":"WPN_005_Pike"));
  GameObject bolt=null;
  if(crossbow)
  {
   var existing=weapon.Find("Loaded Bolt");
   if(existing)bolt=existing.gameObject;
   else
   {
    var model=AssetDatabase.FindAssets("PRJ_002_Bolt t:Model",new[]{Root}).Select(AssetDatabase.GUIDToAssetPath)
     .First(p=>Path.GetFileNameWithoutExtension(p)=="PRJ_002_Bolt");
    bolt=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(model),weapon);
    bolt.name="Loaded Bolt";
   }
   var geometry=EquipmentBounds(weapon);
   var axis=geometry.size.y>=geometry.size.z?Vector3.up:Vector3.forward;
   var handle=CrossbowHandle(weapon,geometry,axis);
   if(Vector3.Dot(geometry.center-handle,axis)<0)axis=-axis;
   var up=Vector3.ProjectOnPlane(geometry.center-handle,axis).normalized;
   if(up.sqrMagnitude<.1f)up=axis==Vector3.up?Vector3.forward:Vector3.up;
   var boltGeometry=EquipmentBounds(bolt.transform);
   var boltAxis=boltGeometry.size.y>=boltGeometry.size.z?Vector3.up:Vector3.forward;
   if(boltGeometry.size.x>Mathf.Max(boltGeometry.size.y,boltGeometry.size.z))boltAxis=Vector3.right;
   var boltTip=MaterialCenter(bolt.transform,"Steel");
   if(boltTip.HasValue&&Vector3.Dot(boltTip.Value-boltGeometry.center,boltAxis)<0)boltAxis=-boltAxis;
   bolt.transform.localRotation=Quaternion.FromToRotation(boltAxis,axis);
   var boltBounds=PoseBounds(bolt.GetComponentsInChildren<Renderer>())??new Bounds(Vector3.zero,Vector3.one);
   var metres=Mathf.Max(boltBounds.size.x,boltBounds.size.y,boltBounds.size.z);
   if(metres>.001f)bolt.transform.localScale*=.38f/metres;
   float railHeight=.065f/Mathf.Max(.001f,weapon.TransformVector(up).magnitude);
   bolt.transform.localPosition=geometry.center+up*railHeight-
    bolt.transform.localRotation*Vector3.Scale(boltGeometry.center,bolt.transform.localScale);
  }
  var authored=BakeWeaponAttack(animator,weapon,crossbow,idle.motion as AnimationClip,bolt);
  var path=CombatOutput+"/"+authored.name+".anim";
  var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
  if(!clip){clip=authored;AssetDatabase.CreateAsset(clip,path);}
  else{EditorUtility.CopySerialized(authored,clip);UnityEngine.Object.DestroyImmediate(authored);}
  var attack=machine.states.Select(s=>s.state).FirstOrDefault(s=>s.name==clip.name);
  if(!attack)attack=machine.AddState(clip.name);
  attack.motion=clip;
  attack.writeDefaultValues=true;
  if(!attack.transitions.Any(t=>t.destinationState==idle))
  {
   var exit=attack.AddTransition(idle);
   exit.hasExitTime=true;exit.exitTime=1;exit.hasFixedDuration=true;exit.duration=.09f;
  }
  entry.attackState=attack.name;
  entry.attackReleaseSeconds=crossbow?.62f:.49f;
  entry.animationStates=machine.states.Select(s=>s.state.name).ToArray();
  EditorUtility.SetDirty(clip);EditorUtility.SetDirty(attack);EditorUtility.SetDirty(machine);
  EditorUtility.SetDirty(controller);
 }

 static Material[] FactionFabrics()
 {
  var names=new[]{"Red","Blue","Green","Yellow"};
  var colors=new[]{new Color32(233,31,38,255),new Color32(38,105,245,255),
   new Color32(37,185,75,255),new Color32(250,208,32,255)};
  var maps=AssetDatabase.FindAssets("CF_MAT_009_Linen t:Material",new[]{Root+"/SharedMaterials"});
  var linen=maps.Length>0?AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(maps[0])):null;
  return names.Select((name,index)=>
  {
   var path=CombatOutput+"/CF_FactionFabric_"+name+".mat";
   var material=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(!material)
   {
    material=new Material(Shader.Find("Universal Render Pipeline/Lit"));
    AssetDatabase.CreateAsset(material,path);
   }
   material.SetColor("_BaseColor",colors[index]);
   material.SetFloat("_Metallic",0);
   material.SetFloat("_Smoothness",.22f);
   material.SetFloat("_Cull",0);
   if(linen)
   {
    material.SetTexture("_BaseMap",linen.GetTexture("_BaseMap"));
    var normal=linen.GetTexture("_BumpMap");
    if(normal){material.SetTexture("_BumpMap",normal);material.EnableKeyword("_NORMALMAP");}
   }
   EditorUtility.SetDirty(material);
   return material;
  }).ToArray();
 }

 static Mesh StoreMesh(Mesh mesh,string name)
 {
  var path=CombatOutput+"/"+name+".asset";
  var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
  if(!existing){AssetDatabase.CreateAsset(mesh,path);return mesh;}
  EditorUtility.CopySerialized(mesh,existing);
  UnityEngine.Object.DestroyImmediate(mesh);
  EditorUtility.SetDirty(existing);
  return existing;
 }

 static bool AddTabard(GameObject root,string id,Material fabric)
 {
  var skin=root.GetComponentsInChildren<SkinnedMeshRenderer>(true)
   .Where(r=>r.name!="Faction Tabard"&&r.sharedMesh&&(r.name.StartsWith("CHR_")||r.name.Contains("Infantry")))
   .OrderByDescending(r=>r.sharedMesh.vertexCount).FirstOrDefault();
  if(!skin)return false;
  Transform Bone(string name)=>skin.bones.FirstOrDefault(b=>b&&b.name.Split(':').Last()==name);
  var hips=Bone("Hips");
  var neck=Bone("Neck");
  var left=Bone("LeftArm");
  var right=Bone("RightArm");
  if(!hips||!neck||!left||!right)return false;
  var source=skin.sharedMesh;
  var points=source.vertices;
  var normals=source.normals;
  var weights=source.boneWeights;
  if(weights.Length!=points.Length||normals.Length!=points.Length||skin.bones.Length!=source.bindposes.Length)return false;
  var matrices=skin.bones.Zip(source.bindposes,(bone,bind)=>bone?bone.localToWorldMatrix*bind:Matrix4x4.identity).ToArray();
  var torso=skin.bones.Select(b=>b&&(b.name.Split(':').Last()=="Hips"||b.name.Split(':').Last().StartsWith("Spine",StringComparison.Ordinal))).ToArray();
  var shoulder=(left.position+right.position)*.5f;
  var across=(right.position-left.position).normalized;
  var up=Vector3.ProjectOnPlane(neck.position-hips.position,across).normalized;
  float height=Vector3.Dot(neck.position-hips.position,up);
  float width=Vector3.Distance(left.position,right.position);
  if(height<=.07f||width<=.08f)return false;
  var world=points.Select((point,i)=>
  {
   var w=weights[i];
   return matrices[w.boneIndex0].MultiplyPoint3x4(point)*w.weight0+
    matrices[w.boneIndex1].MultiplyPoint3x4(point)*w.weight1+
    matrices[w.boneIndex2].MultiplyPoint3x4(point)*w.weight2+
    matrices[w.boneIndex3].MultiplyPoint3x4(point)*w.weight3;
  }).ToArray();
  var vertices=new List<Vector3>();
  var panelNormals=new List<Vector3>();
  var panelWeights=new List<BoneWeight>();
  var uv=new List<Vector2>();
  var triangles=new List<int>();
  var indices=new Dictionary<int,int>();
  var sourceTriangles=source.triangles;
  float seam=source.bounds.size.magnitude*.004f;
  for(int i=0;i<sourceTriangles.Length;i+=3)
  {
   int a=sourceTriangles[i],b=sourceTriangles[i+1],c=sourceTriangles[i+2];
   var center=(world[a]+world[b]+world[c])/3;
   float y=Vector3.Dot(center-hips.position,up)/height;
   float x=Mathf.Abs(Vector3.Dot(center-shoulder,across))/width;
   if(y<.10f||y>.91f||x>.37f)continue;
   if(!Safe(a)||!Safe(b)||!Safe(c))continue;
   triangles.Add(Add(a));triangles.Add(Add(b));triangles.Add(Add(c));
  }
  if(triangles.Count<12)return false;
  var panel=new Mesh { name=id+" Faction Tabard",bindposes=source.bindposes };
  panel.SetVertices(vertices);panel.SetNormals(panelNormals);panel.SetUVs(0,uv);
  panel.boneWeights=panelWeights.ToArray();panel.SetTriangles(triangles,0);
  panel.RecalculateTangents();panel.RecalculateBounds();
  var existing=skin.transform.Find("Faction Tabard");
  var overlay=existing?existing.GetComponent<SkinnedMeshRenderer>():new GameObject("Faction Tabard").AddComponent<SkinnedMeshRenderer>();
  if(!existing)overlay.transform.SetParent(skin.transform,false);
  overlay.sharedMesh=StoreMesh(panel,id+"_Tabard");
  overlay.sharedMaterial=fabric;overlay.bones=skin.bones;overlay.rootBone=skin.rootBone;
  overlay.localBounds=skin.localBounds;
  return true;

  bool Safe(int index)
  {
   var point=world[index];
   float vertical=Vector3.Dot(point-hips.position,up)/height;
   var w=weights[index];
   float torsoWeight=(torso[w.boneIndex0]?w.weight0:0)+(torso[w.boneIndex1]?w.weight1:0)+
    (torso[w.boneIndex2]?w.weight2:0)+(torso[w.boneIndex3]?w.weight3:0);
   return torsoWeight>=.55f&&vertical>=-.025f&&vertical<=.99f&&Mathf.Abs(Vector3.Dot(point-shoulder,across))<=width*.49f;
  }
  int Add(int index)
  {
   if(indices.TryGetValue(index,out int known))return known;
   int added=vertices.Count;
   indices.Add(index,added);
   vertices.Add(points[index]+normals[index]*seam);
   panelNormals.Add(normals[index]);panelWeights.Add(weights[index]);
   uv.Add(new Vector2(.5f+Vector3.Dot(world[index]-shoulder,across)/width,
    Vector3.Dot(world[index]-hips.position,up)/height));
   return added;
  }
 }

 static bool AddSaddlecloth(GameObject root,string id,Material fabric)
 {
  var saddle=root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="saddle_socket");
  var horse=root.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r=>r.name=="Warhorse_Lite");
  if(!saddle||!horse)return false;
  var body=PoseBounds(new[]{horse})??horse.bounds;
  var vertices=new List<Vector3>();
  var triangles=new List<int>();
  foreach(int side in new[]{-1,1})
  {
   float edge=body.extents.x*.73f,halfLength=body.extents.z*.21f;
   var center=new Vector3(body.center.x,saddle.position.y-.07f,saddle.position.z);
   vertices.Add(saddle.InverseTransformPoint(center+new Vector3(side*edge*.64f,0,-halfLength)));
   vertices.Add(saddle.InverseTransformPoint(center+new Vector3(side*edge*.64f,0,halfLength)));
   vertices.Add(saddle.InverseTransformPoint(center+new Vector3(side*edge,-.38f,halfLength*.85f)));
   vertices.Add(saddle.InverseTransformPoint(center+new Vector3(side*edge,-.42f,-halfLength*.85f)));
   int offset=vertices.Count-4;
   triangles.AddRange((side>0?new[]{0,1,2,0,2,3}:new[]{0,2,1,0,3,2}).Select(i=>i+offset));
  }
  var mesh=new Mesh { name=id+" Faction Saddlecloth" };
  mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);
  mesh.uv=new[]{Vector2.up,Vector2.one,Vector2.right,Vector2.zero,Vector2.up,Vector2.one,Vector2.right,Vector2.zero};
  mesh.RecalculateNormals();mesh.RecalculateTangents();
  var node=saddle.Find("Faction Saddlecloth");
  if(!node){node=new GameObject("Faction Saddlecloth",typeof(MeshFilter),typeof(MeshRenderer)).transform;node.SetParent(saddle,false);}
  node.GetComponent<MeshFilter>().sharedMesh=StoreMesh(mesh,id+"_Saddlecloth");
  node.GetComponent<MeshRenderer>().sharedMaterial=fabric;
  return true;
 }

 [MenuItem("Crownfall/Medieval Assets/07 - Extend Military Attacks and Factions")]
 public static void ExtendMilitary()
 {
  Directory.CreateDirectory(CombatOutput);AssetDatabase.Refresh();
  var catalog=AssetDatabase.LoadAssetAtPath<MedievalAssetCatalog>(Output+"/Catalog.asset");
  if(!catalog)throw new InvalidOperationException("Generated medieval catalog unavailable.");
  catalog.factionMaterials=FactionFabrics();
  catalog.mixedArmyIds=MixedArmy.Split(',');
  var mounted=catalog.entries.Single(e=>e.id=="Cavalry_Idle");
  var rider=catalog.entries.Single(e=>e.id=="CHR_012_LightCavalryRider_Rigged");
  var log=new List<string>();
  paths=AssetDatabase.FindAssets("t:Model",new[]{Root}).Select(AssetDatabase.GUIDToAssetPath)
   .Where(p=>p.EndsWith(".fbx",StringComparison.OrdinalIgnoreCase)).OrderBy(p=>p.Contains("/BulkLibrary/")).ToArray();
  foreach(var entry in catalog.entries.Where(e=>e!=rider&&new[]{"Military","Villagers","Civilian activities","Mounted cavalry"}.Contains(e.category)))
  {
   var prefabPath=AssetDatabase.GetAssetPath(entry.prefab);
   var root=PrefabUtility.LoadPrefabContents(prefabPath);
   try
   {
    bool cloth=AddTabard(root,entry.id,catalog.factionMaterials[0]);
    log.Add((cloth?"TABARD ":"NO TABARD ")+entry.id);
    if(entry.category=="Mounted cavalry")AddSaddlecloth(root,entry.id,catalog.factionMaterials[0]);
    if(entry.id.Contains("Crossbowman")||entry.id.Contains("Pikeman"))ExtendWeaponAttack(entry,root);
    if(entry.id=="Infantry_01_Rigged"&&!entry.animationStates.Any(s=>s.StartsWith("Attack",StringComparison.Ordinal)))
    {
     var animator=root.GetComponentsInChildren<Animator>().First(a=>a.isHuman&&a.runtimeAnimatorController);
     var previous=(AnimatorController)animator.runtimeAnimatorController;
     var motions=previous.layers[0].stateMachine.states.Select(s=>(s.state.name,s.state.motion as AnimationClip)).ToArray();
     if(!animator.GetComponentsInChildren<Transform>().Any(t=>t.name=="WPN_001_ShortSword"))
     {
      Attach(animator.gameObject,"WPN_001_ShortSword",false);
      Attach(animator.gameObject,"SHD_001_RoundShield",true);
     }
     var compatible=paths.Where(p=>p.Contains("/Animations/Military/Swordsman/Attack"))
      .SelectMany(p=>Clips(p).Select(c=>(Path.GetFileNameWithoutExtension(p),c)));
     entry.animationStates=Controller(animator.gameObject,entry.id,motions.Concat(compatible));
    }
    if(entry.category=="Military")FitShield(root);
    if(!PrefabUtility.SaveAsPrefabAsset(root,prefabPath))throw new InvalidOperationException("Could not save "+entry.id);
   }
   finally{PrefabUtility.UnloadPrefabContents(root);}
  }
  var riderPath=AssetDatabase.GetAssetPath(rider.prefab);
  var riderRoot=PrefabUtility.LoadPrefabContents(riderPath);
  try
  {
   var existing=riderRoot.transform.Find("Mounted Visual");
   if(!existing)
   {
    var original=riderRoot.transform.Find("Visual Origin");
    if(original)UnityEngine.Object.DestroyImmediate(original.gameObject);
    var mountedVisual=(GameObject)PrefabUtility.InstantiatePrefab(mounted.prefab,riderRoot.transform);
    mountedVisual.name="Mounted Visual";
   }
   if(!PrefabUtility.SaveAsPrefabAsset(riderRoot,riderPath))throw new InvalidOperationException("Could not save mounted rider.");
  }
  finally{PrefabUtility.UnloadPrefabContents(riderRoot);}
  rider.animationStates=mounted.animationStates.ToArray();
  rider.attackState="LanceAttack";
  mounted.attackState="LanceAttack";
  foreach(var entry in catalog.entries.Where(e=>e.category=="Military"))
  {
   if(string.IsNullOrEmpty(entry.attackState))
    entry.attackState=entry.animationStates.FirstOrDefault(s=>s.StartsWith("Attack",StringComparison.Ordinal));
   if(string.IsNullOrEmpty(entry.attackState))throw new InvalidOperationException("No compatible attack on "+entry.id);
   if(entry.attackReleaseSeconds<=0)entry.attackReleaseSeconds=-1;
   log.Add("ATTACK "+entry.id+": "+entry.attackState);
  }
  EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
  Directory.CreateDirectory("Library/MedievalCombatFactions");
  File.WriteAllLines("Library/MedievalCombatFactions/Report.txt",log);
  Debug.Log("Military and faction extension applied without rebuilding the catalog.");
  if(catalog.firstRelease)ApplyFirstRelease();
 }

 public static void CombatFactionSmoke()
 {
  const string output="Library/MedievalCombatFactions";
  Directory.CreateDirectory(output);
  var catalog=AssetDatabase.LoadAssetAtPath<MedievalAssetCatalog>(Output+"/Catalog.asset");
  EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  var camera=new GameObject("Combat smoke camera").AddComponent<Camera>();
  camera.orthographic=true;camera.backgroundColor=new Color(.19f,.24f,.27f);camera.clearFlags=CameraClearFlags.SolidColor;
  var sun=new GameObject("Sun").AddComponent<Light>();
  sun.type=LightType.Directional;sun.intensity=1.55f;sun.shadows=LightShadows.Soft;
  sun.transform.rotation=Quaternion.Euler(52,-155,0);
  var fill=new GameObject("Fill").AddComponent<Light>();
  fill.type=LightType.Directional;fill.intensity=.65f;fill.transform.rotation=Quaternion.Euler(25,24,0);
  var ground=GameObject.CreatePrimitive(PrimitiveType.Plane);
  ground.transform.localScale=Vector3.one*20;
  var canvas=new Material(Shader.Find("Universal Render Pipeline/Lit"));
  canvas.color=new Color(.26f,.29f,.24f);
  ground.GetComponent<Renderer>().sharedMaterial=canvas;
  var target=new RenderTexture(768,480,24);
  var pixels=new Texture2D(768,480,TextureFormat.RGB24,false);
  var checks=new List<string>();
  int failures=0;
  try
  {
   var army=catalog.mixedArmyIds.Select((id,i)=>
   {
    var item=UnityEngine.Object.Instantiate(catalog.Find(id));
    item.transform.position=new Vector3((i%4-1.5f)*2.35f,0,(i/4-.5f)*3.4f);
    return item;
   }).ToArray();
   var graphs=army.Select(root=>Pose(root,"Idle",.18f)).ToArray();
   try
   {
    for(int faction=0;faction<catalog.factionMaterials.Length;faction++)
    {
     foreach(var unit in army)
     {
      // Compare live material slots to ensure color is limited to authored overlays/trim.
      var slots=unit.GetComponentsInChildren<Renderer>().Select(r=>(r,r.sharedMaterials)).ToArray();
      catalog.ApplyFaction(unit,faction);
      int regions=0;
      foreach(var (renderer,before) in slots)
      {
       var after=renderer.sharedMaterials;
       for(int i=0;i<before.Length;i++)
       {
        if(after[i]==catalog.factionMaterials[faction])regions++;
        if(before[i]!=after[i]&&!MedievalAssetCatalog.IsFactionRegion(before[i].name)&&
           !catalog.factionMaterials.Contains(before[i]))
        {checks.Add("UNEXPECTED MATERIAL CHANGE "+unit.name+"/"+renderer.name);failures++;}
       }
      }
      if(regions==0){checks.Add("NO VISIBLE FACTION REGION "+unit.name);failures++;}
     }
     Capture("Army_"+catalog.factionMaterials[faction].name.Split('_').Last(),new Vector3(0,.85f,0),4.05f,new Vector3(.28f,.78f,1));
    }
   }
   finally
   {
    foreach(var graph in graphs)if(graph.IsValid())graph.Destroy();
    foreach(var unit in army)UnityEngine.Object.DestroyImmediate(unit);
   }

   foreach(var id in new[]{"SHD_001_RoundShield","BLD_001_TownCentre","SGE_001_BatteringRam","NAV_003_Warship"})
   {
    var fixture=UnityEngine.Object.Instantiate(catalog.Find(id));
    var graph=Pose(fixture,"Idle",.1f);
    try
    {
     catalog.ApplyFaction(fixture,2);
     var visible=fixture.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();
     int regions=visible.Count(r=>r.sharedMaterials.Contains(catalog.factionMaterials[2]));
     checks.Add("FACTION SURFACES "+id+": "+regions);
     if(regions<(id=="NAV_003_Warship"?3:1))failures++;
     var bounds=PoseBounds(visible)??new Bounds(Vector3.up,Vector3.one);
     Capture("Faction_"+id,bounds.center,Mathf.Max(.6f,bounds.extents.magnitude),new Vector3(.7f,.5f,1));
    }
    finally
    {
     if(graph.IsValid())graph.Destroy();
     UnityEngine.Object.DestroyImmediate(fixture);
    }
   }

   foreach(var (id,state,samples) in new[]{
    ("CHR_011_Crossbowman_Rigged","Attack_Crossbow",new[]{.18f,.304f,.33f,.59f,.87f}),
    ("CHR_007_RoyalPikeman_Rigged","Attack_PikeThrust",new[]{.18f,.46f}),
    ("CHR_012_LightCavalryRider_Rigged","LanceAttack",new[]{.34f}),
    ("CHR_012_LightCavalryRider_Rigged","SwordAttack",new[]{.34f})})
   {
    var item=UnityEngine.Object.Instantiate(catalog.Find(id));
    var animator=item.GetComponentsInChildren<Animator>().First(a=>a.runtimeAnimatorController);
    if(!animator.HasState(0,Animator.StringToHash("Base Layer."+state)))
    {
     // An Animator is not guaranteed to be initialized in edit mode; check the controller itself.
     var controller=(AnimatorController)animator.runtimeAnimatorController;
     if(!controller.layers[0].stateMachine.states.Any(s=>s.state.name==state))
     {failures++;checks.Add("MISSING STATE "+id+"/"+state);}
    }
    try
    {
     var weapon=item.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>
      t.name==(state.Contains("Crossbow")?"WPN_009_Crossbow":state.Contains("Pike")?"WPN_005_Pike":
       state=="LanceAttack"?"CF_MountedLance_Grip":"CF_MountedSword_Grip"));
     var poses=new List<Matrix4x4>();
     foreach(float phase in samples)
     {
      var graph=Pose(item,state,phase);
      try
      {
       if(weapon)poses.Add(weapon.localToWorldMatrix);
       float contact=GroundHeight(item,true);
       checks.Add($"{state} at {phase:F2}: ground contact {contact:F2} m");
       if(contact<-.14f||contact>.32f){checks.Add("ABNORMAL CONTACT "+state);failures++;}
       if(state=="Attack_Crossbow")
       {
        var bolt=weapon?weapon.Find("Loaded Bolt"):null;
        bool visible=bolt&&bolt.GetComponentsInChildren<MeshRenderer>().Any(r=>r.enabled);
        bool expected=phase*2.18f<.69f||phase*2.18f>=1.87f;
        if(visible!=expected){checks.Add("BOLT POSE MISMATCH "+phase);failures++;}
       }
       var bounds=PoseBounds(item.GetComponentsInChildren<Renderer>().Where(r=>r.enabled))??new Bounds(Vector3.up,Vector3.one);
       Capture(state+"_"+Mathf.RoundToInt(phase*100),bounds.center,Mathf.Max(1.1f,bounds.extents.magnitude*.99f),new Vector3(1,.37f,1));
      }
      finally{if(graph.IsValid())graph.Destroy();}
     }
     if(!weapon||poses.Count>1&&!poses.Skip(1).Any(p=>p!=poses[0]))
     {checks.Add("UNANIMATED OR MISSING WEAPON "+state);failures++;}
     else checks.Add("PLAYED "+id+"/"+state);
    }
    finally{UnityEngine.Object.DestroyImmediate(item);}
   }
  }
  finally
  {
   UnityEngine.Object.DestroyImmediate(pixels);UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(canvas);
   var summary=$"Mixed-army factions={catalog.factionMaterials.Length}; verification failures={failures}";
   File.WriteAllLines(output+"/SmokeReport.txt",new[]{summary}.Concat(checks));
   Debug.Log(summary);
  }
  if(failures>0)throw new InvalidOperationException("Combat/faction smoke checks failed; see Report.txt.");

  UnityEngine.Playables.PlayableGraph Pose(GameObject item,string state,float phase)
  {
   var animator=item.GetComponentsInChildren<Animator>().FirstOrDefault(a=>a.runtimeAnimatorController);
   if(!animator)return default;
   animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
   var graph=UnityEngine.Playables.PlayableGraph.Create("Medieval smoke");
   graph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);
   var playable=UnityEngine.Animations.AnimatorControllerPlayable.Create(graph,animator.runtimeAnimatorController);
   var source=UnityEngine.Animations.AnimationPlayableOutput.Create(graph,"Pose",animator);
   source.SetSourcePlayable(playable);
   int hash=Animator.StringToHash("Base Layer."+state);
   graph.Play();
   if(playable.HasState(0,hash))playable.Play(hash,0,phase);
   graph.Evaluate(.001f);
   return graph;
  }

  void Capture(string name,Vector3 lookAt,float size,Vector3 offset)
  {
   camera.orthographicSize=size;
   camera.transform.position=lookAt+offset.normalized*(size*5+5);
   camera.transform.LookAt(lookAt);
   var request=new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination=target };
   UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,request);
   var old=RenderTexture.active;
   try
   {
    RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();
    File.WriteAllBytes(output+"/"+name+".png",pixels.EncodeToPNG());
   }
   finally{RenderTexture.active=old;}
  }
 }

 public static void ExtendAndVerifyMilitary()
 {
  ExtendMilitary();
  CombatFactionSmoke();
 }

 [MenuItem("Crownfall/Medieval Assets/06 - Build Final Integration")]
 public static void Build(){
 if(EditorApplication.isPlayingOrWillChangePlaymode)return;
 notes.Clear();
 Directory.CreateDirectory(Output+"/Prefabs");Directory.CreateDirectory(Output+"/Controllers");AssetDatabase.Refresh();
 paths=AssetDatabase.FindAssets("t:Model",new[]{Root}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.EndsWith(".fbx",StringComparison.OrdinalIgnoreCase)).OrderBy(p=>p.Contains("/BulkLibrary/")).ThenBy(p=>p,StringComparer.Ordinal).ToArray();
 PrepareImports();
 var horse=RecoverHorse();
 var shared=AssetDatabase.FindAssets("t:Material",new[]{Root+"/SharedMaterials"}).Select(AssetDatabase.GUIDToAssetPath)
 .Select(AssetDatabase.LoadAssetAtPath<Material>).Where(m=>m).GroupBy(m=>m.name).ToDictionary(g=>g.Key,g=>g.First());
 var riderPath=paths.FirstOrDefault(p=>p.EndsWith("/CHR_012_LightCavalryRider_Rigged.fbx"));
 var rider=riderPath==null?null:AssetDatabase.LoadAssetAtPath<GameObject>(riderPath).GetComponentsInChildren<Renderer>(true)
 .SelectMany(r=>r.sharedMaterials).FirstOrDefault(HasAlbedo);
 var catalog=AssetDatabase.LoadAssetAtPath<MedievalAssetCatalog>(Output+"/Catalog.asset");
 if(!catalog){catalog=ScriptableObject.CreateInstance<MedievalAssetCatalog>();AssetDatabase.CreateAsset(catalog,Output+"/Catalog.asset");}
 catalog.factionMaterials=new[]{"CF_MAT_013_FactionRed","CF_MAT_014_FactionBlue","CF_MAT_015_FactionGreen","CF_MAT_016_FactionYellow"}
 .Select(name=>shared.TryGetValue(name,out var material)?material:null).ToArray();
 var entries=catalog.entries.Where(e=>e.prefab).ToDictionary(e=>e.id);
 var seen=new HashSet<string>();
 int failures=0;
 foreach(var p in paths){
 if(p.Contains("/Animations/")||p.Contains("/Dependencies/"))continue;
 var id=Path.GetFileNameWithoutExtension(p);
 if(p.Contains("/CivilianActivities/")||p.Contains("/AnimalsCavalry/")||p.Contains("/RestrictedLocal/"))id=Path.GetFileName(Path.GetDirectoryName(p))+"_"+id;
 if(!seen.Add(id)){notes.Add("Preferred source retained for "+id+" over "+p);continue;}
 GameObject o=null;
 try{
 var model=AssetDatabase.LoadAssetAtPath<GameObject>(p);if(model==null)continue;
 o=new GameObject(id);
 var grounding=new GameObject("Visual Origin").transform;
 grounding.SetParent(o.transform,false);
 var visual=(GameObject)PrefabUtility.InstantiatePrefab(model);
 visual.transform.SetParent(grounding,false);
 var category=Category(p);
 var clips=id=="Cavalry_Idle"?MountedMotions(visual,p):
 Clips(p).Select(c=>(NativeSet(p)||category=="Civilian activities"?Path.GetFileNameWithoutExtension(p):c.name,c));
 if(NativeSet(p)&&category!="Mounted cavalry"){
 var variants=paths.Where(x=>x!=p&&Path.GetDirectoryName(x)==Path.GetDirectoryName(p));
 clips=clips.Concat(variants.SelectMany(x=>Clips(x).Select(c=>(Path.GetFileNameWithoutExtension(x),c))));
 }
 if(p.Contains("/Characters/")){
 var gender=id.Contains("Female")?"Female":"Male";
 var family=MilitaryFamily(id);
 var locomotion=paths.Where(x=>id.Contains("Villager")?x.Contains("/Animations/Civilian/"+gender+"/"):
 x.Contains("/Animations/Military/Swordsman/")&&new[]{"Idle","Walk","Run","Hit","Death"}.Contains(Path.GetFileNameWithoutExtension(x)));
 var combat=paths.Where(x=>family!=null&&x.Contains("/Animations/Military/"+family+"/")&&
 (Path.GetFileNameWithoutExtension(x).StartsWith("Attack")||Path.GetFileNameWithoutExtension(x)=="Block"));
 clips=locomotion.Concat(combat).SelectMany(x=>Clips(x).Where(c=>c.humanMotion).Select(c=>(Path.GetFileNameWithoutExtension(x),c))).Concat(clips);
 Equipment(visual,id);
 }
 // Civilian activity FBXs retain their embedded equipment.
 var states=Controller(visual,id,clips);
 if(category=="Civilian activities"&&id.EndsWith("_BasketGathering"))
 RebindBasket(visual,Clips(p).FirstOrDefault(),id);
 RepairVisual(visual,grounding,p,id,category,shared,horse,rider);
 var prefab=PrefabUtility.SaveAsPrefabAsset(o,Output+"/Prefabs/"+id+".prefab");
 if(!prefab)throw new InvalidOperationException("Prefab save failed");
 entries[id]=new MedievalAssetCatalog.Entry{id=id,prefab=prefab,category=category,animationStates=states,
 finishedBuildingId=category=="Construction"?Stage.Replace(id,""):"",previewGroundHeight=id.Contains("FreshwaterFish")?-.5f:0};
 }catch(Exception e){failures++;notes.Add("ERROR "+id+": "+e);}finally{if(o!=null)UnityEngine.Object.DestroyImmediate(o);}
 }
 catalog.entries=entries.Values.OrderBy(e=>e.id,StringComparer.Ordinal).ToList();
 EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
 var scenePath=Output+"/Showcase.unity";
 var scene=UnityEngine.SceneManagement.SceneManager.GetSceneByPath(scenePath);
 var opened=!scene.IsValid()||!scene.isLoaded;
 if(opened)scene=EditorSceneManager.OpenScene(scenePath,OpenSceneMode.Additive);
 try{
 var roots=scene.GetRootGameObjects();
 var demo=roots.Select(x=>x.GetComponent<MedievalShowcase>()).First(x=>x);demo.catalog=catalog;
 foreach(var root in roots){var light=root.GetComponent<Light>();if(light)light.shadows=LightShadows.Soft;}
 EditorSceneManager.MarkSceneDirty(scene);
 if(!EditorSceneManager.SaveScene(scene,scenePath))throw new IOException("Showcase save failed");
 }finally{if(opened)EditorSceneManager.CloseScene(scene,true);}
 var summary=$"Prefabs={catalog.entries.Count}; Rebuilt={seen.Count-failures}; Errors={failures}; Findings={notes.Count}";
 File.WriteAllLines("MedievalIntegrationReport.txt",new[]{summary}.Concat(notes.Distinct()));
 Debug.Log(summary);
 if(failures>0)throw new InvalidOperationException("Prefab generation failures; see MedievalIntegrationReport.txt.");
 if(catalog.entries.Any(e=>e.id=="Cavalry_Idle")&&catalog.entries.Any(e=>e.id=="CHR_012_LightCavalryRider_Rigged"))
 {
 ExtendMilitary();
 if(!catalog.firstRelease)ApplyFirstRelease();
 }
 }
}

