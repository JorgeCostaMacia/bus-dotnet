using JorgeCostaMacia.Bus.Domain;
using JorgeCostaMacia.Bus.Domain.Contexts;

namespace JorgeCostaMacia.Bus.Tests.Domain.Contexts;

public sealed class ITransportContextTests
{
    [Fact]
    public void AContextOfAConcreteTransport_FlowsAsAContextOfTheGeneralTransport()
    {
        KafkaLikeTransport transport = new KafkaLikeTransport("orders", 3);
        ITransportContext<KafkaLikeTransport> context = new TransportContext<KafkaLikeTransport>(transport);

        ITransportContext<ITransport> general = context;

        Assert.Same(transport, general.Transport);
    }

    private sealed record KafkaLikeTransport(
        string Topic,
        int Partition
    ) : ITransport;

    private sealed class TransportContext<TTransport> : ITransportContext<TTransport>
        where TTransport : ITransport
    {
        public TransportContext(TTransport transport)
        {
            Transport = transport;
        }

        public TTransport Transport { get; }
    }
}
