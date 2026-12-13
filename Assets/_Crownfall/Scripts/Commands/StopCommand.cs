using System;
using System.Collections.Generic;
using EntityId = Crownfall.Entities.EntityId;

namespace Crownfall.Commands
{
    public sealed class StopCommand : IGameCommand
    {
        public CommandType Type =>
            CommandType.Stop;

        public IReadOnlyList<EntityId> EntityIds { get; }

        public StopCommand(
            IEnumerable<EntityId> entityIds)
        {
            if (entityIds == null)
            {
                throw new ArgumentNullException(
                    nameof(entityIds));
            }

            EntityIds = new List<EntityId>(
                entityIds).AsReadOnly();
        }
    }
}