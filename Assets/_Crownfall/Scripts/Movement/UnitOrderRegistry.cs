using System;
using System.Collections.Generic;
using UnityEngine;
using EntityId=Crownfall.Entities.EntityId;
namespace Crownfall.Movement {
 public sealed class UnitOrderRegistry {
  private readonly Dictionary<EntityId,UnitOrder> orders=new Dictionary<EntityId,UnitOrder>();
  private readonly List<EntityId> removalBuffer=new List<EntityId>();
  public int Count=>orders.Count;
  internal void SetMoveOrder(EntityId id,Vector3 destination) => orders[id]=new UnitOrder(id,UnitOrderType.Move,destination);
  internal void Stop(EntityId id)=>orders.Remove(id);
  public bool TryGet(EntityId id,out UnitOrder order)=>orders.TryGetValue(id,out order);
  public bool HasOrder(EntityId id)=>orders.ContainsKey(id);
  internal int RemoveInvalidOrders(Predicate<EntityId> isValid) {
   if(isValid==null) throw new ArgumentNullException(nameof(isValid));
   removalBuffer.Clear(); foreach(var id in orders.Keys) if(!isValid(id)) removalBuffer.Add(id);
   int count=removalBuffer.Count; foreach(var id in removalBuffer) orders.Remove(id); removalBuffer.Clear(); return count;
  }
  internal void Clear(){orders.Clear();removalBuffer.Clear();}
 }
}
