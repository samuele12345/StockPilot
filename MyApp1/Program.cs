using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Azure;
using MyApp1.Data;
using MyApp1.Models;
using MyApp1.Services;
using MyApp1.Services.Interfaces;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args); 

builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Configura il contesto del database e usa la connection string salvata in appsettings.json.
builder.Services.AddDbContext<MyApp1Context>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("AzureDBConnectionString"),
    sqlOptions => sqlOptions.EnableRetryOnFailure()));

builder.Services.AddAzureClients(azureBuilder =>
{
    azureBuilder.AddBlobServiceClient(builder.Configuration.GetConnectionString("StorageConectionString"));
});

builder.Services.AddIdentity<UserM, IdentityRole>(options =>
{
    options.Password.RequireNonAlphanumeric = false; // default true
    options.Password.RequiredLength = 8;
    options.Password.RequireLowercase = false; // default true
    options.Password.RequireUppercase = false; // default true
    options.User.RequireUniqueEmail = false;
    options.SignIn.RequireConfirmedEmail = true;
    options.SignIn.RequireConfirmedPhoneNumber = false;
    options.SignIn.RequireConfirmedAccount = false;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.AllowedForNewUsers = true;
    options.Tokens.PasswordResetTokenProvider = nameof(PasswordResetTokenProviderService);
})
    .AddEntityFrameworkStores<MyApp1Context>()
    .AddDefaultTokenProviders()
    .AddTokenProvider<PasswordResetTokenProviderService>(nameof(PasswordResetTokenProviderService));

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("LoginPolicy", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(2),
                QueueLimit = 0
            }));

    // Cosa succede quando scatta il blocco
    options.OnRejected = async (context, token) =>
    {
        var tempDataFactory = context.HttpContext.RequestServices.GetRequiredService<ITempDataDictionaryFactory>();
        var tempData = tempDataFactory.GetTempData(context.HttpContext);

        tempData["RateLimitError"] = "Too many attempts, try later!";

        tempData.Save();

        context.HttpContext.Response.Redirect("/Account/Login");
        await Task.CompletedTask;
    };
});

builder.Services.AddLogging();

builder.Services.AddTransient<IBarcodeService, BarcodeService>();

builder.Services.AddScoped<IBlobService, BlobService>();

builder.Services.AddScoped<IEmailSenderService, EmailSenderService>();

builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
{
    options.TokenLifespan = TimeSpan.FromHours(24);
});

builder.Services.Configure<PasswordResetTokenProviderServiceOptions>(options =>
{
    options.TokenLifespan = TimeSpan.FromHours(1);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.UseRateLimiter();

app.MapControllerRoute(
    name: "default",
    // utilizzabile con https://localhost:7159/Items/Edit/3
    pattern: "{controller=Home}/{action=Index}/{id?}") // ci permette di ricevere un id
    .WithStaticAssets();





app.Run();
