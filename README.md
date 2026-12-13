# SQMS - Student Query Management System (Assignment No. 3, MVC part + all 4 bonus ideas)

ASP.NET Core MVC on **.NET 10**, Entity Framework Core 10, SQL Server database `SqmsDB`.
Bonus ideas from the assignment (all four are done): **file attachments**, **in-app notifications** (bell), an **FAQ page that suggests answers while the student types a title**, and **charts on the administrator dashboard**. See section 9.

Works from Visual Studio Code (C# Dev Kit) or the `dotnet` command line, and also opens in Visual Studio 2022/2026.

## 1. What you need installed
- .NET 10 SDK  (check with `dotnet --version`, it should start with 10)
- SQL Server, SQL Server Express or SQL Server LocalDB
- VS Code with the **C# Dev Kit** extension (and, for running the .sql file inside VS Code, the **SQL Server (mssql)** extension - optional)

## 2. Open the project
1. Unzip `SqmsApp-Assignment3-Final.zip`.
2. In VS Code: File > Open Folder > choose the `SqmsApp` folder.
   (In Visual Studio: open `SqmsApp.csproj`.)
3. Open a terminal in that folder (Terminal > New Terminal). All commands below run there.

## 3. Set the connection string
`appsettings.json` only contains a placeholder (`YOUR_SERVER_NAME`) on purpose - real values must not be in submitted code.
Pick the line that matches your SQL Server and put it in user-secrets (this keeps it out of the project files):

```
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=SqmsDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
```
Other common server names: `.\SQLEXPRESS`, `localhost`, `localhost,1433` (Docker; then use `User Id=sa;Password=...` instead of `Trusted_Connection=True`).
Alternative: just edit the value in `appsettings.json` on your own computer, but put the placeholder back before you submit.

## 4. Create the database - choose ONE option

### Option A: SQL script (quickest)
Run `Database/SqmsDB.sql` once. It creates `SqmsDB`, all tables, keys, indexes and the sample data.
- sqlcmd:  `sqlcmd -S "(localdb)\MSSQLLocalDB" -E -i Database\SqmsDB.sql`
- or open the file in SSMS / Azure Data Studio / VS Code (mssql extension), connect to your server and press Run.

### Option B: EF Core migrations (this is what the assignment text asks for)
```
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate
dotnet ef database update
```
(If `dotnet-ef` is already installed, update it: `dotnet tool update --global dotnet-ef`. Keep the new `Migrations/` folder in your submission.)
The app seeds the sample data the first time it starts.

The script was extended for the bonus features (new tables `QueryAttachments`, `Notifications`, `Faqs`). If you ran an older version of the script, just run this one again: it drops and re-creates all tables.

Do not mix the two options on the same database. To start over: `dotnet ef database drop` (or drop `SqmsDB` in SSMS) and repeat one option.

## 5. Run
```
dotnet run
```
Open the address printed in the terminal (https://localhost:7100 or http://localhost:5100).
In VS Code you can also press F5 (choose ".NET Core" if it asks).
If the browser warns about the HTTPS certificate once: `dotnet dev-certs https --trust`.

## 6. Sample accounts (seeded)
| Role    | Email                             | Password    | Department          |
|---------|-----------------------------------|-------------|---------------------|
| Admin   | admin@sqms.edu                    | Admin@123   | -                   |
| Staff   | ayesha.khan@sqms.edu              | Staff@123   | Admissions Office   |
| Staff   | bilal.ahmed@sqms.edu              | Staff@123   | Accounts & Fees     |
| Staff   | sara.malik@sqms.edu               | Staff@123   | Examination Section |
| Staff   | usman.tariq@sqms.edu              | Staff@123   | Examination Section |
| Staff   | hina.raza@sqms.edu                | Staff@123   | Hostel Office       |
| Staff   | kamran.siddiqui@sqms.edu          | Staff@123   | Academic Office     |
| Student | hamza.ali@student.sqms.edu        | Student@123 | 2024-BSE-001        |
| Student | fatima.noor@student.sqms.edu      | Student@123 | 2024-BSE-002        |
| Student | zain.abbas@student.sqms.edu       | Student@123 | 2024-BSE-003        |
| Student | areeba.shah@student.sqms.edu      | Student@123 | 2024-BSE-004        |

Passwords are salted PBKDF2 hashes (`PasswordHasher<AppUser>`); no plain-text password is stored anywhere.

## 7. Troubleshooting
| Message / problem | Fix |
|---|---|
| "The SqmsDB database is not ready..." | The database was not created yet (do step 4) or the connection string is wrong (step 3). |
| "A network-related or instance-specific error" | Wrong server name, or SQL Server service is not running. |
| `dotnet ef` not found | `dotnet tool install --global dotnet-ef`, then open a new terminal. |
| "No .NET SDKs were found" / wrong version | Install the .NET 10 SDK; `dotnet --version` must show 10.x. |
| Cannot connect with `Trusted_Connection` (Docker / Linux / Mac) | Use `User Id=sa;Password=YourPassword;TrustServerCertificate=True` in the connection string. |
| Port already in use | Change the ports in `Properties/launchSettings.json`. |

## 8. Folder structure
```
SqmsApp/
  Program.cs                      DI, cookie auth, start-up database check + seed
  appsettings.json                placeholder connection string
  Database/SqmsDB.sql             SQL script: database, tables, keys, indexes, sample data
  Models/                         AppUser (table Users), Department, QueryCategory, Query, QueryResponse, Enums,
                                  + bonus: QueryAttachment, Notification, Faq
  Data/ApplicationDbContext.cs    DbSets, keys, indexes, foreign keys, delete rules
  Data/DbSeeder.cs                admin, staff, students, departments, categories, queries, replies, internal notes
  ViewModels/                     forms and list models (views never use entities)
  Controllers/                    Account, Home, Student, Staff, Admin (+ AppController base),
                                  + bonus: Attachments, Notifications, Faq
  Services/                       QueryProjections, QueryDetailsBuilder,
                                  + bonus: AttachmentService, NotificationService, FaqSearch, UploadOptions
  ViewComponents/                 NotificationBell (the bell in the menu)
  Helpers/                        AuthHelper (cookie sign-in), UiHelpers (labels, icons)
  Views/                          one folder per controller + Shared (_Layout with role-based menu, partials)
  wwwroot/                        site.css, site.js, Bootstrap 5 + icons + jQuery validation (local copies, works offline)
  docs/                           ER-Diagram.png and its Graphviz source
```

## 9. Notes on a few decisions
- `Queries` has one extra column, `ReopenCount`, to enforce "reopen a Resolved query only once".
- A new query starts as Submitted with no department. The admin assigns a department (status becomes Assigned);
  staff only see queries of their own department.
- A student opening another student's query id gets a 404 (the lookup filters by StudentId).
  Staff opening a query of another department also get a 404.
- Users are deactivated, not deleted, so old queries and replies keep their author. A deactivated user's cookie stops working immediately.
- Staff can set In Progress or Resolved. The student closes a Resolved query (or the admin closes any query).
- Emails are stored in lower case; login is by email + password.

## 10. Bonus features (assignment section 11)
| Bonus idea | What was built | Where to see it |
|---|---|---|
| File attachments (limit size and type) | Optional file on the New query form, plus an Attachments card on every query page (student, staff, admin). Limit 2 MB, max 5 files per query, types PDF / PNG / JPG / DOCX / TXT (extension AND first bytes are checked). Files are stored in `App_Data/uploads` under a random name, outside `wwwroot`, and downloaded through `AttachmentsController` which checks who may open the query. Settings: `Uploads` section of `appsettings.json`. | Student > New Query; any query page |
| In-app notification when a query status changes | A bell in the menu with an unread counter and a Notifications page. Created when the status changes (assign, in progress, resolved, closed, reopened), when a reply or follow-up arrives, and when a new query needs a department. Internal notes never notify the student. | Bell in the menu, `/Notifications` |
| FAQ page that suggests answers while typing a title | `/Faq` page with search, 13 seeded answers, and a suggestion box under the Title field of the New query form (calls `/Faq/Suggest`). The admin manages the FAQs on the new FAQs page. | Student > New Query (type "fee challan"), Admin > FAQs |
| Charts on the administrator dashboard | Doughnut chart (queries per status) and line chart (queries per day, last 14 days), drawn as SVG on the server (no internet needed), next to the existing bar charts. | Admin > Dashboard |

Notes: uploaded files are never kept in the zip (`App_Data/uploads` is in `.gitignore`). If you delete a query, its files are deleted too.
