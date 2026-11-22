
using Microsoft.AspNetCore.Identity;
using RescueRoute.ViewModels;

namespace RescueRoute.Repositories.Interfaces
{
    public interface IUserRepository
    {
        Task<List<AdminUserViewModel>> GetAllUsersAsync();

        Task<IdentityUser?> FindByIdAsync(string userId);

        Task<IList<string>> GetRolesAsync(IdentityUser user);

        Task<IdentityResult> SetUsernameAsync(
            IdentityUser user, string username);

        Task<IdentityResult> AddToRoleAsync(
            IdentityUser user, string role);

        Task<IdentityResult> RemoveFromRolesAsync(
            IdentityUser user, IEnumerable<string> roles);

        Task<bool> IsInRoleAsync(
            IdentityUser user, string role);

        Task<bool> IsLockedOutAsync(IdentityUser user);

        Task<IdentityResult> SetLockoutEnabledAsync(
            IdentityUser user, bool enabled);

        Task<IdentityResult> SetLockoutEndDateAsync(
            IdentityUser user, DateTimeOffset? endDate);

        Task<IdentityResult> UpdateSecurityStampAsync(
            IdentityUser user);
    }
}
