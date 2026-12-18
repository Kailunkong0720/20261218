namespace LikeList.Common.Models;

/// <summary>
/// 一筆喜好紀錄和它的產品資料。
/// 查詢時由 LikeList、Product、User 三張表 JOIN 出來，
/// 新增和修改時由資料層拆成 Product 和 LikeList 分別寫入。
/// </summary>
public class LikeItem
{
    /// <summary>喜好清單流水序號（主鍵）</summary>
    public int SN { get; set; }

    /// <summary>所屬使用者 ID</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>使用者名稱，查詢時才有值</summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>使用者的聯絡信箱，查詢時才有值</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>對應的產品流水號</summary>
    public int ProductNo { get; set; }

    /// <summary>產品名稱</summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>產品價格</summary>
    public decimal Price { get; set; }

    /// <summary>手續費率，0.01 代表 1%</summary>
    public decimal FeeRate { get; set; }

    /// <summary>購買數量</summary>
    public int PurchaseQuantity { get; set; }

    /// <summary>預計扣款帳號</summary>
    public string Account { get; set; } = string.Empty;

    /// <summary>總手續費用（台幣，元）</summary>
    public decimal TotalFee { get; set; }

    /// <summary>預計扣款總金額（台幣，元）</summary>
    public decimal TotalAmount { get; set; }
}
