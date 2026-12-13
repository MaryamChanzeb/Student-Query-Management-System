using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SqmsApp.Models;

namespace SqmsApp.Data;

/// <summary>
/// Fills an empty database with sample data. Passwords are hashed here (with a random salt)
/// instead of being typed into the migration, so no hash or password lives in the migration files.
///
/// Sample logins:   admin@sqms.edu / Admin@123   |   staff: see list below / Staff@123
///                  students: see list below / Student@123
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(ApplicationDbContext db, IPasswordHasher<AppUser> hasher)
    {
        if (await db.Users.AnyAsync())
        {
            return; // already seeded
        }

        // ---------- Departments ----------
        var admissions = new Department { Name = "Admissions Office", Description = "Admission forms, deadlines, merit lists and eligibility." };
        var accounts   = new Department { Name = "Accounts & Fees", Description = "Fee challans, installments, scholarships and refunds." };
        var exams      = new Department { Name = "Examination Section", Description = "Exam schedules, results, re-checking and transcripts." };
        var hostel     = new Department { Name = "Hostel Office", Description = "Hostel allotment, room changes and mess." };
        var academic   = new Department { Name = "Academic Office", Description = "Timetables, course registration and class clashes." };
        db.Departments.AddRange(admissions, accounts, exams, hostel, academic);

        // ---------- Categories ----------
        var catAdmission = new QueryCategory { Name = "Admissions" };
        var catFee       = new QueryCategory { Name = "Fee & Challan" };
        var catExam      = new QueryCategory { Name = "Exams" };
        var catResult    = new QueryCategory { Name = "Results" };
        var catHostel    = new QueryCategory { Name = "Hostel" };
        var catTimetable = new QueryCategory { Name = "Timetable" };
        var catOther     = new QueryCategory { Name = "Other" };
        db.QueryCategories.AddRange(catAdmission, catFee, catExam, catResult, catHostel, catTimetable, catOther);

        // ---------- Users ----------
        AppUser NewUser(string fullName, string email, string role, string password,
                        string? regNo = null, Department? department = null)
        {
            var user = new AppUser
            {
                FullName = fullName,
                Email = email,
                Role = role,
                RegistrationNo = regNo,
                Department = department,
                IsActive = true
            };
            user.PasswordHash = hasher.HashPassword(user, password);
            return user;
        }

        var admin = NewUser("System Administrator", "admin@sqms.edu", Roles.Admin, "Admin@123");

        var ayesha = NewUser("Ayesha Khan",    "ayesha.khan@sqms.edu",    Roles.Staff, "Staff@123", department: admissions);
        var bilal  = NewUser("Bilal Ahmed",    "bilal.ahmed@sqms.edu",    Roles.Staff, "Staff@123", department: accounts);
        var sara   = NewUser("Sara Malik",     "sara.malik@sqms.edu",     Roles.Staff, "Staff@123", department: exams);
        var usman  = NewUser("Usman Tariq",    "usman.tariq@sqms.edu",    Roles.Staff, "Staff@123", department: exams);
        var hina   = NewUser("Hina Raza",      "hina.raza@sqms.edu",      Roles.Staff, "Staff@123", department: hostel);
        var kamran = NewUser("Kamran Siddiqui","kamran.siddiqui@sqms.edu",Roles.Staff, "Staff@123", department: academic);

        var hamza  = NewUser("Hamza Ali",   "hamza.ali@student.sqms.edu",   Roles.Student, "Student@123", "2024-BSE-001");
        var fatima = NewUser("Fatima Noor", "fatima.noor@student.sqms.edu", Roles.Student, "Student@123", "2024-BSE-002");
        var zain   = NewUser("Zain Abbas",  "zain.abbas@student.sqms.edu",  Roles.Student, "Student@123", "2024-BSE-003");
        var areeba = NewUser("Areeba Shah", "areeba.shah@student.sqms.edu", Roles.Student, "Student@123", "2024-BSE-004");

        db.Users.AddRange(admin, ayesha, bilal, sara, usman, hina, kamran, hamza, fatima, zain, areeba);

        // ---------- Queries ----------
        Query NewQuery(string title, string description, QueryStatus status, QueryPriority priority, int daysAgo,
                       AppUser student, QueryCategory category, Department? department = null,
                       AppUser? staff = null, int reopenCount = 0)
        {
            return new Query
            {
                Title = title,
                Description = description,
                Status = status,
                Priority = priority,
                CreatedOn = DateTime.Now.AddDays(-daysAgo).AddHours(-2),
                Student = student,
                Category = category,
                Department = department,
                AssignedStaff = staff,
                ReopenCount = reopenCount
            };
        }

        var q1 = NewQuery("Fee challan not generated for Fall 2026",
            "My fee challan is not showing on the student portal even though the last date is close. Please generate it so I can pay on time.",
            QueryStatus.InProgress, QueryPriority.High, 3, hamza, catFee, accounts, bilal);

        var q2 = NewQuery("Request for hostel room change",
            "My current room is very noisy because it is next to the common room. I would like to move to a quieter block if a seat is free.",
            QueryStatus.Assigned, QueryPriority.Medium, 1, hamza, catHostel, hostel);

        var q3 = NewQuery("Data Structures mid-term result not visible",
            "The mid-term marks of Data Structures are missing from my result page, other subjects are showing fine.",
            QueryStatus.Resolved, QueryPriority.High, 6, fatima, catResult, exams, sara);

        var q4 = NewQuery("Last date for MS admission form",
            "Can you tell me the last date to submit the MS Software Engineering admission form and whether late forms are accepted?",
            QueryStatus.Closed, QueryPriority.Low, 12, fatima, catAdmission, admissions, ayesha);

        var q5 = NewQuery("Timetable clash between two courses",
            "Software Construction lab and Visual Programming lecture are both on Tuesday at 11:00. Which one should I attend?",
            QueryStatus.InProgress, QueryPriority.Medium, 2, zain, catTimetable, academic, kamran);

        var q6 = NewQuery("Need a duplicate transcript",
            "I lost my original transcript and need a duplicate copy for an internship application. What is the process?",
            QueryStatus.Submitted, QueryPriority.Low, 0, zain, catExam);

        var q7 = NewQuery("Scholarship amount not adjusted in installment",
            "My merit scholarship was approved, but the first installment challan still shows the full fee.",
            QueryStatus.Assigned, QueryPriority.Medium, 2, areeba, catFee, accounts);

        var q8 = NewQuery("Re-checking of final exam paper",
            "I would like to apply for re-checking of my Discrete Structures final paper because I expected much higher marks.",
            QueryStatus.InProgress, QueryPriority.High, 9, areeba, catExam, exams, usman, reopenCount: 1);

        var q9 = NewQuery("Bus pass for the new semester",
            "Where can I get the university bus pass for this semester and what documents are needed?",
            QueryStatus.Submitted, QueryPriority.Low, 0, hamza, catOther);

        var q10 = NewQuery("Hostel mess timings during exams",
            "Is it possible to keep the mess open a little later during the exam week?",
            QueryStatus.Resolved, QueryPriority.Low, 5, fatima, catHostel, hostel, hina);

        db.Queries.AddRange(q1, q2, q3, q4, q5, q6, q7, q8, q9, q10);

        // ---------- Responses and internal notes ----------
        QueryResponse Reply(Query query, AppUser responder, string message, double hoursAfterCreated, bool internalNote = false)
        {
            return new QueryResponse
            {
                Query = query,
                Responder = responder,
                Message = message,
                IsInternalNote = internalNote,
                CreatedOn = query.CreatedOn.AddHours(hoursAfterCreated)
            };
        }

        db.QueryResponses.AddRange(
            Reply(q1, bilal, "Thank you for reporting this. We are checking why the challan batch for your semester did not generate.", 5),
            Reply(q1, bilal, "Batch for BSE-5 failed last night. Need IT to re-run it before replying with a date.", 5.5, internalNote: true),
            Reply(q1, hamza, "Okay, please let me know as soon as it is ready. The deadline is on Friday.", 20),

            Reply(q3, sara, "We have noted your concern and are checking with the course teacher.", 4),
            Reply(q3, sara, "Teacher sent marks late. Already confirmed with the department, upload pending only.", 4.5, internalNote: true),
            Reply(q3, sara, "The marks have now been uploaded. Please refresh your result page and confirm.", 48),

            Reply(q4, ayesha, "The last date is 30 December. Late forms are accepted only with a late fee until 5 January.", 6),
            Reply(q4, fatima, "Thank you, that answers my question.", 30),

            Reply(q5, kamran, "We are checking the section lists. Please attend the lecture for now and we will move the lab slot.", 8),

            Reply(q8, usman, "Re-checking was done and the total has not changed. This is our final answer for this paper.", 72),
            Reply(q8, areeba, "Reopened the query: one question on page 3 looks unmarked, please check that again.", 96),
            Reply(q8, usman, "Student claims page 3 question was skipped. Need to pull the original script from the store.", 100, internalNote: true),

            Reply(q10, hina, "The mess will stay open until 10:30 pm during exam week. Notice will be put on the board.", 10)
        );

        // ---------- Bonus: FAQ entries (suggested while a student types a query title) ----------
        db.Faqs.AddRange(SampleFaqs());

        // ---------- Bonus: a few notifications so the bell is not empty on the first run ----------
        Notification Note(AppUser user, Query query, string text, double hoursAgo, bool read) => new()
        {
            User = user,
            Query = query,
            Message = text,
            IsRead = read,
            CreatedOn = DateTime.Now.AddHours(-hoursAgo)
        };

        db.Notifications.AddRange(
            Note(hamza,  q1, "Query #1 \"Fee challan not generated for Fall 2026\" changed from Assigned to In Progress.", 60, false),
            Note(hamza,  q1, "You have a new reply on query #1 \"Fee challan not generated for Fall 2026\".", 59, false),
            Note(fatima, q3, "Query #3 \"Data Structures mid-term result not visible\" changed from In Progress to Resolved.", 20, false),
            Note(fatima, q10, "Query #10 \"Hostel mess timings during exams\" changed from In Progress to Resolved.", 110, true),
            Note(areeba, q8, "New message from the student on query #8 \"Re-checking of final exam paper\".", 120, true),
            Note(usman,  q8, "New message from the student on query #8 \"Re-checking of final exam paper\".", 119, false),
            Note(admin,  q6, "New query #6 \"Need a duplicate transcript\" from Zain Abbas needs a department.", 2, false),
            Note(admin,  q9, "New query #9 \"Bus pass for the new semester\" from Hamza Ali needs a department.", 2, false)
        );

        await db.SaveChangesAsync();
    }

    /// <summary>Sample FAQ entries. They are examples for the demo, not real university rules.</summary>
    private static List<Faq> SampleFaqs() => new()
    {
        new Faq { Question = "My fee challan is not showing on the student portal. What should I do?",
                  Answer = "Challans are generated by the Accounts & Fees office after course registration closes. If yours is missing close to the due date, submit a query in the Fee & Challan category with High priority and write your registration number.",
                  Keywords = "fee challan voucher generate portal payment" },
        new Faq { Question = "How can I pay my fee in installments?",
                  Answer = "Installments are approved by the Accounts & Fees office. Submit a query in the Fee & Challan category with the number of installments you need and the reason. You get the new challans once it is approved.",
                  Keywords = "installment instalment fee payment split" },
        new Faq { Question = "My scholarship is approved but the challan shows the full fee.",
                  Answer = "Scholarship amounts are adjusted by the Accounts & Fees office. Submit a query with a copy of the approval letter attached, and the challan will be corrected.",
                  Keywords = "scholarship merit discount challan adjust" },
        new Faq { Question = "Marks of one subject are missing from my result page.",
                  Answer = "This normally means the teacher has not uploaded the marks yet. Submit a query in the Results category with the course name and the exam (mid-term or final).",
                  Keywords = "result marks missing midterm mid-term grade visible" },
        new Faq { Question = "How do I apply for re-checking of an exam paper?",
                  Answer = "Submit a query in the Exams category soon after the result is announced. Write the course name and code, and the question you think was marked wrongly.",
                  Keywords = "recheck re-checking rechecking paper exam marks" },
        new Faq { Question = "How can I get a duplicate transcript?",
                  Answer = "Submit a query in the Exams category and say what the transcript is needed for. The Examination Section will tell you the documents and the fee.",
                  Keywords = "transcript duplicate copy degree certificate lost" },
        new Faq { Question = "What is the last date for the admission form?",
                  Answer = "Admission dates are announced by the Admissions Office for every intake. Check the notice board or submit a query in the Admissions category and name the program.",
                  Keywords = "admission form deadline last date apply late fee" },
        new Faq { Question = "How can I change my hostel room?",
                  Answer = "Room changes depend on free seats. Submit a query in the Hostel category with your current room and the reason for the change. The Hostel Office replies after it checks availability.",
                  Keywords = "hostel room change shift noisy block seat" },
        new Faq { Question = "What can I do if two of my classes are at the same time?",
                  Answer = "Submit a query in the Timetable category with both course names, the day and the time. The Academic Office will move one of the sections. Until then, attend the lecture.",
                  Keywords = "timetable clash class lecture lab schedule same time section" },
        new Faq { Question = "Where can I get the university bus pass?",
                  Answer = "Bus passes are issued every semester. Submit a query in the Other category if you need to know the documents and the counter timings.",
                  Keywords = "bus pass transport semester card" },
        new Faq { Question = "How long does it take to get an answer to my query?",
                  Answer = "Staff reply to High priority queries first. Most queries get a first reply within two working days. You will see a notification in the bell when something changes.",
                  Keywords = "reply response time wait status priority" },
        new Faq { Question = "Can I edit or delete a query after I submitted it?",
                  Answer = "Yes, but only while its status is still Submitted. Once the administrator assigns it to a department you can only add follow-up messages.",
                  Keywords = "edit delete change remove query submitted" },
        new Faq { Question = "The answer did not solve my problem. Can I reopen the query?",
                  Answer = "A Resolved query can be reopened one time, with a short reason. If it is still not solved after that, submit a new query and refer to the old query number.",
                  Keywords = "reopen resolved not solved again closed" }
    };
}
