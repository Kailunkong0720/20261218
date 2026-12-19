using System.Data;
using LikeList.Common.Models;
using LikeList.Repository.Interfaces;
using Microsoft.Data.SqlClient;

namespace LikeList.Repository;

/// <summary>
/// 喜好清單的資料存取，全部透過 Stored Procedure。
/// 新增、修改、刪除都要改 Product 和 LikeList 兩張表，所以用 Transaction 包起來。
/// </summary>
public class LikeListRepository : ILikeListRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public LikeListRepository(SqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    #region 查詢

    public async Task<IReadOnlyList<LikeItem>> GetByUserAsync(string userId)
    {
        await using var connection = _connectionFactory.Create();
        await using var command = StoredProcedure.CreateCommand(connection, "dbo.usp_LikeList_GetByUser");
        command.Parameters.Add("@UserID", SqlDbType.VarChar, 20).Value = userId;

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();

        var items = new List<LikeItem>();
        while (await reader.ReadAsync())
        {
            items.Add(MapLikeItem(reader));
        }

        return items;
    }

    public async Task<LikeItem?> GetBySnAsync(int sn)
    {
        await using var connection = _connectionFactory.Create();
        await using var command = StoredProcedure.CreateCommand(connection, "dbo.usp_LikeList_GetBySN");
        command.Parameters.Add("@SN", SqlDbType.Int).Value = sn;

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();

        return await reader.ReadAsync() ? MapLikeItem(reader) : null;
    }

    #endregion

    #region 新增 / 修改 / 刪除（Transaction）

    public async Task<int> AddAsync(LikeItem item)
    {
        await using var connection = _connectionFactory.Create();
        await connection.OpenAsync();
        await using var transaction = connection.BeginTransaction();

        try
        {
            // 先新增產品，拿到流水號再新增喜好紀錄
            int productNo = await InsertProductAsync(connection, transaction, item);
            int sn = await InsertLikeListAsync(connection, transaction, item, productNo);

            await transaction.CommitAsync();
            return sn;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task UpdateAsync(LikeItem item)
    {
        await using var connection = _connectionFactory.Create();
        await connection.OpenAsync();
        await using var transaction = connection.BeginTransaction();

        try
        {
            await UpdateProductAsync(connection, transaction, item);
            await UpdateLikeListAsync(connection, transaction, item);

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task DeleteAsync(int sn, int productNo)
    {
        await using var connection = _connectionFactory.Create();
        await connection.OpenAsync();
        await using var transaction = connection.BeginTransaction();

        try
        {
            // LikeList 有外鍵參照 Product，所以要先刪
            await DeleteLikeListAsync(connection, transaction, sn);
            await DeleteProductAsync(connection, transaction, productNo);

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    #endregion

    #region Product 單表操作

    private static async Task<int> InsertProductAsync(SqlConnection connection, SqlTransaction transaction, LikeItem item)
    {
        await using var command = StoredProcedure.CreateCommand(connection, "dbo.usp_Product_Insert", transaction);
        AddProductParameters(command, item);

        var productNoParameter = command.Parameters.Add("@ProductNo", SqlDbType.Int);
        productNoParameter.Direction = ParameterDirection.Output;

        await command.ExecuteNonQueryAsync();
        return (int)productNoParameter.Value;
    }

    private static async Task UpdateProductAsync(SqlConnection connection, SqlTransaction transaction, LikeItem item)
    {
        await using var command = StoredProcedure.CreateCommand(connection, "dbo.usp_Product_Update", transaction);
        command.Parameters.Add("@ProductNo", SqlDbType.Int).Value = item.ProductNo;
        AddProductParameters(command, item);

        await command.ExecuteNonQueryAsync();
    }

    private static async Task DeleteProductAsync(SqlConnection connection, SqlTransaction transaction, int productNo)
    {
        await using var command = StoredProcedure.CreateCommand(connection, "dbo.usp_Product_Delete", transaction);
        command.Parameters.Add("@ProductNo", SqlDbType.Int).Value = productNo;

        await command.ExecuteNonQueryAsync();
    }

    /// <summary>新增和修改產品共用的參數</summary>
    private static void AddProductParameters(SqlCommand command, LikeItem item)
    {
        command.Parameters.Add("@ProductName", SqlDbType.NVarChar, 100).Value = item.ProductName;
        command.Parameters.Add(StoredProcedure.DecimalParameter("@Price", item.Price, 18, 2));
        command.Parameters.Add(StoredProcedure.DecimalParameter("@FeeRate", item.FeeRate, 6, 4));
    }

    #endregion

    #region LikeList 單表操作

    private static async Task<int> InsertLikeListAsync(SqlConnection connection, SqlTransaction transaction, LikeItem item, int productNo)
    {
        await using var command = StoredProcedure.CreateCommand(connection, "dbo.usp_LikeList_Insert", transaction);
        command.Parameters.Add("@UserID", SqlDbType.VarChar, 20).Value = item.UserId;
        command.Parameters.Add("@ProductNo", SqlDbType.Int).Value = productNo;
        AddLikeListParameters(command, item);

        var snParameter = command.Parameters.Add("@SN", SqlDbType.Int);
        snParameter.Direction = ParameterDirection.Output;

        await command.ExecuteNonQueryAsync();
        return (int)snParameter.Value;
    }

    private static async Task UpdateLikeListAsync(SqlConnection connection, SqlTransaction transaction, LikeItem item)
    {
        await using var command = StoredProcedure.CreateCommand(connection, "dbo.usp_LikeList_Update", transaction);
        command.Parameters.Add("@SN", SqlDbType.Int).Value = item.SN;
        AddLikeListParameters(command, item);

        await command.ExecuteNonQueryAsync();
    }

    private static async Task DeleteLikeListAsync(SqlConnection connection, SqlTransaction transaction, int sn)
    {
        await using var command = StoredProcedure.CreateCommand(connection, "dbo.usp_LikeList_Delete", transaction);
        command.Parameters.Add("@SN", SqlDbType.Int).Value = sn;

        await command.ExecuteNonQueryAsync();
    }

    /// <summary>新增和修改喜好紀錄共用的參數</summary>
    private static void AddLikeListParameters(SqlCommand command, LikeItem item)
    {
        command.Parameters.Add("@PurchaseQuantity", SqlDbType.Int).Value = item.PurchaseQuantity;
        command.Parameters.Add("@Account", SqlDbType.VarChar, 20).Value = item.Account;
        command.Parameters.Add(StoredProcedure.DecimalParameter("@TotalFee", item.TotalFee, 18, 0));
        command.Parameters.Add(StoredProcedure.DecimalParameter("@TotalAmount", item.TotalAmount, 18, 0));
    }

    #endregion

    private static LikeItem MapLikeItem(SqlDataReader reader)
    {
        return new LikeItem
        {
            SN = reader.GetInt32(reader.GetOrdinal("SN")),
            UserId = reader.GetString(reader.GetOrdinal("UserID")),
            UserName = reader.GetString(reader.GetOrdinal("UserName")),
            Email = reader.GetString(reader.GetOrdinal("Email")),
            ProductNo = reader.GetInt32(reader.GetOrdinal("ProductNo")),
            ProductName = reader.GetString(reader.GetOrdinal("ProductName")),
            Price = reader.GetDecimal(reader.GetOrdinal("Price")),
            FeeRate = reader.GetDecimal(reader.GetOrdinal("FeeRate")),
            PurchaseQuantity = reader.GetInt32(reader.GetOrdinal("PurchaseQuantity")),
            Account = reader.GetString(reader.GetOrdinal("Account")),
            TotalFee = reader.GetDecimal(reader.GetOrdinal("TotalFee")),
            TotalAmount = reader.GetDecimal(reader.GetOrdinal("TotalAmount"))
        };
    }
}
