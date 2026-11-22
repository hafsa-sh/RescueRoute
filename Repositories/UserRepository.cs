
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RescueRoute.Repositories.Interfaces;
using RescueRoute.ViewModels;

namespace RescueRoute.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly UserManager<IdentityUser> _userManager;

        public UserRepository(
            UserManager<IdentityUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<List<AdminUserViewModel>>
            GetAllUsersAsync()
        {
            var users = await _userManager.Users.ToListAsync();
            var userList = new List<AdminUserViewModel>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);

                userList.Add(new AdminUserViewModel
                {
                    Id = user.Id,
                    Username = user.UserName ?? "",
                    Email = user.Email ?? "",
                    Role = string.Join(", ", roles),
                    Status = user.LockoutEnd.HasValue &&
                             user.LockoutEnd.Value > DateTimeOffset.UtcNow
                             ? "Locked"
                             : "Active"
                });
            }

            return userList;
        }

        public Task<IdentityUser?> FindByIdAsync(string userId)
        {
            return _userManager.FindByIdAsync(userId);
        }

        public Task<IList<string>> GetRolesAsync(IdentityUser user)
        {
            return _userManager.GetRolesAsync(user);
        }

        public Task<IdentityResult> SetUsernameAsync(
            IdentityUser user, string username)
        {
            return _userManager.SetUserNameAsync(user, username);
        }

        public Task<IdentityResult> AddToRoleAsync(
            IdentityUser user, string role)
        {
            return _userManager.AddToRoleAsync(user, role);
        }

        public Task<IdentityResult> RemoveFromRolesAsync(
            IdentityUser user, IEnumerable<string> roles)
        {
            return _userManager.RemoveFromRolesAsync(user, roles);
        }

        public Task<bool> IsInRoleAsync(
            IdentityUser user, string role)
        {
            return _userManager.IsInRoleAsync(user, role);
        }

        public Task<bool> IsLockedOutAsync(IdentityUser user)
        {
            return _userManager.IsLockedOutAsync(user);
        }

        public Task<IdentityResult> SetLockoutEnabledAsync(
            IdentityUser user, bool enabled)
        {
            return _userManager.SetLockoutEnabledAsync(user, enabled);
        }

        public Task<IdentityResult> SetLockoutEndDateAsync(
            IdentityUser user, DateTimeOffset? endDate)
        {
            return _userManager.SetLockoutEndDateAsync(user, endDate);
        }

        public Task<IdentityResult> UpdateSecurityStampAsync(
            IdentityUser user)
        {
            return _userManager.UpdateSecurityStampAsync(user);
        }
    }
}
