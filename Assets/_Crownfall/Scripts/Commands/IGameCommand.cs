using System.Collections.Generic;
using EntityId = Crownfall.Entities.EntityId;

namespace Crownfall.Commands
{
    public interface IGameCommand
    {
        CommandType Type { get; }

        IReadOnlyList<EntityId> EntityIds { get; }
    }
}