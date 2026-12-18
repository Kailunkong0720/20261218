using LikeList.Common.Models;
using LikeList.Repository;
using Microsoft.Data.SqlClient;

namespace LikeList.Tests;

/// <summary>
/// 測試用輸入的內容組出連線字串。
/// </summary>
public class SqlConnectionStringsTests
{
    [Fact]
    public void Build_SqlAuthentication_ContainsServerDatabaseAndLogin()
    {
        var request = new DatabaseSetupRequest { Server = "192.168.1.10,1433", UserName = "sa", Password = "secret" };

        var built = new SqlConnectionStringBuilder(SqlConnectionStrings.Build(request, "LikeListDB"));

        Assert.Equal("192.168.1.10,1433", built.DataSource);
        Assert.Equal("LikeListDB", built.InitialCatalog);
        Assert.Equal("sa", built.UserID);
        Assert.Equal("secret", built.Password);
        Assert.False(built.IntegratedSecurity);
    }

    [Fact]
    public void Build_PasswordWithSpecialCharacters_IsNotParsedAsOtherSettings()
    {
        // 密碼裡有其他連線參數時，也只會當成密碼
        const string password = "abc;Database=master;Integrated Security=true";
        var request = new DatabaseSetupRequest { Server = "db01", UserName = "sa", Password = password };

        var built = new SqlConnectionStringBuilder(SqlConnectionStrings.Build(request, "LikeListDB"));

        Assert.Equal(password, built.Password);
        Assert.Equal("LikeListDB", built.InitialCatalog);
        Assert.False(built.IntegratedSecurity);
    }

    [Fact]
    public void Build_WindowsAuthentication_UsesIntegratedSecurity()
    {
        var request = new DatabaseSetupRequest { Server = ".", UseWindowsAuthentication = true };

        var built = new SqlConnectionStringBuilder(SqlConnectionStrings.Build(request, "master"));

        Assert.True(built.IntegratedSecurity);
        Assert.Empty(built.UserID);
        Assert.Equal("master", built.InitialCatalog);
    }
}
