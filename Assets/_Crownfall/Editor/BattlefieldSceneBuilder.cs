using Crownfall.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Crownfall.Editor {
 public static class BattlefieldSceneBuilder {
  public const string ScenePath="Assets/_Crownfall/Scenes/FoundationBattlefield.unity";
  [MenuItem("Crownfall/Foundation/Create or Open Battlefield")]
  public static void CreateOrOpen(){
   if(EditorApplication.isPlayingOrWillChangePlaymode){Debug.LogWarning("Exit Play mode first.");return;}
   if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
   if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)!=null){EditorSceneManager.OpenScene(ScenePath);return;}
   if(System.IO.File.Exists(ScenePath)){Debug.LogError("Scene already exists on disk. Import it before proceeding.");return;}
   var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   var root=new GameObject("Crownfall Bootstrap");root.AddComponent<BattlefieldBootstrap>();
   var camObject=new GameObject("Main Camera");camObject.tag="MainCamera";var cam=camObject.AddComponent<Camera>();cam.orthographic=true;cam.orthographicSize=75;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.18f,.24f,.28f);cam.nearClipPlane=.3f;cam.farClipPlane=400;cam.transform.position=new Vector3(95,115,-95);cam.transform.LookAt(Vector3.zero);camObject.AddComponent<AudioListener>();
   var sun=new GameObject("Directional Light");var light=sun.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.25f;light.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(50,-30,0);
   RenderSettings.ambientLight=new Color(.65f,.65f,.65f);
   if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new System.InvalidOperationException("Failed to save battlefield scene.");
   AssetDatabase.Refresh();Debug.Log("[Crownfall] Foundation battlefield created. Press Play.");
  }
 }
}
