# Buklat — Library & Learning Resource Circulation System

## Project Overview

**Buklat** is a database-driven Library & Learning Resource Circulation System built with C# and ASP.NET Core 8.0. It manages library collections, subject categories, registered borrowers, and daily check-out/return transactions through a clean catalog interface inspired by Open Library.

All create, update, delete, borrow, and return actions persist to a local SQLite database via Entity Framework Core and broadcast updates in real time to open browser sessions using Server-Sent Events (SSE).

---

## Core Modules & Entities

| Entity | Description | Key Operations |
| :--- | :--- | :--- |
| `ResourceCategory` | Subject classifications and default borrowing durations | Create, search, edit, delete (protected when assigned items exist) |
| `ResourceItem` | Books, textbooks, journals, theses, media, and lab equipment | Create, search/filter by subject/type/availability, shelf & table views, edit, delete |
| `LibraryMember` | Registered students, faculty, researchers, and staff | Register, search/filter by type & status, enforce borrow limits, edit, delete |
| `CirculationLog` | Borrowing, return, overdue tracking, and condition records | Check out items, process returns, track overdue days, edit/void records with copy sync |

---

## Team Members & Roles

| Member | Role / Module Focus |
| :--- | :--- |
| Emilio Villanueva | Project Lead, ASP.NET Core Scaffold, EF Core Data Layer (`BuklatDbContext`, `DbSeeder`) & Integration |
| Matthew Mentes | Shared Validation DTOs & `ResourceCategory` CRUD API |
| Lance Valerio | `ResourceItem` Catalog API, Search/Filtering & Dashboard Summary Metrics |
| Mark Jason Manlapaz | `LibraryMember` Directory CRUD, Duplicate Checks & System Documentation |
| Klarence Celso | `CirculationLog` Borrow/Return Workflow & Real-Time SSE Event Bus |
| Lawrenz Garcia | Open Library–Inspired Frontend UI, Live Table Sync & `README.md` |

---

## System Architecture & Tech Stack

| Layer | Technology | Responsibility |
| :--- | :--- | :--- |
| Web Backend & API | C# / ASP.NET Core 8.0 (`net8.0`) | REST API controllers, request validation, transactional circulation logic, static file serving |
| Data Access (ORM) | Entity Framework Core 8.0.11 | Relational mapping, unique indexes, restrict-delete referential integrity, database seeding |
| Database | SQLite (`buklat.db`, WAL mode) | Zero-configuration persistent relational storage |
| Real-Time Updates | Server-Sent Events (`System.Threading.Channels`) | Broadcasts CRUD and circulation changes to all connected clients via `/api/events` |
| Frontend UI | HTML5, CSS3, Vanilla JavaScript | Catalog shelf/table views, subject ribbon, circulation desk, modals, and live table refresh |

### Project Structure

```text
Buklat/
├── Buklat.csproj                   # .NET 8.0 web project definition
├── Program.cs                      # DI setup, validation error formatting, DB init, routing
├── appsettings.json                # SQLite connection string & logging settings
├── Properties/
│   └── launchSettings.json         # Local HTTP launch profile (http://localhost:5080)
├── Models/
│   ├── ResourceCategory.cs         # Category entity
│   ├── ResourceItem.cs             # Catalog item entity
│   ├── LibraryMember.cs            # Member entity
│   ├── CirculationLog.cs           # Borrowing/return ledger entity
│   └── Dtos.cs                     # Request validation DTO records
├── Data/
│   ├── BuklatDbContext.cs          # EF Core context, indexes, and foreign keys
│   └── DbSeeder.cs                 # Initial catalog, member, and circulation seed data
├── Services/
│   └── RealtimeEventBus.cs         # Channel-based publish/subscribe bus for SSE
├── Controllers/
│   ├── CategoriesController.cs     # /api/categories CRUD endpoints
│   ├── ResourcesController.cs      # /api/resources CRUD & catalog filter endpoints
│   ├── MembersController.cs        # /api/members CRUD & status filter endpoints
│   ├── CirculationController.cs    # /api/circulation borrow, return, edit, delete endpoints
│   ├── DashboardController.cs      # /api/dashboard/summary live metrics endpoint
│   └── EventsController.cs         # /api/events SSE stream endpoint
├── wwwroot/
│   ├── index.html                  # Main application layout and modals
│   ├── css/buklat.css              # Open Library–inspired classic catalog stylesheet
│   └── js/app.js                   # Client state, API handlers, SSE sync, DOM rendering
└── docs/
    └── DOCUMENTATION.md            # Project overview, architecture, and user manual
```

---

## Setup & Installation Steps

### Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### Running Locally

1. Clone the repository and enter the project folder:

```powershell
git clone [https://github.com/MenjiTwo/buklat.git](https://github.com/MenjiTwo/buklat.git)
cd buklat
```

2. Restore NuGet packages and build the project:

```powershell
dotnet restore
dotnet build
```

3. Run the application:

```powershell
dotnet run
```

4. Open your browser and navigate to:

```text
http://localhost:5080
```

On first launch, Buklat automatically creates `buklat.db` in the project directory and populates sample categories, catalog resources, library members, and circulation records. To reset the database to its initial dataset, stop the app, delete `buklat.db` (along with any `.db-wal`/`.db-shm` files), and run `dotnet run` again.

---

## REST API Summary

| Endpoint | Methods | Purpose |
| :--- | :--- | :--- |
| `/api/dashboard/summary` | `GET` | Live counts for titles, shelf copies, active members, active loans, overdue & returned items |
| `/api/categories` | `GET`, `POST` | List/search categories or create a new category |
| `/api/categories/{id}` | `GET`, `PUT`, `DELETE` | Retrieve, update, or delete a category (blocked if items exist) |
| `/api/resources` | `GET`, `POST` | List/filter catalog items (`q`, `categoryId`, `type`, `availableOnly`) or add an item |
| `/api/resources/{id}` | `GET`, `PUT`, `DELETE` | Retrieve, update (with copy-count integrity check), or delete a resource |
| `/api/members` | `GET`, `POST` | List/filter members (`q`, `status`, `memberType`) or register a member |
| `/api/members/{id}` | `GET`, `PUT`, `DELETE` | Retrieve, update, or delete a member (blocked if loans exist) |
| `/api/circulation` | `GET`, `POST` | List/filter circulation logs (`q`, `status`) or check out a resource |
| `/api/circulation/{id}/return` | `POST` | Process an item return with condition (`Good`, `Fair`, `Damaged`, `Lost`) |
| `/api/circulation/{id}` | `PUT`, `DELETE` | Update due date/status/notes or delete a record (restoring copy counts safely) |
| `/api/events` | `GET` | Server-Sent Events stream for real-time table synchronization |

---

## Documentation

- **Repository:** [https://github.com/MenjiTwo/buklat](https://github.com/MenjiTwo/buklat)
- **System Documentation & User Manual:** See [`docs/DOCUMENTATION.md`](docs/DOCUMENTATION.md)