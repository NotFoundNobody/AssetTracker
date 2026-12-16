using Core.Models;
using Microsoft.Extensions.Logging;
using System;
using System.IO;

namespace UI.Logging
{
    // Writes logs to a Logs folder next to the executable.
    public sealed class FileLoggerProvider : ILoggerProvider
    {
        private static readonly object SyncRoot = new();

        public ILogger CreateLogger(string categoryName)
        {
            return new FileLogger(categoryName);
        }

        public void Dispose()
        {
        }

        internal static void Write(string line)
        {
            try
            {
                lock (SyncRoot)
                {
                    string folder = Path.Combine(
                        AppContext.BaseDirectory, "Logs");

                    Directory.CreateDirectory(folder);

                    string file = Path.Combine(
                        folder,
                        $"app-{DateTime.Now:yyyyMMdd}.log");

                    File.AppendAllText(file, line + Environment.NewLine);
                }
            }
            catch
            {
                // Logging must never crash the app.
            }
        }

        private sealed class FileLogger(string categoryName) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) =>
                logLevel >= LogLevel.Information;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                if (!IsEnabled(logLevel))
                    return;

                string message = formatter(state, exception);

                string actor = string.IsNullOrEmpty(
                    CurrentUserContext.Username)
                    ? "-"
                    : CurrentUserContext.Username;

                Write(
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} " +
                    $"[{logLevel}] [{actor}] {categoryName}: {message}" +
                    (exception == null
                        ? string.Empty
                        : Environment.NewLine + exception));
            }
        }
    }
}
