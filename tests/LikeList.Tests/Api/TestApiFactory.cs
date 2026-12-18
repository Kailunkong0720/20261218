using LikeList.Api.Controllers;
using LikeList.Repository.Interfaces;
using LikeList.Tests.Fakes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace LikeList.Tests.Api;

/// <summary>
/// 在記憶體中啟動 Application Server（LikeList.Api），不會佔用連接埠。
/// 資料層換成假物件，所以不需要資料庫，也不會動到真正的設定檔。
/// 泛型參數只是用來找到 API 專案，用 API 專案裡的哪個類別都可以。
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
