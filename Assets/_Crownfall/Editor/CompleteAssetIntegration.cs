using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
namespace Crownfall.EditorTools {
public static class CompleteAssetIntegration {
 const string Root="Assets/_Crownfall/Art/Medieval";
 const string Out=Root+"/Integration24";
 [Serializable] class Mapping {public string material,texture;}
 [Serializable] class Record {public string path;public Mapping[] maps;}
 [Serializable] class Issue {public string path,issue;}
 [Serializable] class Plan {public Record[] models;public Issue[] issues;}
 [MenuItem("Crownfall/Medieval Assets/05 - Complete Asset Integration")]
 public static void Run(){
  if(EditorApplication.isPlayingOrWillChangePlaymode) return;
  if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android) throw new Exception("Android target required");
  var plan=JsonUtility.FromJson<Plan>(File.ReadAllText(Out+"/TexturePlan.json"));
  var log=new List<string>(); int mapped=0,human=0,clips=0,failed=0;
  foreach(var issue in plan.issues) log.Add("RECOVERY REVIEW "+issue.path+" "+issue.issue);
  try{
   foreach(var file in Directory.GetFiles(Out+"/Textures").Where(p=>p.EndsWith(".png")||p.EndsWith(".jpg"))){
    var p=file.Replace('\\','/'); var t=(TextureImporter)AssetImporter.GetAtPath(p);
    t.sRGBTexture=true;t.mipmapEnabled=true;t.isReadable=false;t.maxTextureSize=1024;
    var a=t.GetPlatformTextureSettings("Android");a.overridden=true;a.maxTextureSize=1024;a.format=TextureImporterFormat.ASTC_6x6;a.compressionQuality=50;t.SetPlatformTextureSettings(a);t.SaveAndReimport();
   }
   for(int j=0;j<plan.models.Length;j++){
    var r=plan.models[j];var p=r.path;
    if(EditorUtility.DisplayCancelableProgressBar("Crownfall Integration",p,(float)j/plan.models.Length)){log.Add("CANCELLED");break;}
    try{
     var i=(ModelImporter)AssetImporter.GetAtPath(p);
     var model=AssetDatabase.LoadAssetAtPath<GameObject>(p);
     if(!model||i==null)throw new Exception("Model missing");
     var mats=model.GetComponentsInChildren<Renderer>(true).SelectMany(x=>x.sharedMaterials).Where(x=>x).Distinct().ToArray();
     bool changed=false;
     foreach(var group in r.maps.GroupBy(x=>x.material)){
      if(group.Select(x=>x.texture).Distinct().Count()!=1){log.Add("AMBIGUOUS "+p+" "+group.Key);continue;}
      var m=mats.FirstOrDefault(x=>x.name==group.Key && AssetDatabase.GetAssetPath(x)==p);
      if(!m||m.name.StartsWith("CF_MAT_"))continue;
      var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Out+"/Textures/"+group.First().texture);
      if(!tex)throw new Exception("Missing recovered texture");
      if(!m.HasProperty("_BaseMap")){log.Add("SHADER REVIEW "+p+" "+m.name);continue;}
      if(m.GetTexture("_BaseMap"))continue;
      string key=Hash128.Compute(p+"|"+m.name).ToString();
      string dest=Out+"/Materials/"+key+".mat";
      var copy=AssetDatabase.LoadAssetAtPath<Material>(dest);
      if(!copy){copy=new Material(m);copy.name=m.name;copy.SetTexture("_BaseMap",tex);AssetDatabase.CreateAsset(copy,dest);}
      i.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),m.name),copy);changed=true;mapped++;
     }
     bool isHuman=p.Contains("/Characters/")||p.Contains("/Animations/");
     if((p.Contains("/CivilianActivities/")||p.Contains("/NativeAnimations/")) &&
        i.animationType!=ModelImporterAnimationType.Generic){
      i.animationType=ModelImporterAnimationType.Generic;
      i.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
      i.optimizeGameObjects=false;
      changed=true;
     }
     if(isHuman){
      var names=model.GetComponentsInChildren<Transform>(true).Select(t=>t.name.Split(':').Last()).ToArray();
      if(new[]{"Hips","Head","LeftHand","RightHand","LeftFoot","RightFoot"}.All(n=>names.Any(x=>x==n||x.EndsWith(n)))){
       i.animationType=ModelImporterAnimationType.Human;i.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;i.optimizeGameObjects=false;changed=true;
      }else log.Add("RIG REVIEW "+p);
     }
     if(changed)i.SaveAndReimport();
     if(isHuman){
      if(AssetDatabase.LoadAllAssetsAtPath(p).OfType<Avatar>().Any(a=>a.isHuman&&a.isValid))human++;
      else log.Add("AVATAR REVIEW "+p);
     }
     clips+=AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().Count(c=>!c.name.StartsWith("__preview__"));
    }catch(Exception e){failed++;log.Add("ERROR "+p+" "+e);}
   }
  }finally{
   EditorUtility.ClearProgressBar();AssetDatabase.SaveAssets();
   string report=@"D:\Projects\CrownfallBackups\UnityValidation\Integration24_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt";
   log.Insert(0,$"Mappings={mapped}; ValidHumanoids={human}; Clips={clips}; Failures={failed}; ProductionApproved=false");
   File.WriteAllLines(report,log);Debug.Log(log[0]+"\n"+report);
  }
 }
}}
