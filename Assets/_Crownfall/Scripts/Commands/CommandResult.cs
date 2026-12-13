namespace Crownfall.Commands
{
    public sealed class CommandResult
    {
        public CommandStatus Status { get; }

        public string Message { get; }

        public int AffectedEntityCount { get; }

        public bool IsSuccess =>
            Status == CommandStatus.Success;

        private CommandResult(
            CommandStatus status,
            string message,
            int affectedEntityCount)
        {
            Status = status;
            Message = message;
            AffectedEntityCount = affectedEntityCount;
        }

        public static CommandResult Accepted(
            int affectedEntityCount)
        {
            return new CommandResult(
                CommandStatus.Success,
                "Command accepted.",
                affectedEntityCount);
        }

        public static CommandResult Rejected(
            CommandStatus status,
            string message)
        {
            return new CommandResult(
                status,
                message,
                0);
        }

        public override string ToString()
        {
            return $"{Status}: {Message} " +
                   $"Affected entities: {AffectedEntityCount}";
        }
    }
}