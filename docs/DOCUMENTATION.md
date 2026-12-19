# Buklat â€” Library & Learning Resource Circulation System
Project Documentation & User Manual

---

## 1. Project Overview

Buklat is a web-based Library and Learning Resource Circulation System developed in C# using ASP.NET Core 8.0 and SQLite. The system supports library staff and academic learning commons in organizing learning materials, registering borrowers, checking out available copies, recording returns, and tracking overdue items.

The user interface takes visual inspiration from Open Libraryâ€”prioritizing readability, warm paper contrast, serif catalog headings, structured subject browsing, and straightforward tabular records.

### Objectives

1. Provide complete, database-connected CRUD (Create, Read, Update, Delete) management for four core entities: Resource Categories, Resource Items, Library Members, and Circulation Logs.
2. Enforce library business rules and referential integrity at the database and API layers (unique codes/call numbers, borrow limits, member account status checks, copy availability tracking, and safe deletion rules).
3. Deliver immediate, real-time table updates across open sessions whenever catalog, member, or circulation records change.
4. Offer an accessible, clean, and reliable web interface that operates locally with minimal setup.

---

## 2. Team Members and Roles

| Member Name | GitHub | Assigned Role | Primary Responsibilities |
| :--- | :--- | :--- | :--- |
| Emilio Villanueva | `@MenjiTwo` | Project Lead & Data Layer | ASP.NET Core scaffold, EF Core `BuklatDbContext`, `DbSeeder`, branch integration |
| Matthew Mentes | `@kuroketai` | Categories & Validation DTOs | Shared request/response DTOs, `ResourceCategory` CRUD API and validation |
| Lance Valerio | `@lv-ruki021` | Catalog & Dashboard API | `ResourceItem` CRUD endpoints, multi-filter search, copy tracking, dashboard summary |
| Mark Jason Manlapaz | `@MarkJason137` | Members Module & Documentation | `LibraryMember` CRUD API, uniqueness/status enforcement, system documentation |
| Klarence Celso | `@Paluxence` | Circulation & Real-Time Sync | `CirculationLog` borrow/return transactions, `RealtimeEventBus`, `/api/events` SSE |
| Lawrenz Garcia | `@Renz5678` | Frontend UI & README | Open Libraryâ€“inspired HTML/CSS layout, shelf/table views, live SSE table refresh, `README.md` |

---

## 3. System Architecture and Technology Stack

Buklat follows a layered client-server architecture packaged as a single ASP.NET Core 8.0 web application:

1. **Presentation Layer (`wwwroot/`)**: Semantic HTML5, custom CSS3 (`buklat.css`), and modular vanilla JavaScript (`app.js`). The client renders four tabbed workspaces (Browse Catalog, Categories, Members, Circulation Desk), communicates with REST endpoints via `fetch()`, and subscribes to live change notifications through `EventSource`.
2. **Application / API Layer (`Controllers/`, `Services/`)**: ASP.NET Core MVC API controllers validate incoming DTOs, enforce business rules, execute atomic SQLite transactions for borrowing and returning resources, and emit change events through `RealtimeEventBus`.
3. **Data Layer (`Models/`, `Data/`)**: Entity Framework Core 8.0.11 maps strongly typed C# entities to SQLite tables (`buklat.db`) with unique indexes and `Restrict` foreign key constraints. `DbSeeder` initializes sample records automatically on first launch.

### Technology Stack

| Component | Technology / Version | Purpose |
| :--- | :--- | :--- |
| Programming Language | C# (.NET 8.0) | Backend application logic and entity models |
| Web Framework | ASP.NET Core 8.0 | REST API controllers, validation pipeline, static web hosting |
| ORM | Entity Framework Core 8.0.11 | Database schema generation, LINQ querying, transactional persistence |
| Database Engine | SQLite (`buklat.db`) | Lightweight, file-based relational database with WAL mode and foreign keys |
| Real-Time Transport | Server-Sent Events (`System.Threading.Channels`) | Pushes live update notifications so tables refresh automatically |
| Frontend | HTML5, CSS3, Vanilla JavaScript | Catalog shelf/table UI, search/filters, modals, form handling |

---

## 4. Database Entities and Relationships

### Entity Relationship Summary

- One `ResourceCategory` contains zero or many `ResourceItem` records (`1 : N`, delete restricted while items exist).
- One `ResourceItem` can appear in zero or many `CirculationLog` records (`1 : N`, delete restricted while logs exist).
- One `LibraryMember` can have zero or many `CirculationLog` records (`1 : N`, delete restricted while logs exist).

### Table 1: `ResourceCategory`

| Column | Type | Constraints / Validation | Description |
| :--- | :--- | :--- | :--- |
| Id | int | Primary Key, Auto-increment | Unique category identifier |
| Code | string(16) | Required, Unique, 2â€“16 chars | Short subject code (e.g., CS, LIT, MATH) |
| Name | string(100) | Required, 2â€“100 chars | Full category name |
| Description | string(300) | Optional | Scope of materials under the category |
| DefaultLoanDays | int | Required, Range 1â€“90 | Default borrowing period in days |
| CreatedAt | DateTime | Required (UTC) | Record creation timestamp |

### Table 2: `ResourceItem`

| Column | Type | Constraints / Validation | Description |
| :--- | :--- | :--- | :--- |
| Id | int | Primary Key, Auto-increment | Unique resource identifier |
| CallNumber | string(32) | Required, Unique, 2â€“32 chars | Library catalog call number |
| Title | string(180) | Required, 2â€“180 chars | Title of book or learning resource |
| AuthorOrCreator | string(140) | Required, 2â€“140 chars | Author, editor, or issuing lab |
| IsbnOrAssetCode | string(40) | Optional | ISBN, ISSN, or hardware asset tag |
| ResourceType | string(40) | Required (Book, Textbook, Journal, Thesis, Equipment, Digital Media) | Material format classification |
| PublicationYear | int | Optional, Range 1450â€“2100 | Year of publication or acquisition |
| ShelfLocation | string(60) | Required | Physical shelf or desk location |
| TotalCopies | int | Required, Range 1â€“500 | Total inventory copies owned |
| AvailableCopies | int | Required, 0 to TotalCopies | Copies currently available on shelf |
| Summary | string(500) | Optional | Brief description or kit contents |
| CoverColor | string(16) | Default `#24476B` | Muted cloth binding color for shelf cover display |
| CategoryId | int | Required, Foreign Key -> ResourceCategory.Id | Assigned subject category |
| CreatedAt | DateTime | Required (UTC) | Record creation timestamp |

### Table 3: `LibraryMember`

| Column | Type | Constraints / Validation | Description |
| :--- | :--- | :--- | :--- |
| Id | int | Primary Key, Auto-increment | Unique member identifier |
| MemberCode | string(24) | Required, Unique, 3â€“24 chars | Library card / member ID (e.g., MEM-2026-001) |
| FullName | string(120) | Required, 2â€“120 chars | Borrower's full name |
| Email | string(150) | Required, Unique, Valid Email | Contact email address |
| Phone | string(30) | Optional | Contact mobile or telephone number |
| Department | string(100) | Required | Academic program, college, or office |
| MemberType | string(30) | Required (Student, Faculty, Staff, Researcher) | Borrower classification |
| Status | string(20) | Required (Active, Suspended, Inactive) | Borrowing eligibility status |
| MaxBorrowLimit | int | Required, Range 1â€“20 | Maximum concurrent active loans allowed |
| RegisteredAt | DateTime | Required (UTC) | Registration timestamp |

### Table 4: `CirculationLog`

| Column | Type | Constraints / Validation | Description |
| :--- | :--- | :--- | :--- |
| Id | int | Primary Key, Auto-increment | Unique transaction identifier |
| ReferenceNumber | string(32) | Required, Unique | Auto-generated circulation reference (e.g., CIR-2026-0001) |
| ResourceItemId | int | Required, Foreign Key -> ResourceItem.Id | Borrowed resource |
| LibraryMemberId | int | Required, Foreign Key -> LibraryMember.Id | Borrowing member |
| BorrowedAt | DateTime | Required (UTC) | Check-out date and time |
| DueDate | DateTime | Required (UTC), >= BorrowedAt | Expected return date |
| ReturnedAt | DateTime | Nullable (UTC) | Actual return date and time |
| Status | string(20) | Required (Borrowed, Returned, Overdue, Lost) | Current transaction status |
| ConditionOnReturn | string(40) | Optional (Good, Fair, Damaged, Lost) | Condition inspected on return |
| Notes | string(300) | Optional | Circulation desk notes |

---

