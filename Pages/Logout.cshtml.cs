using Invisus.Admin.Web.Api;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Invisus.Admin.Web.Pages;

public class LogoutModel(ApiClient api) : PageModel
{
    public IActionResult OnGet() => RedirectToPage("/Customers/Index");

    public async Task<IActionResult> OnPostAsync()
    {
        api.Logout();
        await HttpContext.SignOutAsync();
        return RedirectToPage("/Login");
    }
}
