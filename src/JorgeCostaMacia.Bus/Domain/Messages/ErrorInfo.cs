using System.Collections;
using System.Collections.Immutable;
using System.Text.Json;

namespace JorgeCostaMacia.Bus.Domain.Messages;

/// <summary>
/// A serializable, recursive model of a failure — the exception's type, message, source, stack trace
/// and attached data, plus its inner exception as another <see cref="ErrorInfo"/>, so the whole cause chain is
/// captured (a raw <see cref="Exception"/> does not serialize cleanly). Carried by an
/// <see cref="IErrorMessage"/> so tooling can read <b>and</b> query a parked failure — filter by the
/// inner cause's type, not just read a flattened string.
/// </summary>
public sealed record ErrorInfo
{
    /// <summary>The Web options that the Kafka and RabbitMQ transports serialize their messages with.</summary>
    private static readonly JsonSerializerOptions _options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

    /// <summary>
    /// Full type name of the exception, as <see cref="System.Type.ToString"/> gives it: the namespace and the
    /// name, and for a generic type its arguments without their assembly (<c>Shop.Failed`1[System.Int32]</c>),
    /// so the same exception keeps the same name on every runtime version.
    /// </summary>
    public string Type { get; init; }

    /// <summary>The exception's message.</summary>
    public string Message { get; init; }

    /// <summary>The exception's source (the application or object that caused it), when available.</summary>
    public string? Source { get; init; }

    /// <summary>The exception's stack trace, when available.</summary>
    public string? StackTrace { get; init; }

    /// <summary>The inner exception as its own <see cref="ErrorInfo"/>, or <see langword="null"/> when there is none —
    /// the cause chain, all the way down.</summary>
    public ErrorInfo? InnerError { get; init; }

    /// <summary>
    /// The exception's <see cref="Exception.Data"/> — arbitrary key/value diagnostics the thrower
    /// attached (validation failures, correlation ids, the fields of a database error…). Each value is the
    /// <see cref="JsonElement"/> of what it held when <see cref="Create"/> ran, written with the Web options
    /// that the transports use, or its text when it cannot be written as JSON. Empty when the exception
    /// carried none.
    /// </summary>
    public ImmutableDictionary<string, object?> Data { get; init; }

    /// <summary>Creates the model over the exception's details, its attached data and its inner cause.</summary>
    /// <param name="type">Full type name of the exception, as <see cref="System.Type.ToString"/> gives it.</param>
    /// <param name="message">The exception's message.</param>
    /// <param name="source">The exception's source, when available.</param>
    /// <param name="stackTrace">The exception's stack trace, when available.</param>
    /// <param name="data">The exception's attached key/value diagnostics.</param>
    /// <param name="innerError">The inner exception as its own model, or <see langword="null"/>.</param>
    public ErrorInfo(
        string type,
        string message,
        string? source,
        string? stackTrace,
        ImmutableDictionary<string, object?> data,
        ErrorInfo? innerError
    )
    {
        Type = type;
        Message = message;
        Source = source;
        StackTrace = stackTrace;
        Data = data;
        InnerError = innerError;
    }

    /// <summary>Models an exception and its whole inner-exception chain recursively.</summary>
    /// <param name="exception">The exception to model.</param>
    /// <returns>The serializable model of the exception and its cause chain.</returns>
    public static ErrorInfo Create(Exception exception)
    {
        Type type = exception.GetType();

        return new ErrorInfo(
            type.ToString(),
            exception.Message,
            exception.Source,
            exception.StackTrace,
            ExtractData(exception),
            exception.InnerException is null ? null : Create(exception.InnerException));
    }

    /// <summary>Captures the exception's <see cref="Exception.Data"/> as a serializable dictionary — keys as text
    /// (a key with no text is the empty key), the last wins on a collision, values captured through
    /// <see cref="Snapshot"/>; empty when there is none.</summary>
    private static ImmutableDictionary<string, object?> ExtractData(Exception exception)
    {
        if (exception.Data.Count == 0)
        {
            return ImmutableDictionary<string, object?>.Empty;
        }

        ImmutableDictionary<string, object?>.Builder data = ImmutableDictionary.CreateBuilder<string, object?>();

        foreach (DictionaryEntry entry in exception.Data)
        {
            data[entry.Key.ToString() ?? string.Empty] = Snapshot(entry.Value);
        }

        return data.ToImmutable();
    }

    /// <summary>
    /// Writes a value as JSON now, with the Web options that the transports use, and keeps that JSON: what is parked is
    /// already valid JSON, so no later serialization can fail on it, and it holds the value as it was at the failure.
    /// A value that cannot be written (a reference cycle, a <see cref="System.Type"/>, a delegate, two properties whose
    /// names collide in camelCase…) is captured as its text. The parked error travels serialized through both failure
    /// lanes — a value that cannot serialize would poison them and turn the failure into a hot redelivery loop.
    /// </summary>
    private static object? Snapshot(object? value)
    {
        if (value is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.SerializeToElement(value, _options);
        }
        catch (Exception)
        {
            return value.ToString();
        }
    }
}
