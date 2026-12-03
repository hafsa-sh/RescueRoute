using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace RescueRoute.Hubs
{
    [Authorize]
    public class NotificationHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            if (Context.User?.IsInRole("Coordinator") == true)
            {
                await Groups.AddToGroupAsync(
                    Context.ConnectionId, "Coordinators");
            }

            await base.OnConnectedAsync();
        }
    }
}