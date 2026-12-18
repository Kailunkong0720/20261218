using System.Security.Cryptography;
using System.Text.Json;
using LikeList.Common.Models;
using LikeList.Repository.Interfaces;
using Microsoft.AspNetCore.DataProtection;

namespace LikeList.Api.Settings;

/// <summary>
/// 把資料庫連線設定存成 JSON 檔（App_Data\database.json）。
///
/// 連線字串裡有密碼，所以先用 ASP.NET Core 的 Data Protection 加密再寫入檔案。
/// 在 Windows 上，金鑰放在目前使用者的設定檔中，並用 DPAPI 保護，
/// 所以要同一台電腦、同一個 Windows 帳號才能解密。
/// 伺服器位置和資料庫名稱不用保密，直接用明碼保存。
/// </summary>
public class EncryptedConnectionSettingsStore : IConnectionSettingsStore
{
    /// <summary>加密用途的名稱，用途不同的資料不能互相解密</summary>
    private const string ProtectorPurpose = "LikeList.DatabaseConnection";

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly IDataProtector _protector;
    private readonly string _filePath;
    private readonly ILogger<EncryptedConnectionSettingsStore> _logger;

    /// <summary>
    /// 目前的設定。讀進記憶體後，就不用每次都讀檔和解密。
    /// 保存時整個物件一起換掉，才不會讀到新的伺服器配上舊的連線字串。
    /// </summary>
    private volatile CurrentSettings? _current;

    public EncryptedConnectionSettingsStore(
        IDataProtectionProvider dataProtectionProvider,
        string filePath,
        ILogger<EncryptedConnectionSettingsStore> logger)
    {
        _protector = dataProtectionProvider.CreateProtector(ProtectorPurpose);
        _filePath = filePath;
        _logger = logger;
        _current = Load();
    }

    public string? GetConnectionString() => _current?.ConnectionString;

    public DatabaseStatus GetStatus()
    {
        var current = _current;

        return new DatabaseStatus
        {
            IsConfigured = current != null,
            Server = current?.Server,
            DatabaseName = current?.DatabaseName
        };
    }

    public void Save(string server, string databaseName, string connectionString)
    {
        var file = new SettingsFile
        {
            Server = server,
            DatabaseName = databaseName,
            ProtectedConnectionString = _protector.Protect(connectionString)
        };

        Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
        File.WriteAllText(_filePath, JsonSerializer.Serialize(file, JsonOptions));

        _current = new CurrentSettings(server, databaseName, connectionString);

        // 連線字串裡有密碼，所以 log 只記錄伺服器和資料庫名稱
        _logger.LogInformation("已保存資料庫連線設定：伺服器 {Server}，資料庫 {DatabaseName}", server, databaseName);
    }

    /// <summary>
    /// 讀取設定檔。檔案不存在、格式錯誤或無法解密（例如從別台電腦複製過來）時，
    /// 都當作還沒設定，讓使用者重新設定一次。
    /// </summary>
    private CurrentSettings? Load()
    {
        if (!File.Exists(_filePath))
        {
            return null;
        }

        try
        {
            var file = JsonSerializer.Deserialize<SettingsFile>(File.ReadAllText(_filePath));
            if (file == null)
            {
                return null;
            }

            string connectionString = _protector.Unprotect(file.ProtectedConnectionString);
            return new CurrentSettings(file.Server, file.DatabaseName, connectionString);
        }
        catch (Exception ex) when (ex is JsonException or CryptographicException or FormatException)
        {
            _logger.LogWarning(ex, "無法讀取資料庫設定檔 {FilePath}，視為尚未設定。", _filePath);
            return null;
        }
    }

    /// <summary>記憶體中的設定，連線字串已經解密</summary>
    private sealed record CurrentSettings(string Server, string DatabaseName, string ConnectionString);

    /// <summary>設定檔的內容</summary>
    private sealed class SettingsFile
    {
        public string Server { get; set; } = string.Empty;

        public string DatabaseName { get; set; } = string.Empty;

        /// <summary>加密後的連線字串，裡面有帳號密碼</summary>
        public string ProtectedConnectionString { get; set; } = string.Empty;
    }
}
