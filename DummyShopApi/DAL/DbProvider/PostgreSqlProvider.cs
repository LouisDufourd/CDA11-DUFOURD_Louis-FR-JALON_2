using DummyShopApi.DAL.Entities;
using Npgsql;
using System.Data;
using System.Data.Common;

namespace DummyShopApi.DAL.DbProvider
{
    public class PostgreSqlProvider : IDbProvider
    {
        private readonly NpgsqlDataSource _dataSource;
        public EDbType Type => EDbType.POSTGRESQL;

        public PostgreSqlProvider(string connectionString)
        {
            var builder = new NpgsqlDataSourceBuilder(connectionString);

            builder.MapEnum<EOrderProductStatus>("product_order_status");

            builder.MapEnum<ERole>("roles");

            _dataSource = builder.Build();
        }

        public async Task<IDbTransaction> BeginTransactionAsync(IDbConnection connection)
        {
            return await ((NpgsqlConnection)connection).BeginTransactionAsync();
        }

        public async Task<IDbConnection> OpenConnectionAsync()
        {
            return await _dataSource.OpenConnectionAsync();
        }
    }
}
