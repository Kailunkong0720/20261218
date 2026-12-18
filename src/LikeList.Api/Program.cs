using LikeList.Api.Filters;
using LikeList.Api.Settings;
using LikeList.Repository;
using LikeList.Repository.Interfaces;
using LikeList.Service;
using LikeList.Service.Interfaces;
using Microsoft.AspNetCore.DataProtection;

// Application Server：提供喜好清單的 Web API，只有這個程式會連到資料庫。
// 網站（LikeList.Web）用 HTTP 呼叫這裡的 API。

var builder = WebApplication.CreateBuilder(args);

// ---------- 服務註冊 ----------

builder.Services.AddControllers(options =>
{
    // 欄位檢查都在業務層做，不要讓 MVC 自動把不可為 null 的字串當成必填
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;

    // 還沒設定資料庫時回傳 503
    options.Filters.Add(new DatabaseNotConfiguredExceptionFilter());
});

// 錯誤都用 ProblemDetails 的 JSON 格式回傳
builder.Services.AddProblemDetails();

// 資料庫連線設定由使用者在「資料庫設定」頁面輸入，加密後存在 App_Data\database.json。
// 要換資料庫的話，先停止程式，刪除這個檔案再重新啟動，然後重新設定一次。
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

// ---------- HTTP 請求管線 ----------

if (!app.Environment.IsDevelopment())
{
    // 沒有處理到的例外回傳 500，不把例外的細節傳出去
    app.UseExceptionHandler();
}

// 404 這類沒有內容的錯誤也補上 ProblemDetails，呼叫的程式可以用同樣的方式讀取
app.UseStatusCodePages();

// 不讓瀏覽器自己猜測內容的類型
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    await next();
});

app.MapControllers();

app.Run();
