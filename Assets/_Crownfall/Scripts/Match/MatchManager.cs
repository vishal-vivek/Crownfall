using System;
using Crownfall.Commands;
using Crownfall.Core;
using Crownfall.Entities;
using Crownfall.Players;
using Crownfall.Simulation;
using UnityEngine;
using EntityId=Crownfall.Entities.EntityId;
namespace Crownfall.Match {
 public sealed class MatchManager {
  public const double TickInterval=1.0/GameConstants.SimulationTickRate;
  public const int MaxTicksPerUpdate=8;
  private double accumulatedTime;
  public MatchState State {get;private set;}=MatchState.NotInitialized;
  public MatchSimulation Simulation {get;private set;}
  public MatchConfiguration Configuration=>Simulation?.Configuration;
  public bool IsRunning=>State==MatchState.Running;
  public bool IsPaused=>State==MatchState.Paused;
  public bool Initialize(MatchConfiguration configuration){if(configuration==null)throw new ArgumentNullException(nameof(configuration));if(State!=MatchState.NotInitialized&&State!=MatchState.Completed)return false;var next=new MatchSimulation(configuration);Simulation?.Dispose();Simulation=next;accumulatedTime=0;State=MatchState.Initializing;return true;}
  public bool Start(){if(State!=MatchState.Initializing||Simulation==null)return false;State=MatchState.Running;return true;}
  public bool Pause(){if(!IsRunning)return false;State=MatchState.Paused;return true;}
  public bool Resume(){if(!IsPaused)return false;State=MatchState.Running;return true;}
  public bool Complete(){if(!IsRunning&&!IsPaused)return false;State=MatchState.Completed;accumulatedTime=0;return true;}
  public void Reset(){Simulation?.Dispose();Simulation=null;accumulatedTime=0;State=MatchState.NotInitialized;}
  public int Advance(double deltaTime){if(double.IsNaN(deltaTime)||double.IsInfinity(deltaTime)||deltaTime<0)throw new ArgumentOutOfRangeException(nameof(deltaTime));if(!IsRunning||Simulation==null)return 0;accumulatedTime=Math.Min(accumulatedTime+deltaTime,TickInterval*MaxTicksPerUpdate);int ticks=0;while(accumulatedTime+1e-9>=TickInterval&&ticks<MaxTicksPerUpdate){Simulation.Tick();accumulatedTime=Math.Max(0,accumulatedTime-TickInterval);ticks++;}return ticks;}
  public CommandResult SubmitCommand(PlayerId id,IGameCommand command)=>IsRunning&&Simulation!=null?Simulation.ProcessCommand(id,command):CommandResult.Rejected(CommandStatus.InvalidCommand,"Match not running.");
  public GameEntity SpawnEntity(PlayerId owner,EntityType type,Vector3 position){EnsureMutableMatch();return Simulation.SpawnEntity(owner,type,position);}
  public bool DestroyEntity(EntityId id){EnsureMutableMatch();return Simulation.DestroyEntity(id);}
  public bool TransferEntityOwnership(EntityId id,PlayerId owner){EnsureMutableMatch();return Simulation.TransferEntityOwnership(id,owner);}
  public bool DefeatPlayer(PlayerId id){EnsureMutableMatch();return Simulation.DefeatPlayer(id);}
  private void EnsureMutableMatch(){if(Simulation==null||(State!=MatchState.Initializing&&!IsRunning))throw new InvalidOperationException("Match cannot be modified.");}
 }
}
