
using Microsoft.EntityFrameworkCore;
using RescueRoute.Data;
using RescueRoute.Models;
using RescueRoute.Repositories.Interfaces;

namespace RescueRoute.Repositories
{
    public class EmergencyRequestRepository
        : IEmergencyRequestRepository
    {
        private readonly ApplicationDbContext _context;

        public EmergencyRequestRepository(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<EmergencyRequest>>
            GetByRequesterIdAsync(string requesterId)
        {
            return await _context.EmergencyRequests
                .AsNoTracking()
                .Where(r => r.RequesterId == requesterId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }

        public async Task AddAsync(EmergencyRequest request)
        {
            await _context.EmergencyRequests.AddAsync(request);
            await _context.SaveChangesAsync();
        }
    }
}
