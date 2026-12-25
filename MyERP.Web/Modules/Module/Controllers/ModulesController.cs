using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyERP.Infrastructure.Configurations;
using MyERP.Web.Configuration;
using MyERP.Web.Modules.Module.ViewModels;

namespace MyERP.Web.Modules.Module.Controllers
{
    [Authorize]
    public class ModulesController(IAuthorizationService authorization) : Controller
    {
        [Route("/Modules")]
        public async Task<IActionResult> Index()
        {
            var modules = ModuleRegistry.GetModules();
            var viewModels = new List<ModuleCardViewModel>();

            foreach (var x in modules)
            {
                if (!string.IsNullOrEmpty(x.RequiredPolicy)
                    && !(await authorization.AuthorizeAsync(User, resource: null, policyName: x.RequiredPolicy)).Succeeded)
                {
                    continue;
                }

                viewModels.Add(new ModuleCardViewModel
                {
                    Title = x.Title,
                    Description = x.Description,
                    Icon = x.Icon,
                    Url = x.Url,
                    ButtonText = x.ButtonText,
                    IsEnabled = x.IsEnabled,
                    Badge = x.Badge,
                    ColorTheme = x.ColorTheme,
                    Features = x.Features,
                    RequiredPolicy = x.RequiredPolicy
                });
            }

            var model = new ModuleDashboardViewModel
            {
                WelcomeMessage = "Welcome",
                UserDisplayName = User.GetDisplayName(),
                Modules = viewModels
            };

            return View(model);
        }
    }
}
