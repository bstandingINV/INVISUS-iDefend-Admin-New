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
    public Dictionary<int, DeviceProtectionDto> Protection { get; private set; } = [];
    public List<ProtectionActivityDto> Activity { get; private set; } = [];
    public string? ProtectionError { get; private set; }
    public AppLimitDto? AppLimit { get; private set; }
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
        if (Person != null) await LoadProtectionAsync();
        if (Person != null) await LoadAppLimitAsync();
        return Page();
    }

    // Loaded apart from the rest, so the page still works where the protection endpoints aren't deployed yet.
    private async Task LoadProtectionAsync()
    {
        try
        {
            var details = api.GetAsync<List<DeviceProtectionDto>>($"v1/admin/customers/{Id}/users/{UserId}/protection");
            var activity = api.GetAsync<List<ProtectionActivityDto>>($"v1/admin/customers/{Id}/users/{UserId}/activity?max=50");
            await Task.WhenAll(details, activity);
            Protection = (details.Result ?? []).GroupBy(d => d.DeviceId).ToDictionary(g => g.Key, g => g.First());
            Activity = activity.Result ?? [];
        }
        catch (ApiException ex)
        {
            ProtectionError = ex.Message;
        }
    }

    private async Task LoadAppLimitAsync()
    {
        try { AppLimit = await api.GetAsync<AppLimitDto>($"v1/admin/customers/{Id}/app-limit"); }
        catch (ApiException) { /* not deployed yet: the count is just left off */ }
    }

    public async Task<IActionResult> OnPostDeactivateAsync(int id, int userId, int deviceId)
    {
        try
        {
            await api.PostAsync($"v1/admin/customers/{id}/devices/{deviceId}/deactivate-app", new { });
            Message = "App deactivated. Its slot is free.";
        }
        catch (ApiException ex)
        {
            Message = ex.Message;
        }
        return RedirectToPage(new { id, userId });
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
