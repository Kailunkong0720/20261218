namespace LikeList.Service;

/// <summary>
/// 計算總手續費和預計扣款總金額，以新台幣元為單位，四捨五入到整數。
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

        // Math.Round 預設會把 2.5 捨成 2，指定 AwayFromZero 才會進位成 3
        decimal totalFee = Math.Round(subtotal * feeRate, 0, MidpointRounding.AwayFromZero);
        decimal totalAmount = Math.Round(subtotal + totalFee, 0, MidpointRounding.AwayFromZero);

        return (totalFee, totalAmount);
    }
}
