using JorgeCostaMacia.Bus.Domain;
using JorgeCostaMacia.Bus.Domain.Contexts;
using JorgeCostaMacia.Bus.Domain.Messages;

namespace JorgeCostaMacia.Bus.Tests.Domain.Contexts;

public sealed class IMessageContextTests
{
    [Fact]
    public void AContextOfASpecificMessage_FlowsAsAContextOfAMoreGeneralOne()
    {
        OrderCreated message = new OrderCreated(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);
        IMessageContext<OrderCreated> context = new MessageContext<OrderCreated>(message);

        IMessageContext<ITracedMessage> traced = context;

        Assert.Same(message, traced.Message);
        Assert.IsAssignableFrom<IMessageContext<IMessage>>(context);
    }

    [Fact]
    public void AContextOfRawText_FlowsAsAContextOfObject()
    {
        IMessageContext<string> context = new MessageContext<string>("{\"broken\":");

        IMessageContext<object> raw = context;

        Assert.Equal("{\"broken\":", raw.Message);
    }

    private sealed record OrderCreated(
        Guid AggregateId,
        Guid AggregateCorrelationId,
        DateTime AggregateOccurredAt
    ) : ITracedMessage;

    private sealed class MessageContext<TMessage> : IMessageContext<TMessage>
    {
        public MessageContext(TMessage message)
        {
            Message = message;
        }

        public TMessage Message { get; }
    }
}
