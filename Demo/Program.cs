global using Demo;
global using Demo.Models;
using Demo.Services;
using Stripe;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddSqlServer<DB>($@"
    Data Source=(LocalDB)\MSSQLLocalDB;
    AttachDbFilename={builder.Environment.ContentRootPath}\DB.mdf;
");

//Add authentication 
builder.Services.AddAuthentication()
    .AddCookie(options => {
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;

        // Session management
        options.ExpireTimeSpan = TimeSpan.FromHours(2);
        options.SlidingExpiration = true;

        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";

        options.Cookie.Name = ".Demo.Authentication";
    });

// Add helper
builder.Services.AddHttpContextAccessor();


// Update the Helper registration to include DB
builder.Services.AddScoped<Helper>(provider => new Helper(
    provider.GetRequiredService<IHttpContextAccessor>(),
    provider.GetRequiredService<IConfiguration>(),
    provider.GetRequiredService<DB>()
));

// Add attendance codes dictionary as a singleton service
builder.Services.AddScoped<AttendanceCodeService>();

StripeConfiguration.ApiKey = builder.Configuration["Stripe:SK"];

var app = builder.Build();
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

app.Run();