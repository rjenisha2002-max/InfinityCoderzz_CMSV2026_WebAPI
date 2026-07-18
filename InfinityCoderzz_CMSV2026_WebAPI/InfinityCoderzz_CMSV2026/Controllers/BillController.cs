using Microsoft.AspNetCore.Mvc;
using InfinityCoderzz_CMSV2026.Models.pharmacist;
using InfinityCoderzz_CMSV2026.Services.PharmacyServices;
using InfinityCoderzz_CMSV2026.Services.PharmacyServices.Pdf;
using QuestPDF.Fluent;

namespace InfinityCoderzzz_CMSV2026.Controllers
{
    [ApiController]
    [Route("api/pharmacist/bills")]
    public class BillController : ControllerBase
    {
        private readonly IPharmacyBillService _billService;
        public BillController(IPharmacyBillService billService) => _billService = billService;

        private int PharmacistId => HttpContext.Session.GetInt32("PharmacistId") ?? 0;

        // GET: api/pharmacist/bills
        [HttpGet]
        public IActionResult List()
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });
            return Ok(_billService.GetAllBills());
        }

        // GET: api/pharmacist/bills/new
        // Metadata needed to render a "create bill" form (patients + billable medicines).
        [HttpGet("new")]
        public IActionResult NewBillMeta()
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });

            return Ok(new
            {
                patients = _billService.GetPatients()
                    .Select(p => new { p.PatientId, p.PatientCode, p.FullName, p.DisplayText }),
                medicines = _billService.GetMedicinesForBilling()
            });
        }

        // POST: api/pharmacist/bills
        [HttpPost]
        public IActionResult Create([FromBody] CreateBillViewModel model)
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });

            if (model.BillItems == null || !model.BillItems.Any())
                return BadRequest(new { message = "Please add at least one medicine to the bill." });

            try
            {
                int billId = _billService.CreateBill(model, PharmacistId);
                var bill = _billService.GetBillById(billId);
                return Ok(new { message = "Bill created successfully.", bill });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Failed to create bill. " + ex.Message });
            }
        }

        // GET: api/pharmacist/bills/{id}
        [HttpGet("{id:int}")]
        public IActionResult Details(int id)
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });

            var bill = _billService.GetBillById(id);
            if (bill == null) return NotFound();

            return Ok(new
            {
                bill,
                items = _billService.GetBillItems(id),
                prescriptionLink = _billService.GetBillPrescriptionLink(id)
            });
        }

        public class CancelRequest
        {
            public string? Reason { get; set; }
        }

        // POST: api/pharmacist/bills/{id}/cancel
        [HttpPost("{id:int}/cancel")]
        public IActionResult Cancel(int id, [FromBody] CancelRequest? request)
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });

            try
            {
                _billService.CancelBill(id, PharmacistId, request?.Reason);
                return Ok(new { message = "Bill cancelled successfully. Stock has been restored." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Failed to cancel bill. " + ex.Message });
            }
        }

        // GET: api/pharmacist/bills/{id}/invoice
        // Same payload as Details, kept as a separate route to mirror the original
        // "printable invoice" page — the client renders/prints it from this JSON.
        [HttpGet("{id:int}/invoice")]
        public IActionResult Invoice(int id)
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });

            var bill = _billService.GetBillById(id);
            if (bill == null) return NotFound();

            return Ok(new { bill, items = _billService.GetBillItems(id) });
        }

        // GET: api/pharmacist/bills/{id}/invoice/pdf
        [HttpGet("{id:int}/invoice/pdf")]
        public IActionResult InvoicePdf(int id)
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });

            var bill = _billService.GetBillById(id);
            if (bill == null) return NotFound();

            var items = _billService.GetBillItems(id);
            var document = new InvoiceDocument(bill, items);
            byte[] pdfBytes = document.GeneratePdf();

            return File(pdfBytes, "application/pdf", $"Invoice-{id}.pdf");
        }
    }
}
