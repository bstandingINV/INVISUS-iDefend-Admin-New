using System.Text.Json;

namespace Invisus.Admin.Web.Api;

// Shapes returned by /v1/admin/*. Property names match case-insensitively.

public sealed record CustomerHit(
    int CustomerId, string? FirstName, string? LastName, string? CompanyName, string? Email,
    string? Plan, string? SalesRepCode, string? Sponsor, string? Active, string? Created);

public sealed record PlanRef(int Id, string? Name);
public sealed record AccountRef(string? Status, bool Active);
public sealed record BillingRef(string? Status, string? PaidThruDate);

public sealed record CustomerSummary(
    int CustomerId, JsonElement? AccountId, string? FirstName, string? LastName, string? Email, string? CompanyName,
    PlanRef? Plan, AccountRef? Account, BillingRef? Billing, JsonElement? Devices, JsonElement? MembersCovered,
    string? LastLogin);

public sealed record AdminNoteDto(string? Type, string? Note, string? SubmittedBy, string? Date);
public sealed record NoteTypeDto(int Id, string? Name);

// GET v1/admin/customers/{id}/overview: each section loads on its own.
public sealed record Section<T>(bool Ok, T? Data, string? Error);

public sealed record MemberDto(
    int MemberId, string? MemberType, string? FirstName, string? LastName,
    bool CreditMonitoring, bool CreditVerified, bool IdentityMonitoring, bool SocialMedia,
    bool Financial, bool DataRemoval, bool SexOffenderAlerts);

public sealed record DeviceDto(int DeviceId, string? Category, string? Name);
public sealed record AlertCountDto(int MemberId, string? MemberType, string? Service, int NewCount);

public sealed record Overview(
    Section<List<MemberDto>>? Members,
    Section<List<DeviceDto>>? Devices,
    Section<List<AlertCountDto>>? MonitoringAlerts,
    Section<ProfileDto>? Profile,
    Section<BillingInfoDto>? Billing,
    Section<SubscriptionInfoDto>? Subscription);

public sealed record ProfileDto(
    string? Username, string? Company, string? FirstName, string? LastName, string? Email, string? Phone,
    string? Address1, string? Address2, string? City, string? State, string? Zip, string? Country);

public sealed record RefItem(int Id, string Name);

public sealed record LoginLinkDto(string Url, string Site);

public sealed record CancelResultDto(bool Cancelled, int SubAccountsCancelled, bool NoteAdded, List<string> Skipped, List<string> Failed);

public sealed record BillingInfoDto(string? Method, string? Brand, string? Last4, string? Expires, int ProcessorId, string? Processor, string? NextBilling);

public sealed record SubscriptionRowDto(string? Product, string? KeyCode, string? Description, string? StartDate, bool Active, string? CancelledOn, string? BillingDate, string? Annual);
public sealed record PromoOfferDto(string? EndDate, decimal PromoPrice, decimal AdjustedPrice, string? Term);
public sealed record SubscriptionInfoDto(string? BillingTerm, string? StartDate, string? NextBilling, string? PromoCode, string? Partner, List<SubscriptionRowDto>? Subscriptions,
    decimal? Price, string? PriceTerm, PromoOfferDto? Promo);
