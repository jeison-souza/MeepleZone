using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;

namespace MeepleZone.Systeme.Courriel.Test;

/// <summary>Garde les messages écrits dans le journal pour les vérifier.</summary>
internal sealed class CollecteurJournal : ILoggerProvider, ILogger
{
    public List<string> Messages { get; } = [];

    public ILogger CreateLogger(string categorie) => this;

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull
    {
        return null;
    }

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        Messages.Add(formatter(state, exception));
    }

    public void Dispose()
    {
    }
}
