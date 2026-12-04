using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VehicleInspection.Pages;

public class LoginModel : PageModel
{
    [BindProperty] public string? Password { get; set; }

    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

    public IActionResult OnGet()
    {
        if (AppAuth.IsSignedIn(HttpContext))
            return LocalRedirect(SafeReturnUrl());

        ReturnUrl = SafeReturnUrl();
        return Page();
    }

    public IActionResult OnPost()
    {
        if (!AppAuth.Check(Password))
        {
            ModelState.AddModelError(nameof(Password), "كلمة السر غلط — جرّب تاني.");
            ReturnUrl = SafeReturnUrl();
            return Page();
        }

        AppAuth.StartSession(HttpContext);
        return LocalRedirect(SafeReturnUrl());
    }

    private string SafeReturnUrl()
    {
        if (!string.IsNullOrWhiteSpace(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
            return ReturnUrl;
        return "/";
    }
}
