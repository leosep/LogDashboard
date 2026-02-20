using LogDashboardApp.Data;
using LogDashboardApp.Infrastructure;
using LogDashboardApp.Models;
using LogDashboardApp.Repositories;
using LogDashboardApp.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Serilog;
using System;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog for enterprise logging
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File(
        path: "logs/logdashboard-.log",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();

try
{
    Log.Information("Starting LogDashboardApp enterprise application");

    // Add services to the container.
    builder.Services.AddControllersWithViews();
    builder.Services.AddRazorPages(); // Needed for Identity

    // Configure Azure Key Vault for enterprise secret management
    var azureKeyVaultOptions = new AzureKeyVaultOptions
    {
        VaultUri = builder.Configuration["AzureKeyVault:VaultUri"],
        ClientId = builder.Configuration["AzureKeyVault:ClientId"],
        ClientSecret = builder.Configuration["AzureKeyVault:ClientSecret"],
        UseManagedIdentity = builder.Configuration.GetValue<bool>("AzureKeyVault:UseManagedIdentity", true),
        ConnectionStringSecretName = "DefaultConnection"
    };

    // Add Azure Key Vault if configured
    if (!string.IsNullOrEmpty(azureKeyVaultOptions.VaultUri))
    {
        builder.Configuration.AddAzureKeyVaultConfiguration(azureKeyVaultOptions);
        Log.Information("Azure Key Vault configured for secret management");
    }

    // Configure DbContext with enterprise features
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

    builder.Services.AddDbContext<ApplicationDbContext>(options =>
    {
        options.UseSqlServer(
            connectionString,
            sqlServerOptions =>
            {
                // Enable retry on transient failures
                sqlServerOptions.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(30),
                    errorNumbersToAdd: null);

                // Command timeout for long-running queries
                sqlServerOptions.CommandTimeout(30);
            });

        // Enable detailed errors in development
        if (builder.Environment.IsDevelopment())
        {
            options.EnableDetailedErrors();
        }
    });

    // Configure Identity with enterprise security settings
    builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        // Password requirements for enterprise security
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Password.RequiredLength = 12;

        // Lockout settings
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.AllowedForNewUsers = true;

        // User settings
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false;
        options.SignIn.RequireConfirmedEmail = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

    // Register repositories with proper DI
    builder.Services.AddScoped<ILogEntryRepository, LogEntryRepository>();
    builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

    // Register AuditService for banking compliance
    builder.Services.AddScoped<IAuditService, AuditService>();

    // Register RoleSeeder for enterprise RBAC
    builder.Services.AddScoped<IRoleSeeder, RoleSeeder>();

    // Add health checks for enterprise monitoring
    builder.Services.AddHealthChecks()
        .AddDbContextCheck<ApplicationDbContext>("database", tags: new[] { "db", "sql" })
        .AddCheck("self", () => HealthCheckResult.Healthy("Application is running"), tags: new[] { "self" });

    // Configure application cookie with enterprise security settings
    builder.Services.ConfigureApplicationCookie(options =>
    {
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = builder.Environment.IsProduction()
            ? Microsoft.AspNetCore.Http.CookieSecurePolicy.Always
            : Microsoft.AspNetCore.Http.CookieSecurePolicy.SameAsRequest;
        options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Strict;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = true;
    });

    // Configure session for enterprise scenarios
    builder.Services.AddSession(options =>
    {
        options.IdleTimeout = TimeSpan.FromMinutes(30);
        options.Cookie.HttpOnly = true;
        options.Cookie.IsEssential = true;
        options.Cookie.SecurePolicy = Microsoft.AspNetCore.Http.CookieSecurePolicy.SameAsRequest;
    });

    // Add distributed cache (Redis) if configured
    var redisConnectionString = builder.Configuration.GetConnectionString("RedisConnection");
    if (!string.IsNullOrEmpty(redisConnectionString))
    {
        builder.Services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnectionString;
        });
        Log.Information("Redis cache configured for distributed caching");
    }

    var app = builder.Build();

    // Configure the HTTP request pipeline with enterprise middleware
    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Home/Error");
        app.UseHsts(); // HTTP Strict Transport Security
    }
    else
    {
        app.UseDeveloperExceptionPage();
    }

    // Add security headers
    app.Use(async (context, next) =>
    {
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["X-Frame-Options"] = "DENY";
        context.Response.Headers["X-XSS-Protection"] = "1; mode=block";
        context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        await next();
    });

    // Use HTTPS redirection only in Production
    if (app.Environment.IsProduction())
    {
        app.UseHttpsRedirection();
    }
    app.UseStaticFiles();

    app.UseRouting();

    app.UseAuthentication();
    app.UseAuthorization();
    app.UseSession();

    app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Account}/{action=Login}/{id?}");

    // Initialize database with automatic migrations
    using (var scope = app.Services.CreateScope())
    {
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

        try
        {
            // Check if database exists and has migrations
            if (!context.Database.CanConnect())
            {
                // Database doesn't exist - create it
                Log.Information("Database does not exist - creating...");
                context.Database.EnsureCreated();
                Log.Information("Database created successfully");
            }
            else
            {
                // Database exists - apply migrations
                Log.Information("Ensuring database is migrated");
                context.Database.Migrate();
                Log.Information("Database migration completed successfully");
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "An error occurred while initializing the database");
        }
    }

    // Seed default roles for RBAC
    using (var roleScope = app.Services.CreateScope())
    {
        var roleSeeder = roleScope.ServiceProvider.GetRequiredService<IRoleSeeder>();
        var userManager = roleScope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        try
        {
            await roleSeeder.SeedRolesAsync();
            Log.Information("Role seeding completed successfully");
            
            // Seed default admin user
            await roleSeeder.SeedAdminUserAsync(userManager);
            Log.Information("Admin user seeding completed");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error seeding roles");
        }
    }
    Log.Information("LogDashboardApp enterprise application started successfully");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
