using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Crownfall.Presentation;
namespace Crownfall.Editor {
 public static class InfantryIntegrationBuilder {
  const string Root="Assets/_Crownfall/Art/Models/Infantry_01";
  const string Out="Assets/_Crownfall/Prefabs/Units/InfantryPreview";
  static readonly string[] Names={"Idle","Walk","Run","Attack","Block","Hit","Death"};
  static void Require(bool ok,string msg){if(!ok)throw new InvalidOperationException(msg);}
  static ModelImporter Importer(string p){var i=AssetImporter.GetAtPath(p) as ModelImporter;Require(i!=null,"Missing model "+p);return i;}
  [MenuItem("Crownfall/Characters/Build Infantry Preview")]
  public static void Build(){
   if(EditorApplication.isPlayingOrWillChangePlaymode)return;
   if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
   Require(!AssetDatabase.IsValidFolder(Out),"Preview already exists. Remove generated preview folder only before rebuilding.");
   var path=Root+"/Model/Infantry_01_Rigged.fbx";
   var mi=Importer(path);mi.animationType=ModelImporterAnimationType.Human;mi.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;mi.importAnimation=false;mi.optimizeGameObjects=false;mi.SaveAndReimport();
   var avatar=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault(a=>a.isValid&&a.isHuman);
   Require(avatar!=null,"Invalid humanoid avatar; inspect model Rig tab.");
   var clips=new AnimationClip[Names.Length];
   for(int j=0;j<Names.Length;j++){
    string p=Root+"/Animations/"+Names[j]+".fbx";
    var i=Importer(p);i.animationType=ModelImporterAnimationType.Human;i.avatarSetup=ModelImporterAvatarSetup.CopyFromOther;i.sourceAvatar=avatar;i.importAnimation=true;i.SaveAndReimport();
    var settings=i.defaultClipAnimations;
    Require(settings.Length>0,"No animation "+p);
    foreach(var c in settings){c.loopTime=j<3;c.lockRootPositionXZ=true;c.lockRootHeightY=true;c.lockRootRotation=true;}
    i.clipAnimations=settings;i.SaveAndReimport();
    clips[j]=AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().FirstOrDefault(c=>!c.name.StartsWith("__preview__"));
    Require(clips[j]!=null&&clips[j].humanMotion,"Missing humanoid clip "+p);
   }
   var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Textures/texture.png");Require(tex!=null,"Missing texture");
   var shader=Shader.Find("Universal Render Pipeline/Lit");Require(shader!=null,"URP shader missing");
   AssetDatabase.CreateFolder("Assets/_Crownfall/Prefabs/Units","InfantryPreview");
   var mat=new Material(shader);mat.SetTexture("_BaseMap",tex);mat.SetFloat("_Smoothness",.2f);AssetDatabase.CreateAsset(mat,Out+"/Infantry.mat");
   var controller=AnimatorController.CreateAnimatorControllerAtPath(Out+"/Infantry.controller");
   var sm=controller.layers[0].stateMachine;
   for(int j=0;j<Names.Length;j++){var s=sm.AddState(Names[j]);s.motion=clips[j];if(j==0)sm.defaultState=s;}
   var root=new GameObject("Infantry_01");
   try{
    var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
    model.transform.SetParent(root.transform,false);
    var a=model.GetComponent<Animator>()??model.AddComponent<Animator>();a.avatar=avatar;a.runtimeAnimatorController=controller;a.applyRootMotion=false;
    foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>()){r.sharedMaterials=Enumerable.Repeat(mat,r.sharedMaterials.Length).ToArray();r.updateWhenOffscreen=false;}
    Require(model.GetComponentsInChildren<SkinnedMeshRenderer>().Length>0,"No skinned mesh");
    var prefab=PrefabUtility.SaveAsPrefabAsset(root,Out+"/Infantry.prefab");Require(prefab!=null,"Prefab save failed");
    UnityEngine.Object.DestroyImmediate(root);
    var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
    var camera=new GameObject("Main Camera");camera.tag="MainCamera";var cam=camera.AddComponent<Camera>();cam.orthographic=true;cam.orthographicSize=8;camera.transform.position=new Vector3(20,25,-20);camera.transform.LookAt(Vector3.zero);
    var light=new GameObject("Sun").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.3f;light.transform.rotation=Quaternion.Euler(50,-30,0);
    var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.transform.localScale=new Vector3(6,1,6);
    var harness=new GameObject("Infantry Preview").AddComponent<InfantryPreview>();harness.prefab=prefab;
    Require(EditorSceneManager.SaveScene(scene,Out+"/InfantryPreview.unity"),"Scene save failed");
    AssetDatabase.SaveAssets();Debug.Log("[Crownfall] Infantry preview built. Press Play.");
   }finally{if(root)UnityEngine.Object.DestroyImmediate(root);}
  }
 }
}
