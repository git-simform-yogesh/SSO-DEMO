using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using SSO_DEMO.Models;
using SSO_DEMO.Options;
using SSO_DEMO.Security;
using SSO_DEMO.ViewModels;
using System.Security.Claims;
using System.Diagnostics;

namespace SSO_DEMO.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly AppLinksOptions _appLinksOptions;

        public HomeController(ILogger<HomeController> logger, IOptions<AppLinksOptions> appLinksOptions)
        {
            _logger = logger;
            _appLinksOptions = appLinksOptions.Value;
        }

        /// <summary>
        /// Renders the post-login landing page for authenticated users.
        /// </summary>
        /// <returns>The landing page.</returns>
        [Authorize]
        public IActionResult Index()
        {
            var model = new HomeIndexViewModel
            {
                DisplayName = User.FindFirstValue(ClaimTypes.Name),
                Email = User.FindFirstValue(ClaimTypes.Email),
                SlaAppUrl = _appLinksOptions.SlaAppUrl,
                TeamsUrl = _appLinksOptions.TeamsUrl,
                SharePointUrl = _appLinksOptions.SharePointUrl,
                OutlookUrl = _appLinksOptions.OutlookUrl,
                Roles = User.FindAll(ClaimTypes.Role).Select(static claim => claim.Value).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(static value => value).ToArray(),
                Permissions = User.FindAll(ApplicationClaimTypes.Permission).Select(static claim => claim.Value).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(static value => value).ToArray()
            };

            return View(model);
        }

        /// <summary>
        /// Renders a protected dashboard for authenticated users.
        /// </summary>
        /// <returns>The dashboard view.</returns>
        [Authorize]
        public IActionResult Dashboard()
        {
            return View();
        }

        /// <summary>
        /// Renders a page that requires the internal profile-view permission.
        /// </summary>
        /// <returns>The profile view.</returns>
        [Authorize(Policy = ApplicationPolicies.CanViewOwnProfile)]
        public IActionResult Profile()
        {
            return View();
        }

        /// <summary>
        /// Renders a page that requires an admin-managed permission.
        /// </summary>
        /// <returns>The admin view.</returns>
        [Authorize(Policy = ApplicationPolicies.CanManageRoles)]
        public IActionResult Admin()
        {
            return View();
        }

        /// <summary>
        /// Renders the privacy page.
        /// </summary>
        /// <returns>The privacy view.</returns>
        public IActionResult Privacy()
        {
            return View();
        }

        /// <summary>
        /// Renders the global error view.
        /// </summary>
        /// <returns>The error page.</returns>
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
