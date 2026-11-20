namespace AuctionHouse.Business.Exceptions;

/// <summary>The request conflicts with the current state, e.g. editing an auction that already started (HTTP 409).</summary>
public sealed class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}
