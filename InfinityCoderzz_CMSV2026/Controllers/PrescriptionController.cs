using Microsoft.AspNetCore.Mvc;
using InfinityCoderzz_CMSV2026.Services.PharmacyServices;

namespace InfinityCoderzzz_CMSV2026.Controllers
{
    [ApiController]
    [Route("api/pharmacist/prescriptions")]
    public class PrescriptionController : ControllerBase
    {
        private readonly IPrescriptionService _prescriptionService;
        public PrescriptionController(IPrescriptionService prescriptionService) => _prescriptionService = prescriptionService;

        private int PharmacistId => HttpContext.Session.GetInt32("PharmacistId") ?? 0;

        // GET: api/pharmacist/prescriptions
        [HttpGet]
        public IActionResult List()
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });
            return Ok(_prescriptionService.GetAllPrescriptions());
        }

        // GET: api/pharmacist/prescriptions/{id}
        [HttpGet("{id:int}")]
        public IActionResult Details(int id)
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });

            var prescription = _prescriptionService.GetPrescriptionById(id);
            if (prescription == null) return NotFound();

            var items = _prescriptionService.GetPrescriptionItems(id);
            return Ok(new { prescription, items });
        }

        // POST: api/pharmacist/prescriptions/{id}/dispense
        [HttpPost("{id:int}/dispense")]
        public IActionResult MarkDispensed(int id)
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });

            try
            {
                _prescriptionService.UpdatePrescriptionStatus(id, "Dispensed");
                return Ok(new { message = "Prescription marked as Dispensed." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Could not update prescription status. " + ex.Message });
            }
        }

        public class UpdateStatusRequest
        {
            public string Status { get; set; } = string.Empty;
        }

        // PUT: api/pharmacist/prescriptions/{id}/status
        [HttpPut("{id:int}/status")]
        public IActionResult UpdateStatus(int id, [FromBody] UpdateStatusRequest request)
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });

            if (string.IsNullOrWhiteSpace(request.Status))
                return BadRequest(new { message = "Status cannot be empty." });

            try
            {
                _prescriptionService.UpdatePrescriptionStatus(id, request.Status);
                return Ok(new { message = $"Prescription status updated to '{request.Status}'." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Failed to update status. " + ex.Message });
            }
        }
    }
}
