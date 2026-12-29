using System.Text.Json;
using Invisus.Admin.Web.Api;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Invisus.Admin.Web.Pages.Customers;

public class DetailModel(ApiClient api) : PageModel
{
    static readonly string[] Tabs = ["monthly", "purchases", "failed"];

    [BindProperty(SupportsGet = true)] public int Id { get; set; }
    [BindProperty(SupportsGet = true)] public string Tab { get; set; } = "monthly";
    [BindProperty(SupportsGet = true)] public string? Filter { get; set; }
    [BindProperty(SupportsGet = true)] public string Panel { get; set; } = "activity";   // activity | billing | notes
    [BindProperty(SupportsGet = true)] public int ShowAlerts { get; set; }
    [BindProperty] public int NoteTypeId { get; set; }
    [BindProperty] public string? NoteText { get; set; }
    [TempData] public string? Message { get; set; }

    public CustomerSummary? Customer { get; set; }
    public List<AdminNoteDto> Notes { get; set; } = [];
    public List<NoteTypeDto> NoteTypes { get; set; } = [];
    public AlertListDto? AlertData { get; set; }
    public string? AlertError { get; set; }
    public List<AccountUserDto> Users { get; set; } = [];
    public string? UsersError { get; set; }
    public AppLimitDto? AppLimit { get; private set; }
    public List<AlertDto> AllAlerts => AlertData?.Items ?? [];
    public List<AlertDto> ActiveAlerts => AllAlerts.Where(a => a.Status == "active").ToList();
    public List<ActivityDto> Activity { get; set; } = [];
    public string? ActivityError { get; set; }
    public static readonly string[] ActivityFilters = ["", "support", "billing", "devices"];
    public JsonElement? Transactions { get; set; }
    public string? TransactionsError { get; set; }
    public string? Error { get; set; }
    public Overview? Extra { get; set; }
    public string? ExtraError { get; set; }
    public string[] TabNames => Tabs;

    public string BillingTone => Customer?.Billing?.Status switch
    {
        "current" => "green",
        "suspended_can_pay" => "amber",
        "suspended" => "red",
        _ => "gray"
    };

    public string BillingLabel => Customer?.Billing?.Status switch
    {
        "current" => "Account current",
        "suspended_can_pay" => "Suspended · can pay",
        "suspended" => "Suspended",
        _ => "Billing unknown"
    };

    public string AccountTone => Customer?.Account is { Active: true } ? "green" : "red";
    public string AccountLabel => Customer?.Account is { Active: true } ? "Active" : "Inactive";

    public string Initials(AdminNoteDto n) => string.IsNullOrWhiteSpace(n.SubmittedBy) ? "?" : n.SubmittedBy.Trim()[..1].ToUpperInvariant();

    /// <summary>Fields of the "Update account information" popup.</summary>
    public sealed class EditInput
    {
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Address1 { get; set; }
        public string? Address2 { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }
        public string? Zip { get; set; }
        public string? Country { get; set; }
        public string? Company { get; set; }
    }

    [BindProperty] public EditInput Edit { get; set; } = new();
    public bool OpenEdit { get; set; }
    public string? EditError { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var result = await LoadAsync();
        if (result is PageResult)
        {
            FillEditFromProfile();
            try { AppLimit = await api.GetAsync<AppLimitDto>($"v1/admin/customers/{Id}/app-limit"); }
            catch (ApiException) { /* not deployed yet: the count is just left off */ }
        }
        return result;
    }

    void FillEditFromProfile()
    {
        var p = Profile;
        var c = Customer;
        Edit = new EditInput
        {
            FirstName = p?.FirstName ?? c?.FirstName,
            LastName = p?.LastName ?? c?.LastName,
            Email = p?.Email ?? c?.Email,
            Phone = string.IsNullOrWhiteSpace(p?.Phone) ? "" : FormatPhone(p!.Phone),
            Address1 = p?.Address1,
            Address2 = p?.Address2,
            City = p?.City,
            State = p?.State,
            Zip = p?.Zip,
            Country = string.IsNullOrWhiteSpace(p?.Country) ? "United States" : p!.Country,
            Company = p?.Company ?? c?.CompanyName
        };
    }

    public async Task<IActionResult> OnPostUpdateInfoAsync(int id)
    {
        Id = id;
        try
        {
            await api.PutAsync($"v1/admin/customers/{id}/profile", new
            {
                firstName = Edit.FirstName,
                lastName = Edit.LastName,
                email = Edit.Email,
                phone = Edit.Phone,
                address1 = Edit.Address1,
                address2 = Edit.Address2,
                city = Edit.City,
                state = Edit.State,
                zip = Edit.Zip,
                country = Edit.Country,
                company = Edit.Company
            });
            Message = "Account information updated.";
            return RedirectToPage(new { id });
        }
        catch (ApiException ex)
        {
            EditError = ex.Message;
            OpenEdit = true;
            return await LoadAsync();
        }
    }

    /// <summary>
    /// "Login to account": asks the API for the sign-in address (which also records who did it) and sends
    /// this browser tab to it. The form opens in a new tab.
    /// </summary>
    public async Task<IActionResult> OnPostLoginAsync(int id)
    {
        try
        {
            var link = await api.PostAsync<LoginLinkDto>($"v1/admin/customers/{id}/login-link", new { });
            if (link == null || !Uri.TryCreate(link.Url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
                throw new ApiException(System.Net.HttpStatusCode.BadGateway, "The API did not return a sign-in address.");
            return Redirect(uri.AbsoluteUri);
        }
        catch (ApiException ex)
        {
            Message = "Could not open the account: " + ex.Message;
            return RedirectToPage(new { id });
        }
    }

    /// <summary>
    /// Replaces the card on file. The card fields are plain handler arguments, never bound properties, so they are
    /// not kept on the page model or sent back to the browser, and they are not logged.
    /// </summary>
    public async Task<IActionResult> OnPostUpdatePaymentAsync(int id, string? cardNumber, string? cardExpires, string? cardCvv, string? cardZip)
    {
        try
        {
            await api.PutAsync($"v1/admin/customers/{id}/payment-method", new { cardNumber, expires = cardExpires, cvv = cardCvv, zip = cardZip });
            Message = "Payment method updated.";
        }
        catch (ApiException ex)
        {
            Message = "Could not update the card: " + ex.Message;
        }
        return RedirectToPage(new { id });
    }

    /// <summary>Cancellation reasons for the popup (super admin only).</summary>
    public async Task<IActionResult> OnGetCancelReasonsAsync()
    {
        try
        {
            var reasons = await api.GetAsync<List<RefItem>>("v1/admin/cancellation-reasons") ?? new List<RefItem>();
            return new JsonResult(reasons.Select(r => new { id = r.Id, name = r.Name }));
        }
        catch (ApiException)
        {
            return StatusCode(502);
        }
    }

    public async Task<IActionResult> OnPostCancelAsync(int id, int cancelReasonId, string? cancelNotes)
    {
        try
        {
            var res = await api.PostAsync<CancelResultDto>($"v1/admin/customers/{id}/cancel", new { reasonId = cancelReasonId, notes = cancelNotes });
            var msg = "Account cancelled.";
            if (res?.Skipped is { Count: > 0 }) msg += " Not run on this environment: " + string.Join(", ", res.Skipped) + ".";
            if (res?.Failed is { Count: > 0 }) msg += " These steps failed and need a look: " + string.Join(", ", res.Failed) + ".";
            Message = msg;
        }
        catch (ApiException ex)
        {
            Message = "Could not cancel the account: " + ex.Message;
        }
        return RedirectToPage(new { id });
    }

    /// <summary>Countries, and the states of one country, for the popup's dropdowns.</summary>
    public async Task<IActionResult> OnGetReferenceAsync(string? country)
    {
        try
        {
            var countries = await api.GetAsync<List<RefItem>>("v1/reference/countries") ?? new List<RefItem>();
            var match = countries.FirstOrDefault(c => string.Equals(c.Name, country, StringComparison.OrdinalIgnoreCase));
            var states = match == null
                ? new List<string>()
                : await api.GetAsync<List<string>>($"v1/reference/countries/{match.Id}/states") ?? new List<string>();
            return new JsonResult(new { countries = countries.Select(c => c.Name), states });
        }
        catch (ApiException)
        {
            return StatusCode(502);
        }
    }

    async Task<(AlertListDto?, string?)> LoadAlertsAsync()
    {
        try { return (await api.GetAsync<AlertListDto>($"v1/admin/customers/{Id}/alerts?max=100"), null); }
        catch (ApiException ex) { return (null, ex.Message); }
    }

    async Task<(List<AccountUserDto>, string?)> LoadUsersAsync()
    {
        try { return (await api.GetAsync<List<AccountUserDto>>($"v1/admin/customers/{Id}/users") ?? [], null); }
        catch (ApiException ex) { return ([], ex.Message); }
    }

    public static string SevDot(string? sev) => sev switch { "red" => "red", "amber" => "amber", "ok" => "green", _ => "gray" };

    /// <summary>"Aug 14" this year, "Aug 14, 2025" before that.</summary>
    public static string ShortDate(string? when)
    {
        if (!DateTime.TryParse(when, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d)) return "";
        return d.Year == DateTime.Now.Year ? d.ToString("MMM d") : d.ToString("MMM d, yyyy");
    }

    /// <summary>One person on the account: a login, a covered member, or both (linked by Account_User.IDM_ID).</summary>
    public sealed record Person(AccountUserDto? User, MemberDto? Member)
    {
        public string First => User?.FirstName ?? Member?.FirstName ?? "";
        public string Last => User?.LastName ?? Member?.LastName ?? "";
    }

    public List<Person> People
    {
        get
        {
            var list = new List<Person>();
            var used = new HashSet<int>();
            foreach (var u in Users)
            {
                var m = u.MemberId is { } id ? Members.FirstOrDefault(x => x.MemberId == id) : null;
                if (m != null) used.Add(m.MemberId);
                list.Add(new Person(u, m));
            }
            list.AddRange(Members.Where(m => !used.Contains(m.MemberId)).Select(m => new Person(null, m)));
            // Owner first, then the members in the order the API sends them (primary, spouse, children oldest to youngest,
            // then others); a login with no member record goes last.
            var position = new Dictionary<int, int>();
            for (var i = 0; i < Members.Count; i++) position[Members[i].MemberId] = i;
            int Rank(Person p) => p.User?.Role == "owner" ? -1 : p.Member != null && position.TryGetValue(p.Member.MemberId, out var pos) ? pos : int.MaxValue;
            return list.OrderBy(Rank).ThenBy(p => p.First).ThenBy(p => p.Last).ToList();
        }
    }

    public static string MonitoringText(MemberDto m)
    {
        var parts = new List<string>();
        if (m.CreditMonitoring) parts.Add("Credit");
        if (m.IdentityMonitoring) parts.Add("Identity");
        if (m.SocialMedia) parts.Add("Social");
        if (m.Financial) parts.Add("Financial");
        if (m.DataRemoval) parts.Add("Data removal");
        return parts.Count == 0 ? "No monitoring set up" : string.Join(" · ", parts);
    }

    /// <summary>Tile line: the title, plus the first name of the person it is about.</summary>
    public static string AlertLine(AlertDto a)
    {
        var who = (a.UserName ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return string.IsNullOrEmpty(who) ? (a.Title ?? "Alert") : $"{a.Title} · {who}";
    }

    public async Task<IActionResult> OnPostAlertAsync(int id, long alertId, string? status, string? reason)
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
        return RedirectToPage(new { id, showAlerts = 1 });
    }

    async Task<(List<ActivityDto>, string?)> LoadActivityAsync()
    {
        try
        {
            var items = await api.GetAsync<List<ActivityDto>>($"v1/admin/customers/{Id}/activity?filter={Filter}&max=100");
            return (items ?? [], null);
        }
        catch (ApiException ex)
        {
            return ([], ex.Message);
        }
    }

    /// <summary>"2h ago" for today, "Jul 28" for this year, "Jul 28, 2025" before that.</summary>
    public static string ActivityWhen(string? when)
    {
        if (!DateTime.TryParse(when, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d)) return "";
        var age = DateTime.Now - d;
        if (age < TimeSpan.Zero) age = TimeSpan.Zero;
        if (age.TotalMinutes < 1) return "just now";
        if (age.TotalHours < 1) return $"{(int)age.TotalMinutes}m ago";
        if (age.TotalHours < 24) return $"{(int)age.TotalHours}h ago";
        return d.Year == DateTime.Now.Year ? d.ToString("MMM d") : d.ToString("MMM d, yyyy");
    }

    public static string FilterLabel(string f) => f == "" ? "All" : char.ToUpperInvariant(f[0]) + f[1..];

    async Task<IActionResult> LoadAsync()
    {
        if (Id <= 0) return NotFound();
        if (!Tabs.Contains(Tab)) Tab = "monthly";
        Panel = (Panel ?? "").ToLowerInvariant();
        if (Panel != "billing" && Panel != "notes") Panel = "activity";

        Filter = (Filter ?? "").ToLowerInvariant();
        if (!ActivityFilters.Contains(Filter)) Filter = "";

        var tx = LoadTransactionsAsync();
        var extra = LoadOverviewAsync();
        var activity = LoadActivityAsync();
        var alerts = LoadAlertsAsync();
        var users = LoadUsersAsync();
        try
        {
            var summary = api.GetAsync<CustomerSummary>($"v1/admin/customers/{Id}");
            var notes = api.GetAsync<List<AdminNoteDto>>($"v1/admin/customers/{Id}/notes");
            var types = api.GetAsync<List<NoteTypeDto>>("v1/admin/customers/note-types");
            await Task.WhenAll(summary, notes, types);

            Customer = summary.Result;
            Notes = notes.Result ?? new List<AdminNoteDto>();
            NoteTypes = types.Result ?? new List<NoteTypeDto>();
        }
        catch (ApiException ex)
        {
            Error = ex.Message;
        }

        if (Customer == null && Error == null)
        {
            // The account loader cannot open a record that lacks a row it needs (sales rep, card, bank, address, plan).
            // If the search can still see this customer, show a read-only page that says why instead of a 404.
            try
            {
                var hits = await api.GetAsync<List<CustomerHit>>($"v1/admin/customers?customerNumber={Id}");
                if (hits is { Count: > 0 }) return RedirectToPage("Incomplete", new { id = Id });
            }
            catch (ApiException) { }
            return NotFound();
        }
        Customer ??= new CustomerSummary(Id, null, null, null, null, null, null, null, null, null, null, null);

        (Activity, ActivityError) = await activity;
        (AlertData, AlertError) = await alerts;
        (Users, UsersError) = await users;
        (Transactions, TransactionsError) = await tx;
        (Extra, ExtraError) = await extra;
        return Page();
    }

    public async Task<IActionResult> OnPostAddNoteAsync(int id)
    {
        if (NoteTypeId <= 0 || string.IsNullOrWhiteSpace(NoteText))
        {
            Message = "Pick a note type and write a note.";
            return RedirectToPage(new { id, panel = "notes" });
        }

        try
        {
            await api.PostAsync($"v1/admin/customers/{id}/notes", new { noteTypeId = NoteTypeId, note = NoteText.Trim() });
            Message = "Note added.";
        }
        catch (ApiException ex)
        {
            Message = ex.Message;
        }
        return RedirectToPage(new { id, panel = "notes" });
    }

    async Task<(Overview?, string?)> LoadOverviewAsync()
    {
        try
        {
            return (await api.GetAsync<Overview>($"v1/admin/customers/{Id}/overview"), null);
        }
        catch (ApiException ex)
        {
            return (null, ex.Message);
        }
    }

    public List<MemberDto> Members => Extra?.Members?.Data ?? new List<MemberDto>();
    public List<DeviceDto> Devices => Extra?.Devices?.Data ?? new List<DeviceDto>();
    public List<AlertCountDto> MonitoringAlerts => Extra?.MonitoringAlerts?.Data ?? new List<AlertCountDto>();
    public int NewAlertTotal => MonitoringAlerts.Sum(a => a.NewCount);

    public ProfileDto? Profile => Extra?.Profile?.Data;
    public BillingInfoDto? BillingInfo => Extra?.Billing?.Data;
    public SubscriptionInfoDto? Sub => Extra?.Subscription?.Data;

    public static string Money(decimal v) => "$" + v.ToString("N2", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>"Annual · $129.97" when a promo sets the price, otherwise just the billing term.</summary>
    public string BillingText
    {
        get
        {
            var term = string.IsNullOrWhiteSpace(Sub?.BillingTerm) ? "" : Sub!.BillingTerm!;
            if (Sub?.Price is { } p) return (term.Length > 0 ? term + " \u00b7 " : "") + Money(p);
            return term.Length > 0 ? term : "\u2014";
        }
    }

    public static string DateText(string? iso) =>
        DateTime.TryParse(iso, out var d) ? d.ToString("M/d/yyyy") : "\u2014";

    public string CardLine => BillingInfo switch
    {
        { Method: "card" } b => (string.IsNullOrWhiteSpace(b.Brand) ? "Card" : b.Brand) + " \u2022\u2022\u2022\u2022 " + b.Last4,
        { Method: "paypal" } => "PayPal",
        _ => "None on file"
    };

    public string NextBillingText =>
        DateTime.TryParse(BillingInfo?.NextBilling, out var d) ? d.ToString("M/d/yyyy") : "\u2014";

    /// <summary>Header status pill: cancelled, pending cancellation, or the billing standing.</summary>
    public (string Tone, string Label) AccountPill
    {
        get
        {
            var c = Customer;
            if (c?.Account is { Active: false }) return ("red", "Cancelled");
            if ((c?.Account?.Status ?? "").Trim().ToUpperInvariant() == "P") return ("amber", "Pending cancellation");
            return c?.Billing?.Status switch
            {
                "current" => ("green", "Account current"),
                "suspended_can_pay" => ("amber", "Past due"),
                "suspended" => ("red", "Suspended"),
                _ => ("gray", "Status unknown")
            };
        }
    }

    public static string FormatPhone(string? raw)
    {
        var d = new string((raw ?? "").Where(char.IsDigit).ToArray());
        if (d.Length == 11 && d[0] == '1') d = d[1..];
        return d.Length == 10 ? $"({d[..3]}) {d[3..6]}-{d[6..]}" : (raw ?? "");
    }

    public string AddressLine
    {
        get
        {
            var p = Profile;
            if (p == null) return "";
            var stateZip = $"{p.State} {p.Zip}".Trim();
            return string.Join(", ", new[] { p.Address1, p.Address2, p.City, stateZip }.Where(x => !string.IsNullOrWhiteSpace(x)));
        }
    }

    public bool AnyMember(Func<MemberDto, bool> test) => Members.Any(test);

    public List<(string Label, bool On)> Features => new()
    {
        ("Data removal", AnyMember(m => m.DataRemoval)),
        ("Identity theft protection", AnyMember(m => m.IdentityMonitoring)),
        ("Credit monitoring", AnyMember(m => m.CreditMonitoring)),
        ("Social media monitoring", AnyMember(m => m.SocialMedia)),
        ("Financial monitoring", AnyMember(m => m.Financial)),
        ("Sex offender alerts", AnyMember(m => m.SexOffenderAlerts))
    };

    public static string Initials(string? first, string? last)
    {
        var f = string.IsNullOrWhiteSpace(first) ? "" : first.Trim()[..1];
        var l = string.IsNullOrWhiteSpace(last) ? "" : last.Trim()[..1];
        var s = (f + l).ToUpperInvariant();
        return s.Length == 0 ? "?" : s;
    }

    public static string ServiceLabel(string? s) => s switch
    {
        "identity" => "Identity",
        "credit" => "Credit",
        "socialMedia" => "Social media",
        "financial" => "Financial",
        _ => s ?? "Alert"
    };

    public static string CategoryLabel(string? c) => c switch
    {
        "computers" => "Computer",
        "mobilePhones" => "Phone",
        "tablets" => "Tablet",
        "routers" => "Router",
        "printers" => "Printer",
        "tvs" => "TV",
        "gamingConsoles" => "Gaming console",
        "virtualAssistants" => "Virtual assistant",
        "homeSecurity" => "Home security",
        "smartHome" => "Smart home",
        _ => c ?? ""
    };

    async Task<(JsonElement?, string?)> LoadTransactionsAsync()
    {
        try
        {
            return (await api.GetAsync<JsonElement?>($"v1/admin/customers/{Id}/transactions/{Tab}"), null);
        }
        catch (ApiException ex)
        {
            return (null, ex.Message);
        }
    }
}
