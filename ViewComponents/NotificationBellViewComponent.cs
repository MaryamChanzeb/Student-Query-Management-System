using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SqmsApp.Services;
using SqmsApp.ViewModels;

namespace SqmsApp.ViewComponents;

/// <summary>Bonus feature: the bell in the navigation bar with the number of unread notifications.</summary>
public class NotificationBellViewComponent : ViewComponent
{
    private readonly NotificationService _notifications;

    public NotificationBellViewComponent(NotificationService notifications)
    {
        _notifications = notifications;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (!int.TryParse(UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return Content(string.Empty);
        }

        var latest = await _notifications.LatestAsync(userId, 5);

        return View(new NotificationBellViewModel
        {
            UnreadCount = await _notifications.CountUnreadAsync(userId),
            Latest = latest.Select(n => new NotificationItemViewModel
            {
                Id = n.Id,
                Message = n.Message,
                IsRead = n.IsRead,
                CreatedOn = n.CreatedOn,
                QueryId = n.QueryId
            }).ToList()
        });
    }
}
