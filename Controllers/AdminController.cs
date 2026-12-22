using RescueRoute.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RescueRoute.Models;
using RescueRoute.Repositories.Interfaces;
using RescueRoute.ViewModels;

namespace RescueRoute.Controllers
{
    [Authorize(Roles = "Admin", Policy = "AdminPortalPolicy")]
    public class AdminController : Controller
    {
        private readonly IUserRepository _userRepository;
        private readonly IStatisticsRepository _statisticsRepository;
        private readonly IVolunteerRepository _volunteerRepository;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IEmergencyRequestRepository _requestRepository;

        public AdminController(
            IUserRepository userRepository,
            IStatisticsRepository statisticsRepository,
            IVolunteerRepository volunteerRepository,
            UserManager<IdentityUser> userManager,
            IEmergencyRequestRepository requestRepository)
        {
            _userRepository = userRepository;
            _statisticsRepository = statisticsRepository;
            _volunteerRepository = volunteerRepository;
            _userManager = userManager;
            _requestRepository = requestRepository;
        }


        // Admin Dashboard

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var users =
                await _userRepository.GetAllUsersAsync();

            ViewBag.TotalUsers = users.Count;

            ViewBag.TotalVolunteers = users.Count(
                u => u.Role.Split(", ").Contains("Volunteer"));

            ViewBag.OpenRequests =
                await _statisticsRepository.GetOpenRequestsCountAsync();

            return View(users);
        }


        // Get Open Emergency Requests

        private async Task<List<EmergencyRequest>> GetOpenRequestsAsync()
        {
            var requests =
                await _requestRepository.GetAllAsync();

            return requests.Where(r =>
                r.Status != "Completed" &&
                r.RequesterConfirmedAt == null)
                .ToList();
        }


        // Build Volunteer Directory

        private async Task<List<AdminVolunteerResourceViewModel>>
            BuildVolunteerDirectoryAsync(
                List<EmergencyRequest> openRequests)
        {
            var users =
                await _userRepository.GetAllUsersAsync();

            var profiles =
                await _volunteerRepository.GetAllProfilesAsync();

            var activeVolunteerIds = openRequests
                .Where(r =>
                    !string.IsNullOrEmpty(r.AssignedVolunteerId) &&
                    r.VolunteerResponseStatus != "Rejected")
                .Select(r => r.AssignedVolunteerId!)
                .ToHashSet();

            return users

                .Where(u =>
                    u.Role.Split(", ").Contains("Volunteer"))

                .Select(user =>
                {
                    var profile = profiles
                        .FirstOrDefault(p => p.UserId == user.Id);

                    return new AdminVolunteerResourceViewModel
                    {
                        Username = user.Username,

                        AccountStatus = user.Status,

                        AvailabilityStatus =
                            profile?.AvailabilityStatus ?? "Not Set",

                        ResourcesOffered =
                            profile?.ResourcesOffered ?? "",

                        Location =
                            profile?.Location ?? "",

                        IsEligible =
                            user.Status == "Active" &&
                            profile?.AvailabilityStatus == "Available" &&
                            !activeVolunteerIds.Contains(user.Id)
                    };
                })

                .OrderByDescending(v => v.IsEligible)
                .ThenBy(v => v.Username)
                .ToList();
        }


        // Separate Volunteer Directory Page

        [HttpGet]
        public async Task<IActionResult> VolunteerDirectory()
        {
            var openRequests =
                await GetOpenRequestsAsync();

            var volunteers =
                await BuildVolunteerDirectoryAsync(openRequests);

            return View(volunteers);
        }


        // Separate Resource Monitoring Page

        [HttpGet]
        public async Task<IActionResult> ResourceMonitoring()
        {
            var openRequests =
                await GetOpenRequestsAsync();

            var volunteers =
                await BuildVolunteerDirectoryAsync(openRequests);

            string[] categoryNames =
            {
                "Medical supplies",
                "Food and water",
                "Temporary shelter",
                "Transport"
            };

            var categories = categoryNames

                .Select(category =>
                    new AdminResourceCategoryViewModel
                    {
                        Category = category,

                        OpenRequests = openRequests.Count(r =>
                            r.AssistanceNeeded == category),

                        PotentialMatches = volunteers.Count(v =>
                            v.IsEligible &&
                            ResourceMatcher.GetMatchScore(
                                category,
                                v.ResourcesOffered) == 2),

                        PartialMatches = volunteers.Count(v =>
                            v.IsEligible &&
                            ResourceMatcher.GetMatchScore(
                                category,
                                v.ResourcesOffered) == 1)
                    })

                .ToList();

            return View(categories);
        }


        // Separate Activity Reports Page

        [HttpGet]
        public async Task<IActionResult> ActivityReports()
        {
            var requests =
                await _requestRepository.GetAllAsync();

            return View(requests
                .OrderByDescending(r => r.CreatedAt)
                .ToList());
        }


        // Manage Users

        [HttpGet]
        public async Task<IActionResult> ManageUsers()
        {
            var users =
                await _userRepository.GetAllUsersAsync();

            return View(users);
        }


        // Search Users Using AJAX

        [HttpGet]
        public async Task<IActionResult> SearchUsers(
            string? search,
            string? role,
            string? status)
        {
            var users =
                await _userRepository.GetAllUsersAsync();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                users = users.Where(u =>

                    u.Username.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase) ||

                    u.Email.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase))

                    .ToList();
            }

            if (!string.IsNullOrWhiteSpace(role))
            {
                users = users.Where(u =>
                    u.Role.Split(", ").Contains(role))
                    .ToList();
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                users = users.Where(u =>
                    u.Status == status)
                    .ToList();
            }

            return Json(users);
        }


        // Update Username

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateUsername(
            string userId,
            string username)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                TempData["Error"] =
                    "Username is required.";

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
                await _userRepository.SetUsernameAsync(
                    user,
                    username);

            if (result.Succeeded)
            {
                TempData["Success"] =
                    "Username updated successfully.";
            }
            else
            {
                TempData["Error"] = string.Join(
                    ", ",
                    result.Errors.Select(e => e.Description));
            }

            return RedirectToAction(nameof(ManageUsers));
        }


        // Change User Role

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeRole(
            string userId,
            string newRole)
        {
            string[] allowedRoles =
            {
                "Requester",
                "Volunteer",
                "Coordinator"
            };

            if (string.IsNullOrWhiteSpace(userId) ||
                !allowedRoles.Contains(newRole))
            {
                TempData["Error"] =
                    "Invalid user or role.";

                return RedirectToAction(nameof(ManageUsers));
            }

            var user =
                await _userRepository.FindByIdAsync(userId);

            if (user == null)
                return NotFound();


            // Prevent admin from changing their own role

            if (user.Id == _userManager.GetUserId(User))
            {
                TempData["Error"] =
                    "You cannot change your own role.";

                return RedirectToAction(nameof(ManageUsers));
            }

            var currentRoles =
                await _userRepository.GetRolesAsync(user);


            // Protect admin accounts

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


            // Add new role

            if (!currentRoles.Contains(newRole))
            {
                var addResult =
                    await _userRepository.AddToRoleAsync(
                        user,
                        newRole);

                if (!addResult.Succeeded)
                {
                    TempData["Error"] = string.Join(
                        ", ",
                        addResult.Errors.Select(e => e.Description));

                    return RedirectToAction(nameof(ManageUsers));
                }
            }


            // Remove previous roles

            var rolesToRemove = currentRoles
                .Where(r => r != newRole)
                .ToList();

            if (rolesToRemove.Count > 0)
            {
                var removeResult =
                    await _userRepository.RemoveFromRolesAsync(
                        user,
                        rolesToRemove);

                if (!removeResult.Succeeded)
                {
                    if (!currentRoles.Contains(newRole))
                    {
                        await _userRepository.RemoveFromRolesAsync(
                            user,
                            new[] { newRole });
                    }

                    TempData["Error"] =
                        "Role update failed. Please check the user's roles.";

                    return RedirectToAction(nameof(ManageUsers));
                }
            }


            // Invalidate previous authentication sessions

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


        // Lock or Unlock User Account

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


            // Prevent self-locking

            if (user.Id == _userManager.GetUserId(User))
            {
                TempData["Error"] =
                    "You cannot lock your own account.";

                return RedirectToAction(nameof(ManageUsers));
            }


            // Protect other admin accounts

            if (await _userRepository.IsInRoleAsync(user, "Admin"))
            {
                TempData["Error"] =
                    "Admin accounts cannot be locked here.";

                return RedirectToAction(nameof(ManageUsers));
            }

            bool isLocked =
                await _userRepository.IsLockedOutAsync(user);

            var enableResult =
                await _userRepository.SetLockoutEnabledAsync(
                    user,
                    true);

            if (!enableResult.Succeeded)
            {
                TempData["Error"] = string.Join(
                    ", ",
                    enableResult.Errors.Select(e => e.Description));

                return RedirectToAction(nameof(ManageUsers));
            }


            // Toggle account status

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


        // User Details Page

        [HttpGet]
        public async Task<IActionResult> UserDetails(
            string userId)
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

                Status = await _userRepository.IsLockedOutAsync(user)
                    ? "Locked"
                    : "Active"
            };


            // Volunteer-specific information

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
