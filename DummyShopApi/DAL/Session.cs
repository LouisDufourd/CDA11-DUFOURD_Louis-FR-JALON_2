using DummyShopApi.DAL.DbProvider;
using System.Data;
using System.Data.Common;

namespace DummyShopApi.DAL
{
    public class Session : ISession, IAsyncDisposable
    {
        private readonly IDbProvider _provider;

        public EDbType EDBType => _provider.Type;

        public IDbConnection? Connection { get; private set; }

        public IDbTransaction? Transaction { get; private set; }

        public Session(IDbProvider provider)
        {
            _provider = provider;
        }

        public async Task<IDbConnection> OpenConnectionAsync()
        {
            Connection ??= await _provider.OpenConnectionAsync();

            return Connection;
        }

        public async Task BeginTransactionAsync()
        {
            if (Transaction is not null)
                throw new InvalidOperationException(
                    "A transaction is already active.");

            var connection = await OpenConnectionAsync();

            Transaction =
                await _provider.BeginTransactionAsync(connection);
        }

        public async Task CommitAsync()
        {
            if (Transaction is null)
                throw new InvalidOperationException(
                    "No transaction is active.");

            await ((DbTransaction)Transaction).CommitAsync();

            await DisposeTransactionAsync();
        }

        public async Task RollBackAsync()
        {
            if (Transaction is null)
                return;

            await ((DbTransaction)Transaction).RollbackAsync();

            await DisposeTransactionAsync();
        }

        private async Task DisposeTransactionAsync()
        {
            if (Transaction is not null)
            {
                await ((IAsyncDisposable)Transaction).DisposeAsync();
                Transaction = null;
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (Transaction is not null)
            {
                await ((IAsyncDisposable)Transaction).DisposeAsync();
                Transaction = null;
            }

            if (Connection is not null)
            {
                await ((IAsyncDisposable)Connection).DisposeAsync();
                Connection = null;
            }
        }
    }
}