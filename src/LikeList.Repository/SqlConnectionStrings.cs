using LikeList.Common.Models;
using Microsoft.Data.SqlClient;

namespace LikeList.Repository;

/// <summary>
/// 組出連線字串。用 SqlConnectionStringBuilder，密碼裡有「;」也不會出錯。
/// </summary>
public static class SqlConnectionStrings
{
    public static string Build(DatabaseSetupRequest request, string databaseName)
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = request.Server,
            InitialCatalog = databaseName,

            // 本機的 SQL Server 沒有正式憑證，要加這個才連得上
            TrustServerCertificate = true,

            // 預設是 15 秒
            ConnectTimeout = 10,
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
