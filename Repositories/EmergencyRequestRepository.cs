
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using RescueRoute.Data;
using RescueRoute.Models;
using RescueRoute.Repositories.Interfaces;

namespace RescueRoute.Repositories
{
    public class EmergencyRequestRepository
        : Repository<EmergencyRequest>, IEmergencyRequestRepository
    {
        private readonly IMemoryCache _cache;

        public EmergencyRequestRepository(
            ApplicationDbContext context,
            IMemoryCache cache) : base(context)
        {
            _cache = cache;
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

        public async Task<List<EmergencyRequest>>
            GetByVolunteerIdAsync(string volunteerId)
        {
            return await _context.EmergencyRequests
                .AsNoTracking()
                .Where(r => r.AssignedVolunteerId == volunteerId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }

        public override async Task AddAsync(EmergencyRequest entity)
        {
            await base.AddAsync(entity);
            _cache.Remove(StatisticsRepository.CacheKey);
        }

        public override async Task UpdateAsync(EmergencyRequest entity)
        {
            await base.UpdateAsync(entity);
            _cache.Remove(StatisticsRepository.CacheKey);
        }

        public override async Task DeleteAsync(EmergencyRequest entity)
        {
            await base.DeleteAsync(entity);
            _cache.Remove(StatisticsRepository.CacheKey);
        }
    }
}
