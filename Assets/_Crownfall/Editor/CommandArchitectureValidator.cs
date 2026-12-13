using System;
using System.Collections.Generic;
using Crownfall.Commands;
using Crownfall.Entities;
using Crownfall.Movement;
using Crownfall.Players;
using UnityEditor;
using UnityEngine;
using EntityId = Crownfall.Entities.EntityId;

namespace Crownfall.Editor
{
    public static class CommandArchitectureValidator
    {
        private static int passed;
        private static int failed;

        [MenuItem(
            "Crownfall/Validation/Validate Command Architecture")]
        public static void Validate()
        {
            passed = 0;
            failed = 0;

            Debug.Log(
                "[Crownfall] Starting command validation.");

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
                    "[Crownfall] COMMAND VALIDATION PASSED: " +
                    $"{passed} tests passed, 0 failed.");
            }
            else
            {
                Debug.LogError(
                    "[Crownfall] COMMAND VALIDATION FAILED: " +
                    $"{passed} passed, {failed} failed.");
            }
        }

        private static void RunTests()
        {
            var players = new PlayerRegistry();

            var humanId = new PlayerId(1);
            var cpuId = new PlayerId(2);

            var human = new PlayerState(
                humanId,
                "Human",
                PlayerType.Human,
                1,
                Color.blue);

            var cpu = new PlayerState(
                cpuId,
                "CPU",
                PlayerType.CPU,
                2,
                Color.red);

            players.Register(human);
            players.Register(cpu);

            var entities =
                new EntityRegistry(players);

            var orders =
                new UnitOrderRegistry();

            var processor =
                new CommandProcessor(
                    players,
                    entities,
                    orders);

            GameEntity unit1 = entities.Create(
                humanId,
                EntityType.Unit,
                Vector3.zero);

            GameEntity unit2 = entities.Create(
                humanId,
                EntityType.Unit,
                Vector3.one);

            GameEntity enemy = entities.Create(
                cpuId,
                EntityType.Unit,
                new Vector3(20, 0, 20));

            GameEntity building = entities.Create(
                humanId,
                EntityType.Building,
                new Vector3(5, 0, 5));

            GameEntity resource = entities.Create(
                PlayerId.Neutral,
                EntityType.Resource,
                new Vector3(8, 0, 8));

            Vector3 destination =
                new Vector3(15, 0, 15);

            CommandResult result;

            // Test 1
            result = processor.Process(
                humanId,
                new MoveCommand(
                    new[] { unit1.Id },
                    destination));

            Check(
                "Single unit move accepted",
                result.IsSuccess);

            // Test 2
            Check(
                "Correct affected unit count",
                result.AffectedEntityCount == 1);

            // Test 3
            Check(
                "Move order stored",
                orders.HasOrder(unit1.Id));

            // Test 4
            Check(
                "Correct move destination",
                orders.TryGet(
                    unit1.Id,
                    out UnitOrder order) &&
                order.Destination == destination);

            // Test 5
            Check(
                "Move order has correct type",
                order.Type == UnitOrderType.Move);

            // Test 6
            Check(
                "Command does not teleport units",
                unit1.Position == Vector3.zero);

            // Test 7
            result = processor.Process(
                humanId,
                new MoveCommand(
                    new[] { unit1.Id, unit2.Id },
                    destination));

            Check(
                "Group move accepted",
                result.IsSuccess &&
                result.AffectedEntityCount == 2);

            // Test 8
            Check(
                "Orders assigned to both units",
                orders.HasOrder(unit1.Id) &&
                orders.HasOrder(unit2.Id));

            // Test 9
            result = processor.Process(
                humanId,
                new MoveCommand(
                    new[] { enemy.Id },
                    destination));

            Check(
                "Enemy unit command rejected",
                result.Status ==
                    CommandStatus.OwnershipMismatch);

            // Test 10
            result = processor.Process(
                humanId,
                new MoveCommand(
                    new[] { building.Id },
                    destination));

            Check(
                "Building movement rejected",
                result.Status ==
                    CommandStatus.InvalidEntityType);

            // Test 11
            result = processor.Process(
                humanId,
                new MoveCommand(
                    new[] { resource.Id },
                    destination));

            Check(
                "Neutral resource command rejected",
                result.Status ==
                    CommandStatus.OwnershipMismatch);

            // Test 12
            result = processor.Process(
                new PlayerId(4),
                new MoveCommand(
                    new[] { unit1.Id },
                    destination));

            Check(
                "Unknown player rejected",
                result.Status ==
                    CommandStatus.InvalidPlayer);

            // Test 13
            result = processor.Process(
                humanId,
                new MoveCommand(
                    Array.Empty<EntityId>(),
                    destination));

            Check(
                "Empty selection rejected",
                result.Status ==
                    CommandStatus.EmptySelection);

            // Test 14
            result = processor.Process(
                humanId,
                new MoveCommand(
                    new[] { new EntityId(999) },
                    destination));

            Check(
                "Unknown entity rejected",
                result.Status ==
                    CommandStatus.EntityNotFound);

            // Test 15
            result = processor.Process(
                humanId,
                new MoveCommand(
                    new[] { unit1.Id },
                    new Vector3(float.NaN, 0, 0)));

            Check(
                "Invalid destination rejected",
                result.Status ==
                    CommandStatus.InvalidDestination);

            // Test 16
            Vector3 differentDestination =
                new Vector3(50, 0, 50);

            result = processor.Process(
                humanId,
                new MoveCommand(
                    new[] { unit1.Id, enemy.Id },
                    differentDestination));

            Check(
                "Mixed ownership command rejected",
                result.Status ==
                    CommandStatus.OwnershipMismatch);

            // Test 17
            Check(
                "Rejected command leaves orders unchanged",
                orders.TryGet(
                    unit1.Id,
                    out UnitOrder unchangedOrder) &&
                unchangedOrder.Destination == destination);

            // Test 18
            result = processor.Process(
                humanId,
                new MoveCommand(
                    new[]
                    {
                        unit1.Id,
                        unit1.Id,
                        unit1.Id
                    },
                    destination));

            Check(
                "Duplicate IDs handled correctly",
                result.IsSuccess &&
                result.AffectedEntityCount == 1);

            // Test 19
            result = processor.Process(
                humanId,
                new StopCommand(
                    new[] { unit1.Id }));

            Check(
                "Stop command accepted",
                result.IsSuccess);

            // Test 20
            Check(
                "Stop removes active order",
                !orders.HasOrder(unit1.Id));

            // Test 21
            Check(
                "Other unit order preserved",
                orders.HasOrder(unit2.Id));

            // Test 22
            result = processor.Process(
                cpuId,
                new MoveCommand(
                    new[] { enemy.Id },
                    destination));

            Check(
                "CPU uses same command processor",
                result.IsSuccess &&
                orders.HasOrder(enemy.Id));

            // Test 23
            cpu.MarkDefeated();

            result = processor.Process(
                cpuId,
                new StopCommand(
                    new[] { enemy.Id }));

            Check(
                "Defeated player command rejected",
                result.Status ==
                    CommandStatus.PlayerDefeated);

            // Test 24
            result = processor.Process(
                humanId,
                null);

            Check(
                "Null command rejected",
                result.Status ==
                    CommandStatus.InvalidCommand);

            // Test 25
            entities.Destroy(unit1.Id);

            result = processor.Process(
                humanId,
                new MoveCommand(
                    new[] { unit1.Id },
                    destination));

            Check(
                "Destroyed entity rejected",
                !result.IsSuccess);

            // Test 26
            var largeSelection =
                new List<EntityId>();

            for (int i = 0;
                 i <= CommandProcessor.MaxEntitiesPerCommand;
                 i++)
            {
                largeSelection.Add(unit2.Id);
            }

            result = processor.Process(
                humanId,
                new MoveCommand(
                    largeSelection,
                    destination));

            Check(
                "Oversized command rejected",
                result.Status ==
                    CommandStatus.SelectionLimitExceeded);

            // Test 27
            var originalSelection =
                new List<EntityId> { unit2.Id };

            var immutableCommand =
                new MoveCommand(
                    originalSelection,
                    destination);

            originalSelection.Clear();

            Check(
                "Command selection is immutable",
                immutableCommand.EntityIds.Count == 1);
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