namespace LikeList.Common.Models;

/// <summary>
/// 資料庫設定的結果，用來告訴使用者這次建立了哪些東西。
/// </summary>
public class DatabaseSetupResult
{
    /// <summary>這次有沒有建立資料庫，false 代表原本就有</summary>
    public bool DatabaseCreated { get; set; }

    /// <summary>這次有沒有建立資料表，false 代表原本就有，會沿用裡面的資料</summary>
    public bool TablesCreated { get; set; }

    /// <summary>有沒有匯入範例資料，資料表原本有資料時不會匯入</summary>
    public bool SampleDataInserted { get; set; }
}
