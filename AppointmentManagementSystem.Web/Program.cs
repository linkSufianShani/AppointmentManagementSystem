// AppointmentManagementSystem.Web/Program.cs
using AppointmentManagementSystem.Core.Interfaces;
using AppointmentManagementSystem.Core.Services;
using AppointmentManagementSystem.Web.Models;
using AppointmentManagementSystem.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Configure API settings from appsettings.json
builder.Services.Configure<ApiSettings>(builder.Configuration.GetSection("ApiSettings"));

// Register HttpClient for API calls
builder.Services.AddHttpClient<IApiClientService, ApiClientService>((serviceProvider, client) =>
{
    var config = serviceProvider.GetRequiredService<IConfiguration>();
    var apiSettings = config.GetSection("ApiSettings").Get<ApiSettings>();

    // Use the correct port from API launchSettings
    client.BaseAddress = new Uri(apiSettings?.BaseUrl ?? "https://localhost:7066");
    client.Timeout = TimeSpan.FromSeconds(apiSettings?.TimeoutSeconds ?? 30);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
    client.DefaultRequestHeaders.Add("User-Agent", "AppointmentSystem-Web");
});

// Add CORS for development
builder.Services.AddCors(options =>
{
    options.AddPolicy("DevelopmentCors",
        builder =>
        {
            builder.WithOrigins(
                    "https://localhost:7148",    // Web HTTPS
                    "http://localhost:5263",     // Web HTTP
                    "https://localhost:7066",    // API HTTPS  
                    "http://localhost:5191"      // API HTTP
                )
                .AllowAnyMethod()
                .AllowAnyHeader()
                .AllowCredentials();
        });
});

builder.Services.AddScoped<IApiClientService, ApiClientService>();

// Register all web service implementations
builder.Services.AddScoped<IAuthService, WebAuthService>();
builder.Services.AddScoped<IAppointmentService, WebAppointmentService>();
builder.Services.AddScoped<ITrainingCenterService, WebTrainingCenterService>();
builder.Services.AddScoped<ITrainingService, WebTrainingService>();
builder.Services.AddScoped<IOEPService, WebOEPService>();
builder.Services.AddScoped<ICertificateService, WebCertificateService>();
builder.Services.AddScoped<IDocumentService, WebDocumentService>();
builder.Services.AddScoped<IBiometricService, WebBiometricService>();
builder.Services.AddScoped<IDashboardService, WebDashboardService>();
builder.Services.AddScoped<IPaymentService, WebPaymentService>();
builder.Services.AddScoped<IAuditService, WebAuditService>();
builder.Services.AddScoped<ICenterAllocationService, WebCenterAllocationService>();




// Add HTTP context accessor
builder.Services.AddHttpContextAccessor();

// Add session
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = "AppointmentManagement.Session";
});

// Configure Cookie Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "AppointmentManagement.AuthCookie";
        options.LoginPath = "/Home/Index";
        options.AccessDeniedPath = "/Home/AccessDenied";
        options.LogoutPath = "/Home/Logout";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

// Add Authorization
builder.Services.AddAuthorization();

var app = builder.Build();
app.UseCors("DevelopmentCors");
// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseSession();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();