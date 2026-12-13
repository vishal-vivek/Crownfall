using System;

namespace Crownfall.Entities
{
    [Serializable]
    public readonly struct EntityId : IEquatable<EntityId>
    {
        public int Value { get; }

        public static EntityId Invalid => new EntityId(0);

        public EntityId(int value)
        {
            Value = value;
        }

        public bool IsValid => Value > 0;

        public bool Equals(EntityId other)
        {
            return Value == other.Value;
        }

        public override bool Equals(object obj)
        {
            return obj is EntityId other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Value.GetHashCode();
        }

        public override string ToString()
        {
            return IsValid
                ? $"Entity {Value}"
                : "Invalid Entity";
        }

        public static bool operator ==(
            EntityId left,
            EntityId right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(
            EntityId left,
            EntityId right)
        {
            return !left.Equals(right);
        }
    }
}