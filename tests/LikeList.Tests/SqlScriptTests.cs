using LikeList.Repository;

namespace LikeList.Tests;

/// <summary>
/// 測試腳本的讀取，以及用 GO 切批次。
/// </summary>
public class SqlScriptTests
{
    [Fact]
    public void SplitBatches_SplitsOnGoLines()
    {
        string script = "CREATE TABLE A (Id INT);\nGO\nCREATE TABLE B (Id INT);\r\n  go  \r\nSELECT 1;";

        var batches = SqlScript.SplitBatches(script);

        Assert.Equal(["CREATE TABLE A (Id INT);", "CREATE TABLE B (Id INT);", "SELECT 1;"], batches);
    }

    [Fact]
    public void SplitBatches_GoInsideLine_IsNotSeparator()
    {
        string script = "SELECT 'GO';\n-- GOOD 也不是分隔符號\nGO";

        var batch = Assert.Single(SqlScript.SplitBatches(script));

        Assert.Equal("SELECT 'GO';\n-- GOOD 也不是分隔符號", batch);
    }

    [Fact]
    public void SplitBatches_SkipsEmptyBatches()
    {
        var batches = SqlScript.SplitBatches("GO\n\nGO\nSELECT 1;\nGO\n");

        Assert.Equal(["SELECT 1;"], batches);
    }

    [Theory]
    [InlineData("01_DDL.sql")]
    [InlineData("02_StoredProcedures.sql")]
    [InlineData("03_DML.sql")]
    public void Load_EmbeddedScripts_DoNotHardCodeDatabaseName(string fileName)
    {
        string script = SqlScript.Load(fileName);

        Assert.NotEmpty(SqlScript.SplitBatches(script));

        // 資料庫名稱可以自訂，所以腳本不能寫死 USE LikeListDB
        Assert.DoesNotContain("USE LikeListDB", script);
    }
}
