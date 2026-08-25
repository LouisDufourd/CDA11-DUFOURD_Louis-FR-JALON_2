using DummyShopApi.API.DTO.Models;
using DummyShopApi.BLL.Interfaces;
using DummyShopApi.DAL;
using DummyShopApi.DAL.Entities;
using DummyShopApi.Domain.Exceptions;
using System.ComponentModel.DataAnnotations;

namespace DummyShopApi.BLL.Implementation
{
    public class EcommService : IEcomService
    {
        private readonly IUOW _db;
        public EcommService(IUOW db) 
        { 
            _db = db;
        }

        /// <inheritdoc/>
        public async Task<Order> GetOrderAsync(int id)
        {
            await _db.BeginTransactionAsync();
            var order = await _db.Order.GetByIdAsync(id);
            await _db.CommitAsync();
            return order;
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<Product>> GetProductsAsync(int page = 1, int size = 20)
        {

            await _db.BeginTransactionAsync();
            var inventory = await _db.Inventory.GetAllAsync(page: page, size: size);
            await _db.CommitAsync();
            return inventory;
        }

        /// <inheritdoc/>
        public async Task<Product> GetProductAsync(int id)
        {
            await _db.BeginTransactionAsync();
            var product = await _db.Inventory.GetByIdAsync(id);
            await _db.CommitAsync();
            return product;
        }

        /// <inheritdoc/>
        public async Task<Order> PatchOrderStatusAsync(int id, string status)
        {
            // Démarre une transaction afin de garantir l'intégrité des données.
            await _db.BeginTransactionAsync();

            try
            {
                // Récupère les produits associés à la commande.
                var products = await _db.Order.GetProductsAsync(id);

                // Empêche le passage au statut « À expédier » si tous les produits
                // n'ont pas encore été emballés.
                if (products.Select(op => op.Status != EOrderProductStatus.Packed).Any()
                    && status == "À expédier")
                {
                    throw new UnauthorizedStatusChangeException(
                        "Il est impossible de marquer la commande comme prête à l'expédition car tous les produits ne sont pas emballés.");
                }

                // Met à jour le statut de la commande.
                var order = await _db.Order.PatchOrderStatusAsync(id, status);

                // Valide définitivement la transaction.
                await _db.CommitAsync();

                return order;
            }
            catch
            {
                // Annule toutes les modifications en cas d'erreur.
                await _db.RollBackAsync();
                throw;
            }
        }

        /// <inheritdoc/>
        public async Task<Product> PatchProductQuantityAsync(int productId, int quantity)
        {
            await _db.BeginTransactionAsync();
            try
            {
                var product = await _db.Inventory.PatchQuantityAsync(productId, quantity);
                await _db.CommitAsync();
                return product;
            }
            catch
            {
                await _db.RollBackAsync();
                throw;
            }
            
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<Order>> GetOrdersAsync(int page = 1, int size = 20, string? status = null)
        {
            await _db.BeginTransactionAsync();
            var orders = await _db.Order.GetAllAsync(page, size, status);
            await _db.CommitAsync();
            return orders;
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<OrderProduct>> GetOrderProductsAsync(int id, int page = 1, int size = 20, string? status = null)
        {
            await _db.BeginTransactionAsync();
            var product = await _db.Order.GetProductsAsync(id, page, size, GetOrderProductStatusFromNullableString(status));
            await _db.CommitAsync();
            return product;
        }

        /// <inheritdoc/>
        public async Task PatchProductStatusAsync(int productId, int orderId, string status)
        {
            var enumStatus = GetOrderProductStatusFromNullableString(status);

            if (enumStatus == null)
            {
                throw new ValidationException("Unable to convert status to an enumerable");
            }

            await _db.BeginTransactionAsync();
            try
            {
                await _db.Order.PatchProductStatusAsync(productId: productId, orderId: orderId, status: enumStatus.Value);
                await _db.CommitAsync();
            }
            catch
            {
                await _db.RollBackAsync();
                throw;
            }
        }

        /// <inheritdoc/>
        public async Task PatchProductStatusAsync(int productId, string status)
        {
            var enumStatus = GetOrderProductStatusFromNullableString(status);

            if (enumStatus == null)
            {
                throw new ValidationException("Unable to convert status to an enumerable");
            }

            await _db.BeginTransactionAsync();
            try
            {
                await _db.Order.PatchProductStatusAsync(productId: productId, status: enumStatus.Value);
                await _db.CommitAsync();
            }
            catch
            {
                await _db.RollBackAsync();
                throw;
            }
        }

        /// <inheritdoc/>
        public async Task<User> GetUserAsync(string username)
        {
            await _db.BeginTransactionAsync();
            var user = await _db.User.GetUserByUsername(username);
            await _db.CommitAsync();
            return user;
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<Product>> GetOrdersProductsAsync(int page = 1, int size = 20, string status = "none")
        {
            await _db.BeginTransactionAsync();
            var products = await _db.Order.GetProductsAsync(page, size, GetOrderProductStatusFromString(status));
            await _db.CommitAsync();
            return products;
        }

        /// <summary>
        /// Converts a nullable string representation of an order product status into its corresponding enum value.
        /// </summary>
        /// <param name="status">
        /// The string value representing the order product status, or null if no status filter is provided.
        /// </param>
        /// <returns>
        /// The matching <see cref="EOrderProductStatus"/> value, or null when no status is provided.
        /// </returns>
        private static EOrderProductStatus? GetOrderProductStatusFromNullableString(string? status)
        {
            EOrderProductStatus? enumStatus;
            switch (status?.ToLower())
            {
                case null:
                    enumStatus = null;
                    break;
                default:
                    enumStatus = GetOrderProductStatusFromString(status);
                    break;
            }

            return enumStatus;
        }

        /// <summary>
        /// Converts a non-null string representation of an order product status into its corresponding enum value.
        /// </summary>
        /// <param name="status">The string value representing the order product status.</param>
        /// <returns>The matching <see cref="EOrderProductStatus"/> value.</returns>
        /// <exception cref="NotImplementedException">
        /// Thrown when the provided status does not match an existing order product status.
        /// </exception>
        private static EOrderProductStatus GetOrderProductStatusFromString(string status)
        {
            EOrderProductStatus enumStatus;
            switch (status?.ToLower())
            {
                case "none":
                    enumStatus = EOrderProductStatus.None;
                    break;
                case "picked":
                    enumStatus = EOrderProductStatus.Picked;
                    break;
                case "packed":
                    enumStatus = EOrderProductStatus.Packed;
                    break;
                default:
                    throw new ValidationException("Unknown status type");
            }

            return enumStatus;
        }
    }
}
