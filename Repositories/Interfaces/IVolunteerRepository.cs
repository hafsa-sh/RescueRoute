
using RescueRoute.Models;

namespace RescueRoute.Repositories.Interfaces
{
    public interface IVolunteerRepository
    {
        Task<VolunteerProfile?> GetByUserIdAsync(string userId);

        Task<List<VolunteerProfile>> GetAvailableVolunteersAsync();

        Task<List<VolunteerProfile>> GetAllProfilesAsync();
        Task SaveAsync(VolunteerProfile profile);
    }
}
