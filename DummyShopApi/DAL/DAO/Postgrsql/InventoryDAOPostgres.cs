using Dapper;
using DummyShopApi.DAL.DAO.Interfaces;
using DummyShopApi.DAL.Entities;
using DummyShopApi.Domain.Exceptions;
using Npgsql;
using System.Drawing;
using System.Runtime.CompilerServices;

namespace DummyShopApi.DAL.DAO.Postgrsql
{
    public class InventoryDAOPostgres : IInventoryDAO
    {
        private readonly ISession _db;

        public InventoryDAOPostgres(ISession session)
        {
            _db = session;
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<Product>> GetAllAsync(int page = 1, int size = 20)
        {
            string query = """
                select 
                    product_id as id, 
                    p.name, 
                    p.description,
                    p.quantity,
                    c.category_id as CategoryId,
                    c.name,
                    c.description
                from products p
                join products_categories pc on pc.product_id_fk = p.product_id
                join categories c on pc.category_id_fk = c.category_id
                """;

            var connection = await _db.OpenConnectionAsync();

            IEnumerable<Product> products = await connection.QueryAsync<Product, Category, Product>(
                query,
                param: new { offset = (page - 1) * size, size },
                map: (product, category) =>
                {   
                    if(category != null)
                    {
                        product.Categories = new List<Category> { category };
                    }

                    return product;
                },
                splitOn: "CategoryId", 
                transaction: _db.Transaction
            );

            products = products
                .GroupBy(p => p.Id)
                .Select(g =>
                {
                    Product groupedProduct = g.First();
                    groupedProduct.Categories = g.Select(p => p.Categories.Single()).ToList();
                    return groupedProduct;
                })
                .Skip(page * size - size)
                .Take(size)
                .ToList();

            return products;
        }

        /// <inheritdoc/>
        public async Task<Product> GetByIdAsync(int id)
        {
            string query = """
                select product_id as id, p.name, p.description, price, quantity, c.category_id as categoryid, c.name, c.description
                from products p 
                join products_categories pc on pc.product_id_fk = p.product_id
                join categories c on pc.category_id_fk = c.category_id
                where product_id = @id;
                """;

            var connection = await _db.OpenConnectionAsync();

            IEnumerable<Product> products = await connection.QueryAsync<Product, Category, Product>(
                query,
                (product, category) =>
                {
                    if (category != null)
                        product.Categories = [category];
                    return product;
                },
                new { id },
                splitOn: "categoryid",
                transaction: _db.Transaction
            );

            var newProducts = products
                .GroupBy(p => p.Id)
                .Select(g =>
                {
                    Product groupedProduct = g.First();
                    groupedProduct.Categories = g.Select(p => p.Categories.Single()).ToList();
                    return groupedProduct;
                })
                .ToList();

            if(newProducts.Count == 0)
            {
                throw new EntityNotFoundException("Unable to find the product using the specified id");
            }

            return newProducts.Single();
        }

        /// <inheritdoc/>
        public async Task<Product> PatchQuantityAsync(int id, int quantity)
        {
            string query = """
                update products
                set quantity = @quantity
                where product_id = @id
                """;

            var connection = await _db.OpenConnectionAsync();

            int row = await connection.ExecuteAsync(query, new { id, quantity }, _db.Transaction);

            if(row == 0)
            {
                throw new EntityNotFoundException("Unable to find the product with specified id");
            }

            return await GetByIdAsync(id);
        }
    }
}
