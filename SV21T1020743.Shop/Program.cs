using SV21T1020743.BusinessLayers;
using SV21T1020743.Shop.AppCodes;

var builder = WebApplication.CreateBuilder(args);

// 1. Khai báo chuỗi kết nối (CHỈ KHAI BÁO 1 LẦN)
string connectionString = builder.Configuration.GetConnectionString("LiteCommerceDB");

// 2. Khởi tạo cấu hình cho BusinessLayer TRƯỚC KHI build app
Configuration.Initialize(connectionString);

builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// XÓA DÒNG string connectionString Ở ĐÂY (VÌ ĐÃ CÓ Ở TRÊN)
// XÓA DÒNG Configuration.Initialize Ở ĐÂY (VÌ ĐÃ CÓ Ở TRÊN)

var httpContextAccessor = app.Services.GetRequiredService<IHttpContextAccessor>();
var webHostEnvironment = app.Services.GetRequiredService<IWebHostEnvironment>();

ApplicationContext.Configure(httpContextAccessor, webHostEnvironment, app.Configuration);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();