
using RescueRoute.Models;

namespace RescueRoute.Repositories.Interfaces
{
    public interface IEmergencyRequestRepository
    {
        Task<List<EmergencyRequest>> GetByRequesterIdAsync(
            string requesterId);

        Task AddAsync(EmergencyRequest request);
    }
}

