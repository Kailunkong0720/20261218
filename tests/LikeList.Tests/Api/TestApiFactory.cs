using LikeList.Api.Controllers;
using LikeList.Repository.Interfaces;
using LikeList.Tests.Fakes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace LikeList.Tests.Api;

/// <summary>
/// 在記憶體中啟動 API，資料層換成假的，所以不需要資料庫。
/// UsersController 只是用來指定 API 專案。
/// </summary>
public sealed class TestApiFactory : WebApplicationFactory<UsersController>
{
    public FakeLikeListRepository LikeListRepository { get; } = new();

    /// <summary>預設是還沒設定資料庫</summary>
    public FakeConnectionSettingsStore SettingsStore { get; } = new();

    public FakeDatabaseInitializer DatabaseInitializer { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IUserRepository>(new FakeUserRepository());
            services.AddSingleton<ILikeListRepository>(LikeListRepository);
            services.AddSingleton<IConnectionSettingsStore>(SettingsStore);
            services.AddSingleton<IDatabaseInitializer>(DatabaseInitializer);
        });
    }
}
