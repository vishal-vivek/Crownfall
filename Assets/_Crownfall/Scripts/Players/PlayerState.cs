using System;
using UnityEngine;

namespace Crownfall.Players
{
    public sealed class PlayerState
    {
        public PlayerId Id { get; }

        public string DisplayName { get; }

        public PlayerType Type { get; }

        public int TeamId { get; }

        public Color PlayerColor { get; }

        public bool IsDefeated { get; private set; }

        public PlayerState(
            PlayerId id,
            string displayName,
            PlayerType type,
            int teamId,
            Color playerColor)
        {
            if (!id.IsValid)
            {
                throw new ArgumentException(
                    "Invalid player ID.",
                    nameof(id));
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException(
                    "Player name cannot be empty.",
                    nameof(displayName));
            }

            if (teamId < 1 || teamId > 4)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(teamId));
            }

            Id = id;
            DisplayName = displayName;
            Type = type;
            TeamId = teamId;
            PlayerColor = playerColor;

            IsDefeated = false;
        }

        public bool IsHuman =>
            Type == PlayerType.Human;

        public bool IsCPU =>
            Type == PlayerType.CPU;

        public bool IsAlliedWith(PlayerState other)
        {
            return other != null &&
                   TeamId == other.TeamId;
        }

        public bool IsEnemyOf(PlayerState other)
        {
            return other != null &&
                   TeamId != other.TeamId;
        }

        public void MarkDefeated()
        {
            IsDefeated = true;
        }
    }
}