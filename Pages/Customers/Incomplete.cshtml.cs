using Invisus.Admin.Web.Api;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Invisus.Admin.Web.Pages.Customers;

/// <summary>
/// Read-only page for a customer whose record lacks a row the account page needs (sales rep, card, bank,
/// address, plan). Mostly old cancelled accounts. Shows what the search can read and what is missing.
/// </summary>
public class IncompleteModel(ApiClient api) : PageModel
{
    [BindProperty(SupportsGet = true)] public int Id { get; set; }

    public CustomerHit? Hit { get; private set; }
    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (Id <= 0) return NotFound();
        try
        {
            var hits = await api.GetAsync<List<CustomerHit>>($"v1/admin/customers?customerNumber={Id}");
            Hit = hits?.FirstOrDefault(h => h.CustomerId == Id);
        }
        catch (ApiException ex)
        {
            Error = ex.Message;
        }
        if (Hit == null && Error == null) return NotFound();
        return Page();
    }
}
