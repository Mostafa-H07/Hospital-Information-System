using System.Security.Claims;
using HospitalInformationSystem.Calendar;
using HospitalInformationSystem.Data;
using HospitalInformationSystem.Domain;
using HospitalInformationSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HospitalInformationSystem.Controllers;

// Appointments: list, book, reschedule, cancel and complete.
// admin and staff (reception) manage all appointments. A doctor sees only their own, and can
// complete them. Patients can't open this controller (they see their appointments on /MyProfile).
//
// Times: the database stores timestamptz (UTC in C#). The clinic works in local time
// (Africa/Cairo on our machines), so forms and pages use local time and we convert with
// ToUniversalTime() / ToLocalTime().
//
// Google Calendar (one-way, step 4): booking creates an event in the doctor's calendar,
// rescheduling moves it, cancelling deletes it. Always the database FIRST, the calendar second:
// if Google fails, the change is still saved and the user sees a yellow warning instead.
[Authorize(Roles = "admin,staff,doctor")]
// Private page: tell the browser not to keep a copy (Cache-Control: no-store), so pressing Back
// after logging out asks the server again and gets the login page instead of the old page.
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AppointmentsController : Controller
{
    private readonly AppDbContext _db;
    private readonly GoogleCalendarSync _calendar;

    public AppointmentsController(AppDbContext db, GoogleCalendarSync calendar)
    {
        _db = db;
        _calendar = calendar;
    }

    // GET /Appointments?from=2026-12-01&to=2026-12-31&doctor=Dina&status=booked&type=treatment&page=1&pageSize=10
    // "doctor" is text typed in the filter (with a <datalist> of the doctors' names as suggestions):
    // it matches every doctor whose name contains it, so "Dina" or the full name both work.
    [HttpGet]
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, string? doctor, string? status, string? type,
        int page = 1, string? pageSize = null, CancellationToken cancellationToken = default)
    {
        // Default view (no query string at all, e.g. the menu link): from today onwards.
        // Once the filter form is used, an empty "from" means "all dates".
        if (Request.Query.Count == 0)
        {
            from = DateOnly.FromDateTime(DateTime.Today);
        }
        var size = Paging.ParsePageSize(pageSize); // clamped to 1..100, see Paging
        doctor = string.IsNullOrWhiteSpace(doctor) ? null : doctor.Trim();
        // Unknown values are ignored instead of causing an error.
        if (!AppointmentListViewModel.Statuses.Contains(status)) status = null;
        if (!AppointmentInput.Types.Contains(type)) type = null;

        var isDoctor = User.IsInRole("doctor");
        int? ownDoctorId = null;
        if (isDoctor)
        {
            // A doctor always sees only their own appointments, whatever the URL says.
            // (-1 matches nothing if the account isn't linked to a doctor row.)
            ownDoctorId = await CurrentDoctorIdAsync(cancellationToken) ?? -1;
            doctor = null;
        }

        // Build the query step by step; EF turns it into one SELECT ... WHERE ... at the end.
        IQueryable<Appointment> query = _db.Appointments;
        if (from != null)
        {
            var fromUtc = LocalDateToUtc(from.Value);
            query = query.Where(a => a.VisitDatetime >= fromUtc);
        }
        if (to != null)
        {
            var toUtc = LocalDateToUtc(to.Value.AddDays(1)); // "to" includes the whole day
            query = query.Where(a => a.VisitDatetime < toUtc);
        }
        if (ownDoctorId != null) query = query.Where(a => a.DoctorId == ownDoctorId);
        if (doctor != null)
        {
            // ToLower + Contains becomes  lower(d.full_name) LIKE '%' || lower(@doctor) || '%'  in SQL.
            var search = doctor.ToLower();
            query = query.Where(a => a.Doctor.FullName.ToLower().Contains(search));
        }
        if (status != null) query = query.Where(a => a.Status == status);
        if (type != null) query = query.Where(a => a.AppointmentType == type);

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)size));
        page = Math.Clamp(page, 1, totalPages);

        var appointments = await query
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
            .OrderBy(a => a.VisitDatetime).ThenBy(a => a.Id)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(cancellationToken);

        return View(new AppointmentListViewModel
        {
            From = from,
            To = to,
            Doctor = doctor,
            Status = status,
            Type = type,
            Appointments = appointments,
            Page = page,
            PageSize = size,
            TotalPages = totalPages,
            TotalCount = totalCount,
            ShowDoctorFilter = !isDoctor,
            CalendarEnabled = _calendar.IsEnabled,
            Doctors = isDoctor ? [] : await _db.Doctors.OrderBy(d => d.FullName).ToListAsync(cancellationToken),
        });
    }

    // GET /Appointments/Create?patientId=5&doctorId=2&type=treatment   (all three optional, for prefilling)
    [HttpGet]
    [Authorize(Roles = "admin,staff")]
    public async Task<IActionResult> Create(int? patientId, int? doctorId, string? type, CancellationToken cancellationToken)
    {
        var input = new AppointmentInput
        {
            DoctorId = doctorId,
            AppointmentType = AppointmentInput.Types.Contains(type) ? type! : "consultation",
        };
        // Prefilled patient: shown as read-only text (with a hidden PatientId), if they exist.
        var patient = patientId == null ? null : await _db.Patients.FindAsync([patientId], cancellationToken);
        if (patient != null)
        {
            input.PatientId = patient.Id;
            input.PatientName = patient.FullName;
        }
        await FillListsAsync(input, cancellationToken);
        return View(input);
    }

    // POST /Appointments/Create
    [HttpPost]
    [Authorize(Roles = "admin,staff")]
    public async Task<IActionResult> Create(AppointmentInput input, CancellationToken cancellationToken)
    {
        if (!AppointmentInput.Types.Contains(input.AppointmentType))
        {
            ModelState.AddModelError(nameof(AppointmentInput.AppointmentType), "Choose a type from the list.");
        }
        // Which patient? From the search box if something was typed there, otherwise from the
        // hidden PatientId of a prefilled form. Either way the id is checked against the database:
        // the browser's suggestions are only a convenience, never trusted.
        if (!string.IsNullOrWhiteSpace(input.PatientSearch))
        {
            input.PatientId = PatientIdFromSearch(input.PatientSearch);
            if (input.PatientId == null)
            {
                ModelState.AddModelError(nameof(AppointmentInput.PatientSearch), "Choose a patient from the suggestions.");
            }
        }
        else if (input.PatientId == null)
        {
            ModelState.AddModelError(nameof(AppointmentInput.PatientSearch), "Choose a patient.");
        }
        var patient = input.PatientId == null ? null : await _db.Patients.FindAsync([input.PatientId], cancellationToken);
        if (input.PatientId != null && patient == null)
        {
            ModelState.AddModelError(nameof(AppointmentInput.PatientSearch), "This patient doesn't exist.");
            input.PatientId = null;
        }
        input.PatientName = patient?.FullName;
        var doctor = input.DoctorId == null ? null : await _db.Doctors.FindAsync([input.DoctorId], cancellationToken);
        if (input.DoctorId != null && doctor == null)
        {
            ModelState.AddModelError(nameof(AppointmentInput.DoctorId), "This doctor doesn't exist.");
        }
        var slotUtc = ValidateSlot(input.Date, input.Time);

        if (!ModelState.IsValid)
        {
            await FillListsAsync(input, cancellationToken);
            return View(input);
        }

        var appointment = new Appointment
        {
            PatientId = input.PatientId!.Value,
            DoctorId = doctor!.Id,
            VisitDatetime = slotUtc!.Value,
            AppointmentType = input.AppointmentType,
            Status = "booked",
            Notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim(),
        };
        _db.Appointments.Add(appointment);

        // No "is the slot free?" query first: the partial unique indexes in schema.sql are the
        // guarantee (a check-then-insert could race with another booking). We just try, and turn
        // the index violation into a friendly message.
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (AppDbContext.IsUniqueViolation(ex, AppDbContext.DoctorSlotUnique))
        {
            ModelState.AddModelError(nameof(AppointmentInput.Time), $"{doctor.FullName} already has an appointment at that time.");
            await FillListsAsync(input, cancellationToken);
            return View(input);
        }
        catch (DbUpdateException ex) when (AppDbContext.IsUniqueViolation(ex, AppDbContext.PatientSlotUnique))
        {
            ModelState.AddModelError(nameof(AppointmentInput.Time), "This patient already has an appointment at that time.");
            await FillListsAsync(input, cancellationToken);
            return View(input);
        }

        // STEP 4: calendar sync (create / update / delete event)   -> create the event for this booking
        // The booking is saved; now mirror it in the doctor's calendar.
        var when = appointment.VisitDatetime.ToLocalTime().ToString("ddd d MMM yyyy, HH:mm");
        if (await CreateCalendarEventAsync(appointment, doctor, patient!))
        {
            TempData["Status"] = $"Appointment booked for {when}.";
        }
        else
        {
            TempData["Warning"] = $"Appointment booked for {when}, but the doctor's Google Calendar couldn't be updated.";
        }
        return RedirectToAction("Details", "Patients", new { id = appointment.PatientId });
    }

    // GET /Appointments/Reschedule/5
    [HttpGet]
    [Authorize(Roles = "admin,staff")]
    public async Task<IActionResult> Reschedule(int id, CancellationToken cancellationToken)
    {
        var appointment = await LoadAppointmentAsync(id, cancellationToken);
        if (appointment == null)
        {
            return NotFound();
        }
        if (appointment.Status != "booked")
        {
            TempData["Error"] = "Only booked appointments can be rescheduled.";
            return RedirectToAction(nameof(Index));
        }

        var local = appointment.VisitDatetime.ToLocalTime();
        return View(new RescheduleInput
        {
            Date = DateOnly.FromDateTime(local),
            Time = local.ToString("HH:mm"),
            Appointment = appointment,
        });
    }

    // POST /Appointments/Reschedule/5
    // Only the date and time change. To change the doctor, cancel and book again: in step 4 each
    // appointment is one event in its doctor's Google Calendar, so a new time is a simple event
    // update, while a new doctor would mean moving the event to another calendar.
    [HttpPost]
    [Authorize(Roles = "admin,staff")]
    public async Task<IActionResult> Reschedule(int id, RescheduleInput input, CancellationToken cancellationToken)
    {
        var appointment = await LoadAppointmentAsync(id, cancellationToken);
        if (appointment == null)
        {
            return NotFound();
        }
        if (appointment.Status != "booked")
        {
            TempData["Error"] = "Only booked appointments can be rescheduled.";
            return RedirectToAction(nameof(Index));
        }
        input.Appointment = appointment;

        var slotUtc = ValidateSlot(input.Date, input.Time);
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        appointment.VisitDatetime = slotUtc!.Value;
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (AppDbContext.IsUniqueViolation(ex, AppDbContext.DoctorSlotUnique))
        {
            ModelState.AddModelError(nameof(RescheduleInput.Time), $"{appointment.Doctor.FullName} already has an appointment at that time.");
            return View(input);
        }
        catch (DbUpdateException ex) when (AppDbContext.IsUniqueViolation(ex, AppDbContext.PatientSlotUnique))
        {
            ModelState.AddModelError(nameof(RescheduleInput.Time), "This patient already has an appointment at that time.");
            return View(input);
        }

        // STEP 4: calendar sync (create / update / delete event)   -> update the event's time
        // Move the existing event. If there is none (an earlier sync failed), create it now.
        bool synced;
        if (appointment.GoogleEventId == null)
        {
            synced = await CreateCalendarEventAsync(appointment, appointment.Doctor, appointment.Patient);
        }
        else
        {
            synced = !_calendar.IsEnabled || appointment.Doctor.CalendarId == null
                || await _calendar.UpdateEventAsync(appointment.Doctor.CalendarId, appointment.GoogleEventId, appointment.VisitDatetime);
        }

        var when = appointment.VisitDatetime.ToLocalTime().ToString("ddd d MMM yyyy, HH:mm");
        if (synced)
        {
            TempData["Status"] = $"Appointment moved to {when}.";
        }
        else
        {
            TempData["Warning"] = $"Appointment moved to {when}, but the doctor's Google Calendar couldn't be updated.";
        }
        return RedirectToAction("Details", "Patients", new { id = appointment.PatientId });
    }

    // POST /Appointments/Cancel/5   (form field "returnUrl" = the page to go back to)
    // Sets the status to cancelled. The row is never deleted: cancelled appointments are part of
    // the patient's history and of the statistics. A cancelled row no longer blocks its slot,
    // because the double-booking indexes only cover status = 'booked'.
    [HttpPost]
    [Authorize(Roles = "admin,staff")]
    public async Task<IActionResult> Cancel(int id, string? returnUrl, CancellationToken cancellationToken)
    {
        var appointment = await LoadAppointmentAsync(id, cancellationToken);
        if (appointment == null)
        {
            return NotFound();
        }

        if (appointment.Status != "booked")
        {
            TempData["Error"] = "Only booked appointments can be cancelled.";
        }
        else
        {
            appointment.Status = "cancelled";
            await _db.SaveChangesAsync(cancellationToken);

            // STEP 4: calendar sync (create / update / delete event)   -> delete the event
            // The cancellation is saved; now remove the event. Only when Google confirms it is gone
            // do we clear google_event_id, so a failed delete can still be retried later.
            var synced = true;
            if (_calendar.IsEnabled && appointment.GoogleEventId != null && appointment.Doctor.CalendarId != null)
            {
                synced = await _calendar.DeleteEventAsync(appointment.Doctor.CalendarId, appointment.GoogleEventId);
                if (synced)
                {
                    appointment.GoogleEventId = null;
                    // CancellationToken.None: the event is already gone in Google, so this must be saved
                    // even if the user has closed the page in the meantime.
                    await _db.SaveChangesAsync(CancellationToken.None);
                }
            }

            if (synced)
            {
                TempData["Status"] = "Appointment cancelled.";
            }
            else
            {
                TempData["Warning"] = "Appointment cancelled, but the doctor's Google Calendar couldn't be updated.";
            }
        }

        // Only follow returnUrl if it points inside this site.
        if (Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return RedirectToAction(nameof(Index));
    }

    // GET /Appointments/Complete/5   (admin, staff, or the doctor who owns the appointment)
    [HttpGet]
    public async Task<IActionResult> Complete(int id, CancellationToken cancellationToken)
    {
        var appointment = await LoadAppointmentAsync(id, cancellationToken);
        if (appointment == null)
        {
            return NotFound();
        }
        if (!await MayCompleteAsync(appointment, cancellationToken))
        {
            return Forbid(); // the cookie handler shows the access-denied page
        }
        var problem = CompleteProblem(appointment);
        if (problem != null)
        {
            TempData["Error"] = problem;
            return RedirectToAction(nameof(Index));
        }

        return View(new CompleteAppointmentInput { Appointment = appointment });
    }

    // POST /Appointments/Complete/5
    [HttpPost]
    public async Task<IActionResult> Complete(int id, CompleteAppointmentInput input, CancellationToken cancellationToken)
    {
        var appointment = await LoadAppointmentAsync(id, cancellationToken);
        if (appointment == null)
        {
            return NotFound();
        }
        if (!await MayCompleteAsync(appointment, cancellationToken))
        {
            return Forbid();
        }
        var problem = CompleteProblem(appointment);
        if (problem != null)
        {
            TempData["Error"] = problem;
            return RedirectToAction(nameof(Index));
        }
        input.Appointment = appointment;

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        // Google Calendar: completing leaves the event alone. The appointment did happen at that
        // time, so the event stays as a record, and the requirement only covers booking,
        // rescheduling and cancelling.
        //
        // Two changes that belong together: the appointment becomes "completed" AND its visit
        // record is inserted. They must happen together or not at all: a completed appointment
        // without a visit (or a visit for an appointment that still says "booked") would be
        // inconsistent. EF sends everything in ONE SaveChanges inside one database transaction
        // (UPDATE appointments ...; INSERT INTO visits ...; COMMIT), so if the INSERT fails,
        // the UPDATE is rolled back too.
        appointment.Status = "completed";
        _db.Visits.Add(new Visit
        {
            PatientId = appointment.PatientId,
            DoctorId = appointment.DoctorId,
            AppointmentId = appointment.Id,
            VisitDate = appointment.VisitDatetime,
            Stage = appointment.AppointmentType,
            Procedure = input.Procedure.Trim(),
            Teeth = string.IsNullOrWhiteSpace(input.Teeth) ? null : input.Teeth.Trim(),
            Notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim(),
            Outcome = string.IsNullOrWhiteSpace(input.Outcome) ? null : input.Outcome.Trim(),
        });

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (AppDbContext.IsUniqueViolation(ex, AppDbContext.VisitsAppointmentUnique))
        {
            // Someone else completed it at the same moment (visits.appointment_id is UNIQUE).
            TempData["Error"] = "This appointment has already been completed.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Status"] = "Visit recorded.";

        // The next step of the dental journey: consultation -> treatment -> follow-up.
        // Reception (admin/staff) gets a link to Create, prefilled with the same patient and doctor.
        var nextType = appointment.AppointmentType switch
        {
            "consultation" => "treatment",
            "treatment" => "follow_up",
            _ => null,
        };
        if (nextType != null && (User.IsInRole("admin") || User.IsInRole("staff")))
        {
            TempData["NextStepUrl"] = Url.Action(nameof(Create),
                new { patientId = appointment.PatientId, doctorId = appointment.DoctorId, type = nextType });
            TempData["NextStepText"] = nextType == "treatment" ? "Book treatment" : "Book follow-up";
        }
        else if (nextType != null)
        {
            TempData["Status"] = $"Visit recorded. Reception can book the {nextType.Replace('_', '-')} from the patient's profile.";
        }

        return RedirectToAction("Details", "Patients", new { id = appointment.PatientId });
    }

    // POST /Appointments/SyncCalendar/5   (form field "returnUrl" = the page to go back to)
    // Retries creating the Google event of a booked, future appointment that has none because an
    // earlier sync failed (the list shows "Not in calendar" and this button on such rows).
    [HttpPost]
    [Authorize(Roles = "admin,staff")]
    public async Task<IActionResult> SyncCalendar(int id, string? returnUrl, CancellationToken cancellationToken)
    {
        var appointment = await LoadAppointmentAsync(id, cancellationToken);
        if (appointment == null)
        {
            return NotFound();
        }

        if (!AppointmentListViewModel.IsMissingFromCalendar(appointment, _calendar.IsEnabled))
        {
            TempData["Error"] = "Only a booked, future appointment that isn't in the doctor's Google Calendar yet can be synced.";
        }
        else if (await CreateCalendarEventAsync(appointment, appointment.Doctor, appointment.Patient))
        {
            TempData["Status"] = $"Added to {appointment.Doctor.FullName}'s Google Calendar.";
        }
        else
        {
            TempData["Warning"] = "The doctor's Google Calendar still couldn't be updated. Try again later.";
        }

        if (Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return RedirectToAction(nameof(Index));
    }

    // Creates the Google event for a booked appointment and stores its id in google_event_id.
    // Call it AFTER the appointment is saved. Returns false only when sync is on and Google failed;
    // true when it worked or there was nothing to do (sync off, or the doctor has no calendar).
    private async Task<bool> CreateCalendarEventAsync(Appointment appointment, Doctor doctor, Patient patient)
    {
        if (!_calendar.IsEnabled || doctor.CalendarId == null)
        {
            return true;
        }

        var eventId = await _calendar.CreateEventAsync(doctor.CalendarId, new CalendarAppointment(
            appointment.Id, patient.Id, patient.FullName, appointment.AppointmentType, appointment.VisitDatetime, appointment.Notes));
        if (eventId == null)
        {
            return false; // google_event_id stays NULL, so "Sync to calendar" can retry
        }

        appointment.GoogleEventId = eventId;
        // CancellationToken.None: the event now exists in Google, so its id must be saved even if
        // the user has closed the page (otherwise a retry would create a second event).
        await _db.SaveChangesAsync(CancellationToken.None);
        return true;
    }

    // Reads the patient id from a datalist suggestion such as "Fatma Ali Ibrahim (#2, 1992-07-22)".
    // Returns null if the text has no "(#number" in it (e.g. a name typed without picking a suggestion).
    private static int? PatientIdFromSearch(string text)
    {
        var match = System.Text.RegularExpressions.Regex.Match(text, @"\(#(\d+)");
        return match.Success && int.TryParse(match.Groups[1].Value, out var id) ? id : null;
    }

    // Checks the date and time of a booking or reschedule. Adds errors to ModelState and returns
    // the slot in UTC (for the database), or null if it isn't valid.
    private DateTime? ValidateSlot(DateOnly? date, string? time)
    {
        if (date == null || time == null)
        {
            return null; // [Required] already added the message
        }
        // Clinic hours and 30-minute slots: only the times offered in the drop-down.
        if (!AppointmentInput.TimeSlots.Contains(time))
        {
            ModelState.AddModelError("Time", "Choose a time between 09:00 and 16:30, on the hour or half hour.");
            return null;
        }

        var local = DateTime.SpecifyKind(date.Value.ToDateTime(TimeOnly.ParseExact(time, "HH:mm")), DateTimeKind.Local);
        if (local <= DateTime.Now)
        {
            ModelState.AddModelError("Date", "The appointment must be in the future.");
            return null;
        }
        return local.ToUniversalTime();
    }

    // Admin and staff may complete any appointment; a doctor only their own. Ownership goes
    // through doctors.user_id: the appointment's doctor must be linked to the logged-in user.
    private async Task<bool> MayCompleteAsync(Appointment appointment, CancellationToken cancellationToken)
    {
        if (User.IsInRole("admin") || User.IsInRole("staff"))
        {
            return true;
        }
        return appointment.DoctorId == await CurrentDoctorIdAsync(cancellationToken);
    }

    // Why an appointment can't be completed (yet), or null if it can.
    // It must still be booked, and its start time must have come: a visit is recorded when the
    // patient is in the chair, so completing is allowed from the appointment's start time on,
    // never for an appointment that is still in the future.
    private static string? CompleteProblem(Appointment appointment)
    {
        if (appointment.Status != "booked")
        {
            return "Only booked appointments can be completed.";
        }
        if (appointment.VisitDatetime > DateTime.UtcNow)
        {
            return "This appointment hasn't started yet. It can be completed from its start time.";
        }
        return null;
    }

    // The doctors.id linked to the logged-in user (through doctors.user_id), or null.
    private async Task<int?> CurrentDoctorIdAsync(CancellationToken cancellationToken)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return await _db.Doctors
            .Where(d => d.UserId == userId)
            .Select(d => (int?)d.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<Appointment?> LoadAppointmentAsync(int id, CancellationToken cancellationToken)
    {
        return await _db.Appointments
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
            .SingleOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    private async Task FillListsAsync(AppointmentInput input, CancellationToken cancellationToken)
    {
        input.Patients = await _db.Patients.OrderBy(p => p.FullName).ToListAsync(cancellationToken);
        input.Doctors = await _db.Doctors.OrderBy(d => d.FullName).ToListAsync(cancellationToken);
    }

    // Midnight at the start of a local date, as UTC for comparing with visit_datetime.
    private static DateTime LocalDateToUtc(DateOnly date)
    {
        return DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Local).ToUniversalTime();
    }
}
