using System;
using System.Collections.Generic;
using Crownfall.Entities;
using Crownfall.Movement;
using Crownfall.Players;
using UnityEngine;
using EntityId = Crownfall.Entities.EntityId;

namespace Crownfall.Commands
{
    public sealed class CommandProcessor
    {
        public const int MaxEntitiesPerCommand = 512;

        private readonly PlayerRegistry players;

        private readonly EntityRegistry entities;

        private readonly UnitOrderRegistry orders;

        public CommandProcessor(
            PlayerRegistry players,
            EntityRegistry entities,
            UnitOrderRegistry orders)
        {
            this.players = players
                ?? throw new ArgumentNullException(
                    nameof(players));

            this.entities = entities
                ?? throw new ArgumentNullException(
                    nameof(entities));

            this.orders = orders
                ?? throw new ArgumentNullException(
                    nameof(orders));
        }

        public CommandResult Process(
            PlayerId issuingPlayerId,
            IGameCommand command)
        {
            if (command == null)
            {
                return CommandResult.Rejected(
                    CommandStatus.InvalidCommand,
                    "Command cannot be null.");
            }

            if (!players.TryGet(
                issuingPlayerId,
                out PlayerState player))
            {
                return CommandResult.Rejected(
                    CommandStatus.InvalidPlayer,
                    "Issuing player is not registered.");
            }

            if (player.IsDefeated)
            {
                return CommandResult.Rejected(
                    CommandStatus.PlayerDefeated,
                    "Defeated players cannot issue commands.");
            }

            if (!(command is MoveCommand) &&
                !(command is StopCommand))
            {
                return CommandResult.Rejected(
                    CommandStatus.UnsupportedCommand,
                    "Command type is not implemented.");
            }

            if (command.EntityIds == null ||
                command.EntityIds.Count == 0)
            {
                return CommandResult.Rejected(
                    CommandStatus.EmptySelection,
                    "No entities were selected.");
            }

            if (command.EntityIds.Count >
                MaxEntitiesPerCommand)
            {
                return CommandResult.Rejected(
                    CommandStatus.SelectionLimitExceeded,
                    "Too many entities in one command.");
            }

            var validatedEntities =
                new List<EntityId>();

            var uniqueIds =
                new HashSet<EntityId>();

            foreach (EntityId entityId
                     in command.EntityIds)
            {
                if (!uniqueIds.Add(entityId))
                {
                    continue;
                }

                if (!entities.TryGet(
                    entityId,
                    out GameEntity entity))
                {
                    return CommandResult.Rejected(
                        CommandStatus.EntityNotFound,
                        $"Entity {entityId.Value} was not found.");
                }

                if (entity.IsDestroyed)
                {
                    return CommandResult.Rejected(
                        CommandStatus.EntityDestroyed,
                        $"Entity {entityId.Value} is destroyed.");
                }

                if (entity.OwnerId != issuingPlayerId)
                {
                    return CommandResult.Rejected(
                        CommandStatus.OwnershipMismatch,
                        $"Player does not own entity " +
                        $"{entityId.Value}.");
                }

                if (entity.Type != EntityType.Unit)
                {
                    return CommandResult.Rejected(
                        CommandStatus.InvalidEntityType,
                        $"Entity {entityId.Value} is not a unit.");
                }

                validatedEntities.Add(entityId);
            }

            switch (command)
            {
                case MoveCommand moveCommand:
                    return ProcessMove(
                        moveCommand,
                        validatedEntities);

                case StopCommand stopCommand:
                    return ProcessStop(
                        validatedEntities);

                default:
                    return CommandResult.Rejected(
                        CommandStatus.UnsupportedCommand,
                        "Command type is not implemented.");
            }
        }

        private CommandResult ProcessMove(
            MoveCommand command,
            List<EntityId> validatedEntities)
        {
            if (!IsFinite(command.Destination))
            {
                return CommandResult.Rejected(
                    CommandStatus.InvalidDestination,
                    "Move destination is invalid.");
            }

            foreach (EntityId entityId
                     in validatedEntities)
            {
                orders.SetMoveOrder(
                    entityId,
                    command.Destination);
            }

            return CommandResult.Accepted(
                validatedEntities.Count);
        }

        private CommandResult ProcessStop(
            List<EntityId> validatedEntities)
        {
            foreach (EntityId entityId
                     in validatedEntities)
            {
                orders.Stop(entityId);
            }

            return CommandResult.Accepted(
                validatedEntities.Count);
        }

        private static bool IsFinite(Vector3 value)
        {
            return
                !float.IsNaN(value.x) &&
                !float.IsNaN(value.y) &&
                !float.IsNaN(value.z) &&
                !float.IsInfinity(value.x) &&
                !float.IsInfinity(value.y) &&
                !float.IsInfinity(value.z);
        }
    }
}