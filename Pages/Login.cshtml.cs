using System.Security.Claims;
using Invisus.Admin.Web.Api;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Invisus.Admin.Web.Pages;

public class LoginModel(ApiClient api) : PageModel
{
    [BindProperty] public string Username { get; set; } = "";
    [BindProperty] public string Password { get; set; } = "";
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }
    public string? Error { get; set; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrEmpty(Password))
        {
            Error = "Enter your user name and password.";
            return Page();
        }

        LoginResult result;
        try
        {
            result = await api.LoginAsync(Username.Trim(), Password);
        }
        catch (HttpRequestException)
        {
            Error = "The API could not be reached. Try again in a moment.";
            return Page();
        }
        finally
        {
            Password = "";
        }

        if (!result.Ok)
        {
            Error = result.Error;
            return Page();
        }

        var claims = new List<Claim> { new(ClaimTypes.Name, result.Name), new("sid", result.Sid) };
        if (result.SuperAdmin) claims.Add(new Claim("super_admin", "true"));
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

        return LocalRedirect(!string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl) ? ReturnUrl : "/Customers");
    }
}
