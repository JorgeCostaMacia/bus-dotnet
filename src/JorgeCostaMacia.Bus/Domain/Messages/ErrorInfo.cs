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
    /// <summary>
    /// The most inner errors that are modeled one by one. The inner error at this level ends the chain: it holds its
    /// own inner exceptions as the text of its <see cref="Message"/>.
    /// </summary>
    private const int MaxInnerErrors = 32;

    /// <summary>
    /// The levels of JSON that a transport may write around the error: the error message that carries it
    /// (<c>CommandError</c>, <c>EventFault</c>…) and one more, to spare.
    /// </summary>
    private const int TransportLevels = 2;

    /// <summary>The deepest JSON that System.Text.Json writes with its default options, the transports' too.</summary>
    private const int MaxJsonDepth = 64;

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

    /// <summary>
    /// Models an exception and its inner-exception chain recursively. The model always serializes, also inside the
    /// error message of a transport: the first <see cref="MaxInnerErrors"/> inner errors are modeled one by one, and
    /// the last of them holds the rest of the chain as the text of <see cref="Exception.ToString"/>; a data value
    /// that would nest deeper than JSON allows at its place is kept as its text.
    /// </summary>
    /// <param name="exception">The exception to model.</param>
    /// <returns>The serializable model of the exception and its cause chain.</returns>
    public static ErrorInfo Create(Exception exception) => CreateAt(exception, 0);

    /// <summary>Models an exception at a level of the cause chain: 0 for the exception itself.</summary>
    private static ErrorInfo CreateAt(Exception exception, int level)
    {
        Type type = exception.GetType();
        bool last = level == MaxInnerErrors && exception.InnerException is not null;

        return new ErrorInfo(
            type.ToString(),
            last ? exception.ToString() : exception.Message,
            exception.Source,
            exception.StackTrace,
            ExtractData(exception, DataDepth(level)),
            exception.InnerException is null || last ? null : CreateAt(exception.InnerException, level + 1));
    }

    /// <summary>
    /// The deepest data value that an error at <paramref name="level"/> of the chain can hold: what JSON allows, less
    /// the levels of the transport, of each error above it, of the error itself and of its <see cref="Data"/>.
    /// </summary>
    private static int DataDepth(int level) => MaxJsonDepth - TransportLevels - level - 2;

    /// <summary>Captures the exception's <see cref="Exception.Data"/> as a serializable dictionary — keys as text
    /// (a key with no text is the empty key), the last wins on a collision, values captured through
    /// <see cref="Snapshot"/>; empty when there is none.</summary>
    private static ImmutableDictionary<string, object?> ExtractData(Exception exception, int maxDepth)
    {
        if (exception.Data.Count == 0)
        {
            return ImmutableDictionary<string, object?>.Empty;
        }

        ImmutableDictionary<string, object?>.Builder data = ImmutableDictionary.CreateBuilder<string, object?>();

        foreach (DictionaryEntry entry in exception.Data)
        {
            data[entry.Key.ToString() ?? string.Empty] = Snapshot(entry.Value, maxDepth);
        }

        return data.ToImmutable();
    }

    /// <summary>
    /// Writes a value as JSON now, with the Web options that the transports use, and keeps that JSON: what is parked is
    /// already valid JSON, so no later serialization can fail on it, and it holds the value as it was at the failure.
    /// A value that cannot be written (a reference cycle, a <see cref="System.Type"/>, a delegate, two properties whose
    /// names collide in camelCase…) is captured as its text. The parked error travels serialized through both failure
    /// lanes — a value that cannot serialize would poison them and turn the failure into a hot redelivery loop. So is a
    /// value that nests deeper than <paramref name="maxDepth"/>: written at its place in the error, it would pass the
    /// depth that JSON allows.
    /// </summary>
    private static object? Snapshot(object? value, int maxDepth)
    {
        if (value is null)
        {
            return null;
        }

        try
        {
            JsonElement element = JsonSerializer.SerializeToElement(value, _options);

            return Depth(element) <= maxDepth ? element : value.ToString();
        }
        catch (Exception)
        {
            return value.ToString();
        }
    }

    /// <summary>The levels of objects and arrays that a JSON value nests: 0 for a scalar, 1 for a flat object.</summary>
    private static int Depth(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object && element.ValueKind != JsonValueKind.Array)
        {
            return 0;
        }

        int deepest = 0;

        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty property in element.EnumerateObject())
            {
                deepest = Math.Max(deepest, Depth(property.Value));
            }
        }
        else
        {
            foreach (JsonElement item in element.EnumerateArray())
            {
                deepest = Math.Max(deepest, Depth(item));
            }
        }

        return deepest + 1;
    }
}
