-- =============================================================================
-- Hospital Information System (dental clinic) - database schema
-- =============================================================================
-- This script is the SOURCE OF TRUTH for the database. EF Core only maps to
-- these tables; there are no EF migrations. To change the schema, edit this
-- file first, then the matching C# entity class in Domain/, then run
-- `dotnet run -- --reset-db`, and tell the team.
--
-- The app runs this script (then seed.sql) by itself on first start, when the
-- tables don't exist yet (Data/DatabaseInitializer.cs), and again on every
-- `dotnet run -- --reset-db`. Both scripts run in ONE transaction: if either
-- has an error, nothing changes and the app stops with the file and line.
--
-- Re-runnable: it DROPS every table and recreates it, so all data is lost.
-- seed.sql must run afterwards to get sample data back. You can also run both
-- by hand in pgAdmin or psql.
--
-- Tables
--   users          Everyone who can log in. Passwords are stored only as
--                  hashes (PasswordHasher<User>). Rows are created by the app
--                  (DatabaseInitializer, /register, /Users), never by seed.sql,
--                  because the hash must be produced by the app.
--                  - CHECK on role: only the four roles the app knows
--                    (admin, staff, doctor, patient). A typo like 'Admin'
--                    would otherwise create an account no page lets in.
--   patients       The clinic's patients.
--                  - date_of_birth instead of age: age goes stale every year,
--                    a birth date never does. Age is calculated when shown.
--                  - photo_path stores only the web path (e.g.
--                    /uploads/patients/<guid>.jpg). The file itself lives in
--                    wwwroot/uploads/patients/. Images don't belong in the DB.
--                  - photo_path is nullable so a patient whose file is missing
--                    (e.g. seed data) shows a placeholder instead of breaking.
--                  - user_id: the patient's own login account, if they have
--                    one. Nullable, because staff can register patients who
--                    never sign up. UNIQUE: one account is one patient.
--                    ON DELETE SET NULL: removing the account keeps the
--                    patient's record.
--   departments    Clinic departments (we seed only the dental department).
--   doctors        The dentists, optionally linked to a department.
--                  - department_id ON DELETE SET NULL: deleting a department
--                    keeps its doctors.
--                  - user_id: the doctor's login account (UNIQUE, SET NULL,
--                    for the same reasons as patients.user_id).
--                  - photo_path works like patients.photo_path.
--                  - calendar_id: the doctor's Google Calendar ID (step 4).
--   appointments   A booked time slot of a patient with a doctor.
--                  - patient_id ON DELETE CASCADE: deleting a patient deletes
--                    their appointments (see "Deleting patients" below).
--                  - doctor_id ON DELETE RESTRICT: a doctor with appointments
--                    can't be deleted. Doctors can't be deleted from the app.
--                  - CHECK on status and on appointment_type keeps them to the
--                    known values.
--                  - google_event_id: the matching Google Calendar event
--                    (step 4).
--                  - ck_appointments_half_hour: appointments use fixed
--                    30-minute slots, so the time must be on :00 or :30 with
--                    no seconds. EXTRACT reads the time in the session's time
--                    zone (Africa/Cairo on our machines), the same local time
--                    the app uses for clinic hours.
--                  - No double booking: two PARTIAL UNIQUE INDEXES.
--                    ux_appointments_doctor_slot is UNIQUE on
--                    (doctor_id, visit_datetime) but only for rows WHERE
--                    status = 'booked'; ux_appointments_patient_slot is the
--                    same on (patient_id, visit_datetime). A doctor (or a
--                    patient) can't have two booked appointments in the same
--                    slot, while cancelled and completed rows fall outside the
--                    WHERE, so a cancelled appointment frees its slot and
--                    stays in the history. This is a rule only the database
--                    can guarantee: if the app first checked "is the slot
--                    free?" and then inserted, two receptionists booking at
--                    the same moment could both see a free slot. The index
--                    makes the second INSERT fail, whatever the timing.
--                    The app catches that error by the index name.
--                  - The other indexes support looking up appointments by date,
--                    by patient and by doctor (PostgreSQL does not index
--                    foreign key columns automatically).
--   visits         The clinical record of a completed appointment: what was
--                  done, on which teeth, and the outcome.
--                  - patient_id CASCADE and doctor_id RESTRICT, as above.
--                  - appointment_id UNIQUE: one appointment has at most one
--                    visit record. Nullable with ON DELETE SET NULL: a visit
--                    can be recorded without an appointment (walk-in), and the
--                    clinical record survives if the appointment row goes.
--                  - stage uses the same CHECK as appointments.appointment_type.
--                  - teeth is free text in FDI numbering, e.g. '16, 17'.
--                  - Index on patient_id for a patient's history.
--   patient_files  Uploaded documents for a patient (x-rays, reports, ...).
--                  - patient_id ON DELETE CASCADE: the files belong to the
--                    patient and are meaningless without them.
--                  - uploaded_by ON DELETE SET NULL: removing the uploader's
--                    account keeps the file.
--                  - CHECK on category keeps it to the four known values.
--                  - Only the stored file name (a GUID) is kept; the file is
--                    on disk in App_Data/patient-files/, OUTSIDE wwwroot, so
--                    it can only be downloaded through the app's permission
--                    check (PatientFilesController.Download).
--                  - Index on patient_id for a patient's file list.
--   contact_messages  Messages sent through the public contact form.
--                  is_handled lets staff mark a message as dealt with.
--
-- Deleting patients
--   The project requirement asks for patients to be deleted from the
--   database, so appointments, visits and patient_files all use
--   ON DELETE CASCADE on patient_id: one DELETE on patients removes the
--   patient and everything that belongs to them. The app then deletes their
--   uploaded files from disk. A real clinic would keep medical history
--   instead, with ON DELETE RESTRICT or a "soft delete" (an is_deleted flag).
--
-- UNIQUE constraints get PostgreSQL's default names (users_email_key,
-- patients_email_key, doctors_email_key). The C# code relies on those names
-- to detect a duplicate email, so don't rename them without updating
-- AppDbContext.
--
-- Emails in users, patients, doctors and contact_messages must be stored in
-- lower case (CHECK (email = lower(email))). Mail providers treat
-- Mariam@x.com and mariam@x.com as the same inbox, but UNIQUE compares exact
-- strings, so without this one person could register twice. The CHECK makes
-- any code that forgets to lower-case an email fail right away during testing
-- instead of quietly saving a bad row.
-- =============================================================================

-- Drop in reverse dependency order (children before parents).
DROP TABLE IF EXISTS contact_messages;
DROP TABLE IF EXISTS patient_files;
DROP TABLE IF EXISTS visits;
DROP TABLE IF EXISTS appointments;
DROP TABLE IF EXISTS doctors;
DROP TABLE IF EXISTS departments;
DROP TABLE IF EXISTS patients;
DROP TABLE IF EXISTS users;

CREATE TABLE users (
    id             INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    full_name      VARCHAR(100) NOT NULL,
    email          VARCHAR(254) NOT NULL UNIQUE CHECK (email = lower(email)),
    password_hash  TEXT         NOT NULL,
    role           VARCHAR(20)  NOT NULL DEFAULT 'staff'
                   CHECK (role IN ('admin', 'staff', 'doctor', 'patient'))
);

CREATE TABLE patients (
    id             INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    full_name      VARCHAR(100) NOT NULL,
    date_of_birth  DATE         NOT NULL,
    email          VARCHAR(254) NOT NULL UNIQUE CHECK (email = lower(email)),
    phone          VARCHAR(20)  NOT NULL,
    city           VARCHAR(100),
    photo_path     VARCHAR(260),
    user_id        INTEGER      UNIQUE REFERENCES users (id) ON DELETE SET NULL,
    created_at     TIMESTAMPTZ  NOT NULL DEFAULT now()
);

CREATE TABLE departments (
    id             INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    name           VARCHAR(100) NOT NULL UNIQUE
);

CREATE TABLE doctors (
    id             INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    full_name      VARCHAR(100) NOT NULL,
    email          VARCHAR(254) NOT NULL UNIQUE CHECK (email = lower(email)),
    phone          VARCHAR(20),
    specialty      VARCHAR(100),
    department_id  INTEGER      REFERENCES departments (id) ON DELETE SET NULL,
    user_id        INTEGER      UNIQUE REFERENCES users (id) ON DELETE SET NULL,
    bio            TEXT,
    photo_path     VARCHAR(260),
    calendar_id    VARCHAR(255)
);

CREATE TABLE appointments (
    id               INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    patient_id       INTEGER      NOT NULL REFERENCES patients (id) ON DELETE CASCADE,
    doctor_id        INTEGER      NOT NULL REFERENCES doctors (id)  ON DELETE RESTRICT,
    visit_datetime   TIMESTAMPTZ  NOT NULL,
    appointment_type VARCHAR(20)  NOT NULL
                     CHECK (appointment_type IN ('consultation', 'treatment', 'follow_up')),
    status           VARCHAR(20)  NOT NULL DEFAULT 'booked'
                     CHECK (status IN ('booked', 'completed', 'cancelled')),
    notes            TEXT,
    google_event_id  VARCHAR(255),
    created_at       TIMESTAMPTZ  NOT NULL DEFAULT now(),
    CONSTRAINT ck_appointments_half_hour
        CHECK (EXTRACT(MINUTE FROM visit_datetime) IN (0, 30)
               AND EXTRACT(SECOND FROM visit_datetime) = 0)
);

-- Partial unique indexes: no double booking among BOOKED appointments only.
CREATE UNIQUE INDEX ux_appointments_doctor_slot  ON appointments (doctor_id, visit_datetime)  WHERE status = 'booked';
CREATE UNIQUE INDEX ux_appointments_patient_slot ON appointments (patient_id, visit_datetime) WHERE status = 'booked';

CREATE INDEX ix_appointments_visit_datetime ON appointments (visit_datetime);
CREATE INDEX ix_appointments_patient_id     ON appointments (patient_id);
CREATE INDEX ix_appointments_doctor_id      ON appointments (doctor_id);

CREATE TABLE visits (
    id               INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    patient_id       INTEGER      NOT NULL REFERENCES patients (id) ON DELETE CASCADE,
    doctor_id        INTEGER      NOT NULL REFERENCES doctors (id)  ON DELETE RESTRICT,
    appointment_id   INTEGER      UNIQUE REFERENCES appointments (id) ON DELETE SET NULL,
    visit_date       TIMESTAMPTZ  NOT NULL,
    stage            VARCHAR(20)  NOT NULL
                     CHECK (stage IN ('consultation', 'treatment', 'follow_up')),
    procedure        VARCHAR(150),
    teeth            VARCHAR(50),
    notes            TEXT,
    outcome          TEXT,
    created_at       TIMESTAMPTZ  NOT NULL DEFAULT now()
);

CREATE INDEX ix_visits_patient_id ON visits (patient_id);

CREATE TABLE patient_files (
    id               INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    patient_id       INTEGER      NOT NULL REFERENCES patients (id) ON DELETE CASCADE,
    uploaded_by      INTEGER      REFERENCES users (id) ON DELETE SET NULL,
    category         VARCHAR(20)  NOT NULL
                     CHECK (category IN ('xray', 'report', 'referral', 'other')),
    file_path        VARCHAR(260) NOT NULL,
    original_name    VARCHAR(255) NOT NULL,
    description      VARCHAR(255),
    uploaded_at      TIMESTAMPTZ  NOT NULL DEFAULT now()
);

CREATE INDEX ix_patient_files_patient_id ON patient_files (patient_id);

CREATE TABLE contact_messages (
    id               INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    full_name        VARCHAR(100) NOT NULL,
    email            VARCHAR(254) NOT NULL CHECK (email = lower(email)),
    phone            VARCHAR(20),
    subject          VARCHAR(150) NOT NULL,
    message          TEXT         NOT NULL,
    created_at       TIMESTAMPTZ  NOT NULL DEFAULT now(),
    is_handled       BOOLEAN      NOT NULL DEFAULT false
);
