using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using MyERP.Infrastructure.Configurations;
using MyERP.Web.Modules.Module.ViewModels;

namespace MyERP.Web.ViewComponents
{
    public class ReportsSidebarViewComponent : ViewComponent
    {
        private readonly IMapper _mapper;
        private readonly IAuthorizationService _authorization;

        public ReportsSidebarViewComponent(IMapper mapper, IAuthorizationService authorization)
        {
            _mapper = mapper;
            _authorization = authorization;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var sidebarDto = ReportsNavigation.GetSideBar();
            var sidebarViewModel = _mapper.Map<ModuleSidebarViewModel>(sidebarDto);

            var visibleItems = new List<ModuleNavItemViewModel>();
            foreach (var item in sidebarViewModel.Items)
            {
                if (string.IsNullOrEmpty(item.Policy)
                    || (await _authorization.AuthorizeAsync(HttpContext.User, resource: null, policyName: item.Policy)).Succeeded)
                {
                    visibleItems.Add(item);
                }
            }
            sidebarViewModel.Items = visibleItems;

            return new ViewViewComponentResult
            {
                ViewData = new ViewDataDictionary<ModuleSidebarViewModel>(
                    ViewData,
                    sidebarViewModel)
            };
        }
    }
}
