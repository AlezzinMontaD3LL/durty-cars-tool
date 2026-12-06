namespace DurtyCarsTool.App.ViewModels;

public enum LogLevel
{
    Info,
    Success,
    Warning,
    Error,
    Muted
}

public sealed class LogEntry
{
    public LogEntry(LogLevel level, string message)
    {
        Level = level;
        Message = message;
        Time = DateTime.Now.ToString("HH:mm:ss");
    }

    public LogLevel Level { get; }
    public string Message { get; }
    public string Time { get; }
}

public sealed record OptionItem(string Value, string Label);
