using System.Security.Cryptography;
using System.Text.Json;
using LikeList.Common.Models;
using LikeList.Repository.Interfaces;
using Microsoft.AspNetCore.DataProtection;

namespace LikeList.Api.Settings;

/// <summary>
/// 把連線設定存到 App_Data\database.json。
/// 連線字串有密碼，所以用 Data Protection 加密，換電腦或換 Windows 帳號就解不開。
/// </summary>
public class EncryptedConnectionSettingsStore : IConnectionSettingsStore
{
    private const string ProtectorPurpose = "LikeList.DatabaseConnection";

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly IDataProtector _protector;
    private readonly string _filePath;
    private readonly ILogger<EncryptedConnectionSettingsStore> _logger;

    // 放在記憶體，不用每次都讀檔和解密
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

        // 連線字串有密碼，不能寫進 log
        _logger.LogInformation("已保存資料庫連線設定：伺服器 {Server}，資料庫 {DatabaseName}", server, databaseName);
    }

    /// <summary>讀取設定檔，檔案不存在或解不開就當作還沒設定</summary>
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

    private sealed record CurrentSettings(string Server, string DatabaseName, string ConnectionString);

    /// <summary>設定檔的內容</summary>
    private sealed class SettingsFile
    {
        public string Server { get; set; } = string.Empty;

        public string DatabaseName { get; set; } = string.Empty;

        /// <summary>加密後的連線字串</summary>
        public string ProtectedConnectionString { get; set; } = string.Empty;
    }
}
