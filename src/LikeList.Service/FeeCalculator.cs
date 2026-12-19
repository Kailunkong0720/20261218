namespace LikeList.Service;

/// <summary>
/// 計算總手續費和預計扣款總金額，四捨五入到元。
/// </summary>
public static class FeeCalculator
{
    /// <summary>
    /// 總手續費 = 價格 × 數量 × 手續費率
    /// 總金額   = 價格 × 數量 + 總手續費
    /// </summary>
    public static (decimal TotalFee, decimal TotalAmount) Calculate(decimal price, decimal feeRate, int quantity)
    {
        decimal subtotal = price * quantity;

        // Math.Round 預設 2.5 會變成 2，要加 AwayFromZero 才是四捨五入
        decimal totalFee = Math.Round(subtotal * feeRate, 0, MidpointRounding.AwayFromZero);
        decimal totalAmount = Math.Round(subtotal + totalFee, 0, MidpointRounding.AwayFromZero);

        return (totalFee, totalAmount);
    }
}
