namespace CloudSave.Worker;

/// <summary>Log mínimo a un archivo (Windows, donde el servicio no tiene consola). Se rota a 1 MB.</summary>
public sealed class FileLoggerProvider(string path) : ILoggerProvider
{
    private const long MaxBytes = 1024 * 1024;
    private readonly object _lock = new();

    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);
    public void Dispose() { }

    private void Write(string line)
    {
        lock (_lock)
        {
            try
            {
                if (File.Exists(path) && new FileInfo(path).Length > MaxBytes)
                    File.Move(path, path + ".1", overwrite: true);
                File.AppendAllText(path, line + Environment.NewLine);
            }
            catch (IOException) { /* el log nunca debe tumbar el servicio */ }
        }
    }

    private sealed class FileLogger(FileLoggerProvider provider, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;
            var source = category.Contains("CloudSave") ? "" : $" [{category}]";
            var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {logLevel,-11}{source} {formatter(state, exception)}";
            if (exception != null) line += Environment.NewLine + exception;
            provider.Write(line);
        }
    }
}
