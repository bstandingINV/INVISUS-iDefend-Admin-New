using Invisus.Admin.Web.Api;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace Invisus.Admin.Web.Pages.Customers;

public class IndexModel(ApiClient api, TokenStore tokens) : PageModel
{
    /// <summary>The top-bar search box.</summary>
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }

    // Advanced search: exact fields.
    [BindProperty(SupportsGet = true)] public string? FirstName { get; set; }
    [BindProperty(SupportsGet = true)] public string? LastName { get; set; }
    [BindProperty(SupportsGet = true)] public string? Company { get; set; }
    [BindProperty(SupportsGet = true)] public string? Email { get; set; }
    [BindProperty(SupportsGet = true)] public string? CustomerNumber { get; set; }
    [BindProperty(SupportsGet = true)] public string? AccountNumber { get; set; }
    [BindProperty(SupportsGet = true)] public string? KeyCode { get; set; }
    [BindProperty(SupportsGet = true)] public string? Phone { get; set; }
    [BindProperty(SupportsGet = true)] public string? SalesRep { get; set; }
    [BindProperty(SupportsGet = true)] public string? OrderId { get; set; }
    [BindProperty(SupportsGet = true)] public string? PpTxn { get; set; }
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    [BindProperty(SupportsGet = true)] public string? Plan { get; set; }
    [BindProperty(SupportsGet = true)] public string? StartedWithin { get; set; }
    [BindProperty(SupportsGet = true)] public string? CardLast4 { get; set; }
    [BindProperty(SupportsGet = true)] public string? CardExpires { get; set; }

    public List<SearchTerm> Terms { get; private set; } = [];
    public List<CustomerHit>? Results { get; private set; }
    public string? Error { get; private set; }
    
    public async Task OnGetAsync()
    {
        if (!string.IsNullOrWhiteSpace(Q))
        {
            // The top bar searches every field: each word must match something. Show the words as chips.
            foreach (var w in Q.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(6))
                Terms.Add(new SearchTerm("q", "Matches", w));
        }
        else
        {
            void Add(string param, string label, string? value)
            {
                if (!string.IsNullOrWhiteSpace(value)) Terms.Add(new SearchTerm(param, label, value.Trim()));
            }
            Add("firstName", "First name", FirstName);
            Add("lastName", "Last name", LastName);
            Add("company", "Company", Company);
            Add("email", "Email", Email);
            Add("customerNumber", "Customer number", CustomerNumber);
            Add("accountNumber", "Account number", AccountNumber);
            Add("keyCode", "Key code", KeyCode);
            Add("phone", "Phone", Phone);
            Add("salesRep", "Affiliate code", SalesRep);
            Add("orderId", "Order ID", OrderId);
            Add("proPayTxn", "ProPay TXN", PpTxn);
            Add("status", "Status", Status);
            Add("plan", "Plan", Plan);
            Add("startedWithinDays", "Started in last (days)", StartedWithin);
            Add("cardLast4", "Card last 4", CardLast4);
            Add("cardExpires", "Card expires", CardExpires);
        }

        if (Terms.Count == 0) return;

        var query = !string.IsNullOrWhiteSpace(Q)
            ? new Dictionary<string, string?> { ["q"] = Q.Trim() }
            : Terms.ToDictionary(t => t.Param, t => (string?)t.Value);
        try
        {
            Results = await api.GetAsync<List<CustomerHit>>(QueryHelpers.AddQueryString("v1/admin/customers", query))
                      ?? new List<CustomerHit>();

            // Remember this search for the "Back to results" link on the account pages (kept on the server, per sign-in).
            var search = Request.QueryString.Value;
            if (tokens.Get(User.FindFirst("sid")?.Value) is { } set && !string.IsNullOrEmpty(search) && search.StartsWith('?'))
            {
                set.LastSearch = search;
                set.LastSearchCount = Results.Count;
            }
        }
        catch (ApiException ex)
        {
            Error = ex.Message;
        }
    }

    public static string StatusLabel(string? active) => IsActive(active) ? "Active" : "Inactive";
    public static string StatusTone(string? active) => IsActive(active) ? "green" : "red";
    static bool IsActive(string? a) => a is not null && (a.Equals("Y", StringComparison.OrdinalIgnoreCase)
        || a.Equals("Yes", StringComparison.OrdinalIgnoreCase) || a.Equals("Active", StringComparison.OrdinalIgnoreCase)
        || a.Equals("true", StringComparison.OrdinalIgnoreCase) || a == "1");

    public static string Initials(CustomerHit c)
    {
        var f = string.IsNullOrWhiteSpace(c.FirstName) ? "" : c.FirstName.Trim()[..1];
        var l = string.IsNullOrWhiteSpace(c.LastName) ? "" : c.LastName.Trim()[..1];
        var s = (f + l).ToUpperInvariant();
        return s.Length == 0 ? "?" : s;
    }
}
