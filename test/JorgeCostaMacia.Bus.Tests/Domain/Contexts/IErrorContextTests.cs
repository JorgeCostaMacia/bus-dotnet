using JorgeCostaMacia.Bus.Domain.Contexts;

namespace JorgeCostaMacia.Bus.Tests.Domain.Contexts;

public sealed class IErrorContextTests
{
    [Fact]
    public void AContextOfASpecificError_FlowsAsAContextOfTheGeneralException()
    {
        InvalidOperationException failure = new InvalidOperationException("boom");
        IErrorContext<InvalidOperationException> context = new ErrorContext<InvalidOperationException>(failure);

        IErrorContext<Exception> general = context;

        Assert.Same(failure, general.Error);
    }

    private sealed class ErrorContext<TError> : IErrorContext<TError>
        where TError : Exception
    {
        public ErrorContext(TError error)
        {
            Error = error;
        }

        public TError Error { get; }
    }
}
