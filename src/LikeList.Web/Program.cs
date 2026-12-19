using System.Globalization;
using LikeList.Web.ApiClients;
using LikeList.Web.Filters;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

// Web Server：負責畫面，資料都向 Application Server（LikeList.Api）取得

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
{
    // 所有 POST 都檢查 AntiForgeryToken，防止 CSRF
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());

    options.Filters.Add(new ApiUnavailableExceptionFilter());
    options.Filters.Add(new DatabaseNotConfiguredRedirectFilter());

    // 預設的錯誤訊息是英文，改成中文
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustNotBeNullAccessor(field => $"請輸入{field}。");
    messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"「{value}」不是有效的{field}。");
    messages.SetValueMustBeANumberAccessor(field => $"{field}必須是數字。");
});

string apiBaseUrl = builder.Configuration["LikeListApi:BaseUrl"]
    ?? throw new InvalidOperationException("appsettings.json 缺少 LikeListApi:BaseUrl 設定。");

builder.Services.AddHttpClient<LikeListApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);

    // 第一次建立資料庫比較久，逾時設長一點
    client.Timeout = TimeSpan.FromMinutes(2);
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;

    // 不讓瀏覽器自己猜檔案類型
    headers["X-Content-Type-Options"] = "nosniff";

    // 不能被其他網站用 iframe 嵌入
    headers["X-Frame-Options"] = "DENY";

    // 只能載入本站的 script 和 css，防止 XSS。Bootstrap 的小圖示是 data: 格式，要另外允許
    headers["Content-Security-Policy"] = "default-src 'self'; img-src 'self' data:; object-src 'none'; frame-ancestors 'none'";

    await next();
});

app.UseHttpsRedirection();

// 數字和日期用台灣的格式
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
