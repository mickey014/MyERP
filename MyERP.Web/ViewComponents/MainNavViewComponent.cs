using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyERP.Application.Modules;
using MyERP.Infrastructure.Configurations;
using MyERP.Web.Configuration;
using MyERP.Web.ViewModels;

namespace MyERP.Web.ViewComponents
{
    /// <summary>
    /// Builds the main-nav "Modules" dropdown from the same navigation configs
    /// the module sidebars use, filtering every module and feature by policy.
    /// </summary>
    public class MainNavViewComponent : ViewComponent
    {
        private readonly IAuthorizationService authorization;

        public MainNavViewComponent(IAuthorizationService authorization)
        {
            this.authorization = authorization;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var modules = new List<MainNavModuleViewModel>();

            await AddModuleAsync(modules, POSNavigation.GetSideBar(), AppPolicies.PosEnter);
            await AddModuleAsync(modules, CRMNavigation.GetSideBar(), AppPolicies.CrmEnter);

            return View(new MainNavViewModel { Modules = modules });
        }

        private async Task AddModuleAsync(
            List<MainNavModuleViewModel> modules,
            ModuleSidebarDto sidebar,
            string enterPolicy)
        {
            if (!await IsAllowedAsync(enterPolicy))
            {
                return;
            }

            var features = new List<MainNavFeatureViewModel>();
            foreach (var item in sidebar.Items)
            {
                if (!await IsAllowedAsync(item.Policy))
                {
                    continue;
                }

                features.Add(new MainNavFeatureViewModel
                {
                    Label = item.Label,
                    Icon = item.Icon,
                    Url = item.Url
                });
            }

            if (features.Count == 0)
            {
                return;
            }

            modules.Add(new MainNavModuleViewModel
            {
                Label = sidebar.ModuleTitle,
                Icon = sidebar.ModuleIcon,
                Features = features
            });
        }

        private async Task<bool> IsAllowedAsync(string? policy)
        {
            if (string.IsNullOrEmpty(policy))
            {
                return true;
            }

            var result = await authorization.AuthorizeAsync(
                UserClaimsPrincipal, resource: null, policyName: policy);
            return result.Succeeded;
        }
    }
}
