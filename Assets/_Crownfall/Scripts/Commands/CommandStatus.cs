namespace Crownfall.Commands
{
    public enum CommandStatus
    {
        Success = 0,
        InvalidCommand = 1,
        InvalidPlayer = 2,
        PlayerDefeated = 3,
        EmptySelection = 4,
        EntityNotFound = 5,
        EntityDestroyed = 6,
        OwnershipMismatch = 7,
        InvalidEntityType = 8,
        InvalidDestination = 9,
        UnsupportedCommand = 10,
        SelectionLimitExceeded = 11
    }
}