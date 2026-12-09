# messages/error-info Specification

## Purpose

Models a failure so that a transport can always park it as JSON, and so that tooling can query the parked failure by its type on every runtime version.

## Requirements

### Requirement: The attached data is captured as JSON at the failure

`ErrorInfo.Create` SHALL capture each value of `Exception.Data` as the `JsonElement` of what it held when `Create` ran, written with the Web options of System.Text.Json, the options of the transports. A value that the Web options cannot write is captured as its text, so the `ErrorInfo` always serializes.

#### Scenario: An object

- GIVEN an exception whose `Data["order"]` is a record with `Number` = `A-1` and `Lines` = 3, WHEN `ErrorInfo.Create` runs, THEN `Data["order"]` is the JSON `{"number":"A-1","lines":3}`

#### Scenario: A value that only the default options can write

- GIVEN an exception whose `Data["payload"]` has the properties `Name` and `name`, WHEN `ErrorInfo.Create` runs and the result is serialized with the Web options, THEN `Data["payload"]` is its text and the serialization succeeds

#### Scenario: A value changed after the failure

- GIVEN an exception whose `Data["ids"]` is a list with 1, WHEN `ErrorInfo.Create` runs and 2 is added to the list after it, THEN `Data["ids"]` is `[1]`

#### Scenario: A key with no text

- GIVEN an exception whose `Data` has a key whose `ToString()` is null and the value `x`, WHEN `ErrorInfo.Create` runs, THEN it does not throw and `Data[""]` is `x`

### Requirement: The parked error stays within the JSON depth

`ErrorInfo.Create` SHALL give an `ErrorInfo` that serializes within the 64 levels of JSON of System.Text.Json, also inside the error message of a transport and one more level. It SHALL model the first 32 inner errors one by one; the 32nd holds the rest of the chain as the text of `Exception.ToString()` in its `Message`. A data value that would pass the depth at its place in the error SHALL be captured as its text.

#### Scenario: A data value at the deepest depth

- GIVEN an exception whose `Data["deep"]` nests 60 levels of arrays, WHEN `ErrorInfo.Create` runs, THEN `Data["deep"]` is its JSON and the error serializes two levels deep in an object

#### Scenario: A data value one level deeper

- GIVEN an exception whose `Data["deep"]` nests 61 levels of arrays, WHEN `ErrorInfo.Create` runs, THEN `Data["deep"]` is its text and the error serializes two levels deep in an object

#### Scenario: A long cause chain

- GIVEN an exception with 71 exceptions in its cause chain, WHEN `ErrorInfo.Create` runs, THEN 32 inner errors are modeled, the message of the last one contains the message of the deepest exception, and the error serializes two levels deep in an object

### Requirement: The type name has no assembly details

`ErrorInfo.Type` SHALL be the full type name as `Type.ToString()` gives it: for a generic exception, its arguments without assembly, version or key, so the same exception has the same name on every runtime version.

#### Scenario: A generic exception

- GIVEN a `Shop.GenericFailure<int>` exception, WHEN `ErrorInfo.Create` runs, THEN `Type` is ``Shop.GenericFailure`1[System.Int32]``

#### Scenario: A plain exception

- GIVEN an `InvalidOperationException`, WHEN `ErrorInfo.Create` runs, THEN `Type` is `System.InvalidOperationException`
