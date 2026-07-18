using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Text.RegularExpressions;
using InfinityCoderzz_CMSV2026.Models.pharmacist;
using InfinityCoderzz_CMSV2026.Services.PharmacyServices;

namespace InfinityCoderzzz_CMSV2026.Controllers
{
    [ApiController]
    [Route("api/pharmacist/medicine-stock")]
    public class MedicineStockController : ControllerBase
    {
        private readonly IMedicineStockService _medicineStockService;
        public MedicineStockController(IMedicineStockService medicineStockService) => _medicineStockService = medicineStockService;

        private int PharmacistId => HttpContext.Session.GetInt32("PharmacistId") ?? 0;

        // GET: api/pharmacist/medicine-stock
        [HttpGet]
        public IActionResult List()
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });
            return Ok(_medicineStockService.GetAllMedicineStock());
        }

        // GET: api/pharmacist/medicine-stock/new
        [HttpGet("new")]
        public IActionResult NewStockMeta()
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });
            return Ok(new { medicines = _medicineStockService.GetAllMedicines() });
        }

        // POST: api/pharmacist/medicine-stock
        [HttpPost]
        public IActionResult Create([FromBody] MedicineStock stock)
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });

            // Never trust a client-supplied identity for a new record.
            stock.StockId = 0;
            stock.BatchNumber = stock.BatchNumber?.Trim();

            // Selected medicine must exist and be active.
            if (!_medicineStockService.GetAllMedicines().Any(m => m.MedicineId == stock.MedicineId))
            {
                ModelState.AddModelError(nameof(stock.MedicineId), "Selected medicine is not valid or is inactive.");
            }

            // Batch number format — enforced only for NEW batches.
            if (!string.IsNullOrWhiteSpace(stock.BatchNumber)
                && !Regex.IsMatch(stock.BatchNumber, @"^[A-Za-z0-9/\-]+$"))
            {
                ModelState.AddModelError(nameof(stock.BatchNumber),
                    "Batch number may only contain letters, numbers, hyphen (-) and slash (/).");
            }

            // New stock cannot already be expired (or expiring today).
            if (stock.ExpiryDate != default && stock.ExpiryDate.Date <= DateTime.Today)
            {
                ModelState.AddModelError(nameof(stock.ExpiryDate), "Expiry date must be a future date.");
            }

            // Purchase price may not have more than 2 decimal places.
            if (stock.PurchasePrice.HasValue && HasMoreThanTwoDecimals(stock.PurchasePrice.Value))
            {
                ModelState.AddModelError(nameof(stock.PurchasePrice), "Purchase price cannot have more than 2 decimal places.");
            }

            // Batch number must be unique per medicine.
            if (stock.MedicineId > 0 && !string.IsNullOrWhiteSpace(stock.BatchNumber)
                && _medicineStockService.BatchExists(stock.MedicineId, stock.BatchNumber, 0))
            {
                ModelState.AddModelError(nameof(stock.BatchNumber), "This batch number already exists for the selected medicine.");
            }

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // Default the purchase date to today when not supplied.
            if (stock.PurchaseDate == null)
                stock.PurchaseDate = DateTime.Today;

            try
            {
                _medicineStockService.AddMedicineStock(stock);
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                // Concurrency safety-net: the DB unique constraint on
                // (MedicineId, BatchNumber) rejected a duplicate that slipped past the
                // app-level check. Surface a friendly message instead of a 500.
                ModelState.AddModelError(nameof(stock.BatchNumber), "This batch number already exists for the selected medicine.");
                return BadRequest(ModelState);
            }

            return Ok(new { message = "Stock added successfully.", stock });
        }

        // GET: api/pharmacist/medicine-stock/{id}
        [HttpGet("{id:int}")]
        public IActionResult GetById(int id)
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });

            var stock = _medicineStockService.GetMedicineStockById(id);
            if (stock == null) return NotFound();
            return Ok(stock);
        }

        // PUT: api/pharmacist/medicine-stock/{id}
        [HttpPut("{id:int}")]
        public IActionResult Update(int id, [FromBody] MedicineStock stock)
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });

            stock.StockId = id;
            stock.BatchNumber = stock.BatchNumber?.Trim();

            // Load the existing row to validate against its stored values.
            var existing = _medicineStockService.GetMedicineStockById(stock.StockId);
            if (existing == null) return NotFound();

            // Batch number must remain unique per medicine (excluding this row).
            if (stock.MedicineId > 0 && !string.IsNullOrWhiteSpace(stock.BatchNumber)
                && _medicineStockService.BatchExists(stock.MedicineId, stock.BatchNumber, stock.StockId))
            {
                ModelState.AddModelError(nameof(stock.BatchNumber), "This batch number already exists for the selected medicine.");
            }

            // Purchase price may not have more than 2 decimal places.
            if (stock.PurchasePrice.HasValue && HasMoreThanTwoDecimals(stock.PurchasePrice.Value))
            {
                ModelState.AddModelError(nameof(stock.PurchasePrice), "Purchase price cannot have more than 2 decimal places.");
            }

            // Expiry must stay after the batch's recorded purchase date.
            if (stock.ExpiryDate != default && existing.PurchaseDate.HasValue
                && stock.ExpiryDate.Date <= existing.PurchaseDate.Value.Date)
            {
                ModelState.AddModelError(nameof(stock.ExpiryDate), "Expiry date must be after the purchase date.");
            }

            // You may keep an already-past expiry, but you cannot CHANGE the expiry
            // to a new past (or today) date.
            if (stock.ExpiryDate != default
                && stock.ExpiryDate.Date != existing.ExpiryDate.Date
                && stock.ExpiryDate.Date <= DateTime.Today)
            {
                ModelState.AddModelError(nameof(stock.ExpiryDate), "Expiry date cannot be changed to a past date.");
            }

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            _medicineStockService.UpdateMedicineStock(stock);
            return Ok(new { message = "Stock updated successfully.", stock });
        }

        // GET: api/pharmacist/medicine-stock/low-stock
        [HttpGet("low-stock")]
        public IActionResult LowStock()
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });
            return Ok(_medicineStockService.GetLowStockMedicines());
        }

        // GET: api/pharmacist/medicine-stock/expiring
        [HttpGet("expiring")]
        public IActionResult ExpiringMedicines()
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });
            return Ok(_medicineStockService.GetExpiringMedicines());
        }

        // GET: api/pharmacist/medicine-stock/expired
        [HttpGet("expired")]
        public IActionResult ExpiredMedicines()
        {
            if (PharmacistId == 0) return Unauthorized(new { message = "Not logged in." });
            return Ok(_medicineStockService.GetExpiredMedicines());
        }

        // True when the value carries more than 2 decimal places (e.g. 12.345).
        private static bool HasMoreThanTwoDecimals(decimal value)
            => value != decimal.Round(value, 2, MidpointRounding.AwayFromZero);
    }
}
