using System.Text.RegularExpressions;
using LikeList.Common;
using LikeList.Common.Models;
using LikeList.Repository.Interfaces;
using LikeList.Service.Interfaces;

namespace LikeList.Service;

/// <summary>
/// 喜好清單的業務邏輯。
/// Web Server 的表單已經檢查過欄位，但是 API 可能會被直接呼叫，
/// 所以這裡會再檢查一次，總手續費和總金額也在這裡計算。
/// </summary>
public class LikeListService : ILikeListService
{
    private const string NotFoundMessage = "找不到這筆喜好紀錄，可能已被刪除。";

    private readonly ILikeListRepository _likeListRepository;
    private readonly IUserRepository _userRepository;

    public LikeListService(ILikeListRepository likeListRepository, IUserRepository userRepository)
    {
        _likeListRepository = likeListRepository;
        _userRepository = userRepository;
    }

    public Task<IReadOnlyList<LikeItem>> GetByUserAsync(string userId) => _likeListRepository.GetByUserAsync(userId);

    public Task<LikeItem?> GetBySnAsync(int sn) => _likeListRepository.GetBySnAsync(sn);

    public async Task<ServiceResult> AddAsync(LikeItem item)
    {
        Normalize(item);

        string? error = Validate(item);
        if (error != null)
        {
            return ServiceResult.Invalid(error);
        }

        var user = string.IsNullOrEmpty(item.UserId) ? null : await _userRepository.GetByIdAsync(item.UserId);
        if (user == null)
        {
            return ServiceResult.Invalid("找不到此使用者。");
        }

        ApplyTotals(item);

        // 把新的流水序號寫回 item，API 會用它組出新資料的網址
        item.SN = await _likeListRepository.AddAsync(item);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> UpdateAsync(LikeItem item)
    {
        Normalize(item);

        string? error = Validate(item);
        if (error != null)
        {
            return ServiceResult.Invalid(error);
        }

        var existing = await _likeListRepository.GetBySnAsync(item.SN);
        if (existing == null)
        {
            return ServiceResult.NotFound(NotFoundMessage);
        }

        // 所屬使用者和產品流水號用資料庫的值，不用畫面傳回來的值
        item.UserId = existing.UserId;
        item.ProductNo = existing.ProductNo;

        ApplyTotals(item);
        await _likeListRepository.UpdateAsync(item);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int sn)
    {
        var existing = await _likeListRepository.GetBySnAsync(sn);
        if (existing == null)
        {
            return ServiceResult.NotFound(NotFoundMessage);
        }

        await _likeListRepository.DeleteAsync(existing.SN, existing.ProductNo);

        return ServiceResult.Success();
    }

    /// <summary>
    /// 去掉文字欄位前後的空白。
    /// API 收到的欄位可能是 null，先改成空字串，後面檢查時才不會出錯。
    /// </summary>
    private static void Normalize(LikeItem item)
    {
        item.UserId = item.UserId?.Trim() ?? string.Empty;
        item.ProductName = item.ProductName?.Trim() ?? string.Empty;
        item.Account = item.Account?.Trim() ?? string.Empty;
    }

    /// <summary>
    /// 檢查輸入的資料，回傳第一個錯誤訊息，全部正確就回傳 null。
    /// </summary>
    private static string? Validate(LikeItem item)
    {
        if (string.IsNullOrEmpty(item.ProductName))
        {
            return "請輸入產品名稱。";
        }

        if (item.ProductName.Length > ValidationRules.ProductNameMaxLength)
        {
            return $"產品名稱不可超過 {ValidationRules.ProductNameMaxLength} 個字。";
        }

        if (item.Price < (decimal)ValidationRules.PriceMin || item.Price > (decimal)ValidationRules.PriceMax)
        {
            return $"產品價格需介於 {ValidationRules.PriceMin} 到 {ValidationRules.PriceMax:N2} 之間。";
        }

        if (HasTooManyDecimalPlaces(item.Price, ValidationRules.PriceDecimalPlaces))
        {
            return $"產品價格最多到小數第 {ValidationRules.PriceDecimalPlaces} 位。";
        }

        if (item.FeeRate < (decimal)ValidationRules.FeeRateMin || item.FeeRate > (decimal)ValidationRules.FeeRateMax)
        {
            return "手續費率需介於 0 到 1 之間（例如 0.01 代表 1%）。";
        }

        if (HasTooManyDecimalPlaces(item.FeeRate, ValidationRules.FeeRateDecimalPlaces))
        {
            return $"手續費率最多到小數第 {ValidationRules.FeeRateDecimalPlaces} 位。";
        }

        if (item.PurchaseQuantity < ValidationRules.QuantityMin || item.PurchaseQuantity > ValidationRules.QuantityMax)
        {
            return $"購買數量需介於 {ValidationRules.QuantityMin} 到 {ValidationRules.QuantityMax:N0} 之間。";
        }

        if (!Regex.IsMatch(item.Account, ValidationRules.AccountPattern))
        {
            return "扣款帳號需為 10 到 16 位數字。";
        }

        return null;
    }

    private static bool HasTooManyDecimalPlaces(decimal value, int decimalPlaces)
    {
        return Math.Round(value, decimalPlaces) != value;
    }

    /// <summary>計算總手續費和總金額，寫回 item</summary>
    private static void ApplyTotals(LikeItem item)
    {
        var (totalFee, totalAmount) = FeeCalculator.Calculate(item.Price, item.FeeRate, item.PurchaseQuantity);
        item.TotalFee = totalFee;
        item.TotalAmount = totalAmount;
    }
}
