using LikeList.Common.Models;
using LikeList.Repository;
using LikeList.Tests.Fakes;
using Microsoft.Data.SqlClient;

namespace LikeList.Tests.Integration;

/// <summary>
/// 在真正的資料庫上測試資料層，主要是確認 Transaction 有作用。
/// </summary>
public class LikeListRepositoryTests
{
    // DB\03_DML.sql 建立的範例使用者
    private const string ExistingUserId = "A1236456789";

    [DatabaseFact]
    public async Task AddAsync_WhenLikeListInsertFails_ProductIsRolledBack()
    {
        var repository = CreateRepository();
        int productCountBefore = await CountProductsAsync();

        // 使用者不存在，寫入 LikeList 會失敗，前面寫入的 Product 也要還原
        var item = CreateItem("NO_SUCH_USER");

        await Assert.ThrowsAsync<SqlException>(() => repository.AddAsync(item));

        Assert.Equal(productCountBefore, await CountProductsAsync());
    }

    [DatabaseFact]
    public async Task AddAsync_ThenDeleteAsync_WritesAndRemovesBothTables()
    {
        var repository = CreateRepository();
        int productCountBefore = await CountProductsAsync();

        int sn = await repository.AddAsync(CreateItem(ExistingUserId));
        var saved = await repository.GetBySnAsync(sn);

        Assert.NotNull(saved);
        Assert.Equal("整合測試商品", saved.ProductName);
        Assert.Equal(productCountBefore + 1, await CountProductsAsync());

        await repository.DeleteAsync(saved.SN, saved.ProductNo);

        Assert.Null(await repository.GetBySnAsync(sn));
        Assert.Equal(productCountBefore, await CountProductsAsync());
    }

    [DatabaseFact]
    public async Task UpdateAsync_UpdatesProductAndLikeList()
    {
        var repository = CreateRepository();
        int sn = await repository.AddAsync(CreateItem(ExistingUserId));

        try
        {
            var item = (await repository.GetBySnAsync(sn))!;
            item.ProductName = "整合測試商品-已修改";
            item.Price = 200m;
            item.PurchaseQuantity = 3;
            item.TotalFee = 6m;
            item.TotalAmount = 606m;

            await repository.UpdateAsync(item);

            var updated = (await repository.GetBySnAsync(sn))!;
            Assert.Equal("整合測試商品-已修改", updated.ProductName);   // Product 表
            Assert.Equal(200m, updated.Price);
            Assert.Equal(3, updated.PurchaseQuantity);                  // LikeList 表
            Assert.Equal(606m, updated.TotalAmount);
        }
        finally
        {
            var current = await repository.GetBySnAsync(sn);
            if (current != null)
            {
                await repository.DeleteAsync(current.SN, current.ProductNo);
            }
        }
    }

    private static LikeListRepository CreateRepository()
    {
        var settings = new FakeConnectionSettingsStore(DatabaseFactAttribute.ConnectionString);
        return new LikeListRepository(new SqlConnectionFactory(settings));
    }

    private static LikeItem CreateItem(string userId) => new()
    {
        UserId = userId,
        ProductName = "整合測試商品",
        Price = 100m,
        FeeRate = 0.01m,
        PurchaseQuantity = 1,
        Account = "1111999666",
        TotalFee = 1m,
        TotalAmount = 101m
    };

    private static async Task<int> CountProductsAsync()
    {
        await using var connection = new SqlConnection(DatabaseFactAttribute.ConnectionString);
        await using var command = new SqlCommand("SELECT COUNT(*) FROM dbo.Product", connection);

        await connection.OpenAsync();
        return (int)(await command.ExecuteScalarAsync())!;
    }
}
