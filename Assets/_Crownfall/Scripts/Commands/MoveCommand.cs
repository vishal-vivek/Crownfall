using System;
using System.Collections.Generic;
using UnityEngine;
using EntityId = Crownfall.Entities.EntityId;

namespace Crownfall.Commands
{
    public sealed class MoveCommand : IGameCommand
    {
        public CommandType Type =>
            CommandType.Move;

        public IReadOnlyList<EntityId> EntityIds { get; }

        public Vector3 Destination { get; }

        public MoveCommand(
            IEnumerable<EntityId> entityIds,
            Vector3 destination)
        {
            if (entityIds == null)
            {
                throw new ArgumentNullException(
                    nameof(entityIds));
            }

            EntityIds = new List<EntityId>(
                entityIds).AsReadOnly();

            Destination = destination;
        }
    }
}