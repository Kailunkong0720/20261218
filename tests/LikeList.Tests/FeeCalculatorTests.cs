using LikeList.Service;

namespace LikeList.Tests;

public class FeeCalculatorTests
{
    [Theory]
    [InlineData(1000, 0.015, 10, 150, 10150)]   // 剛好是整數
    [InlineData(35.5, 0.0014, 1000, 50, 35550)] // 49.7 → 50
    [InlineData(250, 0.01, 3, 8, 758)]          // 7.5 → 8
    [InlineData(100, 0, 5, 0, 500)]             // 免手續費
    public void Calculate_ReturnsExpectedTotals(double price, double feeRate, int quantity, double expectedFee, double expectedAmount)
    {
        var (totalFee, totalAmount) = FeeCalculator.Calculate((decimal)price, (decimal)feeRate, quantity);

        Assert.Equal((decimal)expectedFee, totalFee);
        Assert.Equal((decimal)expectedAmount, totalAmount);
    }

    [Fact]
    public void Calculate_HalfValue_RoundsAwayFromZero()
    {
        // 250 × 1 × 1% = 2.5，四捨五入要是 3，不能是 2
        var (totalFee, totalAmount) = FeeCalculator.Calculate(250m, 0.01m, 1);

        Assert.Equal(3m, totalFee);
        Assert.Equal(253m, totalAmount);
    }
}
