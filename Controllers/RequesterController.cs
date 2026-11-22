
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RescueRoute.Models;
using RescueRoute.Repositories.Interfaces;

namespace RescueRoute.Controllers
{
    [Authorize(Roles = "Requester")]
    public class RequesterController : Controller
    {
        private readonly IEmergencyRequestRepository
            _requestRepository;

        private readonly UserManager<IdentityUser> _userManager;

        public RequesterController(
            IEmergencyRequestRepository requestRepository,
            UserManager<IdentityUser> userManager)
        {
            _requestRepository = requestRepository;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var requests =
                await _requestRepository.GetByRequesterIdAsync(userId);

            return View(requests);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            string assistanceNeeded,
            string location,
            string urgency,
            string details)
        {
            if (string.IsNullOrWhiteSpace(assistanceNeeded) ||
                string.IsNullOrWhiteSpace(location) ||
                string.IsNullOrWhiteSpace(details) ||
                !new[] { "Medium", "High", "Critical" }
                    .Contains(urgency))
            {
                TempData["Error"] =
                    "Please provide valid request details.";

                return RedirectToAction(nameof(Index));
            }

            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var request = new EmergencyRequest
            {
                RequesterId = userId,
                AssistanceNeeded = assistanceNeeded.Trim(),
                Location = location.Trim(),
                Urgency = urgency,
                Details = details.Trim(),
                Status = "Pending Review"
            };

            await _requestRepository.AddAsync(request);

            TempData["Success"] =
                "Request submitted successfully!";

            return RedirectToAction(nameof(Index));
        }
    }
}
