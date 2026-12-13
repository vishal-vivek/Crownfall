using System;
using Crownfall.Core;

namespace Crownfall.Players
{
    [Serializable]
    public readonly struct PlayerId : IEquatable<PlayerId>
    {
        public int Value { get; }

        public static PlayerId Neutral =>
            new PlayerId(GameConstants.NeutralPlayerId);

        public static PlayerId Invalid =>
            new PlayerId(GameConstants.InvalidPlayerId);

        public PlayerId(int value)
        {
            Value = value;
        }

        public bool IsValid =>
            Value >= 1 && Value <= GameConstants.MaxPlayers;

        public bool IsNeutral =>
            Value == GameConstants.NeutralPlayerId;

        public bool Equals(PlayerId other)
        {
            return Value == other.Value;
        }

        public override bool Equals(object obj)
        {
            return obj is PlayerId other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Value.GetHashCode();
        }

        public override string ToString()
        {
            return IsNeutral ? "Neutral" : $"Player {Value}";
        }

        public static bool operator ==(
            PlayerId left,
            PlayerId right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(
            PlayerId left,
            PlayerId right)
        {
            return !left.Equals(right);
        }
    }
}