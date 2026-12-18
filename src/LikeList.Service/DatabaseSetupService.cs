using System.Text.RegularExpressions;
using LikeList.Common;
using LikeList.Common.Models;
using LikeList.Repository;
using LikeList.Repository.Interfaces;
using LikeList.Service.Interfaces;

namespace LikeList.Service;

/// <summary>
/// 資料庫設定的業務邏輯。
///
/// 先檢查輸入，資料庫不存在就建立，接著建立資料表和 Stored Procedure，
/// 資料表沒有資料時匯入範例資料，全部成功後才保存連線設定。
/// 每一步都可以重複執行，中途失敗的話，修正後再設定一次就好。
///
/// 只有還沒設定時可以執行，設定完成後不能從網頁修改，避免別人把系統改連到其他資料庫。
/// 已經存在的資料庫不會被清空，原本的資料表和資料都會保留。
/// 資料庫名稱會用在 CREATE DATABASE，所以只能用英文、數字和底線。
/// </summary>
public class DatabaseSetupService : IDatabaseSetupService
{
    private const string AlreadyConfiguredMessage =
        "資料庫已經設定完成。為了安全，設定完成後無法從網頁變更。";

    /// <summary>SQL Server 內建的系統資料庫，不能拿來使用</summary>
    private static readonly string[] SystemDatabases = ["master", "model", "msdb", "tempdb"];

    /// <summary>
    /// 同一時間只能有一個設定流程，避免兩個請求同時進來，重複建立資料庫。
    /// 每個請求都會建立一個新的 DatabaseSetupService，所以鎖要宣告成 static 才能共用。
    /// </summary>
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
            // 連不上、登入失敗、沒有權限等錯誤，訊息在資料層已經轉成中文
            return ServiceResult<DatabaseSetupResult>.Invalid(ex.Message);
        }
        finally
        {
            SetupLock.Release();
        }
    }

    private async Task<DatabaseSetupResult> RunSetupAsync(DatabaseSetupRequest request)
    {
        // 資料庫還沒建立時連不進去，所以先連到 master 檢查和建立
        string serverConnectionString = SqlConnectionStrings.Build(request, "master");
        string databaseConnectionString = SqlConnectionStrings.Build(request, request.DatabaseName);

        var result = new DatabaseSetupResult();

        // 1. 資料庫不存在就建立，位置或帳號密碼錯誤也會在這一步發現
        if (!await _initializer.DatabaseExistsAsync(serverConnectionString, request.DatabaseName))
        {
            await _initializer.CreateDatabaseAsync(serverConnectionString, request.DatabaseName);
            result.DatabaseCreated = true;
        }

        // 2. 建立資料表和 Stored Procedure
        result.TablesCreated = await _initializer.CreateSchemaAsync(databaseConnectionString);

        // 3. 沒有資料時才匯入範例資料，不會蓋掉原本的資料
        if (request.CreateSampleData && !await _initializer.HasDataAsync(databaseConnectionString))
        {
            await _initializer.InsertSampleDataAsync(databaseConnectionString);
            result.SampleDataInserted = true;
        }

        // 4. 全部成功才保存設定
        _settingsStore.Save(request.Server, request.DatabaseName, databaseConnectionString);

        return result;
    }

    /// <summary>
    /// 去掉前後的空白，null 改成空字串。
    /// 密碼不去空白，因為空白也可能是密碼的一部分。
    /// Windows 驗證不需要帳號密碼，直接清空。
    /// </summary>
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

    /// <summary>檢查輸入的內容，回傳第一個錯誤訊息，全部正確就回傳 null</summary>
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
