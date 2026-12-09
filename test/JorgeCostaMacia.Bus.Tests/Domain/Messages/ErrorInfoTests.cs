using System.Text.Json;
using System.Text.Json.Serialization;
using JorgeCostaMacia.Bus.Domain.Messages;

namespace JorgeCostaMacia.Bus.Tests.Domain.Messages;

public sealed class ErrorInfoTests
{
    [Fact]
    public void Create_WithAThrownException_MapsTypeMessageAndStackTrace()
    {
        Exception thrown = Throw(new InvalidOperationException("boom"));

        ErrorInfo error = ErrorInfo.Create(thrown);

        Assert.Equal("System.InvalidOperationException", error.Type);
        Assert.Equal("boom", error.Message);
        Assert.NotNull(error.StackTrace);
        Assert.Null(error.InnerError);
    }

    [Fact]
    public void Create_WithANestedInnerChain_RecursesThroughIt()
    {
        InvalidOperationException outer = new InvalidOperationException(
            "outer",
            new ArgumentException(
                "middle",
                new FormatException("deepest")));

        ErrorInfo error = ErrorInfo.Create(outer);

        Assert.Equal("outer", error.Message);
        Assert.Equal("System.ArgumentException", error.InnerError?.Type);
        Assert.Equal("System.FormatException", error.InnerError?.InnerError?.Type);
        Assert.Null(error.InnerError?.InnerError?.InnerError);
    }

    [Fact]
    public void Create_NoData_YieldsEmptyDictionary()
        => Assert.Empty(ErrorInfo.Create(new InvalidOperationException("boom")).Data);

    [Fact]
    public void Create_ExtractsData_StringifyingNonStringKeys()
    {
        InvalidOperationException exception = new InvalidOperationException("boom");
        exception.Data["order"] = "42";
        exception.Data[7] = "seven";
        exception.Data["nothing"] = null;

        ErrorInfo error = ErrorInfo.Create(exception);

        Assert.Equal("42", Json(error.Data["order"]).GetString());
        Assert.Equal("seven", Json(error.Data["7"]).GetString());   // non-string keys travel as their ToString
        Assert.Null(error.Data["nothing"]);
        Assert.Equal(3, error.Data.Count);
    }

    [Fact]
    public void Create_UnserializableDataValues_TravelAsText()
    {
        // the parked error is serialized through both failure lanes — a value that cannot serialize
        // (a reference cycle, a Type…) must degrade to its text instead of poisoning the park and
        // turning the failure into a hot redelivery loop.
        InvalidOperationException exception = new InvalidOperationException("boom");
        Dictionary<string, object> cyclic = new Dictionary<string, object>();
        cyclic["self"] = cyclic;
        exception.Data["cyclic"] = cyclic;
        exception.Data["type"] = typeof(InvalidOperationException);
        exception.Data["order"] = 42;

        ErrorInfo error = ErrorInfo.Create(exception);

        Assert.IsType<string>(error.Data["cyclic"]);
        Assert.Equal(typeof(InvalidOperationException).ToString(), error.Data["type"]);
        Assert.Equal(42, Json(error.Data["order"]).GetInt32());   // serializable values keep their JSON shape
    }

    [Fact]
    public void Create_WithAThrownException_MapsItsSource()
    {
        Exception thrown = Throw(new InvalidOperationException("boom"));

        ErrorInfo error = ErrorInfo.Create(thrown);

        Assert.NotNull(error.Source);            // the runtime stamps Source when the exception is thrown
        Assert.Equal(thrown.Source, error.Source);
    }

    [Fact]
    public void JsonRoundTrip_WithTheWebOptions_PreservesTheParkedContract()
    {
        // the parked failure travels serialized through both failure lanes and tooling reads it back
        // with the Web options — Type/Message/Source/StackTrace and the whole inner-cause chain survive.
        Exception thrown = Throw(new InvalidOperationException(
            "outer",
            new FormatException("inner")));
        ErrorInfo error = ErrorInfo.Create(thrown);
        JsonSerializerOptions options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        ErrorInfo roundTripped = JsonSerializer.Deserialize<ErrorInfo>(
            JsonSerializer.Serialize(error, options),
            options)!;

        Assert.Equal(error.Type, roundTripped.Type);
        Assert.Equal(error.Message, roundTripped.Message);
        Assert.Equal(error.Source, roundTripped.Source);
        Assert.Equal(error.StackTrace, roundTripped.StackTrace);
        Assert.Equal("System.FormatException", roundTripped.InnerError?.Type);
        Assert.Equal("inner", roundTripped.InnerError?.Message);
        Assert.Null(roundTripped.InnerError?.InnerError);
    }

    [Fact]
    public void Create_DataKeyCollision_LastStringifiedWriteWins()
    {
        // an int key and a string key that stringify to the same text collapse to one entry — the
        // later write wins (Exception.Data preserves insertion order).
        InvalidOperationException exception = new InvalidOperationException("boom");
        exception.Data[7] = "int-seven";
        exception.Data["7"] = "string-seven";

        ErrorInfo error = ErrorInfo.Create(exception);

        Assert.Equal("string-seven", Json(error.Data["7"]).GetString());
        Assert.Single(error.Data);
    }

    [Fact]
    public void Create_ADataValueThatTheWebOptionsCannotWrite_TravelsAsTextAndTheErrorStillSerializes()
    {
        // Name and the property named "name" collide in camelCase: the default options write the value, the Web
        // options of the transports do not. The value must degrade to text, so the parked error still serializes.
        InvalidOperationException exception = new InvalidOperationException("boom");
        exception.Data["payload"] = new CamelCaseCollision { Name = "a", Alias = "b" };

        ErrorInfo error = ErrorInfo.Create(exception);

        Assert.IsType<string>(error.Data["payload"]);
        Assert.Contains(
            "\"boom\"",
            JsonSerializer.Serialize(error, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Create_ADataValueChangedLater_KeepsTheValueOfTheFailure()
    {
        List<int> ids = new List<int> { 1 };
        InvalidOperationException exception = new InvalidOperationException("boom");
        exception.Data["ids"] = ids;

        ErrorInfo error = ErrorInfo.Create(exception);
        ids.Add(2);

        Assert.Equal("[1]", Json(error.Data["ids"]).GetRawText());
    }

    [Fact]
    public void Create_ADataObject_IsWrittenWithTheWebOptions()
    {
        InvalidOperationException exception = new InvalidOperationException("boom");
        exception.Data["order"] = new OrderData("A-1", 3);

        ErrorInfo error = ErrorInfo.Create(exception);

        Assert.Equal("{\"number\":\"A-1\",\"lines\":3}", Json(error.Data["order"]).GetRawText());
    }

    [Fact]
    public void Create_ADataKeyWithNoText_UsesTheEmptyKey()
    {
        InvalidOperationException exception = new InvalidOperationException("boom");
        exception.Data[new KeyWithNoText()] = "x";

        ErrorInfo error = ErrorInfo.Create(exception);

        Assert.Equal("x", Json(error.Data[string.Empty]).GetString());
    }

    [Fact]
    public void Create_AGenericException_NamesItsArgumentsWithoutTheirAssembly()
        => Assert.Equal(
            "JorgeCostaMacia.Bus.Tests.Domain.Messages.GenericFailure`1[System.Int32]",
            ErrorInfo.Create(new GenericFailure<int>()).Type);

    [Fact]
    public void Create_ANestedException_KeepsItsDeclaringType()
        => Assert.Equal(
            "JorgeCostaMacia.Bus.Tests.Domain.Messages.ErrorInfoTests+NestedFailure",
            ErrorInfo.Create(new NestedFailure()).Type);

    [Fact]
    public void JsonRoundTrip_WithData_KeepsTheValues()
    {
        InvalidOperationException exception = new InvalidOperationException("boom");
        exception.Data["TableName"] = "Orders";
        exception.Data["order"] = new OrderData("A-1", 3);
        JsonSerializerOptions options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        ErrorInfo roundTripped = JsonSerializer.Deserialize<ErrorInfo>(
            JsonSerializer.Serialize(ErrorInfo.Create(exception), options),
            options)!;

        Assert.Equal("Orders", Json(roundTripped.Data["TableName"]).GetString());
        Assert.Equal("A-1", Json(roundTripped.Data["order"]).GetProperty("number").GetString());
    }

    // the deepest data value that the error itself can hold: 64 levels of JSON, less two of the transport, one of the
    // error and one of its Data.
    private const int DeepestValue = 60;

    // the inner errors that ErrorInfo models one by one before the rest of the chain becomes text.
    private const int MaxInnerErrors = 32;

    [Fact]
    public void Create_ADataValueAtTheDeepestDepth_KeepsItsJsonAndTheParkedErrorSerializes()
    {
        InvalidOperationException exception = new InvalidOperationException("boom");
        exception.Data["deep"] = Nested(DeepestValue);

        ErrorInfo error = ErrorInfo.Create(exception);

        Json(error.Data["deep"]);
        Assert.Contains("\"boom\"", Parked(error), StringComparison.Ordinal);
    }

    [Fact]
    public void Create_ADataValueOneLevelDeeper_TravelsAsTextAndTheParkedErrorSerializes()
    {
        InvalidOperationException exception = new InvalidOperationException("boom");
        exception.Data["deep"] = Nested(DeepestValue + 1);

        ErrorInfo error = ErrorInfo.Create(exception);

        Assert.IsType<string>(error.Data["deep"]);
        Assert.Contains("\"boom\"", Parked(error), StringComparison.Ordinal);
    }

    [Fact]
    public void Create_ADeepDataValueOnAnInnerError_CountsTheLevelsOfTheErrorsAbove()
    {
        // the inner error is one level deeper than its outer error, so it holds one level less of data.
        InvalidOperationException inner = new InvalidOperationException("inner");
        inner.Data["deep"] = Nested(DeepestValue);
        InvalidOperationException outer = new InvalidOperationException("outer", inner);

        ErrorInfo error = ErrorInfo.Create(outer);

        Assert.IsType<string>(error.InnerError?.Data["deep"]);
        Assert.Contains("\"inner\"", Parked(error), StringComparison.Ordinal);
    }

    [Fact]
    public void Create_AChainLongerThanTheLimit_EndsWithTheRestAsTextAndTheParkedErrorSerializes()
    {
        Exception chain = new FormatException("deepest");

        for (int i = 0; i < 70; i++)
        {
            chain = new InvalidOperationException($"level {69 - i}", chain);
        }

        ErrorInfo error = ErrorInfo.Create(chain);

        ErrorInfo last = error;
        int modeled = 0;

        while (last.InnerError is not null)
        {
            last = last.InnerError;
            modeled++;
        }

        Assert.Equal(MaxInnerErrors, modeled);
        Assert.Contains("deepest", last.Message, StringComparison.Ordinal);
        Assert.Contains("\"level 0\"", Parked(error), StringComparison.Ordinal);
    }

    [Fact]
    public void Create_AChainAtTheLimit_ModelsEveryError()
    {
        Exception chain = new FormatException("deepest");

        for (int i = 0; i < MaxInnerErrors; i++)
        {
            chain = new InvalidOperationException("level", chain);
        }

        ErrorInfo last = ErrorInfo.Create(chain);

        while (last.InnerError is not null)
        {
            last = last.InnerError;
        }

        Assert.Equal("System.FormatException", last.Type);
        Assert.Equal("deepest", last.Message);
    }

    // the error as a transport parks it: inside its error message, with the one spare level on top, and the Web options.
    private static string Parked(ErrorInfo error)
        => JsonSerializer.Serialize(
            new Dictionary<string, object>
            {
                ["spare"] = new Dictionary<string, object> { ["error"] = error }
            },
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

    // arrays nested depth levels deep, with a number in the deepest one.
    private static object Nested(int depth)
    {
        object value = new int[] { 1 };

        for (int i = 1; i < depth; i++)
        {
            value = new object[] { value };
        }

        return value;
    }

    private static JsonElement Json(object? value) => Assert.IsType<JsonElement>(value);

    private sealed class NestedFailure : Exception;

    private sealed record OrderData(string Number, int Lines);

    private sealed class KeyWithNoText
    {
        public override string? ToString() => null;
    }

    private sealed class CamelCaseCollision
    {
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Alias { get; set; } = string.Empty;
    }

    private static Exception Throw(Exception exception)
    {
        try
        {
            throw exception;
        }
        catch (Exception thrown)
        {
            return thrown;
        }
    }
}

// a top-level generic exception, for its type name; internal, so it needs no standard constructors (CA1032).
internal sealed class GenericFailure<T> : Exception;
