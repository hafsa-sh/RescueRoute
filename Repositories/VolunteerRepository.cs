
using Microsoft.EntityFrameworkCore;
using RescueRoute.Data;
using RescueRoute.Models;
using RescueRoute.Repositories.Interfaces;

namespace RescueRoute.Repositories
{
    public class VolunteerRepository : IVolunteerRepository
    {
        private readonly ApplicationDbContext _context;

        public VolunteerRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<VolunteerProfile?> GetByUserIdAsync(
            string userId)
        {
            return await _context.VolunteerProfiles
                .FirstOrDefaultAsync(v => v.UserId == userId);
        }

        public async Task<List<VolunteerProfile>> GetAllProfilesAsync()
        {
            return await _context.VolunteerProfiles
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<List<VolunteerProfile>>
            GetAvailableVolunteersAsync()
        {
            return await _context.VolunteerProfiles
                .AsNoTracking()
                .Where(v => v.AvailabilityStatus == "Available")
                .ToListAsync();
        }

        public async Task SaveAsync(VolunteerProfile profile)
        {
            if (profile.Id == 0)
            {
                await _context.VolunteerProfiles.AddAsync(profile);
            }

            await _context.SaveChangesAsync();
        }
    }
}
