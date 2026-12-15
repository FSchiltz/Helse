namespace Helse.Api.Data;

/// <summary>
/// Base interface for the database contexts.
/// </summary>
internal interface IRepository
{
    Task<ITransaction> BeginTransactionAsync();
}
