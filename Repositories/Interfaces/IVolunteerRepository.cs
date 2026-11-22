
using RescueRoute.Models;

namespace RescueRoute.Repositories.Interfaces
{
    public interface IVolunteerRepository
    {
        Task<VolunteerProfile?> GetByUserIdAsync(string userId);

        Task SaveAsync(VolunteerProfile profile);
    }
}
