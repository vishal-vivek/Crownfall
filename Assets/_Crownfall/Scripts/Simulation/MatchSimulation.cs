using System;
using System.Collections.Generic;
using Crownfall.Commands;
using Crownfall.Core;
using Crownfall.Entities;
using Crownfall.Match;
using Crownfall.Movement;
using Crownfall.Players;
using UnityEngine;
using EntityId=Crownfall.Entities.EntityId;
namespace Crownfall.Simulation {
 public sealed class MatchSimulation {
  private readonly PlayerRegistry players=new PlayerRegistry();
  private readonly EntityRegistry entities;
  private readonly UnitOrderRegistry orders=new UnitOrderRegistry();
  private readonly CommandProcessor commands;
  public MatchConfiguration Configuration {get;}
  public long CurrentTick {get;private set;}
  public double ElapsedSeconds=>(double)CurrentTick/GameConstants.SimulationTickRate;
  public int PlayerCount=>players.Count;
  public int EntityCount=>entities.Count;
  public int ActiveOrderCount=>orders.Count;
  public int ActivePlayerCount=>players.GetActivePlayerCount();
  public bool IsDisposed {get;private set;}
  public IEnumerable<GameEntity> AllEntities=>entities.AllEntities;
  public IEnumerable<PlayerState> AllPlayers=>players.AllPlayers;
  internal MatchSimulation(MatchConfiguration configuration){
   Configuration=configuration??throw new ArgumentNullException(nameof(configuration));
   entities=new EntityRegistry(players); commands=new CommandProcessor(players,entities,orders);
   foreach(var config in configuration.Players) if(!players.Register(config.CreatePlayerState())) throw new InvalidOperationException("Player registration failed.");
  }
  internal void Tick(){EnsureActive();orders.RemoveInvalidOrders(IsOrderValid);CurrentTick++;}
  internal CommandResult ProcessCommand(PlayerId id,IGameCommand command){EnsureActive();return commands.Process(id,command);}
  internal GameEntity SpawnEntity(PlayerId owner,EntityType type,Vector3 position){EnsureActive();return entities.Create(owner,type,position);}
  internal bool DestroyEntity(EntityId id){EnsureActive();if(!entities.Destroy(id))return false;orders.Stop(id);return true;}
  internal bool TransferEntityOwnership(EntityId id,PlayerId owner){EnsureActive();if(!entities.TryGet(id,out var entity))return false;if(entity.OwnerId==owner)return true;if(!entities.TransferOwnership(id,owner))return false;orders.Stop(id);return true;}
  internal bool DefeatPlayer(PlayerId id){EnsureActive();if(!players.TryGet(id,out var player)||player.IsDefeated)return false;player.MarkDefeated();orders.RemoveInvalidOrders(IsOrderValid);return true;}
  public bool TryGetEntity(EntityId id,out GameEntity entity)=>entities.TryGet(id,out entity);
  public bool TryGetPlayer(PlayerId id,out PlayerState player)=>players.TryGet(id,out player);
  public bool TryGetOrder(EntityId id,out UnitOrder order)=>orders.TryGet(id,out order);
  private bool IsOrderValid(EntityId id)=>entities.TryGet(id,out var entity)&&entity.IsAlive&&entity.Type==EntityType.Unit&&players.TryGet(entity.OwnerId,out var owner)&&!owner.IsDefeated;
  internal void Dispose(){if(IsDisposed)return;orders.Clear();entities.Clear();players.Clear();IsDisposed=true;}
  private void EnsureActive(){if(IsDisposed)throw new InvalidOperationException("Simulation disposed.");}
 }
}
