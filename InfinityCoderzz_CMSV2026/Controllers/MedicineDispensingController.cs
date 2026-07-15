using Microsoft.AspNetCore.Mvc;
using InfinityCoderzz_CMSV2026.Helpers;
using InfinityCoderzz_CMSV2026.Models.pharmacist;
using InfinityCoderzz_CMSV2026.Services.PharmacyServices;

namespace InfinityCoderzzz_CMSV2026.Controllers
{
    [ApiController]
    [Route("api/pharmacist/dispensing")]
    public class MedicineDispensingController : ControllerBase
    {
        private readonly IMedicineDispensingService _service;
        public MedicineDispensingController(IMedicineDispensingService service) => _service = service;

        private int PharmacistId => HttpContext.Session.GetInt32("PharmacistId") ?? 0;

        // GET: api/pharmacist/dispensing
        // Prescriptions awaiting dispensing.
        [HttpGet]
        public IActionResult PendingPrescriptions()
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });
            return Ok(_service.GetDispensablePrescriptions());
        }

        public class DispenseRequest
        {
            public int PrescriptionId { get; set; }
            public string? Remarks { get; set; }
        }

        // POST: api/pharmacist/dispensing
        // Dispenses a whole prescription and auto-generates its bill.
        [HttpPost]
        public IActionResult DispenseAndBill([FromBody] DispenseRequest request)
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });

            if (request.PrescriptionId <= 0)
                return BadRequest(new { message = "Invalid prescription selected." });

            try
            {
                DispenseBillResult result = _service.DispenseAndBill(request.PrescriptionId, PharmacistId, request.Remarks);
                return Ok(new
                {
                    message = $"Prescription dispensed and bill {RefNo.Bill(result.BillId)} generated automatically. " +
                              $"Stock updated (Dispense {RefNo.Dispense(result.DispenseId)}).",
                    result
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Failed to dispense prescription. " + ex.Message });
            }
        }

        // GET: api/pharmacist/dispensing/history
        [HttpGet("history")]
        public IActionResult History()
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });
            return Ok(_service.GetDispensingHistory());
        }

        // GET: api/pharmacist/dispensing/{dispenseId}/items
        [HttpGet("{dispenseId:int}/items")]
        public IActionResult Items(int dispenseId)
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });
            return Ok(_service.GetDispensingItems(dispenseId));
        }
    }
}
