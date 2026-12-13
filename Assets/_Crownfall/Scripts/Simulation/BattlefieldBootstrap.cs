using System.Collections.Generic;
using Crownfall.Commands;
using Crownfall.Entities;
using Crownfall.Match;
using Crownfall.Players;
using UnityEngine;
using EntityId=Crownfall.Entities.EntityId;
namespace Crownfall.Simulation {
 [DisallowMultipleComponent]
 public sealed class BattlefieldBootstrap:MonoBehaviour {
  [SerializeField,Range(1,3)] private int cpuOpponents=3;
  [SerializeField] private int mapSeed=12345;
  private readonly MatchManager manager=new MatchManager();
  private readonly Dictionary<EntityId,GameObject> views=new Dictionary<EntityId,GameObject>();
  private readonly Dictionary<Color,Material> materials=new Dictionary<Color,Material>();
  private Transform visualRoot;
  private string feedback="Ready";
  public MatchManager Manager=>manager;
  private void Start(){RestartMatch();}
  private void Update(){manager.Advance(Time.unscaledDeltaTime);}
  public void RestartMatch(){
   manager.Reset(); ClearVisuals();
   manager.Initialize(MatchConfiguration.CreateOffline(cpuOpponents,mapSeed));
   BattlefieldLayout.Populate(manager);
   visualRoot=new GameObject("Runtime Battlefield").transform;visualRoot.SetParent(transform,false);
   foreach(var entity in manager.Simulation.AllEntities) CreateView(entity);
   var ground=GameObject.CreatePrimitive(PrimitiveType.Cube);ground.name="Terrain placeholder";ground.transform.SetParent(visualRoot,false);ground.transform.position=new Vector3(0,-.25f,0);ground.transform.localScale=new Vector3(BattlefieldLayout.MapSize,.5f,BattlefieldLayout.MapSize);ground.GetComponent<Renderer>().sharedMaterial=GetMaterial(new Color(.34f,.48f,.23f));
   manager.Start();feedback="Fresh match started";
  }
  private void CreateView(GameEntity entity){
   bool unit=entity.Type==EntityType.Unit;bool building=entity.Type==EntityType.Building;
   var view=GameObject.CreatePrimitive(unit?PrimitiveType.Capsule:building?PrimitiveType.Cube:PrimitiveType.Cylinder);
   view.name=$"{entity.Type} {entity.Id.Value} ({entity.OwnerId.Value})";view.transform.SetParent(visualRoot,false);
   view.transform.localScale=unit?new Vector3(.85f,.9f,.85f):building?new Vector3(4,3,4):new Vector3(1.2f,1.4f,1.2f);
   view.transform.position=entity.Position+Vector3.up*(building ? 1.5f : unit ? .9f : 1.4f);
   Color color=manager.Simulation.TryGetPlayer(entity.OwnerId,out var player)?player.PlayerColor:new Color(.19f,.30f,.12f);
   view.GetComponent<Renderer>().sharedMaterial=GetMaterial(color);views.Add(entity.Id,view);
  }
  private Material GetMaterial(Color color){
   if(materials.TryGetValue(color,out var m))return m;
   var shader=Shader.Find("Universal Render Pipeline/Lit");if(shader==null)shader=Shader.Find("Standard");
   if(shader==null)throw new System.InvalidOperationException("No compatible placeholder shader found.");
   m=new Material(shader);m.color=color;materials.Add(color,m);return m;
  }
  private void ClearVisuals(){if(visualRoot!=null){visualRoot.gameObject.SetActive(false);Destroy(visualRoot.gameObject);}views.Clear();}
  private void OnDestroy(){manager.Reset();ClearVisuals();foreach(var m in materials.Values)if(m!=null)Destroy(m);materials.Clear();}
  private void SubmitDemoOrder(bool stop){
   if(manager.Simulation==null)return;var ids=new List<EntityId>();var local=new PlayerId(1);
   foreach(var e in manager.Simulation.AllEntities)if(e.OwnerId==local&&e.Type==EntityType.Unit)ids.Add(e.Id);
   IGameCommand command=stop?(IGameCommand)new StopCommand(ids):new MoveCommand(ids,Vector3.zero);
   feedback=manager.SubmitCommand(local,command).ToString();
  }
  private void OnGUI(){
   if(manager.Simulation==null)return;
   var sim=manager.Simulation;float scale=Mathf.Clamp(Screen.height/600f,.7f,2f);var previous=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
   GUILayout.BeginArea(new Rect(12,12,355,270),GUI.skin.box);
   GUILayout.Label("CROWNFALL | Foundation debug");GUILayout.Label($"State: {manager.State}   Tick: {sim.CurrentTick}");GUILayout.Label($"Elapsed: {sim.ElapsedSeconds:F1}s | Players: {sim.PlayerCount}");GUILayout.Label($"Entities: {sim.EntityCount} | Orders: {sim.ActiveOrderCount}");
   GUILayout.BeginHorizontal();if(GUILayout.Button("Pause / Resume")){if(manager.IsRunning)manager.Pause();else if(manager.IsPaused)manager.Resume();}if(GUILayout.Button("Restart"))RestartMatch();GUILayout.EndHorizontal();
   GUI.enabled=manager.IsRunning;GUILayout.BeginHorizontal();if(GUILayout.Button("Demo Move"))SubmitDemoOrder(false);if(GUILayout.Button("Demo Stop"))SubmitDemoOrder(true);GUILayout.EndHorizontal();GUI.enabled=true;
   GUILayout.Label(feedback);GUILayout.Label("Orders only; movement not implemented.");GUILayout.EndArea();GUI.matrix=previous;
  }
 }
}
