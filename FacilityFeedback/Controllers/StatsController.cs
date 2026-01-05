using Facility_Feedback.Service;
using Facility_Feedback.Service.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FacilityFeedback.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class StatsController : ControllerBase
    {
        private readonly IStatsService _statsService;

        public StatsController(IStatsService statsService)
        {
            _statsService = statsService;
        }

        [HttpGet("departments")]
        public ActionResult<IEnumerable<object>> GetDepartmentStats()
        {
            return Ok(_statsService.GetDepartmentStats());
        }

        [HttpGet("sla-report")]
        public ActionResult<SlaReport> GetSlaReport()
        {
            return Ok(_statsService.GetSlaReport());
        }
    }
}

