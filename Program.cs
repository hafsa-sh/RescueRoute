using System.Security.Claims;
using RescueRoute.Repositories;
using RescueRoute.Repositories.Interfaces;
using RescueRoute.Middleware;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RescueRoute.Data;
using RescueRoute.Hubs;

namespace RescueRoute
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Database Connection

            var connectionString = builder.Configuration
                .GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Connection string 'DefaultConnection' not found.");

            builder.Services.AddDbContext<ApplicationDbContext>(
                options => options.UseSqlServer(connectionString));

            builder.Services.AddDatabaseDeveloperPageExceptionFilter();


            // ASP.NET Core Identity

            builder.Services
                .AddDefaultIdentity<IdentityUser>(options =>
                {
                    options.SignIn.RequireConfirmedAccount = true;
                })
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();


            // MVC Services

            builder.Services.AddControllersWithViews();


            // Policy-Based and Claim-Based Authorization

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy("AdminPortalPolicy", policy =>
                {
                    policy.RequireAuthenticatedUser();

                    policy.RequireRole("Admin");

                    policy.RequireClaim(
                        "permission",
                        "admin.portal");
                });

                options.AddPolicy(
                    "VolunteerAssignmentPolicy", policy =>
                    {
                        policy.RequireAuthenticatedUser();

                        policy.RequireRole("Coordinator");

                        policy.RequireClaim(
                            "permission",
                            "volunteer.assign");
                    });
            });


            // Caching

            builder.Services.AddDistributedMemoryCache();

            builder.Services.AddMemoryCache();


            // SignalR

            builder.Services.AddSignalR();


            // Session Configuration

            builder.Services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(30);

                options.Cookie.HttpOnly = true;

                options.Cookie.IsEssential = true;
            });


            // Identity Configuration

            builder.Services.Configure<IdentityOptions>(options =>
            {
                options.User.AllowedUserNameCharacters =
                    "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+ ";
            });


            // Authentication Cookie Validation

            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.Events.OnValidatePrincipal = async context =>
                {
                    var validator = context.HttpContext
                        .RequestServices
                        .GetRequiredService<ISecurityStampValidator>();

                    await validator.ValidateAsync(context);

                    if (context.Principal?.Identity
                        ?.IsAuthenticated != true)
                    {
                        return;
                    }

                    var userManager = context.HttpContext
                        .RequestServices
                        .GetRequiredService<UserManager<IdentityUser>>();

                    var user = await userManager.GetUserAsync(
                        context.Principal);

                    // Reject deleted or locked accounts

                    if (user == null ||
                        await userManager.IsLockedOutAsync(user))
                    {
                        context.RejectPrincipal();

                        await context.HttpContext.SignOutAsync(
                            IdentityConstants.ApplicationScheme);
                    }
                };
            });


            // Repository Pattern and Dependency Injection

            builder.Services.AddScoped(
                typeof(IRepository<>),
                typeof(Repository<>));

            builder.Services.AddScoped<
                IStatisticsRepository,
                StatisticsRepository>();

            builder.Services.AddScoped<
                IEmergencyRequestRepository,
                EmergencyRequestRepository>();

            builder.Services.AddScoped<
                IVolunteerRepository,
                VolunteerRepository>();

            builder.Services.AddScoped<
                IUserRepository,
                UserRepository>();


            var app = builder.Build();


            // Environment Configuration

            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");

                app.UseHsts();
            }


            // Middleware Pipeline

            app.UseHttpsRedirection();

            app.UseStaticFiles();

            app.UseRouting();


            // Custom Request Logging Middleware

            app.UseMiddleware<RequestLoggingMiddleware>();


            // Session Middleware

            app.UseSession();


            // Authentication and Authorization Middleware

            app.UseAuthentication();

            app.UseAuthorization();


            // MVC Routing

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");


            // Identity Razor Pages

            app.MapRazorPages();


            // SignalR Hub

            app.MapHub<NotificationHub>("/notificationHub");


            // Seed Application Roles and Role Claims

            using (var scope = app.Services.CreateScope())
            {
                var roleManager = scope.ServiceProvider
                    .GetRequiredService<RoleManager<IdentityRole>>();


                // Application Roles

                string[] roles =
                {
                    "Requester",
                    "Volunteer",
                    "Coordinator",
                    "Admin"
                };


                // Create Roles if they do not exist

                foreach (var role in roles)
                {
                    if (!await roleManager.RoleExistsAsync(role))
                    {
                        var result =
                            await roleManager.CreateAsync(
                                new IdentityRole(role));

                        if (!result.Succeeded)
                        {
                            throw new InvalidOperationException(
                                $"Failed to create role: {role}");
                        }
                    }
                }


                // Define Role Permissions

                var permissions = new[]
                {
                    (
                        Role: "Admin",
                        Permission: "admin.portal"
                    ),

                    (
                        Role: "Coordinator",
                        Permission: "volunteer.assign"
                    )
                };


                // Add Claims to Roles

                foreach (var item in permissions)
                {
                    var role = await roleManager.FindByNameAsync(
                        item.Role);

                    if (role == null)
                    {
                        throw new InvalidOperationException(
                            $"Role {item.Role} not found.");
                    }


                    // Retrieve existing role claims

                    var claims =
                        await roleManager.GetClaimsAsync(role);


                    // Prevent duplicate claims

                    bool claimExists = claims.Any(c =>
                        c.Type == "permission" &&
                        c.Value == item.Permission);


                    if (!claimExists)
                    {
                        var result =
                            await roleManager.AddClaimAsync(
                                role,
                                new Claim(
                                    "permission",
                                    item.Permission));

                        if (!result.Succeeded)
                        {
                            throw new InvalidOperationException(
                                $"Failed to add permission: {item.Permission}");
                        }
                    }
                }
            }


            // Run Application

            await app.RunAsync();
        }
    }
}