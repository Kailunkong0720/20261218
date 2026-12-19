using System.Reflection;
using Microsoft.Data.SqlClient;

namespace LikeList.Repository;

/// <summary>
/// 讀取並執行 DB 資料夾的 .sql 腳本，編譯時會包進程式。
/// </summary>
internal static class SqlScript
{
    /// <summary>逾時秒數，建立資料庫比較久，所以設長一點</summary>
    public const int CommandTimeoutSeconds = 120;

    public static string Load(string fileName)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(fileName)
            ?? throw new InvalidOperationException($"找不到內嵌的腳本 {fileName}。");

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    /// <summary>
    /// 用 GO 把腳本切開。
    /// GO 是 SSMS 和 sqlcmd 才認得的，用程式執行要自己切，一次送一段。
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

    /// <summary>執行腳本，連線要先開啟</summary>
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

    /// <summary>兩個 GO 連在一起時中間是空的，不用加入</summary>
    private static void AddBatch(List<string> batches, List<string> lines)
    {
        string batch = string.Join("\n", lines).Trim();
        if (batch.Length > 0)
        {
            batches.Add(batch);
        }
    }
}
