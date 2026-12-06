namespace JorgeCostaMacia.Bus.Domain.Contexts;

/// <summary>
/// Envelope facet exposing the delivered message itself — one of the two real objects a delivery
/// carries (alongside the transport via <see cref="ITransportContext{TTransport}"/>). Every other
/// facet is a read-only projection over the message's envelope; this one is the message. Typically
/// the typed <see cref="IMessage"/>; fault contexts close it over a raw representation (e.g.
/// <see cref="string"/>) when the message could not be deserialized. Covariant, so a context closed over
/// a specific message flows wherever a more general one is required (a context of <c>OrderCreated</c> is an
/// <c>IMessageContext&lt;ITracedMessage&gt;</c>).
/// </summary>
/// <typeparam name="TMessage">The type of the delivered message.</typeparam>
public interface IMessageContext<out TMessage> : IContext
{
    /// <summary>The delivered message.</summary>
    TMessage Message { get; }
}
