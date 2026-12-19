using System.ComponentModel.DataAnnotations;
using LikeList.Common;
using LikeList.Common.Models;

namespace LikeList.Web.Models;

/// <summary>
/// 新增和修改喜好商品的表單。數值用 nullable，沒填時才會顯示「請輸入…」。
/// </summary>
public class LikeItemFormViewModel
{
    /// <summary>流水序號，新增時是 0</summary>
    public int SN { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    /// <summary>只用來顯示</summary>
    public string? UserName { get; set; }

    [Display(Name = "產品名稱")]
    [Required(ErrorMessage = "請輸入產品名稱。")]
    [StringLength(ValidationRules.ProductNameMaxLength, ErrorMessage = "產品名稱不可超過 {1} 個字。")]
    public string ProductName { get; set; } = string.Empty;

    [Display(Name = "產品價格")]
    [Required(ErrorMessage = "請輸入產品價格。")]
    [Range(ValidationRules.PriceMin, ValidationRules.PriceMax, ErrorMessage = "產品價格需介於 {1} 到 {2} 之間。")]
    public decimal? Price { get; set; }

    [Display(Name = "手續費率")]
    [Required(ErrorMessage = "請輸入手續費率。")]
    [Range(ValidationRules.FeeRateMin, ValidationRules.FeeRateMax, ErrorMessage = "手續費率需介於 0 到 1 之間（例如 0.01 代表 1%）。")]
    public decimal? FeeRate { get; set; }

    [Display(Name = "購買數量")]
    [Required(ErrorMessage = "請輸入購買數量。")]
    [Range(ValidationRules.QuantityMin, ValidationRules.QuantityMax, ErrorMessage = "購買數量需介於 {1} 到 {2} 之間。")]
    public int? PurchaseQuantity { get; set; }

    [Display(Name = "預計扣款帳號")]
    [Required(ErrorMessage = "請輸入預計扣款帳號。")]
    [RegularExpression(ValidationRules.AccountPattern, ErrorMessage = "扣款帳號需為 10 到 16 位數字。")]
    public string Account { get; set; } = string.Empty;

    /// <summary>轉成送給 API 的資料</summary>
    public LikeItemRequest ToRequest()
    {
        return new LikeItemRequest
        {
            UserId = UserId,
            ProductName = ProductName,
            Price = Price.GetValueOrDefault(),
            FeeRate = FeeRate.GetValueOrDefault(),
            PurchaseQuantity = PurchaseQuantity.GetValueOrDefault(),
            Account = Account
        };
    }

    /// <summary>修改時把查到的資料帶進表單</summary>
    public static LikeItemFormViewModel FromLikeItem(LikeItem item)
    {
        return new LikeItemFormViewModel
        {
            SN = item.SN,
            UserId = item.UserId,
            UserName = item.UserName,
            ProductName = item.ProductName,
            Price = item.Price,
            FeeRate = item.FeeRate,
            PurchaseQuantity = item.PurchaseQuantity,
            Account = item.Account
        };
    }
}
