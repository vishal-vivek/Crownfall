using System.Collections.Generic;
using UnityEngine;
using EntityId = Crownfall.Entities.EntityId;

namespace Crownfall.Movement
{
    public sealed class UnitOrderRegistry
    {
        private readonly Dictionary<EntityId, UnitOrder>
            orders =
                new Dictionary<EntityId, UnitOrder>();

        public int Count => orders.Count;

        internal void SetMoveOrder(
            EntityId entityId,
            Vector3 destination)
        {
            orders[entityId] = new UnitOrder(
                entityId,
                UnitOrderType.Move,
                destination);
        }

        internal void Stop(EntityId entityId)
        {
            orders.Remove(entityId);
        }

        public bool TryGet(
            EntityId entityId,
            out UnitOrder order)
        {
            return orders.TryGetValue(
                entityId,
                out order);
        }

        public bool HasOrder(EntityId entityId)
        {
            return orders.ContainsKey(entityId);
        }

        internal void Clear()
        {
            orders.Clear();
        }
    }
}