using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyERP.Web.ViewModels;

namespace MyERP.Web.Controllers;

/// <summary>
/// The 404 / 403 / 500 pages. Reached by the status-code middleware re-executing
/// a bare response here, and by the exception handler sending errors to
/// /Error/500. Anonymous on purpose — a 404 can happen before sign-in.
/// </summary>
[AllowAnonymous]
[IgnoreAntiforgeryToken]
public class ErrorController : Controller
{
    [Route("/Error/{code:int}")]
    public IActionResult Index(int code)
    {
        var model = code switch
        {
            404 => new StatusErrorViewModel
            {
                Code = 404,
                Title = "Page not found",
                Message = "That page doesn't exist, or it has moved.",
                Icon = "fa-solid fa-map-location-dot"
            },
            403 => new StatusErrorViewModel
            {
                Code = 403,
                Title = "You don't have access to that",
                Message = "Your role doesn't include this page. If you think it should, ask an administrator.",
                Icon = "fa-solid fa-lock"
            },
            >= 500 => new StatusErrorViewModel
            {
                Code = code,
                Title = "Something went wrong",
                Message = "The problem has been logged. Try again, and if it keeps happening, let an administrator know.",
                Icon = "fa-solid fa-triangle-exclamation"
            },
            _ => new StatusErrorViewModel
            {
                Code = code,
                Title = "That didn't work",
                Message = "The request couldn't be completed.",
                Icon = "fa-solid fa-circle-exclamation"
            }
        };

        return View("~/Views/Shared/StatusError.cshtml", model);
    }
}
