using System.Reflection;
using Microsoft.Data.SqlClient;

namespace LikeList.Repository;

/// <summary>
/// 讀取並執行 DB 資料夾的 .sql 腳本，建置時已經包進程式（見 csproj）。
/// </summary>
internal static class SqlScript
{
    /// <summary>執行腳本的逾時時間（秒），建立資料庫和資料表比一般查詢久，所以設長一點</summary>
    public const int CommandTimeoutSeconds = 120;

    /// <summary>讀取包進程式的腳本</summary>
    public static string Load(string fileName)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(fileName)
            ?? throw new InvalidOperationException($"找不到內嵌的腳本 {fileName}。");

        // 腳本是有 BOM 的 UTF-8，StreamReader 會自動略過 BOM
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    /// <summary>
    /// 用 GO 把腳本切成多個批次。
    /// GO 不是 T-SQL 語法，是 sqlcmd 和 SSMS 用來分隔批次的，
    /// 所以用程式執行時要自己切開，一次送一個批次。
    /// 整行只有 GO 才算分隔，註解或字串裡的 GO 不受影響。
    /// </summary>
    public static IReadOnlyList<string> SplitBatches(string script)
    {
        var batches = new List<string>();
        var current = new List<string>();

        foreach (string line in script.Split('\n'))
        {
            if (line.Trim().Equals("GO", StringComparison.OrdinalIgnoreCase))
            {
                AddBatch(batches, current);
                current.Clear();
            }
            else
            {
                current.Add(line.TrimEnd('\r'));
            }
        }

        AddBatch(batches, current);
        return batches;
    }

    /// <summary>依序執行腳本中的每個批次，連線要先開啟</summary>
    public static async Task ExecuteAsync(SqlConnection connection, string fileName)
    {
        foreach (string batch in SplitBatches(Load(fileName)))
        {
            await using var command = new SqlCommand(batch, connection)
            {
                CommandTimeout = CommandTimeoutSeconds
            };

            await command.ExecuteNonQueryAsync();
        }
    }

    /// <summary>把目前的內容加入批次，沒有內容（例如兩個 GO 連在一起）就略過</summary>
    private static void AddBatch(List<string> batches, List<string> lines)
    {
        string batch = string.Join("\n", lines).Trim();
        if (batch.Length > 0)
        {
            batches.Add(batch);
        }
    }
}
