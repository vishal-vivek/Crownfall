using System;
using System.Collections.Generic;
using Crownfall.Players;
using UnityEngine;

namespace Crownfall.Entities
{
    public sealed class EntityRegistry
    {
        private readonly Dictionary<EntityId, GameEntity>
            entities = new Dictionary<EntityId, GameEntity>();

        private readonly EntityIdGenerator idGenerator =
            new EntityIdGenerator();

        private readonly PlayerRegistry playerRegistry;

        public int Count => entities.Count;

        public IEnumerable<GameEntity> AllEntities =>
            entities.Values;

        public EntityRegistry(PlayerRegistry playerRegistry)
        {
            this.playerRegistry = playerRegistry
                ?? throw new ArgumentNullException(
                    nameof(playerRegistry));
        }

        public GameEntity Create(
            PlayerId ownerId,
            EntityType type,
            Vector3 position)
        {
            if (!IsKnownOwner(ownerId))
            {
                throw new ArgumentException(
                    $"Owner {ownerId.Value} is not registered.",
                    nameof(ownerId));
            }

            EntityId id = idGenerator.Generate();

            GameEntity entity = new GameEntity(
                id,
                ownerId,
                type,
                position);

            entities.Add(id, entity);

            return entity;
        }

        public bool Contains(EntityId id)
        {
            return entities.ContainsKey(id);
        }

        public bool TryGet(
            EntityId id,
            out GameEntity entity)
        {
            return entities.TryGetValue(id, out entity);
        }

        public GameEntity GetRequired(EntityId id)
        {
            if (!TryGet(id, out GameEntity entity))
            {
                throw new KeyNotFoundException(
                    $"Entity {id.Value} is not registered.");
            }

            return entity;
        }

        public bool Destroy(EntityId id)
        {
            if (!TryGet(id, out GameEntity entity))
            {
                return false;
            }

            entity.MarkDestroyed();

            return entities.Remove(id);
        }

        public bool TransferOwnership(
            EntityId id,
            PlayerId newOwner)
        {
            if (!IsKnownOwner(newOwner))
            {
                return false;
            }

            if (!TryGet(id, out GameEntity entity))
            {
                return false;
            }

            entity.TransferOwnership(newOwner);

            return true;
        }

        public bool UpdatePosition(
            EntityId id,
            Vector3 position)
        {
            if (!TryGet(id, out GameEntity entity))
            {
                return false;
            }

            entity.SetPosition(position);

            return true;
        }

        public List<GameEntity> GetOwnedEntities(
            PlayerId ownerId)
        {
            var result = new List<GameEntity>();

            foreach (GameEntity entity in entities.Values)
            {
                if (entity.IsOwnedBy(ownerId))
                {
                    result.Add(entity);
                }
            }

            return result;
        }

        public List<GameEntity> GetEntitiesByType(
            EntityType type)
        {
            var result = new List<GameEntity>();

            foreach (GameEntity entity in entities.Values)
            {
                if (entity.Type == type)
                {
                    result.Add(entity);
                }
            }

            return result;
        }

        public List<GameEntity> GetOwnedEntitiesByType(
            PlayerId ownerId,
            EntityType type)
        {
            var result = new List<GameEntity>();

            foreach (GameEntity entity in entities.Values)
            {
                if (entity.OwnerId == ownerId &&
                    entity.Type == type)
                {
                    result.Add(entity);
                }
            }

            return result;
        }

        public int GetOwnedEntityCount(PlayerId ownerId)
        {
            int count = 0;

            foreach (GameEntity entity in entities.Values)
            {
                if (entity.OwnerId == ownerId)
                {
                    count++;
                }
            }

            return count;
        }

        public void Clear()
        {
            foreach (GameEntity entity in entities.Values)
            {
                entity.MarkDestroyed();
            }

            entities.Clear();
        }

        private bool IsKnownOwner(PlayerId ownerId)
        {
            return ownerId.IsNeutral ||
                   playerRegistry.Contains(ownerId);
        }
    }
}