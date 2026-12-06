using System;

namespace Microsoft.eShopWeb.ApplicationCore.Exceptions;

public class InsufficientStockException : Exception
{
    public InsufficientStockException(int catalogItemId, int requested, int available)
        : base($"Insufficient stock for catalog item {catalogItemId}: requested {requested}, available {available}")
    {
    }

    protected InsufficientStockException(System.Runtime.Serialization.SerializationInfo info, System.Runtime.Serialization.StreamingContext context) : base(info, context)
    {
    }

    public InsufficientStockException(string message) : base(message)
    {
    }

    public InsufficientStockException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
