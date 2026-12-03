using RescueRoute.Models;

namespace RescueRoute.Repositories.Interfaces
{
    public interface IEmergencyRequestRepository
        : IRepository<EmergencyRequest>
    {
        Task<List<EmergencyRequest>> GetByRequesterIdAsync(
            string requesterId);
    }
}