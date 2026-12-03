using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VehicleInspection.Pages.Vehicles;

public class IndexModel : PageModel
{
    public IActionResult OnGet() => RedirectToPage("Cars");
}
