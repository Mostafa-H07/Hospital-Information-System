using HospitalInformationSystem.Data;
using HospitalInformationSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HospitalInformationSystem.Controllers;

// Admin statistics.
//
// Why raw SQL here, when the rest of the app uses LINQ? These are reports: GROUP BY, COUNT(*)
// FILTER, generate_series and date_trunc read much more clearly in SQL than in LINQ, and this is
// a database course, so the SQL itself is worth showing. Database.SqlQuery<T>($"...") takes an
// interpolated string: every {value} becomes a real SQL parameter (@p0, @p1...), never text
// pasted into the query, so there is no SQL injection. The column aliases are snake_case so EF
// can map them onto the record properties (total_patients -> TotalPatients).
[Authorize(Roles = "admin")]
// Private page: tell the browser not to keep a copy (Cache-Control: no-store), so pressing Back
// after logging out asks the server again and gets the login page instead of the old page.
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class DashboardController : Controller
{
    // How many months back the monthly charts go: this month plus the 5 before it = 6 months.
    private const int MonthsBack = 5;
    private const int TopProcedureCount = 5;

    private readonly AppDbContext _db;

    public DashboardController(AppDbContext db)
    {
        _db = db;
    }

    // GET /Dashboard
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        // 1. Headline numbers: five scalar sub-queries in one row.
        //    current_date is today in the database's time zone; comparing a timestamptz with a
        //    date compares it with that date at midnight.
        var headline = (await _db.Database.SqlQuery<HeadlineNumbers>($"""
            SELECT
                (SELECT count(*) FROM patients)::int AS total_patients,
                (SELECT count(*) FROM doctors)::int AS total_doctors,
                (SELECT count(*) FROM appointments
                  WHERE visit_datetime >= current_date AND visit_datetime < current_date + 1)::int AS appointments_today,
                (SELECT count(*) FROM appointments
                  WHERE status = 'booked' AND visit_datetime >= now())::int AS upcoming_booked,
                (SELECT count(*) FROM contact_messages WHERE NOT is_handled)::int AS unhandled_messages
            """).ToListAsync(cancellationToken))[0];

        // 2. Appointments by status.
        var byStatus = await _db.Database.SqlQuery<LabelCount>($"""
            SELECT status AS label, count(*)::int AS total
            FROM appointments
            GROUP BY status
            ORDER BY status
            """).ToListAsync(cancellationToken);

        // 3. Completed visits per month for the last 6 months, including months with none.
        //    generate_series makes one row per month (even if nothing happened), and the LEFT JOIN
        //    keeps those rows when no visit matches: count(v.id) is then 0. date_trunc('month', ...)
        //    cuts each visit date back to the first of its month, so it can match the series.
        var visitsByMonth = await _db.Database.SqlQuery<MonthCount>($"""
            SELECT m.month_start::date AS month, count(v.id)::int AS total
            FROM generate_series(
                     date_trunc('month', current_date) - make_interval(months => {MonthsBack}),
                     date_trunc('month', current_date),
                     interval '1 month') AS m(month_start)
            LEFT JOIN visits v ON date_trunc('month', v.visit_date) = m.month_start
            GROUP BY m.month_start
            ORDER BY m.month_start
            """).ToListAsync(cancellationToken);

        // 4. Appointments per doctor. COUNT(*) FILTER (WHERE ...) counts only the rows that match,
        //    so one pass over the appointments gives all the columns. LEFT JOIN keeps a doctor who
        //    has no appointments yet (count(a.id) = 0).
        var perDoctor = await _db.Database.SqlQuery<DoctorStats>($"""
            SELECT d.full_name AS doctor_name,
                   count(a.id)::int AS total,
                   count(*) FILTER (WHERE a.status = 'completed')::int AS completed,
                   count(*) FILTER (WHERE a.status = 'cancelled')::int AS cancelled,
                   count(*) FILTER (WHERE a.status = 'booked')::int AS booked
            FROM doctors d
            LEFT JOIN appointments a ON a.doctor_id = d.id
            GROUP BY d.id, d.full_name
            ORDER BY total DESC, d.full_name
            """).ToListAsync(cancellationToken);

        // 5. Appointments by type, in workflow order.
        var byType = await _db.Database.SqlQuery<LabelCount>($"""
            SELECT appointment_type AS label, count(*)::int AS total
            FROM appointments
            GROUP BY appointment_type
            ORDER BY CASE appointment_type WHEN 'consultation' THEN 1 WHEN 'treatment' THEN 2 ELSE 3 END
            """).ToListAsync(cancellationToken);

        // 6. The most common procedures recorded in visits.
        var topProcedures = await _db.Database.SqlQuery<LabelCount>($"""
            SELECT procedure AS label, count(*)::int AS total
            FROM visits
            WHERE procedure IS NOT NULL
            GROUP BY procedure
            ORDER BY total DESC, procedure
            LIMIT {TopProcedureCount}
            """).ToListAsync(cancellationToken);

        // 7. New patients per month for the last 6 months (same month series as query 3).
        var newPatients = await _db.Database.SqlQuery<MonthCount>($"""
            SELECT m.month_start::date AS month, count(p.id)::int AS total
            FROM generate_series(
                     date_trunc('month', current_date) - make_interval(months => {MonthsBack}),
                     date_trunc('month', current_date),
                     interval '1 month') AS m(month_start)
            LEFT JOIN patients p ON date_trunc('month', p.created_at) = m.month_start
            GROUP BY m.month_start
            ORDER BY m.month_start
            """).ToListAsync(cancellationToken);

        return View(new DashboardViewModel
        {
            Headline = headline,
            ByStatus = byStatus,
            VisitsByMonth = visitsByMonth.Select(m => new LabelCount(m.Month.ToString("MMM yyyy"), m.Total)).ToList(),
            PerDoctor = perDoctor,
            ByType = byType.Select(t => t with { Label = t.Label.Replace('_', '-') }).ToList(),
            TopProcedures = topProcedures,
            NewPatientsByMonth = newPatients.Select(m => new LabelCount(m.Month.ToString("MMM yyyy"), m.Total)).ToList(),
        });
    }
}
