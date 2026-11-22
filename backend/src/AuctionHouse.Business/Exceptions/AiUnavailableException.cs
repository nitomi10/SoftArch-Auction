namespace AuctionHouse.Business.Exceptions;

public sealed class AiUnavailableException : Exception
{
    public AiUnavailableException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
