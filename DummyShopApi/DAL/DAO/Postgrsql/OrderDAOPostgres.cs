using Dapper;
using DummyShopApi.DAL.DAO.Interfaces;
using DummyShopApi.DAL.Entities;
using DummyShopApi.Domain.Exceptions;
using System.Text;

namespace DummyShopApi.DAL.DAO.Postgrsql
{
    public class OrderDAOPostgres(ISession db) : IOrderDAO
    {
        private readonly ISession _db = db;

        /// <inheritdoc/>
        public async Task<IEnumerable<Order>> GetAllAsync(int page = 1, int size = 20, string? status = null)
        {
            string query = """
                select 
                    order_id as id, 
                    os.label as status
                from orders o
                join orders_status os on os.order_status_id = o.order_status_id_fk
                where 
                    (@status is null or lower(os.label) = @status)
                limit @limit
                offset @offset;
                """;

            var connection = await _db.OpenConnectionAsync();

            var orders = await connection.QueryAsync<Order>(
                query, 
                new { limit = size, offset = page * size - size, status = status?.ToLower() },
                _db.Transaction
            );

            return orders;
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<Product>> GetProductsAsync(int page, int size, EOrderProductStatus status)
        {
            string query = """
                select
                    p.product_id as id,
                    p.name,
                    sum(op.quantity) as quantity
                from orders_products op
                join products p on p.product_id = op.product_id_fk
                where op.status = @status::product_order_status
                group by p.product_id, p.name
                order by p.product_id
                limit @limit
                offset @offset;
                """;

            var connection = await _db.OpenConnectionAsync();

            var products = await connection.QueryAsync<Product>(query, new { limit = size, offset = page * size - size, status = status.ToString().ToLower() }, _db.Transaction);
            return products;
        }

        /// <inheritdoc/>
        public async Task<Order> GetByIdAsync(int id)
        {
            string query = """
                select
                    order_id as id,
                    os.label as status
                from orders o
                join orders_status os on os.order_status_id = o.order_status_id_fk
                where order_id = @id;
                """;

            var connection = await _db.OpenConnectionAsync();

            var order = await connection.QuerySingleAsync<Order>(query, new { id }, _db.Transaction);

            if (order == null)
            {
                throw new EntityNotFoundException("Unable to find entity with the specified id");
            }

            return order;
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<OrderProduct>> GetProductsAsync(int id, int page = 1, int size = 20, EOrderProductStatus? status = null)
        {
            var query = new StringBuilder("""
                select
                    p.product_id as id,
                    p.name,
                    p.price,
                    p.quantity,
                    p.description,
                    op.status::text as status
                from orders_products op
                join products p on p.product_id = op.product_id_fk
                where order_id_fk = @id
             """);

            var parameters = new DynamicParameters();
            parameters.Add("id", id);
            parameters.Add("size", size);
            parameters.Add("offset", (page - 1) * size);

            if (status.HasValue)
            {
                query.AppendLine("and op.status = @status::product_order_status");
                parameters.Add("status", status.Value.ToString().ToLower());
            }

            query.AppendLine();
            query.AppendLine("limit @size");
            query.AppendLine("offset @offset");

            var connection = await _db.OpenConnectionAsync();

            return await connection.QueryAsync<OrderProduct>(query.ToString(), parameters, _db.Transaction);
        }

        /// <inheritdoc/>
        public async Task<Order> PatchOrderStatusAsync(int id, string status)
        {
            // Requête SQL paramétrée permettant de mettre à jour le statut
            // d'une commande à partir du libellé du statut.
            const string query = """
                update orders 
                set order_status_id_fk = (
                    select order_status_id from orders_status 
                    where label = @status
                    limit 1
                )
                where order_id = @id
            """;

            // Récupère la connexion ouverte par le Unit of Work.
            var connection = await _db.OpenConnectionAsync();

            // Exécute la mise à jour dans la transaction en cours.
            int row = await connection.ExecuteAsync(
                query,
                new { status, id },
                _db.Transaction);

            // Vérifie qu'une ligne a bien été modifiée.
            // Si aucune ligne n'est affectée, la commande n'existe pas.
            if (row == 0)
            {
                throw new EntityNotFoundException(
                    "Unable to update the entity with the specified id because it did not exist");
            }

            // Recharge la commande afin de retourner sa version mise à jour.
            return await GetByIdAsync(id);
        }

        /// <inheritdoc/>
        public async Task PatchProductStatusAsync(int productId, int orderId, EOrderProductStatus status)
        {
            string query = """
                update orders_products
                set status = @status::product_order_status
                where 
                    product_id_fk = @productId and
                    order_id_fk = @orderId
                """;

            var connection = await _db.OpenConnectionAsync();

            int row = await connection.ExecuteAsync(
                query,
                new { orderId, productId, status = status.ToString().ToLower() },
                _db.Transaction
            );

            if (row == 0)
            {
                throw new EntityNotFoundException("Could not find any product with the specified id that are in the order with the specified id");
            }
        }

        /// <inheritdoc/>
        public async Task PatchProductStatusAsync(int productId, EOrderProductStatus status)
        {
            string query = """
                update orders_products
                set status = @status::product_order_status
                where 
                    product_id_fk = @productId and
                    status = @filter::product_order_status
                """;

            var connection = await _db.OpenConnectionAsync();

            int row = await connection.ExecuteAsync(
                query,
                new { productId, status = status.ToString().ToLower(), filter = EOrderProductStatus.None.ToString().ToLower() },
                _db.Transaction
            );

            if (row == 0)
                throw new EntityNotFoundException("Could not find any product with the specified id that are in the order with the specified id");
        }
    }
}
