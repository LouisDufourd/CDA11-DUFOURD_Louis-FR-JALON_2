using DummyShopApi.DAL.DAO.Interfaces;

namespace DummyShopApi.DAL
{
    public interface IUOW
    {

        public IInventoryDAO Inventory { get; }
        public IOrderDAO Order { get; }
        public IUserDAO User { get; }


        /// <summary>
        /// Begin application transaction
        /// </summary>
        public Task BeginTransactionAsync();

        /// <summary>
        /// RollBack persitance context
        /// </summary>
        public Task CommitAsync();

        /// <summary>
        /// Save persitance context
        /// </summary>
        public Task RollBackAsync();
    }
}
