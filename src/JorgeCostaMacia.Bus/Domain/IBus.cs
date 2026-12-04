namespace JorgeCostaMacia.Bus.Domain;

/// <summary>
/// Marker for a message bus, so concrete transports can be registered and declared under a single
/// abstraction (e.g. <c>IBus kafkaBus = …</c>). Implemented through <c>ISenderBus&lt;TMessage&gt;</c>,
/// <c>IPublisherBus&lt;TMessage&gt;</c> and their batch counterparts.
/// </summary>
public interface IBus { }
