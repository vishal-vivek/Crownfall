using System;
using Crownfall.Commands;
using Crownfall.Entities;
using Crownfall.Match;
using Crownfall.Players;
using Crownfall.Simulation;
using UnityEditor;
using UnityEngine;
namespace Crownfall.Editor {
 public static class MatchArchitectureValidator {
  [MenuItem("Crownfall/Validation/Validate Match Architecture")]
  public static void Validate(){Run();}
  public static bool Run(){
   int passed=0,failed=0;
   void Check(string name,bool ok){if(ok){passed++;Debug.Log("[Crownfall] PASS: "+name);}else{failed++;Debug.LogError("[Crownfall] FAIL: "+name);}}
   bool Throws(Action action){try{action();return false;}catch(ArgumentException){return true;}}
   var m=new MatchManager();var p1=new PlayerId(1);var p2=new PlayerId(2);
   try{
    Check("Initial state",m.State==MatchState.NotInitialized);
    var c=MatchConfiguration.CreateOffline(3,12345);
    Check("Four slots",c.PlayerCount==4);Check("Seed",c.MapSeed==12345);
    Check("Initialize",m.Initialize(c));Check("Initializing",m.State==MatchState.Initializing);Check("Registered players",m.Simulation.PlayerCount==4);
    Check("Human",m.Simulation.TryGetPlayer(p1,out var human)&&human.IsHuman);Check("CPU",m.Simulation.TryGetPlayer(p2,out var cpu)&&cpu.IsCPU);
    var unit=m.SpawnEntity(p1,EntityType.Unit,Vector3.zero);var building=m.SpawnEntity(p1,EntityType.Building,Vector3.one);
    Check("Spawn",m.Simulation.EntityCount==2);var move=new MoveCommand(new[]{unit.Id},new Vector3(20,0,20));
    Check("Reject before start",!m.SubmitCommand(p1,move).IsSuccess);Check("Start",m.Start()&&m.IsRunning);Check("Repeat start",!m.Start());
    Check("Command",m.SubmitCommand(p1,move).IsSuccess);Check("Order",m.Simulation.ActiveOrderCount==1);
    Check("Half tick",m.Advance(.025)==0);Check("One tick",m.Advance(.025)==1&&m.Simulation.CurrentTick==1);Check("Three ticks",m.Advance(.15)==3&&m.Simulation.CurrentTick==4);Check("Elapsed",Math.Abs(m.Simulation.ElapsedSeconds-.2)<1e-6);
    Check("Pause",m.Pause()&&m.IsPaused);Check("Paused clock",m.Advance(1)==0&&m.Simulation.CurrentTick==4);Check("Paused command",!m.SubmitCommand(p1,move).IsSuccess);Check("Resume",m.Resume()&&m.IsRunning);Check("Resumed tick",m.Advance(.05)==1&&m.Simulation.CurrentTick==5);
    Check("Transfer",m.TransferEntityOwnership(unit.Id,p2)&&unit.OwnerId==p2);Check("Transfer cleanup",m.Simulation.ActiveOrderCount==0);Check("New owner command",m.SubmitCommand(p2,move).IsSuccess);Check("Defeat",m.DefeatPlayer(p2)&&cpu.IsDefeated);Check("Defeat cleanup",m.Simulation.ActiveOrderCount==0);Check("Defeated command",m.SubmitCommand(p2,move).Status==CommandStatus.PlayerDefeated);
    var second=m.SpawnEntity(p1,EntityType.Unit,Vector3.one);m.SubmitCommand(p1,new MoveCommand(new[]{second.Id},Vector3.one));Check("Destroy",m.DestroyEntity(second.Id));Check("Destroy cleanup",m.Simulation.ActiveOrderCount==0);Check("Active count",m.Simulation.ActivePlayerCount==3);
    Check("Catch-up cap",m.Advance(100)==MatchManager.MaxTicksPerUpdate);Check("Reject reinitialize",!m.Initialize(c));Check("Complete",m.Complete()&&m.State==MatchState.Completed);Check("Completed clock",m.Advance(1)==0);Check("Completed command",!m.SubmitCommand(p1,move).IsSuccess);
    var old=m.Simulation;Check("New match",m.Initialize(MatchConfiguration.CreateOffline()));Check("Old disposed",old.IsDisposed);Check("Old entities destroyed",unit.IsDestroyed&&building.IsDestroyed);Check("Empty match",m.Simulation.EntityCount==0&&m.Simulation.ActiveOrderCount==0);Check("New clock",m.Simulation.CurrentTick==0);
    var fresh=m.SpawnEntity(p1,EntityType.Unit,Vector3.zero);Check("ID reset",fresh.Id.Value==1);Check("Two players",m.Simulation.PlayerCount==2&&m.Simulation.ActivePlayerCount==2);m.Reset();Check("Reset",m.State==MatchState.NotInitialized&&m.Simulation==null);Check("Reset destroys",fresh.IsDestroyed);
    Check("Invalid CPU count",Throws(()=>MatchConfiguration.CreateOffline(4)));Check("Negative time",Throws(()=>m.Advance(-1)));Check("NaN time",Throws(()=>m.Advance(double.NaN)));Check("Start without init",!m.Start());Check("Duplicate IDs",Throws(()=>new MatchConfiguration(new[]{c.Players[0],c.Players[0]},1)));Check("Single team",Throws(()=>new MatchConfiguration(new[]{c.Players[0],new MatchPlayerConfiguration(p2,"CPU",PlayerType.CPU,1,Color.red)},1)));
   }catch(Exception ex){failed++;Debug.LogError(ex);}finally{m.Reset();}
   Debug.Log($"[Crownfall] MATCH VALIDATION {(failed==0?"PASSED":"FAILED")}: {passed} tests passed, {failed} failed.");return failed==0;
  }
 }
}
