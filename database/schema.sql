-- =============================================================================
-- Hospital Information System - database schema
-- =============================================================================
-- This script is the SOURCE OF TRUTH for the database. EF Core only maps to
-- these tables; there are no EF migrations. To change the schema, edit this
-- file first, then the matching C# entity class, and tell the team.
--
-- The app runs this script (then seed.sql) by itself on first start, when the
-- tables don't exist yet (Data/DatabaseInitializer.cs). After changing it,
-- run `dotnet run -- --reset-db` to apply it.
--
-- Re-runnable: it DROPS every table and recreates it, so all data is lost.
-- seed.sql must run afterwards to get sample data back. You can also run both
-- by hand in pgAdmin or psql.
--
-- Tables
--   users        Staff accounts that can log in. Passwords are stored only as
--                hashes (PasswordHasher<User>). Rows are created by the C#
--                DatabaseInitializer at app startup, not by seed.sql, because
--                the hash must be produced by the app.
--   patients     Registered patients (Phase 1).
--                - date_of_birth instead of age: age goes stale every year,
--                  a birth date never does. Age is calculated when shown.
--                - photo_path stores only the web path (e.g.
--                  /uploads/patients/<guid>.jpg). The file itself lives in
--                  wwwroot/uploads/patients/. Images don't belong in the DB.
--                - photo_path is nullable so a patient whose file is missing
--                  (e.g. seed data) shows a placeholder instead of breaking.
--   departments  Hospital departments (Phase 2).
--   doctors      Doctors, optionally linked to a department (Phase 2).
--                ON DELETE SET NULL: deleting a department keeps its doctors.
--   appointments A patient's visit with a doctor (Phase 2).
--                - ON DELETE RESTRICT on patient_id and doctor_id: a patient
--                  or doctor with appointment history can't be silently
--                  deleted; the delete fails until the history is handled.
--                - The CHECK keeps status to the three known values.
--                - The indexes support looking up appointments by date,
--                  by patient and by doctor (PostgreSQL does not index
--                  foreign key columns automatically).
--
-- NOTE: the Phase 2 tables (departments, doctors, appointments) may still
-- change once our department and workflow are chosen.
--
-- UNIQUE constraints get PostgreSQL's default names (users_email_key,
-- patients_email_key). The C# code relies on those names to detect a
-- duplicate email, so don't rename them without updating AppDbContext.
--
-- Emails in users and patients must be stored in lower case
-- (CHECK (email = lower(email))). Mail providers treat Mariam@x.com and
-- mariam@x.com as the same inbox, but UNIQUE compares exact strings, so
-- without this one person could register twice. The CHECK makes any code that
-- forgets to lower-case an email fail right away during testing instead of
-- quietly saving a bad row.
-- =============================================================================

-- Drop in reverse dependency order (children before parents).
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
);

CREATE TABLE patients (
    id             INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    full_name      VARCHAR(100) NOT NULL,
    date_of_birth  DATE         NOT NULL,
    email          VARCHAR(254) NOT NULL UNIQUE CHECK (email = lower(email)),
    phone          VARCHAR(20)  NOT NULL,
    city           VARCHAR(100),
    photo_path     VARCHAR(260),
    created_at     TIMESTAMPTZ  NOT NULL DEFAULT now()
);

CREATE TABLE departments (
    id             INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    name           VARCHAR(100) NOT NULL UNIQUE
);

CREATE TABLE doctors (
    id             INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    full_name      VARCHAR(100) NOT NULL,
    email          VARCHAR(254) NOT NULL UNIQUE,
    phone          VARCHAR(20),
    specialty      VARCHAR(100),
    department_id  INTEGER REFERENCES departments (id) ON DELETE SET NULL
);

CREATE TABLE appointments (
    id               INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    patient_id       INTEGER      NOT NULL REFERENCES patients (id) ON DELETE RESTRICT,
    doctor_id        INTEGER      NOT NULL REFERENCES doctors (id)  ON DELETE RESTRICT,
    visit_datetime   TIMESTAMPTZ  NOT NULL,
    status           VARCHAR(20)  NOT NULL DEFAULT 'booked'
                     CHECK (status IN ('booked', 'completed', 'cancelled')),
    notes            TEXT,
    created_at       TIMESTAMPTZ  NOT NULL DEFAULT now()
);

CREATE INDEX ix_appointments_visit_datetime ON appointments (visit_datetime);
CREATE INDEX ix_appointments_patient_id     ON appointments (patient_id);
CREATE INDEX ix_appointments_doctor_id      ON appointments (doctor_id);
