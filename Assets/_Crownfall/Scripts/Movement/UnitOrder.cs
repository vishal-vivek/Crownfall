using UnityEngine;
using EntityId = Crownfall.Entities.EntityId;

namespace Crownfall.Movement
{
    public sealed class UnitOrder
    {
        public EntityId EntityId { get; }

        public UnitOrderType Type { get; }

        public Vector3 Destination { get; }

        public UnitOrder(
            EntityId entityId,
            UnitOrderType type,
            Vector3 destination)
        {
            EntityId = entityId;
            Type = type;
            Destination = destination;
        }
    }
}