
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RescueRoute.Repositories.Interfaces;
using RescueRoute.ViewModels;

namespace RescueRoute.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly IUserRepository _userRepository;
        private readonly IStatisticsRepository _statisticsRepository;
        private readonly IVolunteerRepository _volunteerRepository;
        private readonly UserManager<IdentityUser> _userManager;

        public AdminController(
            IUserRepository userRepository,
            IStatisticsRepository statisticsRepository,
            IVolunteerRepository volunteerRepository,
            UserManager<IdentityUser> userManager)
        {
            _userRepository = userRepository;
            _statisticsRepository = statisticsRepository;
            _volunteerRepository = volunteerRepository;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var userList =
                await _userRepository.GetAllUsersAsync();

            ViewBag.TotalUsers = userList.Count;

            ViewBag.TotalVolunteers = userList.Count(
                u => u.Role.Split(", ").Contains("Volunteer"));

            ViewBag.OpenRequests =
                await _statisticsRepository.GetOpenRequestsCountAsync();

            return View(userList);
        }

        public async Task<IActionResult> ManageUsers()
        {
            var userList =
                await _userRepository.GetAllUsersAsync();

            return View(userList);
        }

        [HttpGet]
        public async Task<IActionResult> SearchUsers(
            string? search,
            string? role,
            string? status)
        {
            var userList =
                await _userRepository.GetAllUsersAsync();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                userList = userList.Where(u =>
                    u.Username.Contains(
                        search, StringComparison.OrdinalIgnoreCase) ||
                    u.Email.Contains(
                        search, StringComparison.OrdinalIgnoreCase)
                ).ToList();
            }

            if (!string.IsNullOrWhiteSpace(role))
            {
                userList = userList.Where(u =>
                    u.Role.Split(", ").Contains(role)
                ).ToList();
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                userList = userList.Where(u =>
                    u.Status == status
                ).ToList();
            }

            return Json(userList);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateUsername(
            string userId, string username)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                TempData["Error"] = "Username is required.";
                return RedirectToAction(nameof(ManageUsers));
            }

            username = username.Trim();

            if (username.Length < 3 || username.Length > 30)
            {
                TempData["Error"] =
                    "Username must be between 3 and 30 characters.";

                return RedirectToAction(nameof(ManageUsers));
            }

            var user =
                await _userRepository.FindByIdAsync(userId);

            if (user == null)
                return NotFound();

            var result =
                await _userRepository.SetUsernameAsync(user, username);

            if (result.Succeeded)
            {
                TempData["Success"] =
                    "Username updated successfully.";
            }
            else
            {
                TempData["Error"] = string.Join(
                    ", ", result.Errors.Select(e => e.Description));
            }

            return RedirectToAction(nameof(ManageUsers));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeRole(
            string userId, string newRole)
        {
            string[] allowedRoles =
            {
                "Requester", "Volunteer", "Coordinator"
            };

            if (string.IsNullOrWhiteSpace(userId) ||
                !allowedRoles.Contains(newRole))
            {
                TempData["Error"] = "Invalid user or role.";
                return RedirectToAction(nameof(ManageUsers));
            }

            var user =
                await _userRepository.FindByIdAsync(userId);

            if (user == null)
                return NotFound();

            if (user.Id == _userManager.GetUserId(User))
            {
                TempData["Error"] =
                    "You cannot change your own role.";

                return RedirectToAction(nameof(ManageUsers));
            }

            var currentRoles =
                await _userRepository.GetRolesAsync(user);

            if (currentRoles.Contains("Admin"))
            {
                TempData["Error"] =
                    "Admin roles cannot be changed here.";

                return RedirectToAction(nameof(ManageUsers));
            }

            if (currentRoles.Count == 1 &&
                currentRoles.Contains(newRole))
            {
                TempData["Success"] =
                    "User already has this role.";

                return RedirectToAction(nameof(ManageUsers));
            }

            if (!currentRoles.Contains(newRole))
            {
                var addResult =
                    await _userRepository.AddToRoleAsync(
                        user, newRole);

                if (!addResult.Succeeded)
                {
                    TempData["Error"] = string.Join(
                        ", ",
                        addResult.Errors.Select(
                            e => e.Description));

                    return RedirectToAction(nameof(ManageUsers));
                }
            }

            var rolesToRemove = currentRoles
                .Where(r => r != newRole)
                .ToList();

            if (rolesToRemove.Count > 0)
            {
                var removeResult =
                    await _userRepository.RemoveFromRolesAsync(
                        user, rolesToRemove);

                if (!removeResult.Succeeded)
                {
                    if (!currentRoles.Contains(newRole))
                    {
                        await _userRepository.RemoveFromRolesAsync(
                            user, new[] { newRole });
                    }

                    TempData["Error"] =
                        "Role update failed. Please check the user's roles.";

                    return RedirectToAction(nameof(ManageUsers));
                }
            }

            var stampResult =
                await _userRepository.UpdateSecurityStampAsync(user);

            if (!stampResult.Succeeded)
            {
                TempData["Error"] =
                    "Role changed, but session invalidation failed.";

                return RedirectToAction(nameof(ManageUsers));
            }

            TempData["Success"] =
                "User role updated successfully.";

            return RedirectToAction(nameof(ManageUsers));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleUserLock(
            string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return BadRequest();

            var user =
                await _userRepository.FindByIdAsync(userId);

            if (user == null)
                return NotFound();

            if (user.Id == _userManager.GetUserId(User))
            {
                TempData["Error"] =
                    "You cannot lock your own account.";

                return RedirectToAction(nameof(ManageUsers));
            }

            if (await _userRepository.IsInRoleAsync(
                user, "Admin"))
            {
                TempData["Error"] =
                    "Admin accounts cannot be locked here.";

                return RedirectToAction(nameof(ManageUsers));
            }

            bool isLocked =
                await _userRepository.IsLockedOutAsync(user);

            var enableResult =
                await _userRepository.SetLockoutEnabledAsync(
                    user, true);

            if (!enableResult.Succeeded)
            {
                TempData["Error"] = string.Join(
                    ", ",
                    enableResult.Errors.Select(
                        e => e.Description));

                return RedirectToAction(nameof(ManageUsers));
            }

            var result =
                await _userRepository.SetLockoutEndDateAsync(
                    user,
                    isLocked
                        ? (DateTimeOffset?)null
                        : DateTimeOffset.UtcNow.AddYears(100));

            if (result.Succeeded)
            {
                var stampResult =
                    await _userRepository.UpdateSecurityStampAsync(user);

                if (!stampResult.Succeeded)
                {
                    TempData["Error"] =
                        "Account status changed, but session invalidation failed.";
                }
                else
                {
                    TempData["Success"] = isLocked
                        ? "User account unlocked successfully."
                        : "User account locked successfully.";
                }
            }
            else
            {
                TempData["Error"] = string.Join(
                    ", ",
                    result.Errors.Select(e => e.Description));
            }

            return RedirectToAction(nameof(ManageUsers));
        }

        [HttpGet]
        public async Task<IActionResult> UserDetails(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return BadRequest();

            var user =
                await _userRepository.FindByIdAsync(userId);

            if (user == null)
                return NotFound();

            var roles =
                await _userRepository.GetRolesAsync(user);

            var model = new AdminUserDetailsViewModel
            {
                Id = user.Id,
                Username = user.UserName ?? "",
                Email = user.Email ?? "",
                Role = string.Join(", ", roles),
                Status = user.LockoutEnd.HasValue &&
                         user.LockoutEnd.Value > DateTimeOffset.UtcNow
                         ? "Locked"
                         : "Active"
            };

            if (roles.Contains("Volunteer"))
            {
                var profile =
                    await _volunteerRepository.GetByUserIdAsync(
                        user.Id);

                model.AvailabilityStatus =
                    profile?.AvailabilityStatus ?? "Not Set";

                model.ResourcesOffered =
                    profile?.ResourcesOffered ?? "Not Provided";
            }

            return View(model);
        }
    }
}
