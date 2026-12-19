using LikeList.Api.Filters;
using LikeList.Api.Settings;
using LikeList.Repository;
using LikeList.Repository.Interfaces;
using LikeList.Service;
using LikeList.Service.Interfaces;
using Microsoft.AspNetCore.DataProtection;

// Application Server：提供 API 給網站呼叫，只有這裡會連到資料庫

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options =>
{
    // 欄位在業務層檢查，關掉 MVC 自動的必填檢查
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    options.Filters.Add(new DatabaseNotConfiguredExceptionFilter());
});

builder.Services.AddProblemDetails();

// 連線設定加密後存在 App_Data\database.json，要換資料庫就刪掉這個檔案再重新啟動
builder.Services.AddDataProtection().SetApplicationName("LikeList.Api");
string settingsFilePath = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "database.json");

builder.Services.AddSingleton<IConnectionSettingsStore>(services => new EncryptedConnectionSettingsStore(
    services.GetRequiredService<IDataProtectionProvider>(),
    settingsFilePath,
    services.GetRequiredService<ILogger<EncryptedConnectionSettingsStore>>()));

// 資料層
builder.Services.AddSingleton<SqlConnectionFactory>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ILikeListRepository, LikeListRepository>();
builder.Services.AddScoped<IDatabaseInitializer, DatabaseInitializer>();

// 業務層
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<ILikeListService, LikeListService>();
builder.Services.AddScoped<IDatabaseSetupService, DatabaseSetupService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    // 正式環境不回傳例外的內容
    app.UseExceptionHandler();
}

// 沒有內容的錯誤（例如 404）也用 ProblemDetails 回傳
app.UseStatusCodePages();

// 不讓瀏覽器自己猜檔案類型
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    await next();
});

app.MapControllers();

app.Run();
