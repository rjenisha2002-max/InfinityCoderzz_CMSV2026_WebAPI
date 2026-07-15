using Microsoft.AspNetCore.Mvc;
using InfinityCoderzz_CMSV2026.Services.PharmacyServices;

namespace InfinityCoderzzz_CMSV2026.Controllers
{
    [ApiController]
    [Route("api/pharmacist")]
    public class PharmacyDashboardController : ControllerBase
    {
        private readonly IPharmacyDashboardService _dashboardService;
        public PharmacyDashboardController(IPharmacyDashboardService dashboardService) => _dashboardService = dashboardService;

        private int PharmacistId => HttpContext.Session.GetInt32("PharmacistId") ?? 0;

        // GET: api/pharmacist/dashboard
        [HttpGet("dashboard")]
        public IActionResult Index()
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });

            var dashboard = _dashboardService.GetDashboardData();
            return Ok(dashboard);
        }
    }
}
