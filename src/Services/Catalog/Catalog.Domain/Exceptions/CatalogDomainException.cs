namespace Catalog.Domain.Exceptions;

public sealed class CatalogDomainException : Exception
{
    public CatalogDomainException(string message)
        : base(message)
    {
    }
}
