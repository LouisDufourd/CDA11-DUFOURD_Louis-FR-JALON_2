namespace DummyShopApi.Domain.Exceptions
{
    public class UnauthorizedStatusChangeException : Exception
    {
        public UnauthorizedStatusChangeException()
        {
        }

        public UnauthorizedStatusChangeException(string? message) : base(message)
        {
        }
    }
}
