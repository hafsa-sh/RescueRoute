using RescueRoute.Repositories;
using RescueRoute.Repositories.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RescueRoute.Data;

namespace RescueRoute
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Database connection
            var connectionString = builder.Configuration
                .GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Connection string 'DefaultConnection' not found.");

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));

            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            // ASP.NET Core Identity with Roles
            builder.Services
                .AddDefaultIdentity<IdentityUser>(options =>
                {
                    options.SignIn.RequireConfirmedAccount = true;
                })
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();

            builder.Services.AddControllersWithViews();

            // Allow spaces in usernames
            builder.Services.Configure<IdentityOptions>(options =>
            {
                options.User.AllowedUserNameCharacters =
                    "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+ ";
            });

            // Validate security stamp and account lockout
            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.Events.OnValidatePrincipal = async context =>
                {
                    var validator = context.HttpContext.RequestServices
                        .GetRequiredService<ISecurityStampValidator>();

                    // Preserve Identity security-stamp validation
                    await validator.ValidateAsync(context);

                    if (context.Principal?.Identity?.IsAuthenticated != true)
                        return;

                    var userManager = context.HttpContext.RequestServices
                        .GetRequiredService<UserManager<IdentityUser>>();

                    var user = await userManager.GetUserAsync(
                        context.Principal);

                    // Reject sessions belonging to locked accounts
                    if (user == null ||
                        await userManager.IsLockedOutAsync(user))
                    {
                        context.RejectPrincipal();

                        await context.HttpContext.SignOutAsync(
                            IdentityConstants.ApplicationScheme);
                    }
                };
            });
            builder.Services.AddScoped<IStatisticsRepository, StatisticsRepository>();
            builder.Services.AddScoped<IEmergencyRequestRepository,EmergencyRequestRepository>();
            builder.Services.AddScoped<IVolunteerRepository, VolunteerRepository>();
            builder.Services.AddScoped<IUserRepository, UserRepository>();
            var app = builder.Build();

            // HTTP request pipeline
            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            // MVC routes
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            // Identity Razor Pages
            app.MapRazorPages();

            // Create application roles if they do not exist
            using (var scope = app.Services.CreateScope())
            {
                var roleManager = scope.ServiceProvider
                    .GetRequiredService<RoleManager<IdentityRole>>();

                string[] roles =
                {
                    "Requester",
                    "Volunteer",
                    "Coordinator",
                    "Admin"
                };

                foreach (var role in roles)
                {
                    if (!await roleManager.RoleExistsAsync(role))
                    {
                        var result = await roleManager.CreateAsync(
                            new IdentityRole(role));

                        if (!result.Succeeded)
                        {
                            throw new Exception(
                                $"Failed to create role: {role}");
                        }
                    }
                }
            }

            app.Run();
        }
    }
}
