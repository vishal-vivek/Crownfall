using System;
using Crownfall.Entities;
using Crownfall.Players;
using UnityEditor;
using UnityEngine;
using EntityId = Crownfall.Entities.EntityId;

namespace Crownfall.Editor
{
    public static class EntityArchitectureValidator
    {
        private static int passed;
        private static int failed;

        [MenuItem(
            "Crownfall/Validation/Validate Entity Architecture")]
        public static void Validate()
        {
            passed = 0;
            failed = 0;

            Debug.Log(
                "[Crownfall] Starting entity architecture validation.");

            try
            {
                RunTests();
            }
            catch (Exception exception)
            {
                failed++;

                Debug.LogError(
                    $"[Crownfall] Unexpected error: {exception}");
            }

            if (failed == 0)
            {
                Debug.Log(
                    $"[Crownfall] ENTITY VALIDATION PASSED: " +
                    $"{passed} tests passed, 0 failed.");
            }
            else
            {
                Debug.LogError(
                    $"[Crownfall] ENTITY VALIDATION FAILED: " +
                    $"{passed} passed, {failed} failed.");
            }
        }

        private static void RunTests()
        {
            var players = new PlayerRegistry();

            var player1 = new PlayerId(1);
            var player2 = new PlayerId(2);

            players.Register(
                new PlayerState(
                    player1,
                    "Human",
                    PlayerType.Human,
                    1,
                    Color.blue));

            players.Register(
                new PlayerState(
                    player2,
                    "CPU",
                    PlayerType.CPU,
                    2,
                    Color.red));

            var registry = new EntityRegistry(players);

            Check(
                "Invalid entity ID",
                !EntityId.Invalid.IsValid);

            Check(
                "Valid entity ID",
                new EntityId(1).IsValid);

            GameEntity villager = registry.Create(
                player1,
                EntityType.Unit,
                Vector3.zero);

            GameEntity soldier = registry.Create(
                player1,
                EntityType.Unit,
                new Vector3(2, 0, 2));

            GameEntity townCentre = registry.Create(
                player1,
                EntityType.Building,
                new Vector3(5, 0, 5));

            GameEntity enemy = registry.Create(
                player2,
                EntityType.Unit,
                new Vector3(20, 0, 20));

            GameEntity tree = registry.Create(
                PlayerId.Neutral,
                EntityType.Resource,
                new Vector3(10, 0, 10));

            Check(
                "Entity creation",
                registry.Count == 5);

            Check(
                "Sequential entity IDs",
                villager.Id.Value == 1 &&
                soldier.Id.Value == 2 &&
                townCentre.Id.Value == 3 &&
                enemy.Id.Value == 4 &&
                tree.Id.Value == 5);

            Check(
                "Entity lookup",
                registry.TryGet(
                    villager.Id,
                    out GameEntity found) &&
                ReferenceEquals(found, villager));

            Check(
                "Entity existence",
                registry.Contains(soldier.Id));

            Check(
                "Invalid lookup rejected",
                !registry.TryGet(
                    EntityId.Invalid,
                    out _));

            Check(
                "Entity ownership",
                villager.IsOwnedBy(player1));

            Check(
                "Neutral resource ownership",
                tree.IsNeutral);

            Check(
                "Player-owned entity count",
                registry.GetOwnedEntityCount(player1) == 3);

            Check(
                "Enemy-owned entity count",
                registry.GetOwnedEntityCount(player2) == 1);

            Check(
                "Neutral entity query",
                registry.GetOwnedEntities(
                    PlayerId.Neutral).Count == 1);

            Check(
                "All units query",
                registry.GetEntitiesByType(
                    EntityType.Unit).Count == 3);

            Check(
                "Owned units query",
                registry.GetOwnedEntitiesByType(
                    player1,
                    EntityType.Unit).Count == 2);

            Vector3 newPosition = new Vector3(8, 0, 8);

            Check(
                "Position update",
                registry.UpdatePosition(
                    villager.Id,
                    newPosition) &&
                villager.Position == newPosition);

            Check(
                "Ownership transfer",
                registry.TransferOwnership(
                    soldier.Id,
                    player2) &&
                soldier.OwnerId == player2);

            Check(
                "Ownership query after transfer",
                registry.GetOwnedEntityCount(player1) == 2 &&
                registry.GetOwnedEntityCount(player2) == 2);

            Check(
                "Unregistered owner rejected",
                !registry.TransferOwnership(
                    villager.Id,
                    new PlayerId(4)));

            Check(
                "Entity alive before destruction",
                enemy.IsAlive);

            Check(
                "Entity destruction",
                registry.Destroy(enemy.Id));

            Check(
                "Destroyed state recorded",
                enemy.IsDestroyed && !enemy.IsAlive);

            Check(
                "Destroyed entity removed",
                !registry.Contains(enemy.Id));

            Check(
                "Repeated destruction rejected",
                !registry.Destroy(enemy.Id));

            GameEntity replacement = registry.Create(
                player2,
                EntityType.Unit,
                Vector3.one);

            Check(
                "Destroyed entity IDs are not reused",
                replacement.Id.Value == 6);

            bool invalidOwnerRejected = false;

            try
            {
                registry.Create(
                    new PlayerId(4),
                    EntityType.Unit,
                    Vector3.zero);
            }
            catch (ArgumentException)
            {
                invalidOwnerRejected = true;
            }

            Check(
                "Creation with unknown owner rejected",
                invalidOwnerRejected);

            bool invalidPositionRejected = false;

            try
            {
                registry.UpdatePosition(
                    villager.Id,
                    new Vector3(float.NaN, 0, 0));
            }
            catch (ArgumentException)
            {
                invalidPositionRejected = true;
            }

            Check(
                "Invalid position rejected",
                invalidPositionRejected);

            bool invalidTypeRejected = false;

            try
            {
                registry.Create(
                    player1,
                    EntityType.Unknown,
                    Vector3.zero);
            }
            catch (ArgumentException)
            {
                invalidTypeRejected = true;
            }

            Check(
                "Invalid entity type rejected",
                invalidTypeRejected);

            Check(
                "Missing entity position update rejected",
                !registry.UpdatePosition(
                    new EntityId(999),
                    Vector3.zero));

            registry.Clear();

            Check(
                "Registry cleared",
                registry.Count == 0);

            Check(
                "Cleared entities marked destroyed",
                villager.IsDestroyed &&
                soldier.IsDestroyed &&
                replacement.IsDestroyed);
        }

        private static void Check(
            string testName,
            bool condition)
        {
            if (condition)
            {
                passed++;

                Debug.Log(
                    $"[Crownfall] PASS: {testName}");
            }
            else
            {
                failed++;

                Debug.LogError(
                    $"[Crownfall] FAIL: {testName}");
            }
        }
    }
}