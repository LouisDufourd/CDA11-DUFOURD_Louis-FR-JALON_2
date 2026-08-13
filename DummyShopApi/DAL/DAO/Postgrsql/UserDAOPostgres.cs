using Dapper;
using DummyShopApi.DAL.DAO.Interfaces;
using DummyShopApi.DAL.Entities;
using DummyShopApi.Domain.Exceptions;
using Microsoft.AspNetCore.Identity;

namespace DummyShopApi.DAL.DAO.Postgrsql
{
    public class UserDAOPostgres(ISession db) : IUserDAO
    {
        private readonly ISession _db = db;

        /// <inheritdoc/>
        public async Task<User> GetUserByUsername(string username)
        {
            string query = """
                select 
                    user_id as id,
                    firstname,
                    name as lastname,
                    role
                from users
                join employees on user_id_fk = user_id
                where email = @username;
                """;

            var connection = await _db.OpenConnectionAsync();

            var users = await connection.QueryAsync<User>(query, new { username }, _db.Transaction);

            if(!users.Any())
            {
                throw new NotFoundEntityException("Unable to find user with the specidied username");
            }

            return users.Single();
        }

        /// <inheritdoc/>
        public async Task<bool> Login(string username, string password)
        {
            var selectPasswordQuery = """
                select
                    password
                from users
                join employees on user_id_fk = user_id
                where email = @username
                """;
            var PH = new PasswordHasher<string>();

            var connection = await _db.OpenConnectionAsync();

            var hashedPassowrds = await connection.QueryAsync<string>(selectPasswordQuery, new { username }, _db.Transaction);

            if(!hashedPassowrds.Any())
            {
                return false;
            }

            var hashedPassword = hashedPassowrds.Single();

            return PH.VerifyHashedPassword(username, hashedPassword, password) == PasswordVerificationResult.Success;
        }
    }
}
