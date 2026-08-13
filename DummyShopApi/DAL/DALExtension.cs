using DummyShopApi.DAL.DbProvider;
using Microsoft.AspNetCore.Builder.Extensions;

namespace DummyShopApi.DAL
{
    public static class DALExtension
    {
        public static IServiceCollection AddDAL(this IServiceCollection services, Action<DALOptions>? configure)
        {
            var options = new DALOptions();

            configure?.Invoke(options);

            if (options.TypeDB is null)
            {
                throw new Exception("Property TypeDB needs to be set.");
            }

            if (string.IsNullOrWhiteSpace(options.ConnectionString))
            {
                throw new Exception("Property ConnectionString needs to be set.");
            }

            IDbProvider provider;

            switch(options.TypeDB)
            {
                case EDbType.POSTGRESQL:
                    provider = new PostgreSqlProvider(options.ConnectionString);
                    break;
                default:
                    throw new NotImplementedException($"Database type {options.TypeDB} is not implemented.");
            }

            // One provider for the entire application.
            services.AddSingleton(provider);

            // One session per HTTP request.
            services.AddScoped<ISession, Session>();

            // One UOW per HTTP request.
            services.AddScoped<IUOW, UOW>();

            return services;
        }
    }

    public class DALOptions
    {
        public EDbType? TypeDB;
        public  string? ConnectionString;
    }
}