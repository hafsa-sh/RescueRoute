
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RescueRoute.Models;

namespace RescueRoute.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }
        public DbSet<VolunteerProfile> VolunteerProfiles { get; set; }
        public DbSet<EmergencyRequest> EmergencyRequests { get; set; }
    }
}


