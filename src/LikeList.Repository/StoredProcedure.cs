using System.Data;
using Microsoft.Data.SqlClient;

namespace LikeList.Repository;

/// <summary>
/// 建立呼叫 Stored Procedure 用的 SqlCommand 和參數。
/// 值都用 SqlParameter 傳入，不拼接字串，防止 SQL Injection。
/// </summary>
internal static class StoredProcedure
{
    public static SqlCommand CreateCommand(SqlConnection connection, string procedureName, SqlTransaction? transaction = null)
    {
        return new SqlCommand(procedureName, connection, transaction)
        {
            CommandType = CommandType.StoredProcedure
        };
    }

    /// <summary>
    /// 建立 DECIMAL 參數，精確度和小數位數要和資料表的欄位相同。
    /// </summary>
    public static SqlParameter DecimalParameter(string name, decimal value, byte precision, byte scale)
    {
        return new SqlParameter(name, SqlDbType.Decimal)
        {
            Precision = precision,
            Scale = scale,
            Value = value
        };
    }
}
