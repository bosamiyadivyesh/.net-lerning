# Placement Dashboard — ASP.NET Core MVC

This project follows the ASP.NET Core MVC structure in the supplied DN-9 reference:
`Program.cs`, `Models/Placement.cs`, `Data/PlacementDb.cs`,
`Data/PlacementRepository.cs`, `Controllers/PlacementController.cs`,
`Views/Shared/_Layout.cshtml`, and `Views/Placement` Razor views.

## Requirements
- Visual Studio 2022 (ASP.NET and web development workload)
- .NET 8 SDK

## Run the project
1. Extract the ZIP file.
2. Open `PlacementDashboard.sln` in Visual Studio 2022.
3. Allow NuGet to restore packages.
4. Set `PlacementDashboard` as the startup project.
5. Press **F5** or **Ctrl+F5**.

The application creates `placement.db` automatically and inserts five sample student records on first run. The database file is created in the application working directory.

## Features
- Placement dashboard with total, placed, not-placed and average-package figures.
- Student records displayed in an MVC table (data control).
- Search by student name, enrollment number, department or company.
- Add, view, edit and delete student records.
- Placement report with print support and CSV export.
- SQLite database using Entity Framework Core.

## Important: Crystal Reports compatibility
The supplied DN-9 reference uses ASP.NET Core MVC. SAP Crystal Reports for Visual Studio is designed for the .NET Framework / ASP.NET Web Forms stack; it does **not** provide a supported native ASP.NET Core MVC report viewer. Therefore, this MVC project includes a printable placement report and CSV export instead of a Crystal `.rpt` viewer.

If your practical examiner strictly requires an actual Crystal Reports `.rpt` file and CrystalReportViewer control, the report component must be built in a separate ASP.NET Web Forms project targeting .NET Framework, or hosted as a separate reporting service. Do not add CrystalDecisions references to this .NET 8 project expecting them to work.

## Main files
- `Program.cs` — application setup, dependency injection, database initialization.
- `Models/Placement.cs` — placement entity and validation.
- `Data/PlacementDb.cs` — EF Core database context.
- `Data/PlacementRepository.cs` — database operations.
- `Controllers/PlacementController.cs` — dashboard, CRUD, report and CSV actions.
- `Views/Shared/_Layout.cshtml` — common page layout.
- `Views/Placement/*.cshtml` — dashboard, form, details and report pages.
- `wwwroot/css/site.css` — styling.
