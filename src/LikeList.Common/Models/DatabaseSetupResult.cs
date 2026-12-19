namespace LikeList.Common.Models;

/// <summary>
/// 資料庫設定的結果。
/// </summary>
public class DatabaseSetupResult
{
    /// <summary>有沒有建立資料庫，false 代表原本就有</summary>
    public bool DatabaseCreated { get; set; }

    /// <summary>有沒有建立資料表，false 代表原本就有</summary>
    public bool TablesCreated { get; set; }

    /// <summary>有沒有匯入範例資料</summary>
    public bool SampleDataInserted { get; set; }
}
