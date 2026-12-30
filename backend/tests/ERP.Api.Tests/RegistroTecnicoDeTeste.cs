using System.Collections.Concurrent;
using System.Globalization;
using Microsoft.Extensions.Logging;

namespace ERP.Api.Tests;

/// <summary>
/// Destino de logs só de teste (CA-439): recebe os registros técnicos da Api com os níveis da configuração, como o console, e
/// guarda de cada um a categoria e o texto: a mensagem formatada, os valores estruturados e a exceção, que um destino de logs
/// também gravaria. Os escopos ficam de fora.
/// </summary>
public sealed class RegistroTecnicoDeTeste : ILoggerProvider
{
    private readonly ConcurrentQueue<(string Categoria, string Texto)> _registros = new();

    public IReadOnlyCollection<(string Categoria, string Texto)> Registros => [.. _registros];

    public void Limpar() => _registros.Clear();

    public ILogger CreateLogger(string categoryName) => new Registrador(categoryName, _registros);

    public void Dispose()
    {
    }

    private sealed class Registrador(string categoria, ConcurrentQueue<(string Categoria, string Texto)> registros) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            IEnumerable<string?> valores = state is IEnumerable<KeyValuePair<string, object?>> pares
                ? pares.Select(par => Convert.ToString(par.Value, CultureInfo.InvariantCulture))
                : [];
            IEnumerable<string?> partes = [formatter(state, exception), .. valores, exception?.ToString()];
            registros.Enqueue((categoria, string.Join(" | ", partes)));
        }
    }
}
