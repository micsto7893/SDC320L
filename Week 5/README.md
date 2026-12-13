# Deer Run Property Manager

A C#/.NET console application for tracking property equipment and maintenance history with a local SQLite database.

Deer Run Property Manager was developed around the maintenance needs of a rural property. The application tracks equipment such as a well pump and a planned standby generator, along with service and planning notes. It began as a course project and is designed to be expanded over time.

## Features

- View an equipment inventory, details, and maintenance summaries.
- Add, update, and delete equipment records.
- Add, update, and delete maintenance records associated with equipment.
- Save changes in SQLite so they remain available after the program closes.
- Validate required input and numeric values, handle missing records, and confirm deletion.
- Use a console menu with equipment-specific displays.

## Technology

- C# and .NET 10
- Microsoft.Data.Sqlite
- SQLite (local database; no external server)

## Getting started

Install the .NET 10 SDK, clone or download the repository, and open a terminal in the folder containing `Deer_Run_Property_Manager.csproj`.

```powershell
dotnet restore
dotnet run
```

If Windows Smart App Control blocks your local Debug build, try:

```powershell
dotnet run -c Release
```

The application creates `deer_run.db` in the current working directory on first launch, preloading a sample well pump and a **planned** generator. The database is ignored by Git, and changes are preserved on later runs. Launch from the same working directory to use the same database.

Additionally you can turn 'Smart App Control' off in Windows Security while using this application, just don't forget to turn back on when complete.

## Using the application

Select a numbered menu option and press Enter. Equipment IDs identify equipment records; maintenance record numbers identify individual notes. When updating a record, press Enter to retain an existing value. Deletions require typing `YES`.

**Note:** Deleting an equipment record also deletes its associated maintenance records. Back up `deer_run.db` before deleting important information.

## Application design

`Equipment` is an abstract base class, and `WellPump` and `Generator` are derived equipment types. The base class uses a protected abstract method, `DisplaySpecificDetails()`, to display equipment-specific properties. `IMaintenanceTrackable` defines common maintenance behavior, and equipment objects contain `MaintenanceRecord` collections. `EquipmentRepository` encapsulates SQLite interactions using parameterized SQL queries.

## Project documentation

- [User Interaction Document](docs/User_Interaction_Document.docx)
- [Design Document](docs/Design_Document.docx)
- [Final Demonstration Screenshots](docs/Final_Demonstration_Screenshots.docx)

A video demonstration is not included in this version.

## Project Summary

**Project purpose:** Build a usable console application to manage equipment and maintenance on a rural property while applying object-oriented programming and database concepts.

**Completed work:** Implemented a console user interface, inheritance, composition, abstraction, an interface, polymorphism, overloaded constructors, access specifiers, and a two-table SQLite database with create/read/update/delete support for equipment and maintenance records.

**Challenges and solutions:** The project evolved over several phases from sample objects held in memory to saved records. Separating the SQLite operations into `EquipmentRepository` helped keep the database code apart from the menu, while the abstract `Equipment` class preserved the shared behavior of different equipment types. Release builds also offered a workaround when Windows blocked the local Debug DLL during development.

**Future improvements:** Expand equipment types (such as HVAC and propane), add scheduled maintenance reminders, support search and filtering, and provide export or backup tools. These are potential enhancements, not features of the current build.

**Author:** Michael Stoller
