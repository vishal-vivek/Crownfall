using System;
using System.Collections.Generic;
using Crownfall.Core;

namespace Crownfall.Players
{
    public sealed class PlayerRegistry
    {
        private readonly Dictionary<PlayerId, PlayerState>
            players = new Dictionary<PlayerId, PlayerState>();

        public int Count => players.Count;

        public bool IsFull =>
            Count >= GameConstants.MaxPlayers;

        public IEnumerable<PlayerState> AllPlayers =>
            players.Values;

        public bool Register(PlayerState player)
        {
            if (player == null)
            {
                return false;
            }

            if (IsFull || !player.Id.IsValid)
            {
                return false;
            }

            if (players.ContainsKey(player.Id))
            {
                return false;
            }

            players.Add(player.Id, player);

            return true;
        }

        public bool TryGet(
            PlayerId id,
            out PlayerState player)
        {
            return players.TryGetValue(id, out player);
        }

        public PlayerState GetRequired(PlayerId id)
        {
            if (!TryGet(id, out PlayerState player))
            {
                throw new KeyNotFoundException(
                    $"Player {id.Value} is not registered.");
            }

            return player;
        }

        public bool Contains(PlayerId id)
        {
            return players.ContainsKey(id);
        }

        public bool AreAllies(PlayerId first, PlayerId second)
        {
            if (!TryGet(first, out PlayerState firstPlayer) ||
                !TryGet(second, out PlayerState secondPlayer))
            {
                return false;
            }

            return firstPlayer.IsAlliedWith(secondPlayer);
        }

        public bool AreEnemies(PlayerId first, PlayerId second)
        {
            if (!TryGet(first, out PlayerState firstPlayer) ||
                !TryGet(second, out PlayerState secondPlayer))
            {
                return false;
            }

            return firstPlayer.IsEnemyOf(secondPlayer);
        }

        public int GetActivePlayerCount()
        {
            int count = 0;

            foreach (PlayerState player in players.Values)
            {
                if (!player.IsDefeated)
                {
                    count++;
                }
            }

            return count;
        }

        public void Clear()
        {
            players.Clear();
        }
    }
}