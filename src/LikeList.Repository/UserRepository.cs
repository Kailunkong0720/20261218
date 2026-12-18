using System.Data;
using LikeList.Common.Models;
using LikeList.Repository.Interfaces;
using Microsoft.Data.SqlClient;

namespace LikeList.Repository;

/// <summary>
/// 使用者的資料存取，用 Stored Procedure 查詢 dbo.[User]。
/// </summary>
public class UserRepository : IUserRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public UserRepository(SqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<User>> GetAllAsync()
    {
        await using var connection = _connectionFactory.Create();
        await using var command = StoredProcedure.CreateCommand(connection, "dbo.usp_User_GetAll");

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();

        var users = new List<User>();
        while (await reader.ReadAsync())
        {
            users.Add(MapUser(reader));
        }

        return users;
    }

    public async Task<User?> GetByIdAsync(string userId)
    {
        await using var connection = _connectionFactory.Create();
        await using var command = StoredProcedure.CreateCommand(connection, "dbo.usp_User_GetById");
        command.Parameters.Add("@UserID", SqlDbType.VarChar, 20).Value = userId;

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();

        return await reader.ReadAsync() ? MapUser(reader) : null;
    }

    private static User MapUser(SqlDataReader reader)
    {
        return new User
        {
            UserId = reader.GetString(reader.GetOrdinal("UserID")),
            UserName = reader.GetString(reader.GetOrdinal("UserName")),
            Email = reader.GetString(reader.GetOrdinal("Email")),
            Account = reader.GetString(reader.GetOrdinal("Account"))
        };
    }
}
