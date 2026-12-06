# contexts/context-facets Specification

## Purpose

Lets the context facets that carry the two real objects of a delivery, the message and the transport, flow as their more general shapes, so code shared across messages or transports can type against them.

## Requirements

### Requirement: The message facet is covariant

`IMessageContext<TMessage>` SHALL be covariant in `TMessage`, so a context closed over a specific message is also a context of any type that the message derives from or implements.

#### Scenario: A specific message as a traced message

- GIVEN a context that implements `IMessageContext<OrderCreated>`, where `OrderCreated` implements `ITracedMessage`, WHEN it is assigned to an `IMessageContext<ITracedMessage>`, THEN it compiles and its `Message` is the same `OrderCreated`

#### Scenario: Raw text as an object

- GIVEN a fault context that implements `IMessageContext<string>` with the text `{"broken":`, WHEN it is assigned to an `IMessageContext<object>`, THEN its `Message` is `{"broken":`

### Requirement: The transport facet is covariant

`ITransportContext<TTransport>` SHALL be covariant in `TTransport`, so a context closed over a concrete transport is also a context of `ITransport`.

#### Scenario: A concrete transport as the general transport

- GIVEN a context that implements `ITransportContext<KafkaLikeTransport>`, where `KafkaLikeTransport` implements `ITransport`, WHEN it is assigned to an `ITransportContext<ITransport>`, THEN it compiles and its `Transport` is the same object
