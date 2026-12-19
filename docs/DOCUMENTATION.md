# Buklat — Library & Learning Resource Circulation System
Project Documentation & User Manual

---

## 1. Project Overview

Buklat is a web-based Library and Learning Resource Circulation System developed in C# using ASP.NET Core 8.0 and SQLite. The system supports library staff and academic learning commons in organizing learning materials, registering borrowers, checking out available copies, recording returns, and tracking overdue items.

The user interface takes visual inspiration from Open Library—prioritizing readability, warm paper contrast, serif catalog headings, structured subject browsing, and straightforward tabular records.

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
| Lawrenz Garcia | `@Renz5678` | Frontend UI & README | Open Library–inspired HTML/CSS layout, shelf/table views, live SSE table refresh, `README.md` |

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
| Code | string(16) | Required, Unique, 2–16 chars | Short subject code (e.g., CS, LIT, MATH) |
| Name | string(100) | Required, 2–100 chars | Full category name |
| Description | string(300) | Optional | Scope of materials under the category |
| DefaultLoanDays | int | Required, Range 1–90 | Default borrowing period in days |
| CreatedAt | DateTime | Required (UTC) | Record creation timestamp |

### Table 2: `ResourceItem`

| Column | Type | Constraints / Validation | Description |
| :--- | :--- | :--- | :--- |
| Id | int | Primary Key, Auto-increment | Unique resource identifier |
| CallNumber | string(32) | Required, Unique, 2–32 chars | Library catalog call number |
| Title | string(180) | Required, 2–180 chars | Title of book or learning resource |
| AuthorOrCreator | string(140) | Required, 2–140 chars | Author, editor, or issuing lab |
| IsbnOrAssetCode | string(40) | Optional | ISBN, ISSN, or hardware asset tag |
| ResourceType | string(40) | Required (Book, Textbook, Journal, Thesis, Equipment, Digital Media) | Material format classification |
| PublicationYear | int | Optional, Range 1450–2100 | Year of publication or acquisition |
| ShelfLocation | string(60) | Required | Physical shelf or desk location |
| TotalCopies | int | Required, Range 1–500 | Total inventory copies owned |
| AvailableCopies | int | Required, 0 to TotalCopies | Copies currently available on shelf |
| Summary | string(500) | Optional | Brief description or kit contents |
| CoverColor | string(16) | Default `#24476B` | Muted cloth binding color for shelf cover display |
| CategoryId | int | Required, Foreign Key -> ResourceCategory.Id | Assigned subject category |
| CreatedAt | DateTime | Required (UTC) | Record creation timestamp |

### Table 3: `LibraryMember`

| Column | Type | Constraints / Validation | Description |
| :--- | :--- | :--- | :--- |
| Id | int | Primary Key, Auto-increment | Unique member identifier |
| MemberCode | string(24) | Required, Unique, 3–24 chars | Library card / member ID (e.g., MEM-2026-001) |
| FullName | string(120) | Required, 2–120 chars | Borrower's full name |
| Email | string(150) | Required, Unique, Valid Email | Contact email address |
| Phone | string(30) | Optional | Contact mobile or telephone number |
| Department | string(100) | Required | Academic program, college, or office |
| MemberType | string(30) | Required (Student, Faculty, Staff, Researcher) | Borrower classification |
| Status | string(20) | Required (Active, Suspended, Inactive) | Borrowing eligibility status |
| MaxBorrowLimit | int | Required, Range 1–20 | Maximum concurrent active loans allowed |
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

## 5. CRUD Operations, Validation, and Real-Time Updates

| Module | Validation & Error Handling Rules | Real-Time Update Behavior |
| :--- | :--- | :--- |
| Categories (`/api/categories`) | Rejects duplicate category codes (HTTP 409); validates loan days between 1 and 90; blocks deletion if any `ResourceItem` still references the category (HTTP 409). | Publishes `categories` SSE event; refreshes subject ribbon, categories table, resource form dropdown, and summary strip. |
| Resources (`/api/resources`) | Rejects duplicate call numbers (HTTP 409); verifies category exists; prevents lowering `TotalCopies` below currently checked-out copies (HTTP 400); blocks deletion if circulation records reference the item (HTTP 409). | Publishes `resources` SSE event; refreshes catalog shelf cards, catalog table, checkout dropdowns, and summary strip. |
| Members (`/api/members`) | Rejects duplicate member codes and duplicate emails (HTTP 409); validates email format and allowed types/statuses; blocks deletion if active or historical loans reference the member (HTTP 409). | Publishes `members` SSE event; refreshes members table, checkout member dropdown, and summary strip. |
| Circulation (`/api/circulation`) | Rejects check-outs for Suspended/Inactive members, members at `MaxBorrowLimit`, duplicate unreturned copies of the same item, or items with `0` available copies; rejects past due dates; executes copy decrement/increment inside SQLite transactions; computes `Overdue` status and days late dynamically. | Publishes `circulation` SSE event; refreshes ledger table, catalog shelf availability, member active loan counts, and summary strip across all connected browser tabs. |

---

## 6. Installation and Startup Instructions

1. Install the [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).
2. Clone the repository and open PowerShell or a terminal in the project folder:

```powershell
git clone [https://github.com/MenjiTwo/buklat.git](https://github.com/MenjiTwo/buklat.git)
cd buklat
```

3. Restore dependencies and run the application:

```powershell
dotnet restore
dotnet run
```

4. Open a web browser and go to `http://localhost:5080`.

---

## 7. User Manual

### 7.1 Overview and Navigation

The Buklat interface uses a classic Open Library–inspired layout consisting of:
- A dark top bar (`BUKLAT ARCHIVE`) displaying live catalog counts and a shortcut to the Circulation Desk.
- A two-tier warm parchment header containing the `BUKLAT LIBRARY` brand link, a global search bar with a scope selector (`All`, `Subjects`, `Members`, `Loans`), quick `+ Add Book` / `Check Out` actions, and an icon sub-navigation bar (`Browse Catalog`, `Categories`, `Members`, `Circulation Desk`).
- Three outline-icon feature cards under **Welcome to Buklat** summarizing live catalog availability, active/overdue loans, and registered members.

### 7.2 Managing Catalog Resources (`ResourceItem`)

1. Open the **Browse Catalog** tab.
2. Under **Browse the stacks**, click **Featured** or any fanned subject card (for example, `CS · Computer Science`) to open that category's warm shelf panel and filter titles by subject.
3. Use the **Jump to** links (`All items`, `Available now`, `Books`, `Textbooks`, `Lab Kits & Media`), filter box, resource type dropdown, or **Available only** checkbox to narrow results.
4. Browse book covers horizontally using the left/right carousel arrows, click any book jacket to open the **Catalog Record** detail dialog (`Borrow Copy`, `Edit Record`, `Delete Resource`), or click the **Borrow** button directly below a cover.
5. Switch between **Shelf** and **Table** views using the toggle in the top-right corner of the shelf panel (or click **See table**).
6. To add a new resource, click **+ Add Resource** (or **+ Add Book** in the header), complete the required fields (Call Number, Category, Title, Author/Creator, Resource Type, Total Copies, Shelf Location), and click **Save Resource**.
7. To modify an existing item, click **Edit** beneath a shelf cover or inside the table/detail dialog, adjust the fields, and click **Update Resource**.
8. To remove an item with no circulation references, open its detail view or Table View, click **Delete**, and confirm in the dialog.

### 7.3 Managing Resource Categories (`ResourceCategory`)

1. Open the **Categories** tab.
2. Use the search box to filter categories by code, name, or description.
3. Click **+ Add Category**, enter a unique Code (e.g., `HIST`), Category Name, Default Loan Days (1–90), and optional Description, then click **Save Category**.
4. Click **View Items** on any category row to jump directly to the filtered catalog view for that subject.
5. Click **Edit** to update loan policies or names, or **Delete** to remove an unused category. Attempting to delete a category that still contains catalog items displays a validation message explaining how many items depend on it.

### 7.4 Managing Library Members (`LibraryMember`)

1. Open the **Members** tab.
2. Filter the directory by keyword, Member Type (`Student`, `Faculty`, `Researcher`, `Staff`), or Account Status (`Active`, `Suspended`, `Inactive`).
3. Click **+ Register Member**, provide a unique Member Code, Full Name, unique Email Address, Department, Type, Status, and Max Borrow Limit, and click **Save Member**.
4. Click **Check Out** on an active member row to open the Quick Borrow dialog pre-filled with that member.
5. Click **Edit** to change borrowing limits or suspend an account, or **Delete** to remove a member with no circulation records.

### 7.5 Circulation Desk: Borrowing, Returning, and Overdue Tracking (`CirculationLog`)

#### Checking Out a Resource

Option A (From the Catalog): Click the blue **Borrow** button on any available book card or table row, choose an active member, confirm the auto-calculated Due Date, and click **Confirm Check-Out**.

Option B (From the Circulation Desk):
1. Open the **Circulation Desk** tab.
2. In the **Issue / Check Out a Resource** panel, select an Active Member and an Available Resource.
3. The Due Date field fills automatically using the resource's category default loan period and can be adjusted if needed.
4. Add optional desk notes and click **Check Out Item**.
5. The new transaction appears immediately in the circulation table, and the resource's shelf availability decrements by 1.

#### Processing a Return

1. Locate an active (`Borrowed` or `Overdue`) entry in the Circulation Desk table.
2. Click **Return** on that row.
3. Select the inspected return condition (`Good`, `Fair`, `Damaged`, or `Lost`) and add any notes.
4. Click **Confirm Return**. Returning an item as `Good`, `Fair`, or `Damaged` marks the log `Returned` and restores 1 available copy to the shelf. Selecting `Lost` marks the log `Lost` and keeps the copy unavailable.

#### Editing or Deleting a Circulation Record

1. Click **Edit** on any circulation record to adjust the Due Date, Status, Condition, or Notes.
2. Click **Delete** to remove a record. If an unreturned loan is deleted, Buklat automatically restores 1 copy to `AvailableCopies`.

---

## 8. Version Control & Repository

- **Public Repository:** https://github.com/MenjiTwo/buklat
- **Branching Workflow:** Dedicated feature branches (`feature/database-models`, `feature/categories-api`, `feature/resources-api`, `feature/members-crud`, `feature/circulation-sse`, `feature/openlibrary-ui`, `docs/readme-setup`, `docs/readme-and-manual`) merged incrementally into `dev`, then merged into `main` via Pull Request.
- **Submission Proofs:** Raw application screenshots and GitHub branch, commit, and Pull Request proofs are included in the submitted Google Docs documentation.