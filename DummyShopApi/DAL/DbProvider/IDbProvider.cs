using System.Data;

namespace DummyShopApi.DAL.DbProvider
{
    public interface IDbProvider
    {
        EDbType Type { get; }

        Task<IDbConnection> OpenConnectionAsync();

        Task<IDbTransaction> BeginTransactionAsync(
            IDbConnection connection);
    }
}
