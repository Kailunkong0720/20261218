using LikeList.Api.Settings;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging.Abstractions;

namespace LikeList.Tests.Api;

/// <summary>
/// 測試連線設定檔的保存和讀取，包含密碼加密和無法解密的情況。
/// 每個測試使用自己的暫存資料夾，結束後會刪除。
/// </summary>
public class EncryptedConnectionSettingsStoreTests : IDisposable
{
    private const string ConnectionString = "Data Source=192.168.1.10;Initial Catalog=LikeListDB;User ID=sa;Password=MySecret123";

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "LikeListTests_" + Guid.NewGuid().ToString("N"));
    private readonly string _filePath;

    // 測試用的金鑰只存在記憶體中
    private readonly IDataProtectionProvider _dataProtection = new EphemeralDataProtectionProvider();

    public EncryptedConnectionSettingsStoreTests()
    {
        _filePath = Path.Combine(_folder, "App_Data", "database.json");
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private EncryptedConnectionSettingsStore CreateStore(IDataProtectionProvider? dataProtection = null)
    {
        return new EncryptedConnectionSettingsStore(
            dataProtection ?? _dataProtection, _filePath, NullLogger<EncryptedConnectionSettingsStore>.Instance);
    }

    [Fact]
    public void NoFile_IsNotConfigured()
    {
        var store = CreateStore();

        Assert.Null(store.GetConnectionString());
        Assert.False(store.GetStatus().IsConfigured);
    }

    [Fact]
    public void Save_ThenRestart_LoadsSameSettings()
    {
        CreateStore().Save("192.168.1.10", "LikeListDB", ConnectionString);

        // 重新建立一個物件，模擬程式重新啟動後從檔案讀回設定
        var reloaded = CreateStore();

        Assert.Equal(ConnectionString, reloaded.GetConnectionString());
        var status = reloaded.GetStatus();
        Assert.True(status.IsConfigured);
        Assert.Equal("192.168.1.10", status.Server);
        Assert.Equal("LikeListDB", status.DatabaseName);
    }

    [Fact]
    public void Save_FileDoesNotContainPassword()
    {
        CreateStore().Save("192.168.1.10", "LikeListDB", ConnectionString);

        string fileContent = File.ReadAllText(_filePath);

        Assert.DoesNotContain("MySecret123", fileContent);
        Assert.DoesNotContain("Password", fileContent, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("192.168.1.10", fileContent);
    }

    [Fact]
    public void FileEncryptedWithOtherKey_IsTreatedAsNotConfigured()
    {
        CreateStore().Save("192.168.1.10", "LikeListDB", ConnectionString);

        // 換成另一組金鑰，就像把設定檔複製到別台電腦
        var store = CreateStore(new EphemeralDataProtectionProvider());

        Assert.Null(store.GetConnectionString());
        Assert.False(store.GetStatus().IsConfigured);
    }

    [Fact]
    public void CorruptedFile_IsTreatedAsNotConfigured()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
        File.WriteAllText(_filePath, "這不是 JSON");

        Assert.Null(CreateStore().GetConnectionString());
    }
}
