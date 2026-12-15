using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgriConnect.Web.Controllers;

public sealed class EmployeeHomeController : Controller
{
    [AllowAnonymous]
    [HttpGet]
    [Route("Employee")]
    [Route("EmployeeHome")]
    [Route("EmployeeHome/Index")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Employee home";
        return View();
    }
}
