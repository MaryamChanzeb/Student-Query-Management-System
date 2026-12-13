/* =====================================================================
   SqmsDB.sql  -  Student Query Management System (Assignment No. 3)
   Creates the SqmsDB database, all tables, keys, indexes and sample data.
   Tables: Departments, QueryCategories, Users, Queries, QueryResponses
           + bonus tables QueryAttachments, Notifications, Faqs.

   How to use: open this file in SSMS / Azure Data Studio / VS Code (mssql extension)
   and run it once.  Or from a terminal:
        sqlcmd -S "(localdb)\MSSQLLocalDB" -E -i Database\SqmsDB.sql
   It is safe to run again: it drops and re-creates the tables.

   Use EITHER this script OR EF Core migrations, not both.

   Sample logins (passwords are stored as salted PBKDF2 hashes in the format used by
   ASP.NET Core Identity's PasswordHasher, so the app can verify them):
       admin@sqms.edu                  Admin@123
       staff (all six)                 Staff@123     e.g. sara.malik@sqms.edu
       students (all four)             Student@123   e.g. hamza.ali@student.sqms.edu
   ===================================================================== */

IF DB_ID(N'SqmsDB') IS NULL
    CREATE DATABASE SqmsDB;
GO

USE SqmsDB;
GO

SET NOCOUNT ON;
GO

/* ---------- drop old tables (child tables first) ---------- */
IF OBJECT_ID(N'dbo.QueryAttachments', N'U') IS NOT NULL DROP TABLE dbo.QueryAttachments;
IF OBJECT_ID(N'dbo.Notifications', N'U') IS NOT NULL DROP TABLE dbo.Notifications;
IF OBJECT_ID(N'dbo.Faqs', N'U') IS NOT NULL DROP TABLE dbo.Faqs;
IF OBJECT_ID(N'dbo.QueryResponses', N'U') IS NOT NULL DROP TABLE dbo.QueryResponses;
IF OBJECT_ID(N'dbo.Queries', N'U') IS NOT NULL DROP TABLE dbo.Queries;
IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL DROP TABLE dbo.Users;
IF OBJECT_ID(N'dbo.QueryCategories', N'U') IS NOT NULL DROP TABLE dbo.QueryCategories;
IF OBJECT_ID(N'dbo.Departments', N'U') IS NOT NULL DROP TABLE dbo.Departments;
GO

/* ---------- tables ---------- */
CREATE TABLE dbo.Departments (
    Id          int IDENTITY(1,1) NOT NULL,
    Name        nvarchar(100) NOT NULL,
    Description nvarchar(300) NULL,
    CONSTRAINT PK_Departments PRIMARY KEY (Id)
);
CREATE UNIQUE INDEX IX_Departments_Name ON dbo.Departments (Name);

CREATE TABLE dbo.QueryCategories (
    Id   int IDENTITY(1,1) NOT NULL,
    Name nvarchar(80) NOT NULL,
    CONSTRAINT PK_QueryCategories PRIMARY KEY (Id)
);
CREATE UNIQUE INDEX IX_QueryCategories_Name ON dbo.QueryCategories (Name);

CREATE TABLE dbo.Users (
    Id             int IDENTITY(1,1) NOT NULL,
    FullName       nvarchar(100) NOT NULL,
    Email          nvarchar(150) NOT NULL,
    PasswordHash   nvarchar(max) NOT NULL,
    [Role]         nvarchar(20) NOT NULL,
    RegistrationNo nvarchar(30) NULL,
    DepartmentId   int NULL,
    IsActive       bit NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1),
    CONSTRAINT PK_Users PRIMARY KEY (Id),
    CONSTRAINT FK_Users_Departments_DepartmentId FOREIGN KEY (DepartmentId)
        REFERENCES dbo.Departments (Id) ON DELETE NO ACTION,
    CONSTRAINT CK_Users_Role CHECK ([Role] IN (N'Admin', N'Staff', N'Student'))
);
CREATE UNIQUE INDEX IX_Users_Email ON dbo.Users (Email);
CREATE UNIQUE INDEX IX_Users_RegistrationNo ON dbo.Users (RegistrationNo) WHERE RegistrationNo IS NOT NULL;
CREATE INDEX IX_Users_DepartmentId ON dbo.Users (DepartmentId);

CREATE TABLE dbo.Queries (
    Id              int IDENTITY(1,1) NOT NULL,
    Title           nvarchar(150) NOT NULL,
    Description     nvarchar(2000) NOT NULL,
    [Status]        nvarchar(20) NOT NULL,
    Priority        nvarchar(20) NOT NULL,
    CreatedOn       datetime2 NOT NULL,
    ReopenCount     int NOT NULL CONSTRAINT DF_Queries_ReopenCount DEFAULT (0),
    StudentId       int NOT NULL,
    CategoryId      int NOT NULL,
    DepartmentId    int NULL,
    AssignedStaffId int NULL,
    CONSTRAINT PK_Queries PRIMARY KEY (Id),
    CONSTRAINT FK_Queries_Users_StudentId FOREIGN KEY (StudentId)
        REFERENCES dbo.Users (Id) ON DELETE NO ACTION,
    CONSTRAINT FK_Queries_Users_AssignedStaffId FOREIGN KEY (AssignedStaffId)
        REFERENCES dbo.Users (Id) ON DELETE NO ACTION,
    CONSTRAINT FK_Queries_QueryCategories_CategoryId FOREIGN KEY (CategoryId)
        REFERENCES dbo.QueryCategories (Id) ON DELETE NO ACTION,
    CONSTRAINT FK_Queries_Departments_DepartmentId FOREIGN KEY (DepartmentId)
        REFERENCES dbo.Departments (Id) ON DELETE NO ACTION,
    CONSTRAINT CK_Queries_Status CHECK ([Status] IN (N'Submitted', N'Assigned', N'InProgress', N'Resolved', N'Closed')),
    CONSTRAINT CK_Queries_Priority CHECK (Priority IN (N'Low', N'Medium', N'High'))
);
CREATE INDEX IX_Queries_StudentId ON dbo.Queries (StudentId);
CREATE INDEX IX_Queries_AssignedStaffId ON dbo.Queries (AssignedStaffId);
CREATE INDEX IX_Queries_CategoryId ON dbo.Queries (CategoryId);
CREATE INDEX IX_Queries_DepartmentId ON dbo.Queries (DepartmentId);

CREATE TABLE dbo.QueryResponses (
    Id             int IDENTITY(1,1) NOT NULL,
    QueryId        int NOT NULL,
    ResponderId    int NOT NULL,
    Message        nvarchar(2000) NOT NULL,
    IsInternalNote bit NOT NULL CONSTRAINT DF_QueryResponses_IsInternalNote DEFAULT (0),
    CreatedOn      datetime2 NOT NULL,
    CONSTRAINT PK_QueryResponses PRIMARY KEY (Id),
    CONSTRAINT FK_QueryResponses_Queries_QueryId FOREIGN KEY (QueryId)
        REFERENCES dbo.Queries (Id) ON DELETE CASCADE,
    CONSTRAINT FK_QueryResponses_Users_ResponderId FOREIGN KEY (ResponderId)
        REFERENCES dbo.Users (Id) ON DELETE NO ACTION
);
CREATE INDEX IX_QueryResponses_QueryId ON dbo.QueryResponses (QueryId);
CREATE INDEX IX_QueryResponses_ResponderId ON dbo.QueryResponses (ResponderId);

/* ---------- bonus tables ---------- */
CREATE TABLE dbo.QueryAttachments (
    Id               int IDENTITY(1,1) NOT NULL,
    QueryId          int NOT NULL,
    UploadedById     int NOT NULL,
    OriginalFileName nvarchar(255) NOT NULL,
    StoredFileName   nvarchar(100) NOT NULL,
    ContentType      nvarchar(100) NOT NULL,
    SizeBytes        bigint NOT NULL,
    UploadedOn       datetime2 NOT NULL,
    CONSTRAINT PK_QueryAttachments PRIMARY KEY (Id),
    CONSTRAINT FK_QueryAttachments_Queries_QueryId FOREIGN KEY (QueryId)
        REFERENCES dbo.Queries (Id) ON DELETE CASCADE,
    CONSTRAINT FK_QueryAttachments_Users_UploadedById FOREIGN KEY (UploadedById)
        REFERENCES dbo.Users (Id) ON DELETE NO ACTION
);
CREATE INDEX IX_QueryAttachments_QueryId ON dbo.QueryAttachments (QueryId);
CREATE INDEX IX_QueryAttachments_UploadedById ON dbo.QueryAttachments (UploadedById);

CREATE TABLE dbo.Notifications (
    Id        int IDENTITY(1,1) NOT NULL,
    UserId    int NOT NULL,
    QueryId   int NULL,
    Message   nvarchar(300) NOT NULL,
    IsRead    bit NOT NULL CONSTRAINT DF_Notifications_IsRead DEFAULT (0),
    CreatedOn datetime2 NOT NULL,
    CONSTRAINT PK_Notifications PRIMARY KEY (Id),
    CONSTRAINT FK_Notifications_Users_UserId FOREIGN KEY (UserId)
        REFERENCES dbo.Users (Id) ON DELETE NO ACTION,
    CONSTRAINT FK_Notifications_Queries_QueryId FOREIGN KEY (QueryId)
        REFERENCES dbo.Queries (Id) ON DELETE CASCADE
);
CREATE INDEX IX_Notifications_UserId_IsRead ON dbo.Notifications (UserId, IsRead);
CREATE INDEX IX_Notifications_QueryId ON dbo.Notifications (QueryId);

CREATE TABLE dbo.Faqs (
    Id       int IDENTITY(1,1) NOT NULL,
    Question nvarchar(200) NOT NULL,
    Answer   nvarchar(1500) NOT NULL,
    Keywords nvarchar(300) NULL,
    CONSTRAINT PK_Faqs PRIMARY KEY (Id)
);
GO

/* ---------- sample data ---------- */
DECLARE @now datetime2 = SYSDATETIME();


SET IDENTITY_INSERT dbo.Departments ON;
INSERT INTO dbo.Departments (Id, Name, Description) VALUES
    (1, N'Admissions Office', N'Admission forms, deadlines, merit lists and eligibility.'),
    (2, N'Accounts & Fees', N'Fee challans, installments, scholarships and refunds.'),
    (3, N'Examination Section', N'Exam schedules, results, re-checking and transcripts.'),
    (4, N'Hostel Office', N'Hostel allotment, room changes and mess.'),
    (5, N'Academic Office', N'Timetables, course registration and class clashes.');
SET IDENTITY_INSERT dbo.Departments OFF;

SET IDENTITY_INSERT dbo.QueryCategories ON;
INSERT INTO dbo.QueryCategories (Id, Name) VALUES
    (1, N'Admissions'),
    (2, N'Fee & Challan'),
    (3, N'Exams'),
    (4, N'Results'),
    (5, N'Hostel'),
    (6, N'Timetable'),
    (7, N'Other');
SET IDENTITY_INSERT dbo.QueryCategories OFF;

-- Passwords: Admin@123 / Staff@123 / Student@123 (salted PBKDF2 hashes, one random salt per user)
SET IDENTITY_INSERT dbo.Users ON;
INSERT INTO dbo.Users (Id, FullName, Email, PasswordHash, [Role], RegistrationNo, DepartmentId, IsActive) VALUES
    (1, N'System Administrator', N'admin@sqms.edu', N'AQAAAAIAAYagAAAAEBLB2OnKCFMp2p3JpMrQtDSEhdFZUAa0q6B8EZUb6BN2mR8kwsbFZPVCom6ExJ8IsA==', N'Admin', NULL, NULL, 1),
    (2, N'Ayesha Khan', N'ayesha.khan@sqms.edu', N'AQAAAAIAAYagAAAAENF7QbAy1zo8dL8sQq8awgD9VaORrDo6al5aE4abeYAqGQz4FyPUfm6fjg/505Ex8g==', N'Staff', NULL, 1, 1),
    (3, N'Bilal Ahmed', N'bilal.ahmed@sqms.edu', N'AQAAAAIAAYagAAAAEGPMaQq/4fPL1mGqXtgJWtbsId1s7l8WvLHbvuVauXVjaYY+n7P0KLrGYMfFaIPaXA==', N'Staff', NULL, 2, 1),
    (4, N'Sara Malik', N'sara.malik@sqms.edu', N'AQAAAAIAAYagAAAAELPfd3pp6+kHEh1uSv/4gVHQ3+xlb0SDFRlq9xhgihOuCu9opAAi79dk8bNDkRFf6g==', N'Staff', NULL, 3, 1),
    (5, N'Usman Tariq', N'usman.tariq@sqms.edu', N'AQAAAAIAAYagAAAAEESLP0pr27jggBnp7GZmcc/qQzQU8em5qQAlnTbLsDK1yREvkhugtLwnWfUmpVoeLQ==', N'Staff', NULL, 3, 1),
    (6, N'Hina Raza', N'hina.raza@sqms.edu', N'AQAAAAIAAYagAAAAEH5sQJTpj7czzZAiwa4cOw3qCHHFYPyzZLOG0LNo+5CsnkpVXUBdn7SsI05Xja3qSw==', N'Staff', NULL, 4, 1),
    (7, N'Kamran Siddiqui', N'kamran.siddiqui@sqms.edu', N'AQAAAAIAAYagAAAAEBf2wqOhvb+dIchmcuZ3gifObBRb6J5SxS1SK3h7L+v+TSc1g7ooBp7w428sWq9hVA==', N'Staff', NULL, 5, 1),
    (8, N'Hamza Ali', N'hamza.ali@student.sqms.edu', N'AQAAAAIAAYagAAAAEBaYG9V71Nw+0sEmuFPpHYc/PcaDQ1mJ7B+uBWNQdYlAVB+cmhqgPAfnTG9umrdWkQ==', N'Student', N'2024-BSE-001', NULL, 1),
    (9, N'Fatima Noor', N'fatima.noor@student.sqms.edu', N'AQAAAAIAAYagAAAAEAEhHdawnp2Q/iWAMlkWTKg9BLCCDnkbIr+TmYI2WivoyHkKF6akMJjLyO63IE781w==', N'Student', N'2024-BSE-002', NULL, 1),
    (10, N'Zain Abbas', N'zain.abbas@student.sqms.edu', N'AQAAAAIAAYagAAAAEOXUD02AjZP3OoivmUeWi/+CXwYmGYtPjrZBjARr5aJ5f26NRJwZYG8w9Z6iQWHb6g==', N'Student', N'2024-BSE-003', NULL, 1),
    (11, N'Areeba Shah', N'areeba.shah@student.sqms.edu', N'AQAAAAIAAYagAAAAEAxl0njcibcVrAzCUpUmgXaApnHIzd50x4iEnbUugQRnsw5gXM2Ixd/Bp2dBEpEx/Q==', N'Student', N'2024-BSE-004', NULL, 1);
SET IDENTITY_INSERT dbo.Users OFF;

SET IDENTITY_INSERT dbo.Queries ON;
INSERT INTO dbo.Queries (Id, Title, Description, [Status], Priority, CreatedOn, ReopenCount, StudentId, CategoryId, DepartmentId, AssignedStaffId) VALUES
    (1, N'Fee challan not generated for Fall 2026', N'My fee challan is not showing on the student portal even though the last date is close. Please generate it so I can pay on time.', N'InProgress', N'High', DATEADD(HOUR, -74, @now), 0, 8, 2, 2, 3),
    (2, N'Request for hostel room change', N'My current room is very noisy because it is next to the common room. I would like to move to a quieter block if a seat is free.', N'Assigned', N'Medium', DATEADD(HOUR, -26, @now), 0, 8, 5, 4, NULL),
    (3, N'Data Structures mid-term result not visible', N'The mid-term marks of Data Structures are missing from my result page, other subjects are showing fine.', N'Resolved', N'High', DATEADD(HOUR, -146, @now), 0, 9, 4, 3, 4),
    (4, N'Last date for MS admission form', N'Can you tell me the last date to submit the MS Software Engineering admission form and whether late forms are accepted?', N'Closed', N'Low', DATEADD(HOUR, -290, @now), 0, 9, 1, 1, 2),
    (5, N'Timetable clash between two courses', N'Software Construction lab and Visual Programming lecture are both on Tuesday at 11:00. Which one should I attend?', N'InProgress', N'Medium', DATEADD(HOUR, -50, @now), 0, 10, 6, 5, 7),
    (6, N'Need a duplicate transcript', N'I lost my original transcript and need a duplicate copy for an internship application. What is the process?', N'Submitted', N'Low', DATEADD(HOUR, -2, @now), 0, 10, 3, NULL, NULL),
    (7, N'Scholarship amount not adjusted in installment', N'My merit scholarship was approved, but the first installment challan still shows the full fee.', N'Assigned', N'Medium', DATEADD(HOUR, -50, @now), 0, 11, 2, 2, NULL),
    (8, N'Re-checking of final exam paper', N'I would like to apply for re-checking of my Discrete Structures final paper because I expected much higher marks.', N'InProgress', N'High', DATEADD(HOUR, -218, @now), 1, 11, 3, 3, 5),
    (9, N'Bus pass for the new semester', N'Where can I get the university bus pass for this semester and what documents are needed?', N'Submitted', N'Low', DATEADD(HOUR, -2, @now), 0, 8, 7, NULL, NULL),
    (10, N'Hostel mess timings during exams', N'Is it possible to keep the mess open a little later during the exam week?', N'Resolved', N'Low', DATEADD(HOUR, -122, @now), 0, 9, 5, 4, 6);
SET IDENTITY_INSERT dbo.Queries OFF;

INSERT INTO dbo.QueryResponses (QueryId, ResponderId, Message, IsInternalNote, CreatedOn) VALUES
    (1, 3, N'Thank you for reporting this. We are checking why the challan batch for your semester did not generate.', 0, DATEADD(MINUTE, -4140, @now)),
    (1, 3, N'Batch for BSE-5 failed last night. Need IT to re-run it before replying with a date.', 1, DATEADD(MINUTE, -4110, @now)),
    (1, 8, N'Okay, please let me know as soon as it is ready. The deadline is on Friday.', 0, DATEADD(MINUTE, -3240, @now)),
    (3, 4, N'We have noted your concern and are checking with the course teacher.', 0, DATEADD(MINUTE, -8520, @now)),
    (3, 4, N'Teacher sent marks late. Already confirmed with the department, upload pending only.', 1, DATEADD(MINUTE, -8490, @now)),
    (3, 4, N'The marks have now been uploaded. Please refresh your result page and confirm.', 0, DATEADD(MINUTE, -5880, @now)),
    (4, 2, N'The last date is 30 December. Late forms are accepted only with a late fee until 5 January.', 0, DATEADD(MINUTE, -17040, @now)),
    (4, 9, N'Thank you, that answers my question.', 0, DATEADD(MINUTE, -15600, @now)),
    (5, 7, N'We are checking the section lists. Please attend the lecture for now and we will move the lab slot.', 0, DATEADD(MINUTE, -2520, @now)),
    (8, 5, N'Re-checking was done and the total has not changed. This is our final answer for this paper.', 0, DATEADD(MINUTE, -8760, @now)),
    (8, 11, N'Reopened the query: one question on page 3 looks unmarked, please check that again.', 0, DATEADD(MINUTE, -7320, @now)),
    (8, 5, N'Student claims page 3 question was skipped. Need to pull the original script from the store.', 1, DATEADD(MINUTE, -7080, @now)),
    (10, 6, N'The mess will stay open until 10:30 pm during exam week. Notice will be put on the board.', 0, DATEADD(MINUTE, -6720, @now));

/* bonus: FAQ entries (examples for the demo, not real university rules) */
SET IDENTITY_INSERT dbo.Faqs ON;
INSERT INTO dbo.Faqs (Id, Question, Answer, Keywords) VALUES
    (1, N'My fee challan is not showing on the student portal. What should I do?', N'Challans are generated by the Accounts & Fees office after course registration closes. If yours is missing close to the due date, submit a query in the Fee & Challan category with High priority and write your registration number.', N'fee challan voucher generate portal payment'),
    (2, N'How can I pay my fee in installments?', N'Installments are approved by the Accounts & Fees office. Submit a query in the Fee & Challan category with the number of installments you need and the reason. You get the new challans once it is approved.', N'installment instalment fee payment split'),
    (3, N'My scholarship is approved but the challan shows the full fee.', N'Scholarship amounts are adjusted by the Accounts & Fees office. Submit a query with a copy of the approval letter attached, and the challan will be corrected.', N'scholarship merit discount challan adjust'),
    (4, N'Marks of one subject are missing from my result page.', N'This normally means the teacher has not uploaded the marks yet. Submit a query in the Results category with the course name and the exam (mid-term or final).', N'result marks missing midterm mid-term grade visible'),
    (5, N'How do I apply for re-checking of an exam paper?', N'Submit a query in the Exams category soon after the result is announced. Write the course name and code, and the question you think was marked wrongly.', N'recheck re-checking rechecking paper exam marks'),
    (6, N'How can I get a duplicate transcript?', N'Submit a query in the Exams category and say what the transcript is needed for. The Examination Section will tell you the documents and the fee.', N'transcript duplicate copy degree certificate lost'),
    (7, N'What is the last date for the admission form?', N'Admission dates are announced by the Admissions Office for every intake. Check the notice board or submit a query in the Admissions category and name the program.', N'admission form deadline last date apply late fee'),
    (8, N'How can I change my hostel room?', N'Room changes depend on free seats. Submit a query in the Hostel category with your current room and the reason for the change. The Hostel Office replies after it checks availability.', N'hostel room change shift noisy block seat'),
    (9, N'What can I do if two of my classes are at the same time?', N'Submit a query in the Timetable category with both course names, the day and the time. The Academic Office will move one of the sections. Until then, attend the lecture.', N'timetable clash class lecture lab schedule same time section'),
    (10, N'Where can I get the university bus pass?', N'Bus passes are issued every semester. Submit a query in the Other category if you need to know the documents and the counter timings.', N'bus pass transport semester card'),
    (11, N'How long does it take to get an answer to my query?', N'Staff reply to High priority queries first. Most queries get a first reply within two working days. You will see a notification in the bell when something changes.', N'reply response time wait status priority'),
    (12, N'Can I edit or delete a query after I submitted it?', N'Yes, but only while its status is still Submitted. Once the administrator assigns it to a department you can only add follow-up messages.', N'edit delete change remove query submitted'),
    (13, N'The answer did not solve my problem. Can I reopen the query?', N'A Resolved query can be reopened one time, with a short reason. If it is still not solved after that, submit a new query and refer to the old query number.', N'reopen resolved not solved again closed');
SET IDENTITY_INSERT dbo.Faqs OFF;

/* bonus: a few notifications so the bell is not empty on the first run */
INSERT INTO dbo.Notifications (UserId, QueryId, Message, IsRead, CreatedOn) VALUES
    (8, 1, N'Query #1 "Fee challan not generated for Fall 2026" changed from Assigned to In Progress.', 0, DATEADD(HOUR, -60, @now)),
    (8, 1, N'You have a new reply on query #1 "Fee challan not generated for Fall 2026".', 0, DATEADD(HOUR, -59, @now)),
    (9, 3, N'Query #3 "Data Structures mid-term result not visible" changed from In Progress to Resolved.', 0, DATEADD(HOUR, -20, @now)),
    (9, 10, N'Query #10 "Hostel mess timings during exams" changed from In Progress to Resolved.', 1, DATEADD(HOUR, -110, @now)),
    (11, 8, N'New message from the student on query #8 "Re-checking of final exam paper".', 1, DATEADD(HOUR, -120, @now)),
    (5, 8, N'New message from the student on query #8 "Re-checking of final exam paper".', 0, DATEADD(HOUR, -119, @now)),
    (1, 6, N'New query #6 "Need a duplicate transcript" from Zain Abbas needs a department.', 0, DATEADD(HOUR, -2, @now)),
    (1, 9, N'New query #9 "Bus pass for the new semester" from Hamza Ali needs a department.', 0, DATEADD(HOUR, -2, @now));
GO

/* ---------- quick check ---------- */
SELECT (SELECT COUNT(*) FROM dbo.Users)           AS Users,
       (SELECT COUNT(*) FROM dbo.Departments)     AS Departments,
       (SELECT COUNT(*) FROM dbo.QueryCategories) AS Categories,
       (SELECT COUNT(*) FROM dbo.Queries)         AS Queries,
       (SELECT COUNT(*) FROM dbo.QueryResponses)  AS Responses,
       (SELECT COUNT(*) FROM dbo.Faqs)            AS Faqs,
       (SELECT COUNT(*) FROM dbo.Notifications)   AS Notifications;
GO
