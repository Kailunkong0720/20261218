using System.Globalization;
using LikeList.Web.ApiClients;
using LikeList.Web.Filters;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

// Web Server：負責畫面（MVC + Razor + Bootstrap），不會連到資料庫，
// 資料都用 HTTP 向 Application Server（LikeList.Api）取得。

var builder = WebApplication.CreateBuilder(args);

// ---------- 服務註冊 ----------

builder.Services.AddControllersWithViews(options =>
{
    // 所有 POST 都要帶 AntiForgeryToken，防止 CSRF（表單的 Tag Helper 會自動產生）
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());

    // 連不上 API 時顯示提示頁
    options.Filters.Add(new ApiUnavailableExceptionFilter());

    // 還沒設定資料庫時，導向資料庫設定頁
    options.Filters.Add(new DatabaseNotConfiguredRedirectFilter());

    // 模型繫結的預設錯誤訊息是英文，改成中文
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustNotBeNullAccessor(field => $"請輸入{field}。");
    messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"「{value}」不是有效的{field}。");
    messages.SetValueMustBeANumberAccessor(field => $"{field}必須是數字。");
});

// Application Server 的網址寫在 appsettings.json 的 LikeListApi:BaseUrl
string apiBaseUrl = builder.Configuration["LikeListApi:BaseUrl"]
    ?? throw new InvalidOperationException("appsettings.json 缺少 LikeListApi:BaseUrl 設定。");

builder.Services.AddHttpClient<LikeListApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);

    // 建立資料庫和資料表比一般查詢久，所以逾時設長一點
    client.Timeout = TimeSpan.FromMinutes(2);
});

var app = builder.Build();

// ---------- HTTP 請求管線 ----------

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

// 安全相關的回應標頭
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;

    // 不讓瀏覽器自己猜測檔案的類型
    headers["X-Content-Type-Options"] = "nosniff";

    // 不能被其他網站用 iframe 嵌入，防止點擊劫持
    headers["X-Frame-Options"] = "DENY";

    // 只能載入本站的 script 和 css，就算頁面混進惡意的 script 也不會執行。
    // Bootstrap 有些小圖示是 data: 格式的 SVG，所以圖片要另外允許 data:
    headers["Content-Security-Policy"] = "default-src 'self'; img-src 'self' data:; object-src 'none'; frame-ancestors 'none'";

    await next();
});

app.UseHttpsRedirection();

// 數字和日期都用 zh-TW 的格式
var culture = new CultureInfo("zh-TW");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(culture),
    SupportedCultures = [culture],
    SupportedUICultures = [culture]
});

app.UseRouting();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=LikeList}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
