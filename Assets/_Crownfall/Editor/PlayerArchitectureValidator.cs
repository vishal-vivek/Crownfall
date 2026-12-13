using System;
using UnityEditor;
using UnityEngine;
using Crownfall.Players;

namespace Crownfall.Editor
{
    public static class PlayerArchitectureValidator
    {
        private static int passed;
        private static int failed;

        [MenuItem("Crownfall/Validation/Validate Player Architecture")]
        public static void Validate()
        {
            passed = 0;
            failed = 0;

            Debug.Log(
                "[Crownfall] Starting player architecture validation.");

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
                    $"[Crownfall] VALIDATION PASSED: " +
                    $"{passed} tests passed, 0 failed.");
            }
            else
            {
                Debug.LogError(
                    $"[Crownfall] VALIDATION FAILED: " +
                    $"{passed} passed, {failed} failed.");
            }
        }

        private static void RunTests()
        {
            var registry = new PlayerRegistry();

            var player1 = new PlayerState(
                new PlayerId(1),
                "Human Player",
                PlayerType.Human,
                1,
                Color.blue);

            var player2 = new PlayerState(
                new PlayerId(2),
                "CPU Ally",
                PlayerType.CPU,
                1,
                Color.cyan);

            var player3 = new PlayerState(
                new PlayerId(3),
                "CPU Enemy 1",
                PlayerType.CPU,
                2,
                Color.red);

            var player4 = new PlayerState(
                new PlayerId(4),
                "CPU Enemy 2",
                PlayerType.CPU,
                2,
                Color.yellow);

            Check(
                "Valid player ID",
                new PlayerId(1).IsValid);

            Check(
                "Invalid player ID rejected",
                !new PlayerId(5).IsValid);

            Check(
                "Neutral player identified",
                PlayerId.Neutral.IsNeutral);

            Check(
                "Neutral player is not a participant",
                !PlayerId.Neutral.IsValid);

            Check(
                "Human registration",
                registry.Register(player1));

            Check(
                "CPU registration",
                registry.Register(player2));

            Check(
                "Duplicate registration rejected",
                !registry.Register(player1));

            Check(
                "Third player registration",
                registry.Register(player3));

            Check(
                "Fourth player registration",
                registry.Register(player4));

            Check(
                "Four-player limit reached",
                registry.IsFull);

            Check(
                "Correct player count",
                registry.Count == 4);

            Check(
                "Player lookup",
                registry.TryGet(
                    new PlayerId(1),
                    out PlayerState resolved)
                && ReferenceEquals(resolved, player1));

            Check(
                "Human identification",
                player1.IsHuman);

            Check(
                "CPU identification",
                player2.IsCPU);

            Check(
                "Allied civilizations",
                registry.AreAllies(player1.Id, player2.Id));

            Check(
                "Enemy civilizations",
                registry.AreEnemies(player1.Id, player3.Id));

            Check(
                "Allies are not enemies",
                !registry.AreEnemies(player1.Id, player2.Id));

            Check(
                "Neutral ownership is not an enemy player",
                !registry.AreEnemies(
                    player1.Id,
                    PlayerId.Neutral));

            Check(
                "Four active players",
                registry.GetActivePlayerCount() == 4);

            player4.MarkDefeated();

            Check(
                "Player defeat recorded",
                player4.IsDefeated);

            Check(
                "Active player count after defeat",
                registry.GetActivePlayerCount() == 3);

            registry.Clear();

            Check(
                "Registry reset",
                registry.Count == 0);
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