using LikeList.Common.Models;
using Microsoft.Data.SqlClient;

namespace LikeList.Repository;

/// <summary>
/// 用「資料庫設定」輸入的內容組出連線字串。
/// 用 SqlConnectionStringBuilder 組合，不自己拼接，
/// 密碼裡有「;」或「=」也不會被當成其他連線參數。
/// </summary>
public static class SqlConnectionStrings
{
    /// <summary>
    /// 組出連到指定資料庫的連線字串。
    /// 資料庫還沒建立時，先用 master 連線。
    /// </summary>
    public static string Build(DatabaseSetupRequest request, string databaseName)
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = request.Server,
            InitialCatalog = databaseName,

            // 本機或內部網路的 SQL Server 通常沒有正式的憑證，要設定信任才連得上
            TrustServerCertificate = true,

            // 連不上時 10 秒就回報（預設是 15 秒）
            ConnectTimeout = 10,

            // 在 SQL Server 的連線清單中可以看出是哪個系統
            ApplicationName = "LikeList"
        };

        if (request.UseWindowsAuthentication)
        {
            builder.IntegratedSecurity = true;
        }
        else
        {
            builder.UserID = request.UserName;
            builder.Password = request.Password;
        }

        return builder.ConnectionString;
    }
}
