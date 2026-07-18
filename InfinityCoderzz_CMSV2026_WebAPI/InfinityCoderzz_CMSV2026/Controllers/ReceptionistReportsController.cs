using InfinityCoderzzz_CMSV2026.Services;
using Microsoft.AspNetCore.Mvc;

namespace InfinityCoderzzz_CMSV2026.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReceptionistReportsController : ControllerBase
    {
        private readonly IPatientService _patientService;
        private readonly IAppointmentService _appointmentService;
        private readonly IBillService _billService;

        public ReceptionistReportsController(
            IPatientService patientService,
            IAppointmentService appointmentService,
            IBillService billService)
        {
            _patientService = patientService;
            _appointmentService = appointmentService;
            _billService = billService;
        }

        // GET: api/receptionistreports?reportType=&fromDate=&toDate=&doctorId=&departmentId=
        [HttpGet]
        public IActionResult Get(
            string? reportType,
            DateTime? fromDate,
            DateTime? toDate,
            int? doctorId,
            int? departmentId)
        {
            reportType = string.IsNullOrWhiteSpace(reportType)
                ? "Appointment"
                : reportType;

            DateTime startDate = fromDate ?? DateTime.Today;
            DateTime endDate = toDate ?? DateTime.Today;

            var doctors = _appointmentService.GetAllActiveDoctors();

            var departments = doctors
                .Where(d => !string.IsNullOrWhiteSpace(d.DepartmentName))
                .GroupBy(d => new { d.DepartmentId, d.DepartmentName })
                .Select(g => g.Key)
                .ToList();

            var appointments = _appointmentService.GetAppointmentsByFilter(
                departmentId,
                doctorId,
                null,
                startDate,
                endDate);

            var patients = _patientService.GetAllPatients()
                .Where(p =>
                    p.RegistrationDate.HasValue &&
                    p.RegistrationDate.Value.Date >= startDate.Date &&
                    p.RegistrationDate.Value.Date <= endDate.Date)
                .ToList();

            var bills = _billService.GetAllBills()
                .Where(b =>
                    b.BillDate.HasValue &&
                    b.BillDate.Value.Date >= startDate.Date &&
                    b.BillDate.Value.Date <= endDate.Date)
                .ToList();

            return Ok(new
            {
                reportType,
                fromDate = startDate.ToString("yyyy-MM-dd"),
                toDate = endDate.ToString("yyyy-MM-dd"),
                doctorId,
                departmentId,
                doctors,
                departments,
                appointments,
                patients,
                bills,
                summary = new
                {
                    totalAppointments = appointments.Count,
                    completedAppointments = appointments.Count(a => a.Status == "Completed"),
                    pendingAppointments = appointments.Count(a => a.Status == "Scheduled"),
                    cancelledAppointments = appointments.Count(a => a.Status == "Cancelled"),
                    totalRegistrations = patients.Count,
                    totalCollection = bills.Where(b => b.Status == "Paid").Sum(b => b.TotalAmount),
                    pendingCollection = bills.Where(b => b.Status != "Paid").Sum(b => b.TotalAmount)
                }
            });
        }
    }
}
