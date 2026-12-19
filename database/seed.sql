-- =============================================================================
-- Hospital Information System (dental clinic) - sample data
-- =============================================================================
-- Runs AFTER schema.sql (the app runs both on first start, or with
-- `dotnet run -- --reset-db`; you can also run them by hand). All data is fictional.
--   - 50 patients (5 pages at 10 per page), registered (created_at) over the
--     last 7 months for the dashboard chart. photo_path is NULL for all of
--     them, so the list shows the no-photo placeholder. The first patient's
--     email is patient@hospital.test: the app links the demo patient login to
--     them by that email.
--   - 1 department (Dentistry) and 4 dentists. Their emails (dr.dina@..., ...)
--     are the emails of their login accounts, which the app creates and links.
--     calendar_id stays NULL until step 4 (Google Calendar).
--   - 125 appointments over the last 6 months and the next 3 weeks:
--     92 completed, 8 cancelled (past), 20 booked (future), and 5 booked but
--     already started (earlier today at 09:00 and 09:30, yesterday and the day
--     before, across all four dentists): they are waiting to be completed, so
--     "Complete" can be shown on seeded data;
--     40 consultations, 54 treatments, 31 follow-ups.
--     Dates are written relative to CURRENT_DATE, so the data always looks
--     current after a reset. Every time is on a 30-minute slot between 09:00
--     and 16:30, and no doctor or patient has two appointments in one slot
--     (schema.sql enforces both). Several patients have a full journey:
--     consultation -> treatment -> follow-up.
--   - One visits row (the clinical record) for every completed appointment.
--   - 5 contact messages, 2 of them handled.
--   - No users and no user_id links: the login accounts are created by
--     Data/DatabaseInitializer.cs when the app starts, because the password
--     hashes must come from the app.
-- =============================================================================

INSERT INTO patients (full_name, date_of_birth, email, phone, city) VALUES
('Ahmed Mohamed Hassan',     '1985-03-14', 'patient@hospital.test',         '+20 10 1234 5678', 'Cairo'),
('Fatma Ali Ibrahim',        '1992-07-22', 'fatma.ibrahim@example.com',     '+20 11 2345 6789', 'Giza'),
('Mohamed Mahmoud Saleh',    '1978-11-05', 'mohamed.saleh@example.com',     '+20 12 3456 7890', 'Alexandria'),
('Nour El-Din Mostafa',      '2001-01-30', 'nour.mostafa@example.com',      '+20 15 4567 8901', NULL),
('Mariam Khaled Abdelrahman','1996-09-12', 'mariam.abdelrahman@example.com','+20 10 5678 9012', 'Mansoura'),
('Youssef Tarek Fawzy',      '1989-04-18', 'youssef.fawzy@example.com',     '+20 11 6789 0123', 'Tanta'),
('Salma Hany Gamal',         '2005-12-03', 'salma.gamal@example.com',       '+20 12 7890 1234', 'Cairo'),
('Omar Sherif Nabil',        '1970-06-25', 'omar.nabil@example.com',        '+20 15 8901 2345', NULL),
('Hana Ashraf Lotfy',        '1999-02-08', 'hana.lotfy@example.com',        '+20 10 9012 3456', 'Zagazig'),
('Karim Adel Shawky',        '1983-08-19', 'karim.shawky@example.com',      '+20 11 0123 4567', 'Ismailia'),
('Aya Mostafa Ragab',        '1994-10-27', 'aya.ragab@example.com',         '+20 12 1357 2468', 'Port Said'),
('Mahmoud Samir Fathy',      '1965-05-09', 'mahmoud.fathy@example.com',     '+20 15 2468 1357', 'Suez'),
('Rana Wael Ezzat',          '2010-03-16', 'rana.ezzat@example.com',        '+20 10 3579 4680', 'Cairo'),
('Hassan Ibrahim Kamel',     '1958-12-21', 'hassan.kamel@example.com',      '+20 11 4680 3579', NULL),
('Dina Magdy Soliman',       '1987-07-07', 'dina.soliman@example.com',      '+20 12 5791 6802', 'Asyut'),
('Mostafa Hesham Zaki',      '1991-01-11', 'mostafa.zaki@example.com',      '+20 15 6802 5791', 'Minya'),
('Yasmin Osama Farouk',      '2003-04-29', 'yasmin.farouk@example.com',     '+20 10 7913 8024', 'Sohag'),
('Tamer Reda Abdallah',      '1976-09-02', 'tamer.abdallah@example.com',    '+20 11 8024 7913', 'Luxor'),
('Nada Amr El-Sayed',        '1998-11-15', 'nada.elsayed@example.com',      '+20 12 9135 0246', 'Aswan'),
('Amr Khaled Morsy',         '1980-02-24', 'amr.morsy@example.com',         '+20 15 0246 9135', NULL),
('Heba Said Abdelaziz',      '1972-06-13', 'heba.abdelaziz@example.com',    '+20 10 1122 3344', 'Damanhur'),
('Ali Hamdy Mansour',        '2008-08-01', 'ali.mansour@example.com',       '+20 11 2233 4455', 'Cairo'),
('Sara Ehab Naguib',         '1993-12-19', 'sara.naguib@example.com',       '+20 12 3344 5566', 'Giza'),
('Khaled Fathy Badawy',      '1961-03-27', 'khaled.badawy@example.com',     '+20 15 4455 6677', 'Alexandria'),
('Menna Tamer Helmy',        '2000-05-05', 'menna.helmy@example.com',       '+20 10 5566 7788', NULL),
('Ibrahim Nasser Salem',     '1984-10-10', 'ibrahim.salem@example.com',     '+20 11 6677 8899', 'Faiyum'),
('Reem Hossam Eldin',        '1997-01-23', 'reem.eldin@example.com',        '+20 12 7788 9900', 'Beni Suef'),
('Sherif Mohsen Ramadan',    '1979-07-31', 'sherif.ramadan@example.com',    '+20 15 8899 0011', 'Qena'),
('Laila Yasser Hamed',       '2012-09-09', 'laila.hamed@example.com',       '+20 10 9900 1122', 'Cairo'),
('Tarek Gamal Eissa',        '1968-04-04', 'tarek.eissa@example.com',       '+20 11 1029 3847', NULL),
('Noha Raafat Shalaby',      '1990-11-28', 'noha.shalaby@example.com',      '+20 12 2938 4756', 'Mansoura'),
('Hesham Medhat Azmy',       '1974-02-17', 'hesham.azmy@example.com',       '+20 15 3847 5665', 'Tanta'),
('Malak Ahmed Shafik',       '2015-06-20', 'malak.shafik@example.com',      '+20 10 4756 6574', 'Giza'),
('Waleed Essam Saad',        '1986-08-14', 'waleed.saad@example.com',       '+20 11 5665 7483', 'Hurghada'),
('Shaimaa Fouad Hegazy',     '1995-03-03', 'shaimaa.hegazy@example.com',    '+20 12 6574 8392', NULL),
('Ayman Lotfy Barakat',      '1963-10-26', 'ayman.barakat@example.com',     '+20 15 7483 9201', 'Alexandria'),
('Habiba Karim Wahba',       '2007-01-18', 'habiba.wahba@example.com',      '+20 10 8392 0110', 'Cairo'),
('Ehab Anwar Gaber',         '1981-05-22', 'ehab.gaber@example.com',        '+20 11 9201 1029', 'Kafr El Sheikh'),
('Rania Sobhy Kandil',       '1977-12-08', 'rania.kandil@example.com',      '+20 12 1470 2581', 'Damietta'),
('Ziad Walid Hosny',         '2002-09-30', 'ziad.hosny@example.com',        '+20 15 2581 3692', NULL),
('Mona Hamed El-Masry',      '1969-07-16', 'mona.elmasry@example.com',      '+20 10 3692 4703', 'Cairo'),
('Adham Sameh Rizk',         '1993-04-12', 'adham.rizk@example.com',        '+20 11 4703 5814', 'Giza'),
('Nourhan Ayman Fekry',      '1988-01-06', 'nourhan.fekry@example.com',     '+20 12 5814 6925', 'Banha'),
('Samy Atef Wahdan',         '1955-11-11', 'samy.wahdan@example.com',       '+20 15 6925 7036', 'Port Said'),
('Jana Mohamed Elkady',      '2018-02-14', 'jana.elkady@example.com',       '+20 10 7036 8147', NULL),
('Hossam Salah Ghoneim',     '1982-06-29', 'hossam.ghoneim@example.com',    '+20 11 8147 9258', 'Zagazig'),
('Esraa Nabil Abdelhamid',   '1999-08-23', 'esraa.abdelhamid@example.com',  '+20 12 9258 0369', 'Alexandria'),
('Ramy Ezzat Tawfik',        '1975-10-17', 'ramy.tawfik@example.com',       '+20 15 0369 1470', 'Ismailia'),
('Dalia Sayed Metwally',     '1966-03-08', 'dalia.metwally@example.com',    '+20 10 1593 7531', 'Cairo'),
('Marwan Hatem Shehata',     '2004-12-25', 'marwan.shehata@example.com',    '+20 11 7531 1593', NULL);

-- Spread the registration dates (created_at) over the last 7 months, so the
-- dashboard's "new patients by month" chart has varied bars instead of one.
-- (id * 37) % 210 gives each patient a different number of days ago, 0-209.
UPDATE patients SET created_at = now() - make_interval(days => (id * 37) % 210);

INSERT INTO departments (name) VALUES
('Dentistry');

-- Look the department up by name instead of hard-coding ids, so this still
-- works if the identity values ever differ.
INSERT INTO doctors (full_name, email, phone, specialty, department_id, bio) VALUES
('Dr. Dina Abdelmalek', 'dr.dina@hospital.test',  '+20 10 3000 2001', 'General Dentistry',
    (SELECT id FROM departments WHERE name = 'Dentistry'),
    'Dr. Dina has 12 years of experience in family dentistry. She looks after check-ups, cleanings, fillings and whitening, and is known for putting nervous patients at ease.'),
('Dr. Karim Nassar',    'dr.karim@hospital.test', '+20 11 3000 2002', 'Orthodontics',
    (SELECT id FROM departments WHERE name = 'Dentistry'),
    'Dr. Karim straightens teeth for teenagers and adults with fixed braces and clear aligners. He trained in orthodontics at Cairo University.'),
('Dr. Hoda Fawzy',      'dr.hoda@hospital.test',  '+20 12 3000 2003', 'Endodontics',
    (SELECT id FROM departments WHERE name = 'Dentistry'),
    'Dr. Hoda specialises in root canal treatment and saving teeth that would otherwise be lost. She uses a dental microscope for precise, comfortable treatment.'),
('Dr. Amr Seif',        'dr.amr@hospital.test',   '+20 15 3000 2004', 'Oral Surgery',
    (SELECT id FROM departments WHERE name = 'Dentistry'),
    'Dr. Amr performs wisdom tooth removal, extractions and dental implants. He has placed more than a thousand implants.');

-- Appointments and their visit records.
-- Each row below is one appointment. The last four columns are the visit
-- record (procedure, teeth, notes, outcome), filled in only for completed
-- appointments. The rows go into a temporary table first, so that the two
-- INSERTs below can look patients and doctors up by email instead of
-- hard-coding ids, and give each completed appointment its visit row.
-- day_offset is the number of days from today (negative = in the past).
DROP TABLE IF EXISTS seed_appointments;
CREATE TEMP TABLE seed_appointments (
    patient_email    VARCHAR(254),
    doctor_email     VARCHAR(254),
    day_offset       INTEGER,
    start_time       TIME,
    appointment_type VARCHAR(20),
    status           VARCHAR(20),
    notes            TEXT,
    procedure        VARCHAR(150),
    teeth            VARCHAR(50),
    visit_notes      TEXT,
    outcome          TEXT
);

INSERT INTO seed_appointments VALUES
('menna.helmy@example.com', 'dr.hoda@hospital.test', -178, '10:30', 'follow_up', 'completed', NULL, 'Root canal review', '36', 'Tooth 36 symptom-free. X-ray shows healing.', 'Healing well. Review in 6 months.'),
('hossam.ghoneim@example.com', 'dr.amr@hospital.test', -176, '12:30', 'consultation', 'completed', 'Swelling behind the back teeth', 'Surgical assessment', '18', 'Impacted wisdom tooth 18 with repeated infections. Panoramic x-ray taken.', 'Surgical extraction planned.'),
('fatma.ibrahim@example.com', 'dr.karim@hospital.test', -175, '09:30', 'consultation', 'completed', 'Wants to straighten crooked teeth', 'Orthodontic assessment', NULL, 'Crowding in the upper and lower arches. Impressions and photos taken.', 'Fixed braces recommended. Treatment plan explained.'),
('salma.gamal@example.com', 'dr.karim@hospital.test', -174, '09:30', 'consultation', 'completed', 'Gap between front teeth', 'Orthodontic assessment', NULL, 'Mild spacing between the upper front teeth. Patient prefers clear aligners.', 'Clear aligner plan prepared.'),
('samy.wahdan@example.com', 'dr.karim@hospital.test', -171, '09:00', 'consultation', 'completed', 'Gap between front teeth', 'Orthodontic assessment', NULL, 'Mild spacing between the upper front teeth. Patient prefers clear aligners.', 'Clear aligner plan prepared.'),
('youssef.fawzy@example.com', 'dr.amr@hospital.test', -170, '15:00', 'consultation', 'completed', 'Wants to replace a missing tooth', 'Implant assessment', '46', 'Missing tooth 46. CBCT scan shows enough bone.', 'Implant placement planned.'),
('ziad.hosny@example.com', 'dr.karim@hospital.test', -168, '15:30', 'treatment', 'completed', NULL, 'Braces adjustment', NULL, 'Archwire changed and elastics replaced.', 'Good progress. Next adjustment in 4 weeks.'),
('shaimaa.hegazy@example.com', 'dr.dina@hospital.test', -165, '15:30', 'consultation', 'cancelled', 'Patient did not attend.', NULL, NULL, NULL, NULL),
('rana.ezzat@example.com', 'dr.hoda@hospital.test', -163, '15:00', 'consultation', 'completed', 'Pain when biting', 'Endodontic assessment', '15', 'Cracked tooth suspected on 15. Pulp tests done.', 'Root canal treatment planned, then a crown.'),
('dalia.metwally@example.com', 'dr.dina@hospital.test', -162, '09:00', 'treatment', 'completed', NULL, 'Fissure sealants', '16, 26, 36, 46', 'Sealants applied to the first molars.', 'Sealants intact. Review at the next check-up.'),
('jana.elkady@example.com', 'dr.dina@hospital.test', -162, '11:30', 'treatment', 'completed', NULL, 'Composite filling', '36', 'Caries removed on 36 and a composite filling placed under local anaesthetic.', 'Filling placed. Bite checked and adjusted.'),
('fatma.ibrahim@example.com', 'dr.karim@hospital.test', -160, '09:30', 'treatment', 'completed', NULL, 'Fixed braces fitting', NULL, 'Brackets bonded on both arches and the first wires placed.', 'Braces fitted. Care instructions given.'),
('tamer.abdallah@example.com', 'dr.hoda@hospital.test', -160, '10:00', 'consultation', 'completed', 'Pain when biting', 'Endodontic assessment', '25', 'Cracked tooth suspected on 25. Pulp tests done.', 'Root canal treatment planned, then a crown.'),
('salma.gamal@example.com', 'dr.amr@hospital.test', -160, '11:30', 'follow_up', 'completed', NULL, 'Post-extraction check', '38', 'Socket at 38 healing well. Stitches removed.', 'No further treatment needed.'),
('rana.ezzat@example.com', 'dr.amr@hospital.test', -160, '12:00', 'follow_up', 'completed', NULL, 'Implant healing check', '14', 'Implant at 14 stable, gum healthy.', 'Ready for the crown impression.'),
('ibrahim.salem@example.com', 'dr.karim@hospital.test', -156, '16:00', 'follow_up', 'completed', NULL, 'Aligner progress check', NULL, 'Teeth tracking well with the current aligners.', 'Next set of aligners given.'),
('ibrahim.salem@example.com', 'dr.dina@hospital.test', -154, '10:00', 'treatment', 'completed', NULL, 'Fissure sealants', '16, 26, 36, 46', 'Sealants applied to the first molars.', 'Sealants intact. Review at the next check-up.'),
('shaimaa.hegazy@example.com', 'dr.dina@hospital.test', -154, '14:00', 'follow_up', 'completed', NULL, 'Gum health review', NULL, 'Gum bleeding reduced since the scaling.', 'Healthy gums. Continue flossing daily.'),
('rania.kandil@example.com', 'dr.hoda@hospital.test', -154, '14:30', 'treatment', 'completed', NULL, 'Root canal filling', '46', 'Canals of 46 filled with gutta-percha and a temporary filling placed.', 'Treatment complete. Crown recommended.'),
('shaimaa.hegazy@example.com', 'dr.karim@hospital.test', -152, '15:00', 'treatment', 'completed', NULL, 'Clear aligner fitting', NULL, 'First aligners fitted and attachments placed.', 'Patient to change aligners every 2 weeks.'),
('marwan.shehata@example.com', 'dr.amr@hospital.test', -151, '16:30', 'treatment', 'completed', NULL, 'Wisdom tooth extraction', '28', 'Surgical removal of 28 under local anaesthetic, stitches placed.', 'Uneventful extraction. Aftercare instructions given.'),
('patient@hospital.test', 'dr.hoda@hospital.test', -150, '10:00', 'consultation', 'completed', 'Toothache, lower left', 'Endodontic assessment', '36', 'Lingering pain on 36. Periapical x-ray shows an infection at the root tip.', 'Root canal treatment advised.'),
('yasmin.farouk@example.com', 'dr.karim@hospital.test', -150, '13:30', 'treatment', 'completed', NULL, 'Braces adjustment', NULL, 'Archwire changed and elastics replaced.', 'Good progress. Next adjustment in 4 weeks.'),
('youssef.fawzy@example.com', 'dr.amr@hospital.test', -150, '15:00', 'treatment', 'completed', NULL, 'Dental implant placement', '46', 'Implant placed at 46 and a healing cap fitted.', 'Good primary stability. 3 months of healing before the crown.'),
('dina.soliman@example.com', 'dr.amr@hospital.test', -149, '09:30', 'follow_up', 'completed', NULL, 'Post-extraction check', '48', 'Socket at 48 healing well. Stitches removed.', 'No further treatment needed.'),
('reem.eldin@example.com', 'dr.karim@hospital.test', -149, '10:30', 'follow_up', 'completed', NULL, 'Aligner progress check', NULL, 'Teeth tracking well with the current aligners.', 'Next set of aligners given.'),
('ramy.tawfik@example.com', 'dr.karim@hospital.test', -148, '16:00', 'consultation', 'completed', 'Gap between front teeth', 'Orthodontic assessment', NULL, 'Mild spacing between the upper front teeth. Patient prefers clear aligners.', 'Clear aligner plan prepared.'),
('patient@hospital.test', 'dr.hoda@hospital.test', -140, '10:00', 'treatment', 'completed', 'Root canal, session 1 of 2', 'Root canal treatment', '36', 'Tooth 36 opened, canals cleaned and shaped, medicated dressing placed.', 'Pain relieved. Second session booked.'),
('khaled.badawy@example.com', 'dr.karim@hospital.test', -139, '09:30', 'consultation', 'completed', 'Wants to straighten crooked teeth', 'Orthodontic assessment', NULL, 'Crowding in the upper and lower arches. Impressions and photos taken.', 'Fixed braces recommended. Treatment plan explained.'),
('amr.morsy@example.com', 'dr.dina@hospital.test', -138, '09:30', 'treatment', 'completed', NULL, 'Composite filling', '24', 'Caries removed on 24 and a composite filling placed under local anaesthetic.', 'Filling placed. Bite checked and adjusted.'),
('shaimaa.hegazy@example.com', 'dr.dina@hospital.test', -131, '16:30', 'consultation', 'completed', 'Routine check-up', 'Dental examination', NULL, 'Routine check-up. Moderate plaque and calculus, mild gingivitis.', 'Scaling and polishing booked. Oral hygiene advice given.'),
('malak.shafik@example.com', 'dr.hoda@hospital.test', -131, '16:30', 'treatment', 'completed', NULL, 'Root canal treatment', '46', 'Tooth 46 opened, canals cleaned and shaped, medicated dressing placed.', 'Pain relieved. Second session booked.'),
('fatma.ibrahim@example.com', 'dr.karim@hospital.test', -130, '09:30', 'treatment', 'completed', NULL, 'Braces adjustment', NULL, 'Archwire changed and elastics replaced.', 'Good progress. Next adjustment in 4 weeks.'),
('nour.mostafa@example.com', 'dr.dina@hospital.test', -129, '16:00', 'treatment', 'completed', NULL, 'Fissure sealants', '16, 26, 36, 46', 'Sealants applied to the first molars.', 'Sealants intact. Review at the next check-up.'),
('patient@hospital.test', 'dr.hoda@hospital.test', -126, '10:30', 'treatment', 'completed', 'Root canal, session 2 of 2', 'Root canal filling', '36', 'Canals of 36 filled with gutta-percha and a temporary filling placed.', 'Treatment complete. Crown recommended.'),
('mohamed.saleh@example.com', 'dr.amr@hospital.test', -120, '13:00', 'consultation', 'completed', 'Swelling behind the lower left back teeth', 'Surgical assessment', '38', 'Impacted wisdom tooth 38 with repeated infections. Panoramic x-ray taken.', 'Surgical extraction planned.'),
('adham.rizk@example.com', 'dr.karim@hospital.test', -120, '13:00', 'treatment', 'completed', NULL, 'Clear aligner fitting', NULL, 'First aligners fitted and attachments placed.', 'Patient to change aligners every 2 weeks.'),
('youssef.fawzy@example.com', 'dr.amr@hospital.test', -120, '15:00', 'follow_up', 'completed', NULL, 'Implant healing check', '46', 'Implant at 46 stable, gum healthy.', 'Ready for the crown impression.'),
('esraa.abdelhamid@example.com', 'dr.karim@hospital.test', -117, '12:00', 'consultation', 'completed', 'Wants to straighten crooked teeth', 'Orthodontic assessment', NULL, 'Crowding in the upper and lower arches. Impressions and photos taken.', 'Fixed braces recommended. Treatment plan explained.'),
('amr.morsy@example.com', 'dr.karim@hospital.test', -112, '14:30', 'follow_up', 'completed', NULL, 'Aligner progress check', NULL, 'Teeth tracking well with the current aligners.', 'Next set of aligners given.'),
('mohamed.saleh@example.com', 'dr.amr@hospital.test', -110, '13:00', 'treatment', 'completed', NULL, 'Wisdom tooth extraction', '38', 'Surgical removal of 38 under local anaesthetic, stitches placed.', 'Uneventful extraction. Aftercare instructions given.'),
('reem.eldin@example.com', 'dr.dina@hospital.test', -110, '15:30', 'treatment', 'completed', NULL, 'Composite filling', '24', 'Caries removed on 24 and a composite filling placed under local anaesthetic.', 'Filling placed. Bite checked and adjusted.'),
('aya.ragab@example.com', 'dr.karim@hospital.test', -107, '10:00', 'treatment', 'completed', NULL, 'Clear aligner fitting', NULL, 'First aligners fitted and attachments placed.', 'Patient to change aligners every 2 weeks.'),
('heba.abdelaziz@example.com', 'dr.amr@hospital.test', -107, '11:00', 'treatment', 'completed', NULL, 'Dental implant placement', '14', 'Implant placed at 14 and a healing cap fitted.', 'Good primary stability. 3 months of healing before the crown.'),
('khaled.badawy@example.com', 'dr.hoda@hospital.test', -105, '16:30', 'treatment', 'cancelled', 'Patient did not attend.', NULL, NULL, NULL, NULL),
('sherif.ramadan@example.com', 'dr.amr@hospital.test', -104, '11:30', 'follow_up', 'completed', NULL, 'Post-extraction check', '48', 'Socket at 48 healing well. Stitches removed.', 'No further treatment needed.'),
('mohamed.saleh@example.com', 'dr.amr@hospital.test', -103, '13:30', 'follow_up', 'completed', NULL, 'Post-extraction check', '38', 'Socket at 38 healing well. Stitches removed.', 'No further treatment needed.'),
('fatma.ibrahim@example.com', 'dr.karim@hospital.test', -100, '09:30', 'treatment', 'completed', NULL, 'Braces adjustment', NULL, 'Archwire changed and elastics replaced.', 'Good progress. Next adjustment in 4 weeks.'),
('patient@hospital.test', 'dr.hoda@hospital.test',  -96, '11:00', 'follow_up', 'completed', NULL, 'Root canal review', '36', 'Tooth 36 symptom-free. X-ray shows the infection healing.', 'Healing well. Review in 6 months.'),
('ehab.gaber@example.com', 'dr.dina@hospital.test',  -94, '16:30', 'follow_up', 'completed', NULL, 'Filling review', '36', 'Filling on 36 checked. No sensitivity reported.', 'Satisfactory. Routine recall in 6 months.'),
('rania.kandil@example.com', 'dr.amr@hospital.test',  -93, '12:00', 'consultation', 'completed', 'Swelling behind the back teeth', 'Surgical assessment', '18', 'Impacted wisdom tooth 18 with repeated infections. Panoramic x-ray taken.', 'Surgical extraction planned.'),
('hesham.azmy@example.com', 'dr.hoda@hospital.test',  -93, '12:30', 'follow_up', 'completed', NULL, 'Root canal review', '21', 'Tooth 21 symptom-free. X-ray shows healing.', 'Healing well. Review in 6 months.'),
('mariam.abdelrahman@example.com', 'dr.dina@hospital.test',  -90, '11:30', 'consultation', 'completed', 'Routine check-up', 'Dental examination and x-rays', '14, 15', 'Full examination with bitewing x-rays. Early caries found on 14 and 15.', 'Composite fillings planned.'),
('rania.kandil@example.com', 'dr.dina@hospital.test',  -89, '15:30', 'follow_up', 'completed', NULL, 'Filling review', '14', 'Filling on 14 checked. No sensitivity reported.', 'Satisfactory. Routine recall in 6 months.'),
('marwan.shehata@example.com', 'dr.karim@hospital.test',  -87, '09:30', 'follow_up', 'completed', NULL, 'Retainer check', NULL, 'Retainers checked for fit and wear.', 'Teeth stable. Keep wearing the retainer at night.'),
('ramy.tawfik@example.com', 'dr.hoda@hospital.test',  -87, '10:00', 'consultation', 'completed', 'Pain when biting', 'Endodontic assessment', '15', 'Cracked tooth suspected on 15. Pulp tests done.', 'Root canal treatment planned, then a crown.'),
('mona.elmasry@example.com', 'dr.hoda@hospital.test',  -84, '09:30', 'consultation', 'completed', 'Pain when biting', 'Endodontic assessment', '15', 'Cracked tooth suspected on 15. Pulp tests done.', 'Root canal treatment planned, then a crown.'),
('mariam.abdelrahman@example.com', 'dr.dina@hospital.test',  -83, '11:30', 'treatment', 'completed', NULL, 'Composite filling', '14, 15', 'Caries removed on 14 and 15 and composite fillings placed under local anaesthetic.', 'Fillings placed. Bite checked and adjusted.'),
('tarek.eissa@example.com', 'dr.hoda@hospital.test',  -81, '13:00', 'consultation', 'cancelled', 'Cancelled by the patient.', NULL, NULL, NULL, NULL),
('nada.elsayed@example.com', 'dr.karim@hospital.test',  -81, '13:00', 'treatment', 'completed', NULL, 'Braces adjustment', NULL, 'Archwire changed and elastics replaced.', 'Good progress. Next adjustment in 4 weeks.'),
('adham.rizk@example.com', 'dr.amr@hospital.test',  -81, '16:00', 'follow_up', 'completed', NULL, 'Implant healing check', '24', 'Implant at 24 stable, gum healthy.', 'Ready for the crown impression.'),
('noha.shalaby@example.com', 'dr.karim@hospital.test',  -80, '09:00', 'treatment', 'completed', NULL, 'Braces adjustment', NULL, 'Archwire changed and elastics replaced.', 'Good progress. Next adjustment in 4 weeks.'),
('reem.eldin@example.com', 'dr.amr@hospital.test',  -80, '11:00', 'consultation', 'completed', 'Swelling behind the back teeth', 'Surgical assessment', '48', 'Impacted wisdom tooth 48 with repeated infections. Panoramic x-ray taken.', 'Surgical extraction planned.'),
('rania.kandil@example.com', 'dr.dina@hospital.test',  -70, '09:30', 'consultation', 'completed', 'Routine check-up', 'Dental examination and x-rays', '26', 'Full examination with bitewing x-rays. Early caries found on 26.', 'Composite fillings planned.'),
('fatma.ibrahim@example.com', 'dr.karim@hospital.test',  -70, '09:30', 'treatment', 'completed', NULL, 'Braces adjustment', NULL, 'Archwire changed and elastics replaced.', 'Good progress. Next adjustment in 4 weeks.'),
('adham.rizk@example.com', 'dr.hoda@hospital.test',  -69, '12:00', 'treatment', 'completed', NULL, 'Root canal filling', '11', 'Canals of 11 filled with gutta-percha and a temporary filling placed.', 'Treatment complete. Crown recommended.'),
('menna.helmy@example.com', 'dr.hoda@hospital.test',  -66, '09:00', 'treatment', 'completed', NULL, 'Root canal retreatment', '15', 'Old filling removed from the canals of 15, canals cleaned and refilled.', 'Symptoms settled.'),
('hassan.kamel@example.com', 'dr.dina@hospital.test',  -66, '12:00', 'consultation', 'completed', 'Sensitivity to cold drinks', 'Emergency examination', '25', 'Sensitivity to cold on 25. Small cavity found.', 'Filling planned.'),
('mona.elmasry@example.com', 'dr.karim@hospital.test',  -65, '10:00', 'treatment', 'completed', NULL, 'Clear aligner fitting', NULL, 'First aligners fitted and attachments placed.', 'Patient to change aligners every 2 weeks.'),
('laila.hamed@example.com', 'dr.karim@hospital.test',  -63, '16:30', 'treatment', 'completed', NULL, 'Braces adjustment', NULL, 'Archwire changed and elastics replaced.', 'Good progress. Next adjustment in 4 weeks.'),
('noha.shalaby@example.com', 'dr.amr@hospital.test',  -62, '09:00', 'consultation', 'cancelled', 'Cancelled by the patient.', NULL, NULL, NULL, NULL),
('youssef.fawzy@example.com', 'dr.amr@hospital.test',  -60, '15:00', 'treatment', 'completed', NULL, 'Implant crown fitting', '46', 'Porcelain crown screwed onto the implant at 46.', 'Crown fitted. Bite checked.'),
('ziad.hosny@example.com', 'dr.hoda@hospital.test',  -58, '16:30', 'treatment', 'completed', NULL, 'Root canal treatment', '16', 'Tooth 16 opened, canals cleaned and shaped, medicated dressing placed.', 'Pain relieved. Second session booked.'),
('mariam.abdelrahman@example.com', 'dr.dina@hospital.test',  -55, '11:30', 'follow_up', 'completed', NULL, 'Filling review', '14, 15', 'Fillings on 14 and 15 checked. No sensitivity reported.', 'Satisfactory. Routine recall in 6 months.'),
('ziad.hosny@example.com', 'dr.amr@hospital.test',  -51, '15:00', 'consultation', 'completed', 'Swelling behind the back teeth', 'Surgical assessment', '38', 'Impacted wisdom tooth 38 with repeated infections. Panoramic x-ray taken.', 'Surgical extraction planned.'),
('salma.gamal@example.com', 'dr.dina@hospital.test',  -49, '15:00', 'follow_up', 'completed', NULL, 'Gum health review', NULL, 'Gum bleeding reduced since the scaling.', 'Healthy gums. Continue flossing daily.'),
('waleed.saad@example.com', 'dr.dina@hospital.test',  -48, '16:00', 'treatment', 'completed', NULL, 'Composite filling', '15', 'Caries removed on 15 and a composite filling placed under local anaesthetic.', 'Filling placed. Bite checked and adjusted.'),
('sara.naguib@example.com', 'dr.dina@hospital.test',  -47, '10:30', 'treatment', 'cancelled', 'Cancelled by the patient (rebooked later).', NULL, NULL, NULL, NULL),
('omar.nabil@example.com', 'dr.hoda@hospital.test',  -45, '12:30', 'consultation', 'completed', 'Discoloured front tooth', 'Endodontic assessment', '11', 'Darkened front tooth 11 after an old injury. Pulp tests negative.', 'Root canal treatment advised.'),
('waleed.saad@example.com', 'dr.dina@hospital.test',  -45, '13:30', 'treatment', 'completed', NULL, 'Tooth whitening', NULL, 'In-office whitening, two cycles.', 'Shade improved from A3 to A1. Mild sensitivity expected for a few days.'),
('noha.shalaby@example.com', 'dr.amr@hospital.test',  -42, '12:00', 'consultation', 'completed', 'Wants to replace a missing tooth', 'Implant assessment', '24', 'Missing tooth 24. CBCT scan shows enough bone.', 'Implant placement planned.'),
('fatma.ibrahim@example.com', 'dr.karim@hospital.test',  -40, '09:30', 'treatment', 'completed', NULL, 'Braces adjustment', NULL, 'Archwire changed and elastics replaced.', 'Good progress. Next adjustment in 4 weeks.'),
('nour.mostafa@example.com', 'dr.hoda@hospital.test',  -40, '10:30', 'treatment', 'completed', NULL, 'Root canal treatment', '26', 'Tooth 26 opened, canals cleaned and shaped, medicated dressing placed.', 'Pain relieved. Second session booked.'),
('omar.nabil@example.com', 'dr.hoda@hospital.test',  -38, '12:30', 'treatment', 'completed', NULL, 'Root canal treatment', '11', 'Tooth 11 opened, canal cleaned, shaped and filled in one session.', 'Treatment complete. Internal whitening offered.'),
('dina.soliman@example.com', 'dr.hoda@hospital.test',  -38, '15:30', 'consultation', 'completed', 'Pain when biting', 'Endodontic assessment', '15', 'Cracked tooth suspected on 15. Pulp tests done.', 'Root canal treatment planned, then a crown.'),
('habiba.wahba@example.com', 'dr.dina@hospital.test',  -34, '10:30', 'treatment', 'cancelled', 'Cancelled by the clinic (doctor unavailable).', NULL, NULL, NULL, NULL),
('hesham.azmy@example.com', 'dr.amr@hospital.test',  -33, '15:00', 'treatment', 'completed', NULL, 'Wisdom tooth extraction', '28', 'Surgical removal of 28 under local anaesthetic, stitches placed.', 'Uneventful extraction. Aftercare instructions given.'),
('mahmoud.fathy@example.com', 'dr.dina@hospital.test',  -33, '15:00', 'consultation', 'completed', 'Routine check-up', 'Dental examination and x-rays', '46', 'Full examination with bitewing x-rays. Early caries found on 46.', 'Composite fillings planned.'),
('menna.helmy@example.com', 'dr.hoda@hospital.test',  -28, '11:00', 'consultation', 'cancelled', 'Cancelled by the patient (rebooked later).', NULL, NULL, NULL, NULL),
('nourhan.fekry@example.com', 'dr.amr@hospital.test',  -28, '16:30', 'consultation', 'completed', 'Swelling behind the back teeth', 'Surgical assessment', '48', 'Impacted wisdom tooth 48 with repeated infections. Panoramic x-ray taken.', 'Surgical extraction planned.'),
('ibrahim.salem@example.com', 'dr.dina@hospital.test',  -25, '09:30', 'treatment', 'completed', NULL, 'Composite filling', '36', 'Caries removed on 36 and a composite filling placed under local anaesthetic.', 'Filling placed. Bite checked and adjusted.'),
('laila.hamed@example.com', 'dr.dina@hospital.test',  -24, '10:00', 'consultation', 'completed', 'Routine check-up', 'Dental examination and x-rays', '24', 'Full examination with bitewing x-rays. Early caries found on 24.', 'Composite fillings planned.'),
('mostafa.zaki@example.com', 'dr.dina@hospital.test',  -23, '15:00', 'follow_up', 'completed', NULL, 'Gum health review', NULL, 'Gum bleeding reduced since the scaling.', 'Healthy gums. Continue flossing daily.'),
('hana.lotfy@example.com', 'dr.dina@hospital.test',  -20, '14:00', 'consultation', 'completed', 'Bleeding gums when brushing', 'Dental examination', NULL, 'Routine check-up. Moderate plaque and calculus, mild gingivitis.', 'Scaling and polishing booked. Oral hygiene advice given.'),
('habiba.wahba@example.com', 'dr.dina@hospital.test',  -18, '12:00', 'follow_up', 'completed', NULL, 'Gum health review', NULL, 'Gum bleeding reduced since the scaling.', 'Healthy gums. Continue flossing daily.'),
('hana.lotfy@example.com', 'dr.dina@hospital.test',  -13, '14:00', 'treatment', 'completed', NULL, 'Scaling and polishing', NULL, 'Scaling above and below the gum line, then polishing.', 'Gums healthier.'),
('habiba.wahba@example.com', 'dr.dina@hospital.test',  -12, '16:30', 'follow_up', 'completed', NULL, 'Gum health review', NULL, 'Gum bleeding reduced since the scaling.', 'Healthy gums. Continue flossing daily.'),
('aya.ragab@example.com', 'dr.dina@hospital.test',   -7, '09:30', 'consultation', 'completed', 'Routine check-up', 'Dental examination and x-rays', '26', 'Full examination with bitewing x-rays. Early caries found on 26.', 'Composite fillings planned.'),
('hana.lotfy@example.com', 'dr.dina@hospital.test',   -6, '14:00', 'follow_up', 'cancelled', 'Cancelled by the patient (travelling).', NULL, NULL, NULL, NULL),
('ali.mansour@example.com', 'dr.karim@hospital.test',   -2, '16:30', 'follow_up', 'completed', NULL, 'Aligner progress check', NULL, 'Teeth tracking well with the current aligners.', 'Next set of aligners given.'),
-- Booked but already started, so they wait to be completed (to demonstrate "Complete"):
('khaled.badawy@example.com', 'dr.dina@hospital.test',   -2, '10:00', 'treatment', 'booked', 'Composite filling', NULL, NULL, NULL, NULL),
('ziad.hosny@example.com',    'dr.amr@hospital.test',    -1, '11:00', 'consultation', 'booked', 'Swelling behind the back teeth', NULL, NULL, NULL, NULL),
('nada.elsayed@example.com',  'dr.karim@hospital.test',  -1, '14:30', 'treatment', 'booked', 'Braces adjustment', NULL, NULL, NULL, NULL),
('omar.nabil@example.com',    'dr.dina@hospital.test',    0, '09:00', 'consultation', 'booked', 'Routine check-up', NULL, NULL, NULL, NULL),
('reem.eldin@example.com',    'dr.hoda@hospital.test',    0, '09:30', 'consultation', 'booked', 'Pain when biting', NULL, NULL, NULL, NULL),
('karim.shawky@example.com', 'dr.hoda@hospital.test',    1, '15:00', 'follow_up', 'booked', 'Root canal review', NULL, NULL, NULL, NULL),
('mahmoud.fathy@example.com', 'dr.dina@hospital.test',    3, '13:30', 'follow_up', 'booked', 'Gum health review', NULL, NULL, NULL, NULL),
('omar.nabil@example.com', 'dr.hoda@hospital.test',    5, '12:30', 'follow_up', 'booked', 'Root canal review', NULL, NULL, NULL, NULL),
('patient@hospital.test', 'dr.dina@hospital.test',    6, '12:00', 'consultation', 'booked', 'Routine check-up and cleaning', NULL, NULL, NULL, NULL),
('yasmin.farouk@example.com', 'dr.dina@hospital.test',    7, '15:30', 'treatment', 'booked', 'Tooth whitening', NULL, NULL, NULL, NULL),
('ibrahim.salem@example.com', 'dr.dina@hospital.test',    9, '10:30', 'treatment', 'booked', 'Fissure sealants', NULL, NULL, NULL, NULL),
('fatma.ibrahim@example.com', 'dr.karim@hospital.test',   10, '09:30', 'treatment', 'booked', 'Braces adjustment', NULL, NULL, NULL, NULL),
('ehab.gaber@example.com', 'dr.amr@hospital.test',   10, '12:30', 'treatment', 'booked', 'Wisdom tooth extraction', NULL, NULL, NULL, NULL),
('yasmin.farouk@example.com', 'dr.amr@hospital.test',   11, '10:30', 'treatment', 'booked', 'Simple extraction', NULL, NULL, NULL, NULL),
('malak.shafik@example.com', 'dr.dina@hospital.test',   11, '13:00', 'consultation', 'booked', 'Routine check-up', NULL, NULL, NULL, NULL),
('youssef.fawzy@example.com', 'dr.amr@hospital.test',   12, '15:00', 'follow_up', 'booked', 'One-year implant check', NULL, NULL, NULL, NULL),
('sherif.ramadan@example.com', 'dr.dina@hospital.test',   12, '15:00', 'follow_up', 'booked', 'Gum health review', NULL, NULL, NULL, NULL),
('noha.shalaby@example.com', 'dr.amr@hospital.test',   14, '12:30', 'treatment', 'booked', 'Simple extraction', NULL, NULL, NULL, NULL),
('esraa.abdelhamid@example.com', 'dr.amr@hospital.test',   14, '13:00', 'treatment', 'booked', 'Dental implant placement', NULL, NULL, NULL, NULL),
('dalia.metwally@example.com', 'dr.karim@hospital.test',   15, '14:00', 'consultation', 'booked', 'Wants to straighten crooked teeth', NULL, NULL, NULL, NULL),
('jana.elkady@example.com', 'dr.amr@hospital.test',   16, '15:00', 'follow_up', 'booked', 'Implant healing check', NULL, NULL, NULL, NULL),
('jana.elkady@example.com', 'dr.amr@hospital.test',   18, '09:00', 'consultation', 'booked', 'Wants to replace a missing tooth', NULL, NULL, NULL, NULL),
('dina.soliman@example.com', 'dr.dina@hospital.test',   18, '09:00', 'treatment', 'booked', 'Scaling and polishing', NULL, NULL, NULL, NULL),
('sara.naguib@example.com', 'dr.amr@hospital.test',   19, '13:30', 'follow_up', 'booked', 'Post-extraction check', NULL, NULL, NULL, NULL),
('hassan.kamel@example.com', 'dr.karim@hospital.test',   20, '14:30', 'treatment', 'booked', 'Clear aligner fitting', NULL, NULL, NULL, NULL);

-- CURRENT_DATE + day_offset is a date; adding the TIME gives the appointment's
-- date and time. created_at is set 10 days before the appointment (but never
-- in the future) so the data looks like it was booked in advance.
INSERT INTO appointments (patient_id, doctor_id, visit_datetime, appointment_type, status, notes, created_at)
SELECT p.id, d.id, (CURRENT_DATE + s.day_offset) + s.start_time, s.appointment_type, s.status, s.notes,
       LEAST(now(), (CURRENT_DATE + s.day_offset) + s.start_time - INTERVAL '10 days')
FROM seed_appointments s
JOIN patients p ON p.email = s.patient_email
JOIN doctors  d ON d.email = s.doctor_email
ORDER BY s.day_offset, s.start_time;

-- One visit per completed appointment. A patient never has two appointments
-- at the same time, so patient + date and time finds the right appointment.
INSERT INTO visits (patient_id, doctor_id, appointment_id, visit_date, stage, procedure, teeth, notes, outcome, created_at)
SELECT a.patient_id, a.doctor_id, a.id, a.visit_datetime, a.appointment_type,
       s.procedure, s.teeth, s.visit_notes, s.outcome, a.visit_datetime
FROM seed_appointments s
JOIN patients p     ON p.email = s.patient_email
JOIN appointments a ON a.patient_id = p.id
                   AND a.visit_datetime = (CURRENT_DATE + s.day_offset) + s.start_time
WHERE s.status = 'completed'
ORDER BY a.visit_datetime;

DROP TABLE seed_appointments;

INSERT INTO contact_messages (full_name, email, phone, subject, message, created_at, is_handled) VALUES
('Laila Mansour',   'laila.mansour@example.com', '+20 10 4444 1201', 'Price of teeth whitening',
    'Hello, how much does in-office whitening cost, and how long does a session take?', now() - INTERVAL '12 days', true),
('Sherif Adel',     'sherif.adel@example.com',   NULL,               'Do you treat children?',
    'My son is 7 and has a painful tooth. Does one of your dentists see children?', now() - INTERVAL '9 days', true),
('Mona Kamal',      'mona.kamal@example.com',    '+20 12 4444 1203', 'Clear aligners',
    'I would like to know if clear aligners are an option for me instead of metal braces.', now() - INTERVAL '4 days', false),
('Hossam Ibrahim',  'hossam.ibrahim@example.com','+20 11 4444 1204', 'Opening hours on Saturday',
    'Is the clinic open on Saturday afternoons?', now() - INTERVAL '2 days', false),
('Nadia Farid',     'nadia.farid@example.com',   NULL,               'Insurance',
    'Do you accept AXA medical insurance for implants?', now() - INTERVAL '5 hours', false);
