using LikeList.Common;
using LikeList.Repository.Interfaces;
using Microsoft.Data.SqlClient;

namespace LikeList.Repository;

/// <summary>
/// 建立資料庫連線，Repository 都從這裡取得連線。
/// </summary>
public class SqlConnectionFactory
{
    private readonly IConnectionSettingsStore _settingsStore;

    public SqlConnectionFactory(IConnectionSettingsStore settingsStore)
    {
        _settingsStore = settingsStore;
    }

    /// <summary>
    /// 建立一個還沒開啟的連線，由呼叫的程式負責 Open 和 Dispose。
    /// 每次都重新取得連線字串，所以設定完成後不用重新啟動程式。
    /// </summary>
    /// <exception cref="DatabaseNotConfiguredException">還沒設定資料庫</exception>
    public SqlConnection Create()
    {
        string connectionString = _settingsStore.GetConnectionString()
            ?? throw new DatabaseNotConfiguredException();

        return new SqlConnection(connectionString);
    }
}
