using System;

namespace Crownfall.Entities
{
    public sealed class EntityIdGenerator
    {
        private int lastGeneratedId;

        public int LastGeneratedId => lastGeneratedId;

        public EntityId Generate()
        {
            if (lastGeneratedId == int.MaxValue)
            {
                throw new InvalidOperationException(
                    "Entity ID limit reached.");
            }

            lastGeneratedId++;

            return new EntityId(lastGeneratedId);
        }
    }
}