global using Demo.Models;
global using Demo;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddSqlServer<DB>($@"
    Data Source=(LocalDB)\MSSQLLocalDB;
    AttachDbFilename={builder.Environment.ContentRootPath}\DB.mdf;
");

//builder.Services.AddSession(options => {
//    options.IdleTimeout = TimeSpan.FromMinutes(30);
//    options.Cookie.HttpOnly = true;
//    options.Cookie.IsEssential = true;
//    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
//    options.Cookie.SameSite = SameSiteMode.Strict;
//});

//Add authentication 
builder.Services.AddAuthentication()
    .AddCookie(options => {
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always; 
        options.Cookie.SameSite = SameSiteMode.Strict;      
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
    });

// Add helper
builder.Services.AddHttpContextAccessor();
//builder.Services.AddSingleton<Helper>();
builder.Services.AddScoped<Helper>();

// Add and configure web optimizer
//builder.Services.AddWebOptimizer(pipeline =>
//{
//    pipeline.AddCssBundle("/bundle.css",
//        "/css/pager.css",
//        "/css/app.css"
//    );

//    pipeline.AddJavaScriptBundle("/bundle.js",
//        "/js/jquery.min.js",
//        "/js/jquery.unobtrusive-ajax.min.js",
//        "/js/jquery.validate.min.js",
//        "/js/jquery.validate.unobtrusive.min.js",
//        "/js/app.js"
//    );
//});

var app = builder.Build();
app.UseHttpsRedirection();

//app.UseWebOptimizer();
app.UseStaticFiles();
app.UseRouting();
//app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

app.Run();
