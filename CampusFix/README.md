# CampusFix — Smart College Complaint Management System

CampusFix lets a student report a campus issue, attach a photo, and follow its history. An administrator assigns a department, sets priority, records the resolution and exports filtered reports.

## Run on Windows or Linux

Install the .NET 10 SDK. Extract the ZIP and open a terminal in the folder containing CampusFix.csproj. The first restore needs internet access to NuGet.

```sh
dotnet restore
dotnet build -c Release --no-restore
dotnet run -c Release --no-build --launch-profile http
```

Open **http://localhost:5217**. The development launch profile creates App_Data/campusfix.db, applies both EF migrations, and seeds eight categories, four departments, six complaints and the following demo accounts. Restarting keeps your changes.

| Role | Email | Password |
| --- | --- | --- |
| Student | student@campusfix.test | CampusStudent@123 |
| Admin | admin@campusfix.test | CampusAdmin@123 |

## Five-minute demonstration

1. Sign in as the student. Report a projector problem under Classroom, choose High priority, enter the room and optionally attach a JPEG or PNG. Copy its CF reference.
2. Open the complaint to view the submission event. Students can edit or delete their own pending complaints.
3. Sign in as admin in a second browser profile. Search the reference, open the complaint, assign Facilities and change its status to Assigned.
4. Move it to In Progress, then Resolved. Add a resolution remark. Refresh the student’s detail page to see the history.
5. Open Reports, filter by Resolved and export the CSV. The dashboard derives totals and charts from the same records.

## Docker

Run these commands from the project folder with Docker running. The named volume keeps the database and sign-in keys across container restarts.

```sh
docker build -t campusfix .
docker run --rm -p 127.0.0.1:8080:8080 -e DemoMode=true -v campusfix-data:/app/App_Data campusfix
```

Open **http://localhost:8080**. For a non-demo deployment use a fresh volume, keep DemoMode false and provide Admin__Email and Admin__Password through the deployment environment before the first start. Use HTTPS at your reverse proxy. Turning demo mode off does not remove previously seeded accounts.

## Architecture for the viva

| Component | Responsibility |
| --- | --- |
| Controllers/AccountController.cs | Registration, cookie sign-in, profile and logout through ASP.NET Core Identity |
| Controllers/TicketsController.cs | Student submissions and edits, protected attachments, admin triage and ticket history |
| Controllers/AdminController.cs | Student access, category management and CSV reports |
| Services/DeskService.cs | Ownership-scoped queries, filters and dashboard counts |
| Services/CampusImage.cs | Image type and dimension checks for bounded JPEG and PNG uploads |
| Data/ApplicationDbContext.cs | EF Core mappings for Identity and complaint data |
| Data/Migrations and Data/Seed.cs | Database evolution and demo initialization |
| Views and wwwroot | Razor, Bootstrap 5, responsive layout, themes and Chart.js |

Each complaint belongs to a student and a category. A department is optional until assignment. Each update belongs to one complaint. Revision numbers prevent one user from silently overwriting another user's changes. Resolution or rejection requires a remark. Account suspension invalidates existing student sessions. All write forms use anti-forgery tokens.

Images are stored in SQLite and returned through a role- and ownership-checked endpoint. Bootstrap and form-validation assets are bundled. Chart.js and Bootstrap Icons load from jsDelivr. When Chart.js is unavailable, the dashboard displays the chart totals as text.

## Test the application

After the Release build, run the workflow test with Python 3. It starts the compiled app on an available loopback port, creates a temporary demo database, exercises both roles, and removes its temporary data when finished.

```sh
python tests/workflow.py
```

On Linux use `python3` if that is the installed command. The test checks registration, sign-in, profile editing, submission, complaint privacy, department assignment, resolution, history, filtered CSV and logout. The application itself requires only .NET.
