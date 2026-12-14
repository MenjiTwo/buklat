using Buklat.Models;
using Microsoft.EntityFrameworkCore;

namespace Buklat.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(BuklatDbContext db)
    {
        await db.Database.EnsureCreatedAsync();

        if (await db.ResourceCategories.AnyAsync())
        {
            return;
        }

        var now = DateTime.UtcNow;

        var categories = new List<ResourceCategory>
        {
            new()
            {
                Code = "CS",
                Name = "Computer Science & IT",
                Description = "Software engineering, algorithms, databases, networking, and systems programming titles.",
                DefaultLoanDays = 7,
                CreatedAt = now.AddDays(-60)
            },
            new()
            {
                Code = "LIT",
                Name = "Literature & Filipiniana",
                Description = "Philippine novels, world literature, essays, historical narratives, and literary criticism.",
                DefaultLoanDays = 14,
                CreatedAt = now.AddDays(-60)
            },
            new()
            {
                Code = "MATH",
                Name = "Mathematics & Statistics",
                Description = "Calculus, discrete mathematics, linear algebra, probability theory, and statistical methods.",
                DefaultLoanDays = 7,
                CreatedAt = now.AddDays(-58)
            },
            new()
            {
                Code = "ENG",
                Name = "Engineering & Applied Sciences",
                Description = "Electronics, circuit analysis, mechanics, embedded systems, and technical handbooks.",
                DefaultLoanDays = 7,
                CreatedAt = now.AddDays(-55)
            },
            new()
            {
                Code = "REF",
                Name = "Reference & Research Journals",
                Description = "Peer-reviewed periodicals, academic theses, encyclopedias, and short-loan reserve guides.",
                DefaultLoanDays = 3,
                CreatedAt = now.AddDays(-50)
            },
            new()
            {
                Code = "MEDIA",
                Name = "Learning Kits & Media",
                Description = "Microcontroller lab kits, scientific calculators, instructional DVDs, and audio study packs.",
                DefaultLoanDays = 5,
                CreatedAt = now.AddDays(-45)
            }
        };

        db.ResourceCategories.AddRange(categories);
        await db.SaveChangesAsync();

        var catByCode = categories.ToDictionary(c => c.Code, c => c.Id);

        var resources = new List<ResourceItem>
        {
            new()
            {
                CallNumber = "QA76.73 .C153 2024",
                Title = "C# 12 and .NET 8 — Modern Cross-Platform Development",
                AuthorOrCreator = "Mark J. Price",
                IsbnOrAssetCode = "978-1-83763-587-0",
                ResourceType = "Book",
                PublicationYear = 2024,
                ShelfLocation = "Main Stacks - A1",
                TotalCopies = 4,
                AvailableCopies = 3,
                CoverColor = "#24476B",
                Summary = "Comprehensive guide to C# fundamentals, ASP.NET Core web services, and Entity Framework Core data access.",
                CategoryId = catByCode["CS"],
                CreatedAt = now.AddDays(-40)
            },
            new()
            {
                CallNumber = "QA76.9 .D3 K54 2022",
                Title = "Designing Data-Intensive Applications",
                AuthorOrCreator = "Martin Kleppmann",
                IsbnOrAssetCode = "978-1-4493-7332-0",
                ResourceType = "Textbook",
                PublicationYear = 2022,
                ShelfLocation = "Main Stacks - A2",
                TotalCopies = 3,
                AvailableCopies = 2,
                CoverColor = "#7A2E2A",
                Summary = "Principles of reliable, scalable, and maintainable storage engines, transactions, and distributed systems.",
                CategoryId = catByCode["CS"],
                CreatedAt = now.AddDays(-39)
            },
            new()
            {
                CallNumber = "QA76.76 .R42 M37 2020",
                Title = "Clean Architecture: A Craftsman's Guide",
                AuthorOrCreator = "Robert C. Martin",
                IsbnOrAssetCode = "978-0-13-449416-6",
                ResourceType = "Book",
                PublicationYear = 2020,
                ShelfLocation = "Main Stacks - A2",
                TotalCopies = 3,
                AvailableCopies = 3,
                CoverColor = "#3B5949",
                Summary = "Practical software architecture patterns covering component boundaries, dependency inversion, and maintainability.",
                CategoryId = catByCode["CS"],
                CreatedAt = now.AddDays(-38)
            },
            new()
            {
                CallNumber = "PQ8897 .R5 N6 2018",
                Title = "Noli Me Tangere (Annotated Edition)",
                AuthorOrCreator = "Jose Rizal",
                IsbnOrAssetCode = "978-971-08-7012-4",
                ResourceType = "Book",
                PublicationYear = 2018,
                ShelfLocation = "Filipiniana - F1",
                TotalCopies = 5,
                AvailableCopies = 4,
                CoverColor = "#6E4E2E",
                Summary = "Classic Philippine novel examining colonial society, reform, and national identity with historical footnotes.",
                CategoryId = catByCode["LIT"],
                CreatedAt = now.AddDays(-36)
            },
            new()
            {
                CallNumber = "PL6058.9 .B38 D4 2019",
                Title = "Dekada '70",
                AuthorOrCreator = "Lualhati Bautista",
                IsbnOrAssetCode = "978-971-17-9025-1",
                ResourceType = "Book",
                PublicationYear = 2019,
                ShelfLocation = "Filipiniana - F2",
                TotalCopies = 4,
                AvailableCopies = 4,
                CoverColor = "#5C3D52",
                Summary = "Award-winning Filipino novel following a middle-class family navigating the political upheavals of the 1970s.",
                CategoryId = catByCode["LIT"],
                CreatedAt = now.AddDays(-35)
            },
            new()
            {
                CallNumber = "QA39.3 .R67 2021",
                Title = "Discrete Mathematics and Its Applications",
                AuthorOrCreator = "Kenneth H. Rosen",
                IsbnOrAssetCode = "978-1-259-67651-2",
                ResourceType = "Textbook",
                PublicationYear = 2021,
                ShelfLocation = "Science Wing - M1",
                TotalCopies = 4,
                AvailableCopies = 3,
                CoverColor = "#2E5A6B",
                Summary = "Core logic, proofs, combinatorics, graph theory, and discrete structures for computer science students.",
                CategoryId = catByCode["MATH"],
                CreatedAt = now.AddDays(-33)
            },
            new()
            {
                CallNumber = "QA184.2 .S77 2023",
                Title = "Introduction to Linear Algebra (6th Edition)",
                AuthorOrCreator = "Gilbert Strang",
                IsbnOrAssetCode = "978-1-7331466-7-8",
                ResourceType = "Textbook",
                PublicationYear = 2023,
                ShelfLocation = "Science Wing - M2",
                TotalCopies = 2,
                AvailableCopies = 2,
                CoverColor = "#3D4F6E",
                Summary = "Matrix theory, vector spaces, eigenvalues, orthogonality, and applications in engineering and data science.",
                CategoryId = catByCode["MATH"],
                CreatedAt = now.AddDays(-30)
            },
            new()
            {
                CallNumber = "TK7867 .A44 2021",
                Title = "Fundamentals of Electric Circuits",
                AuthorOrCreator = "Charles K. Alexander & Matthew Sadiku",
                IsbnOrAssetCode = "978-1-260-22640-9",
                ResourceType = "Textbook",
                PublicationYear = 2021,
                ShelfLocation = "Engineering Wing - E3",
                TotalCopies = 3,
                AvailableCopies = 3,
                CoverColor = "#694B2B",
                Summary = "Step-by-step foundations in DC/AC circuit analysis, operational amplifiers, Laplace transforms, and filters.",
                CategoryId = catByCode["ENG"],
                CreatedAt = now.AddDays(-28)
            },
            new()
            {
                CallNumber = "Q180.55 .P45 2025",
                Title = "Philippine Journal of Computing & Applied Research Vol. 14",
                AuthorOrCreator = "University Research Council",
                IsbnOrAssetCode = "ISSN 2467-8910",
                ResourceType = "Journal",
                PublicationYear = 2025,
                ShelfLocation = "Periodicals - R1",
                TotalCopies = 2,
                AvailableCopies = 2,
                CoverColor = "#4F5A45",
                Summary = "Peer-reviewed compilation of undergraduate and graduate computing research studies across local campuses.",
                CategoryId = catByCode["REF"],
                CreatedAt = now.AddDays(-24)
            },
            new()
            {
                CallNumber = "LAB-KIT-014",
                Title = "Arduino Uno R4 Starter Sensor & Breadboard Kit",
                AuthorOrCreator = "Learning Commons Hardware Lab",
                IsbnOrAssetCode = "ASSET-MCU-014",
                ResourceType = "Equipment",
                PublicationYear = 2025,
                ShelfLocation = "Media Counter - L1",
                TotalCopies = 3,
                AvailableCopies = 2,
                CoverColor = "#2E615E",
                Summary = "Complete prototyping case with microcontroller board, jumper wires, ultrasonic sensor, LCD display, and resistor pack.",
                CategoryId = catByCode["MEDIA"],
                CreatedAt = now.AddDays(-20)
            }
        };

        db.ResourceItems.AddRange(resources);
        await db.SaveChangesAsync();

        var members = new List<LibraryMember>
        {
            new()
            {
                MemberCode = "MEM-2026-001",
                FullName = "Clarissa Mendoza",
                Email = "clarissa.mendoza@buklat.edu.ph",
                Phone = "0917-552-1042",
                Department = "BS Computer Science",
                MemberType = "Student",
                Status = "Active",
                MaxBorrowLimit = 5,
                RegisteredAt = now.AddDays(-45)
            },
            new()
            {
                MemberCode = "MEM-2026-002",
                FullName = "Rafael D. Soriano",
                Email = "rafael.soriano@buklat.edu.ph",
                Phone = "0918-410-8821",
                Department = "BS Information Technology",
                MemberType = "Student",
                Status = "Active",
                MaxBorrowLimit = 5,
                RegisteredAt = now.AddDays(-42)
            },
            new()
            {
                MemberCode = "MEM-2026-003",
                FullName = "Prof. Elena Villanueva",
                Email = "elena.villanueva@buklat.edu.ph",
                Phone = "0920-611-3309",
                Department = "Department of Literature",
                MemberType = "Faculty",
                Status = "Active",
                MaxBorrowLimit = 10,
                RegisteredAt = now.AddDays(-40)
            },
            new()
            {
                MemberCode = "MEM-2026-004",
                FullName = "Paolo Miguel Santos",
                Email = "paolo.santos@buklat.edu.ph",
                Phone = "0917-839-4410",
                Department = "BS Electronics Engineering",
                MemberType = "Student",
                Status = "Active",
                MaxBorrowLimit = 5,
                RegisteredAt = now.AddDays(-34)
            },
            new()
            {
                MemberCode = "MEM-2026-005",
                FullName = "Patricia Anne Reyes",
                Email = "patricia.reyes@buklat.edu.ph",
                Phone = "0998-204-7715",
                Department = "BS Mathematics",
                MemberType = "Researcher",
                Status = "Active",
                MaxBorrowLimit = 8,
                RegisteredAt = now.AddDays(-29)
            },
            new()
            {
                MemberCode = "MEM-2026-006",
                FullName = "Gabriel T. Navarro",
                Email = "gabriel.navarro@buklat.edu.ph",
                Phone = "0916-908-1156",
                Department = "Library Operations",
                MemberType = "Staff",
                Status = "Suspended",
                MaxBorrowLimit = 3,
                RegisteredAt = now.AddDays(-25)
            }
        };

        db.LibraryMembers.AddRange(members);
        await db.SaveChangesAsync();

        var logs = new List<CirculationLog>
        {
            new()
            {
                ReferenceNumber = "CIR-2026-0001",
                ResourceItemId = resources[0].Id, // C# 12 and .NET 8 (1 copy borrowed)
                LibraryMemberId = members[0].Id,
                BorrowedAt = now.AddDays(-3),
                DueDate = now.AddDays(4),
                Status = "Borrowed",
                Notes = "For ADET web application lab."
            },
            new()
            {
                ReferenceNumber = "CIR-2026-0002",
                ResourceItemId = resources[1].Id, // Designing Data-Intensive Applications (overdue)
                LibraryMemberId = members[1].Id,
                BorrowedAt = now.AddDays(-11),
                DueDate = now.AddDays(-4),
                Status = "Borrowed",
                Notes = "Database indexing seminar reference."
            },
            new()
            {
                ReferenceNumber = "CIR-2026-0003",
                ResourceItemId = resources[3].Id, // Noli Me Tangere
                LibraryMemberId = members[2].Id,
                BorrowedAt = now.AddDays(-5),
                DueDate = now.AddDays(9),
                Status = "Borrowed",
                Notes = "Lecture preparation copy."
            },
            new()
            {
                ReferenceNumber = "CIR-2026-0004",
                ResourceItemId = resources[5].Id, // Discrete Mathematics
                LibraryMemberId = members[4].Id,
                BorrowedAt = now.AddDays(-2),
                DueDate = now.AddDays(5),
                Status = "Borrowed",
                Notes = "Graph theory problem set."
            },
            new()
            {
                ReferenceNumber = "CIR-2026-0005",
                ResourceItemId = resources[9].Id, // Arduino Kit
                LibraryMemberId = members[3].Id,
                BorrowedAt = now.AddDays(-1),
                DueDate = now.AddDays(4),
                Status = "Borrowed",
                Notes = "All 12 components verified at checkout desk."
            },
            new()
            {
                ReferenceNumber = "CIR-2026-0006",
                ResourceItemId = resources[2].Id, // Clean Architecture (returned)
                LibraryMemberId = members[0].Id,
                BorrowedAt = now.AddDays(-16),
                DueDate = now.AddDays(-9),
                ReturnedAt = now.AddDays(-10),
                Status = "Returned",
                ConditionOnReturn = "Good",
                Notes = "Returned ahead of due date."
            },
            new()
            {
                ReferenceNumber = "CIR-2026-0007",
                ResourceItemId = resources[4].Id, // Dekada '70 (returned)
                LibraryMemberId = members[2].Id,
                BorrowedAt = now.AddDays(-21),
                DueDate = now.AddDays(-7),
                ReturnedAt = now.AddDays(-8),
                Status = "Returned",
                ConditionOnReturn = "Good",
                Notes = "Checked in intact."
            }
        };

        db.CirculationLogs.AddRange(logs);
        await db.SaveChangesAsync();
    }
}
