-- =============================================================================
-- Hospital Information System - sample data
-- =============================================================================
-- Runs AFTER schema.sql (the app runs both on first start, or with
-- `dotnet run -- --reset-db`; you can also run them by hand). All data is fictional.
--   - 50 patients (5 pages at 10 per page). photo_path is NULL for all of
--     them, so the list shows the no-photo placeholder.
--   - 3 departments and 6 doctors (Phase 2 tables).
--   - No appointments yet.
--   - No users: the staff accounts are created by Data/DatabaseInitializer.cs
--     when the app starts, because the password hashes must come from the app.
-- =============================================================================

INSERT INTO patients (full_name, date_of_birth, email, phone, city) VALUES
('Ahmed Mohamed Hassan',     '1985-03-14', 'ahmed.hassan@example.com',      '+20 10 1234 5678', 'Cairo'),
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

INSERT INTO departments (name) VALUES
('Cardiology'),
('Pediatrics'),
('Orthopedics');

-- Look departments up by name instead of hard-coding ids, so this still works
-- if the identity values ever differ.
INSERT INTO doctors (full_name, email, phone, specialty, department_id) VALUES
('Dr. Magdy Abdelfattah', 'magdy.abdelfattah@hospital.test', '+20 10 2000 1001', 'Interventional Cardiology',
    (SELECT id FROM departments WHERE name = 'Cardiology')),
('Dr. Nermeen Fahmy',     'nermeen.fahmy@hospital.test',     '+20 11 2000 1002', 'Cardiac Imaging',
    (SELECT id FROM departments WHERE name = 'Cardiology')),
('Dr. Hany El-Shazly',    'hany.elshazly@hospital.test',     '+20 12 2000 1003', 'Neonatology',
    (SELECT id FROM departments WHERE name = 'Pediatrics')),
('Dr. Ghada Mourad',      'ghada.mourad@hospital.test',      '+20 15 2000 1004', 'General Pediatrics',
    (SELECT id FROM departments WHERE name = 'Pediatrics')),
('Dr. Sameh Abouzeid',    'sameh.abouzeid@hospital.test',    '+20 10 2000 1005', 'Joint Replacement',
    (SELECT id FROM departments WHERE name = 'Orthopedics')),
('Dr. Inas Galal',        'inas.galal@hospital.test',        '+20 11 2000 1006', 'Sports Medicine',
    (SELECT id FROM departments WHERE name = 'Orthopedics'));
