using Invisus.Admin.Web.Api;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Invisus.Admin.Web.Pages.Customers;

/// <summary>One person on an account: their login, covered status, devices and alerts.</summary>
public class UserModel(ApiClient api) : PageModel
{
    [BindProperty(SupportsGet = true)] public int Id { get; set; }
    [BindProperty(SupportsGet = true)] public int UserId { get; set; }
    [TempData] public string? Message { get; set; }

    public AccountUserDto? Person { get; private set; }
    public MemberDto? Member { get; private set; }
    public List<UserDeviceDto> Devices { get; private set; } = [];
    public List<AlertDto> Alerts { get; private set; } = [];
    public int ActiveCount { get; private set; }
    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (Id <= 0 || UserId <= 0) return NotFound();
        try
        {
            var users = api.GetAsync<List<AccountUserDto>>($"v1/admin/customers/{Id}/users");
            var devices = api.GetAsync<List<UserDeviceDto>>($"v1/admin/customers/{Id}/users/{UserId}/devices");
            var alerts = api.GetAsync<AlertListDto>($"v1/admin/customers/{Id}/alerts?userId={UserId}&max=100");
            var members = api.GetAsync<List<MemberDto>>($"v1/admin/customers/{Id}/members");
            await Task.WhenAll(users, devices, alerts, members);

            Person = users.Result?.FirstOrDefault(u => u.UserId == UserId);
            Devices = devices.Result ?? [];
            Alerts = alerts.Result?.Items ?? [];
            ActiveCount = alerts.Result?.ActiveCount ?? 0;
            if (Person?.MemberId is { } mid) Member = members.Result?.FirstOrDefault(m => m.MemberId == mid);
        }
        catch (ApiException ex)
        {
            Error = ex.Message;
        }
        if (Person == null && Error == null) return NotFound();
        return Page();
    }

    public async Task<IActionResult> OnPostAlertAsync(int id, int userId, long alertId, string? status, string? reason)
    {
        try
        {
            await api.PostAsync($"v1/admin/customers/{id}/alerts/{alertId}/status", new { status, reason });
            Message = status == "active" ? "Alert reopened." : status == "resolved" ? "Alert resolved." : "Alert dismissed.";
        }
        catch (ApiException ex)
        {
            Message = ex.Message;
        }
        return RedirectToPage(new { id, userId });
    }
}
