using LikeList.Common.Models;
using LikeList.Repository.Interfaces;

namespace LikeList.Tests.Fakes;

/// <summary>
/// 假的喜好清單資料層，資料放在記憶體，不連資料庫。
/// </summary>
public class FakeLikeListRepository : ILikeListRepository
{
    private int _nextSn = 1;
    private int _nextProductNo = 1;

    public Dictionary<int, LikeItem> Items { get; } = [];

    /// <summary>直接放一筆資料進去，當作資料庫原本就有的資料</summary>
    public LikeItem Seed(LikeItem item)
    {
        item.SN = _nextSn++;
        item.ProductNo = _nextProductNo++;
        Items[item.SN] = item;
        return item;
    }

    public Task<IReadOnlyList<LikeItem>> GetByUserAsync(string userId)
    {
        IReadOnlyList<LikeItem> result = Items.Values.Where(i => i.UserId == userId).ToList();
        return Task.FromResult(result);
    }

    public Task<LikeItem?> GetBySnAsync(int sn) => Task.FromResult(Items.GetValueOrDefault(sn));

    public Task<int> AddAsync(LikeItem item) => Task.FromResult(Seed(item).SN);

    public Task UpdateAsync(LikeItem item)
    {
        Items[item.SN] = item;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(int sn, int productNo)
    {
        Items.Remove(sn);
        return Task.CompletedTask;
    }
}
