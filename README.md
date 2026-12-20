# SQMS - Student Query Management System 

ASP.NET Core MVC + Web API on **.NET 10**, Entity Framework Core 10, SQL Server database `SqmsDB`.
Assignment 4 adds the **REST API** (`/api/...`), a **Postman collection** (`Postman/` folder) and the bonus ideas **Swagger**, **JWT token login**, **stats endpoint** and **Postman scripts that save ids**. See section 11.
Bonus ideas from the assignment (all four are done): **file attachments**, **in-app notifications** (bell), an **FAQ page that suggests answers while the student types a title**, and **charts on the administrator dashboard**. See section 10.

Works from Visual Studio Code (C# Dev Kit) or the `dotnet` command line, and also opens in Visual Studio 2022/2026.

## 1. What you need installed
- .NET 10 SDK  (check with `dotnet --version`, it should start with 10)
- SQL Server, SQL Server Express or SQL Server LocalDB
- VS Code with the **C# Dev Kit** extension (and, for running the .sql file inside VS Code, the **SQL Server (mssql)** extension - optional)

## 2. Open the project
1. This is one project for both assignments: the website (Assignment 3) and the Web API (Assignment 4) start together with one `dotnet run`.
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
  Program.cs                      DI, cookie + JWT auth, Swagger, start-up database check + seed
  appsettings.json                placeholder connection string, sample JWT key, upload limits
  Database/SqmsDB.sql             SQL script: database, tables, keys, indexes, sample data
  Models/                         AppUser (table Users), Department, QueryCategory, Query, QueryResponse, Enums,
                                  + bonus: QueryAttachment, Notification, Faq
  Data/ApplicationDbContext.cs    DbSets, keys, indexes, foreign keys, delete rules
  Data/DbSeeder.cs                admin, staff, students, departments, categories, queries, replies, internal notes
  ViewModels/                     forms and list models (views never use entities)
  Controllers/                    Account, Home, Student, Staff, Admin (+ AppController base),
                                  + bonus: Attachments, Notifications, Faq
  Api/                            Web API (Assignment 4): AuthController, QueriesController, Dtos
  Postman/                        SQMS API collection and SQMS Local environment (Assignment 4)
  Services/                       QueryProjections, QueryDetailsBuilder,
                                  + bonus: AttachmentService, NotificationService, FaqSearch, UploadOptions, JwtTokenService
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

## 11. Assignment No. 4: the Web API
The API lives in the `Api/` folder (`AuthController`, `QueriesController`, DTO classes in `Api/Dtos`). It uses the same database, the same `ApplicationDbContext` (dependency injection) and the same login cookie as the MVC pages. Passwords and internal notes are never returned (DTOs, not entities).

### Endpoints
| Verb | URL | Who | Success | Failure codes |
|---|---|---|---|---|
| POST | `/api/auth/login` | anyone | 200 + cookie | 400, 401 |
| GET | `/api/queries` | Staff (own department), Admin (all) | 200 | 400, 401, 403 |
| GET | `/api/queries/{id}` | owner student, Staff of the department, Admin | 200 | 401, 404 |
| POST | `/api/queries` | Student | 201 + Location | 400, 401, 403 |
| PUT | `/api/queries/{id}/status` | Staff, Admin | 204 | 400, 401, 403, 404 |
| POST | `/api/queries/{id}/responses` | owner student, Staff | 201 | 400, 401, 403, 404 |
| DELETE | `/api/queries/{id}` | Admin | 204 | 401, 403, 404 |
| PUT | `/api/queries/{id}/assign` | Admin (extra) | 204 | 400, 401, 403, 404 |
| GET | `/api/queries/stats` | Staff, Admin (**bonus**) | 200 | 401, 403 |
| POST | `/api/auth/token` | anyone (**bonus**, JWT) | 200 | 400, 401 |
| GET | `/api/auth/me`, POST `/api/auth/logout` | logged in | 200 / 204 | 401 |

A caller who may not reach a query (another student's, another department's) gets **404**, like in the MVC part, so ids cannot be probed. Paths under `/api` never answer with a redirect or an HTML page: not logged in = **401**, wrong role = **403**, with an empty body or JSON.

### Run and test with Postman
1. Do sections 1-5 above (SQL script or migrations, then `dotnet run`). Note the https address, normally `https://localhost:7100`.
2. Postman: **Import** both files from the `Postman/` folder, then choose the environment **SQMS Local** (top right). If your address is different, change `baseUrl` in the environment.
3. If Postman complains about the certificate: Settings > General > turn **SSL certificate verification** off, or run `dotnet dev-certs https --trust`.
4. Run the whole collection: right-click **SQMS API** > Run collection > Run. It logs in as student, staff and admin one after another (the cookie is kept by Postman), creates a test query, works on it, and deletes it at the end, so you can run it again and again.
5. The last request prints the results table (Console and **Visualize** tab). It is the table for the report.
The database must contain the sample data of `Database/SqmsDB.sql` (the collection uses the seeded users and queries 2 and 3).

### Bonus ideas
- **Swagger**: open `https://localhost:7100/swagger` (Development only). Log in with `POST /api/auth/login` inside Swagger (the cookie is kept by the browser) or get a token from `/api/auth/token` and press **Authorize**.
- **JWT**: `POST /api/auth/token` returns a signed token; send it as `Authorization: Bearer <token>`. A request with a Bearer header is checked as a JWT, any other request as the login cookie. The sample signing key in `appsettings.json` must be replaced in real use: `dotnet user-secrets set "Jwt:Key" "<at least 32 random characters>"`.
- **Stats endpoint**: `GET /api/queries/stats` returns the number of queries per status.
- **Postman scripts that save ids**: request 2.1 saves the new query id in `queryId`, request 7.1 saves the token in `jwtToken`; every later request uses them.
