using System;
using Crownfall.Players;
using UnityEngine;

namespace Crownfall.Entities
{
    public sealed class GameEntity
    {
        public EntityId Id { get; }

        public PlayerId OwnerId { get; private set; }

        public EntityType Type { get; }

        public Vector3 Position { get; private set; }

        public bool IsDestroyed { get; private set; }

        public bool IsAlive => !IsDestroyed;

        public bool IsNeutral => OwnerId.IsNeutral;

        public GameEntity(
            EntityId id,
            PlayerId ownerId,
            EntityType type,
            Vector3 position)
        {
            if (!id.IsValid)
            {
                throw new ArgumentException(
                    "Invalid entity ID.",
                    nameof(id));
            }

            ValidateOwner(ownerId);

            if (!Enum.IsDefined(typeof(EntityType), type) ||
                type == EntityType.Unknown)
            {
                throw new ArgumentException(
                    "Invalid entity type.",
                    nameof(type));
            }

            ValidatePosition(position);

            Id = id;
            OwnerId = ownerId;
            Type = type;
            Position = position;

            IsDestroyed = false;
        }

        internal void SetPosition(Vector3 position)
        {
            EnsureAlive();
            ValidatePosition(position);

            Position = position;
        }

        internal void TransferOwnership(PlayerId newOwner)
        {
            EnsureAlive();
            ValidateOwner(newOwner);

            OwnerId = newOwner;
        }

        internal void MarkDestroyed()
        {
            IsDestroyed = true;
        }

        public bool IsOwnedBy(PlayerId playerId)
        {
            return OwnerId == playerId;
        }

        private void EnsureAlive()
        {
            if (IsDestroyed)
            {
                throw new InvalidOperationException(
                    $"Entity {Id.Value} is destroyed.");
            }
        }

        private static void ValidateOwner(PlayerId ownerId)
        {
            if (!ownerId.IsValid && !ownerId.IsNeutral)
            {
                throw new ArgumentException(
                    "Invalid entity owner.",
                    nameof(ownerId));
            }
        }

        private static void ValidatePosition(Vector3 position)
        {
            if (float.IsNaN(position.x) ||
                float.IsNaN(position.y) ||
                float.IsNaN(position.z) ||
                float.IsInfinity(position.x) ||
                float.IsInfinity(position.y) ||
                float.IsInfinity(position.z))
            {
                throw new ArgumentException(
                    "Invalid entity position.",
                    nameof(position));
            }
        }
    }
}