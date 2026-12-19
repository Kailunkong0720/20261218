using System.Text.RegularExpressions;
using LikeList.Common;
using LikeList.Common.Models;
using LikeList.Repository;
using LikeList.Repository.Interfaces;
using LikeList.Service.Interfaces;

namespace LikeList.Service;

/// <summary>
/// 資料庫設定。建立資料庫、資料表、Stored Procedure 和範例資料，成功後保存連線設定。
/// 只能設定一次，資料庫原本有資料的話會保留。
/// </summary>
public class DatabaseSetupService : IDatabaseSetupService
{
    private const string AlreadyConfiguredMessage =
        "資料庫已經設定完成。為了安全，設定完成後無法從網頁變更。";

    // 系統資料庫不能拿來用
    private static readonly string[] SystemDatabases = ["master", "model", "msdb", "tempdb"];

    // 避免兩個請求同時進來重複建立。每個請求都會 new 一個 Service，所以要用 static
    private static readonly SemaphoreSlim SetupLock = new(1, 1);

    private readonly IDatabaseInitializer _initializer;
    private readonly IConnectionSettingsStore _settingsStore;

    public DatabaseSetupService(IDatabaseInitializer initializer, IConnectionSettingsStore settingsStore)
    {
        _initializer = initializer;
        _settingsStore = settingsStore;
    }

    public DatabaseStatus GetStatus() => _settingsStore.GetStatus();

    public async Task<ServiceResult<DatabaseSetupResult>> SetupAsync(DatabaseSetupRequest request)
    {
        await SetupLock.WaitAsync();
        try
        {
            if (_settingsStore.GetConnectionString() != null)
            {
                return ServiceResult<DatabaseSetupResult>.Conflict(AlreadyConfiguredMessage);
            }

            Normalize(request);

            string? error = Validate(request);
            if (error != null)
            {
                return ServiceResult<DatabaseSetupResult>.Invalid(error);
            }

            return ServiceResult<DatabaseSetupResult>.Success(await RunSetupAsync(request));
        }
        catch (DatabaseSetupException ex)
        {
            // 訊息在資料層已經轉成中文
            return ServiceResult<DatabaseSetupResult>.Invalid(ex.Message);
        }
        finally
        {
            SetupLock.Release();
        }
    }

    private async Task<DatabaseSetupResult> RunSetupAsync(DatabaseSetupRequest request)
    {
        // 資料庫可能還沒建立，所以先連到 master
        string serverConnectionString = SqlConnectionStrings.Build(request, "master");
        string databaseConnectionString = SqlConnectionStrings.Build(request, request.DatabaseName);

        var result = new DatabaseSetupResult();

        // 位置或帳號密碼錯誤會在這裡發現
        if (!await _initializer.DatabaseExistsAsync(serverConnectionString, request.DatabaseName))
        {
            await _initializer.CreateDatabaseAsync(serverConnectionString, request.DatabaseName);
            result.DatabaseCreated = true;
        }

        // 資料表和 Stored Procedure
        result.TablesCreated = await _initializer.CreateSchemaAsync(databaseConnectionString);

        // 原本有資料就不匯入
        if (request.CreateSampleData && !await _initializer.HasDataAsync(databaseConnectionString))
        {
            await _initializer.InsertSampleDataAsync(databaseConnectionString);
            result.SampleDataInserted = true;
        }

        // 全部成功才保存
        _settingsStore.Save(request.Server, request.DatabaseName, databaseConnectionString);

        return result;
    }

    /// <summary>去掉前後空白，密碼除外（空白可能是密碼的一部分）</summary>
    private static void Normalize(DatabaseSetupRequest request)
    {
        request.Server = request.Server?.Trim() ?? string.Empty;
        request.DatabaseName = request.DatabaseName?.Trim() ?? string.Empty;
        request.UserName = request.UserName?.Trim() ?? string.Empty;
        request.Password ??= string.Empty;

        if (request.UseWindowsAuthentication)
        {
            request.UserName = string.Empty;
            request.Password = string.Empty;
        }
    }

    /// <summary>檢查輸入，回傳第一個錯誤訊息，沒有錯誤回傳 null</summary>
    private static string? Validate(DatabaseSetupRequest request)
    {
        if (request.Server.Length == 0)
        {
            return "請輸入 SQL Server 位置。";
        }

        if (request.Server.Length > ValidationRules.ServerMaxLength
            || !Regex.IsMatch(request.Server, ValidationRules.ServerPattern))
        {
            return @"SQL Server 位置格式不正確，例如 192.168.1.10、.\SQLEXPRESS 或 192.168.1.10,1433。";
        }

        if (!request.UseWindowsAuthentication)
        {
            if (request.UserName.Length == 0)
            {
                return "使用 SQL Server 驗證時，請輸入帳號。";
            }

            if (request.Password.Length == 0)
            {
                return "使用 SQL Server 驗證時，請輸入密碼。";
            }

            if (request.UserName.Length > ValidationRules.SqlLoginMaxLength
                || request.Password.Length > ValidationRules.SqlLoginMaxLength)
            {
                return $"帳號與密碼最多 {ValidationRules.SqlLoginMaxLength} 個字。";
            }
        }

        if (request.DatabaseName.Length == 0)
        {
            return "請輸入資料庫名稱。";
        }

        if (request.DatabaseName.Length > ValidationRules.DatabaseNameMaxLength
            || !Regex.IsMatch(request.DatabaseName, ValidationRules.DatabaseNamePattern))
        {
            return $"資料庫名稱需以英文字母開頭，只能包含英文字母、數字與底線，最多 {ValidationRules.DatabaseNameMaxLength} 個字。";
        }

        if (SystemDatabases.Contains(request.DatabaseName, StringComparer.OrdinalIgnoreCase))
        {
            return "不能使用 SQL Server 的系統資料庫（master、model、msdb、tempdb）。";
        }

        return null;
    }
}
