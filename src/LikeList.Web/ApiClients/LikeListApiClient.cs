using System.Net;
using System.Text.Json;
using LikeList.Common;
using LikeList.Common.Models;
using Microsoft.AspNetCore.Mvc;

namespace LikeList.Web.ApiClients;

/// <summary>
/// 呼叫 LikeList.Api，網站的資料都從這裡取得。
/// </summary>
public class LikeListApiClient
{
    private const string DefaultErrorMessage = "資料有誤，請檢查後再試一次。";

    private readonly HttpClient _httpClient;

    public LikeListApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    #region 使用者

    public async Task<IReadOnlyList<User>> GetUsersAsync()
    {
        using var response = await _httpClient.GetAsync("api/users");
        return await ReadAsync<List<User>>(response) ?? [];
    }

    /// <summary>找不到回傳 null</summary>
    public async Task<User?> GetUserAsync(string userId)
    {
        using var response = await _httpClient.GetAsync($"api/users/{Uri.EscapeDataString(userId)}");
        return await ReadOrNullAsync<User>(response);
    }

    #endregion

    #region 喜好清單

    public async Task<IReadOnlyList<LikeItem>> GetLikeListAsync(string userId)
    {
        using var response = await _httpClient.GetAsync($"api/likelist?userId={Uri.EscapeDataString(userId)}");
        return await ReadAsync<List<LikeItem>>(response) ?? [];
    }

    /// <summary>找不到回傳 null</summary>
    public async Task<LikeItem?> GetLikeItemAsync(int sn)
    {
        using var response = await _httpClient.GetAsync($"api/likelist/{sn}");
        return await ReadOrNullAsync<LikeItem>(response);
    }

    public async Task<ServiceResult> AddAsync(LikeItemRequest request)
    {
        using var response = await _httpClient.PostAsJsonAsync("api/likelist", request);
        return await ToServiceResultAsync(response);
    }

    public async Task<ServiceResult> UpdateAsync(int sn, LikeItemRequest request)
    {
        using var response = await _httpClient.PutAsJsonAsync($"api/likelist/{sn}", request);
        return await ToServiceResultAsync(response);
    }

    public async Task<ServiceResult> DeleteAsync(int sn)
    {
        using var response = await _httpClient.DeleteAsync($"api/likelist/{sn}");
        return await ToServiceResultAsync(response);
    }

    #endregion

    #region 資料庫設定

    public async Task<DatabaseStatus> GetDatabaseStatusAsync()
    {
        using var response = await _httpClient.GetAsync("api/setup");
        return await ReadAsync<DatabaseStatus>(response) ?? new DatabaseStatus();
    }

    /// <summary>執行資料庫設定，回傳建立了哪些東西</summary>
    public async Task<ServiceResult<DatabaseSetupResult>> SetupDatabaseAsync(DatabaseSetupRequest request)
    {
        using var response = await _httpClient.PostAsJsonAsync("api/setup", request);

        if (response.IsSuccessStatusCode)
        {
            var data = await response.Content.ReadFromJsonAsync<DatabaseSetupResult>();
            return ServiceResult<DatabaseSetupResult>.Success(data!);
        }

        return response.StatusCode switch
        {
            HttpStatusCode.BadRequest => ServiceResult<DatabaseSetupResult>.Invalid(await ReadErrorMessageAsync(response)),
            HttpStatusCode.Conflict => ServiceResult<DatabaseSetupResult>.Conflict(await ReadErrorMessageAsync(response)),
            _ => throw UnexpectedResponse(response)
        };
    }

    #endregion

    /// <summary>讀取查詢的結果，失敗就丟例外</summary>
    private static async Task<T?> ReadAsync<T>(HttpResponseMessage response)
    {
        await ThrowIfDatabaseNotConfiguredAsync(response);

        if (!response.IsSuccessStatusCode)
        {
            throw UnexpectedResponse(response);
        }

        return await response.Content.ReadFromJsonAsync<T>();
    }

    /// <summary>和 ReadAsync 一樣，但是 404 回傳 null</summary>
    private static async Task<T?> ReadOrNullAsync<T>(HttpResponseMessage response) where T : class
    {
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        return await ReadAsync<T>(response);
    }

    /// <summary>把新增、修改、刪除的回應轉成 ServiceResult，500 這類錯誤丟例外</summary>
    private static async Task<ServiceResult> ToServiceResultAsync(HttpResponseMessage response)
    {
        await ThrowIfDatabaseNotConfiguredAsync(response);

        if (response.IsSuccessStatusCode)
        {
            return ServiceResult.Success();
        }

        return response.StatusCode switch
        {
            HttpStatusCode.BadRequest => ServiceResult.Invalid(await ReadErrorMessageAsync(response)),
            HttpStatusCode.NotFound => ServiceResult.NotFound(await ReadErrorMessageAsync(response)),
            _ => throw UnexpectedResponse(response)
        };
    }

    /// <summary>API 說還沒設定資料庫時丟例外，會由 Filter 導向設定頁</summary>
    private static async Task ThrowIfDatabaseNotConfiguredAsync(HttpResponseMessage response)
    {
        if (response.StatusCode != HttpStatusCode.ServiceUnavailable)
        {
            return;
        }

        var problem = await ReadProblemAsync(response);
        if (problem?.Type == ApiProblemTypes.DatabaseNotConfigured)
        {
            throw new DatabaseNotConfiguredException();
        }
    }

    private static async Task<string> ReadErrorMessageAsync(HttpResponseMessage response)
    {
        var problem = await ReadProblemAsync(response);

        return string.IsNullOrEmpty(problem?.Detail) ? DefaultErrorMessage : problem.Detail;
    }

    /// <summary>讀取錯誤內容，格式不對回傳 null</summary>
    private static async Task<ProblemDetails?> ReadProblemAsync(HttpResponseMessage response)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<ProblemDetails>();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static HttpRequestException UnexpectedResponse(HttpResponseMessage response)
    {
        return new HttpRequestException(
            $"Application Server 回應錯誤（HTTP {(int)response.StatusCode}）。", null, response.StatusCode);
    }
}
