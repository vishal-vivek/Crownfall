using System;
using System.Collections.Generic;
using Crownfall.Commands;
using Crownfall.Entities;
using Crownfall.Match;
using Crownfall.Players;
using Crownfall.Simulation;
using UnityEditor;
using UnityEngine;
using EntityId=Crownfall.Entities.EntityId;
namespace Crownfall.Editor {
 public static class FoundationIntegrationValidator {
  [MenuItem("Crownfall/Validation/Validate Complete Foundation")]
  public static void ValidateAll(){
   PlayerArchitectureValidator.Validate();EntityArchitectureValidator.Validate();CommandArchitectureValidator.Validate();MatchArchitectureValidator.Run();Run();
   Debug.Log("[Crownfall] All validation suites invoked. Check each suite summary and Console errors; this message is not an aggregate pass.");
  }
  [MenuItem("Crownfall/Validation/Validate Battlefield Integration")]
  public static void Run(){
   int passed=0,failed=0;void Check(string label,bool ok){if(ok){passed++;Debug.Log("[Crownfall] PASS: "+label);}else{failed++;Debug.LogError("[Crownfall] FAIL: "+label);}}
   var m=new MatchManager();var local=new PlayerId(1);var enemy=new PlayerId(2);
   try{
    var config=MatchConfiguration.CreateOffline(3,12345);m.Initialize(config);BattlefieldLayout.Populate(m);
    Check("Four civilizations",m.Simulation.PlayerCount==4);Check("68 entities",m.Simulation.EntityCount==68);
    var ids=new List<EntityId>();var positions=new Dictionary<EntityId,Vector3>();GameEntity enemyUnit=null;int resources=0,buildings=0;
    foreach(var e in m.Simulation.AllEntities){positions.Add(e.Id,e.Position);if(e.OwnerId==local&&e.Type==EntityType.Unit)ids.Add(e.Id);if(e.OwnerId==enemy&&e.Type==EntityType.Unit)enemyUnit=e;if(e.Type==EntityType.Resource&&e.IsNeutral)resources++;if(e.Type==EntityType.Building)buildings++;}
    Check("12 local units",ids.Count==12);Check("4 buildings",buildings==4);Check("16 neutral resources",resources==16);
    bool duplicateRejected=false;try{BattlefieldLayout.Populate(m);}catch(InvalidOperationException){duplicateRejected=true;}Check("Duplicate population rejected",duplicateRejected);
    Check("Start",m.Start());Check("Group move",m.SubmitCommand(local,new MoveCommand(ids,Vector3.zero)).AffectedEntityCount==12);Check("Orders stored",m.Simulation.ActiveOrderCount==12);
    Check("Enemy ownership rejected",enemyUnit!=null&&m.SubmitCommand(local,new MoveCommand(new[]{enemyUnit.Id},Vector3.zero)).Status==CommandStatus.OwnershipMismatch);
    Check("Clock ticks",m.Advance(.1)==2);Check("Stop group",m.SubmitCommand(local,new StopCommand(ids)).IsSuccess&&m.Simulation.ActiveOrderCount==0);
    m.Reset();m.Initialize(config);BattlefieldLayout.Populate(m);bool same=m.Simulation.EntityCount==positions.Count;foreach(var e in m.Simulation.AllEntities)same &= positions.TryGetValue(e.Id,out var pos)&&pos==e.Position;Check("Same seed layout",same);Check("Restart clock and orders reset",m.Simulation.CurrentTick==0&&m.Simulation.ActiveOrderCount==0);
    m.Reset();m.Initialize(MatchConfiguration.CreateOffline(1));BattlefieldLayout.Populate(m);Check("Two-player layout",m.Simulation.EntityCount==42);
   }catch(Exception ex){failed++;Debug.LogError(ex);}finally{m.Reset();}
   Debug.Log($"[Crownfall] BATTLEFIELD INTEGRATION {(failed==0?"PASSED":"FAILED")}: {passed} tests passed, {failed} failed.");
  }
 }
}
