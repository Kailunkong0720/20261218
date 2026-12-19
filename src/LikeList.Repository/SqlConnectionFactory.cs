using LikeList.Common;
using LikeList.Repository.Interfaces;
using Microsoft.Data.SqlClient;

namespace LikeList.Repository;

/// <summary>
/// 建立資料庫連線。
/// </summary>
public class SqlConnectionFactory
{
    private readonly IConnectionSettingsStore _settingsStore;

    public SqlConnectionFactory(IConnectionSettingsStore settingsStore)
    {
        _settingsStore = settingsStore;
    }

    /// <summary>建立還沒開啟的連線。每次都重新拿連線字串，設定完不用重開程式</summary>
    public SqlConnection Create()
    {
        string connectionString = _settingsStore.GetConnectionString()
            ?? throw new DatabaseNotConfiguredException();

        return new SqlConnection(connectionString);
    }
}
