using RescueRoute.Repositories;
using RescueRoute.Repositories.Interfaces;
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

            var connectionString = builder.Configuration
                .GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Connection string 'DefaultConnection' not found.");

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));

            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            builder.Services
                .AddDefaultIdentity<IdentityUser>(options =>
                {
                    options.SignIn.RequireConfirmedAccount = true;
                })
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();

            builder.Services.AddControllersWithViews();

            builder.Services.AddDistributedMemoryCache();
            builder.Services.AddMemoryCache();
            builder.Services.AddSignalR();
            builder.Services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(30);
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
            });

            builder.Services.Configure<IdentityOptions>(options =>
            {
                options.User.AllowedUserNameCharacters =
                    "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+ ";
            });

            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.Events.OnValidatePrincipal = async context =>
                {
                    var validator = context.HttpContext.RequestServices
                        .GetRequiredService<ISecurityStampValidator>();

                    await validator.ValidateAsync(context);

                    if (context.Principal?.Identity?.IsAuthenticated != true)
                        return;

                    var userManager = context.HttpContext.RequestServices
                        .GetRequiredService<UserManager<IdentityUser>>();

                    var user = await userManager.GetUserAsync(
                        context.Principal);

                    if (user == null ||
                        await userManager.IsLockedOutAsync(user))
                    {
                        context.RejectPrincipal();

                        await context.HttpContext.SignOutAsync(
                            IdentityConstants.ApplicationScheme);
                    }
                };
            });

            builder.Services.AddScoped(
                typeof(IRepository<>), typeof(Repository<>));

            builder.Services.AddScoped<
                IStatisticsRepository, StatisticsRepository>();

            builder.Services.AddScoped<
                IEmergencyRequestRepository, EmergencyRequestRepository>();

            builder.Services.AddScoped<
                IVolunteerRepository, VolunteerRepository>();

            builder.Services.AddScoped<
                IUserRepository, UserRepository>();

            var app = builder.Build();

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

            app.UseSession();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.MapRazorPages();
            app.MapHub<NotificationHub>("/notificationHub");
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