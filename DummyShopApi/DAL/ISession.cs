using System.Data;

namespace DummyShopApi.DAL
{
    public interface ISession
    {
        EDbType DBType { get; }

        IDbConnection? Connection { get; }

        IDbTransaction? Transaction { get; }

        Task<IDbConnection> OpenConnectionAsync();

        Task BeginTransactionAsync();

        Task CommitAsync();

        Task RollBackAsync();
    }
}
