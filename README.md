# Blogging Platform API

A RESTful API built with **.NET 10** and **Entity Framework Core**, featuring relational domain modeling (1:N and N:M relationships), SQLite persistence, and interactive OpenAPI/Scalar documentation.

---

## Features

- **Category Management:** 1-to-many relationship with posts, unique category name constraints, and clean DTO request/response mapping.
- **Tagging System:** Many-to-many relationship between posts and tags via Entity Framework Core join tables.
- **Article Publishing:** Post management with title, unique slug generation for SEO-friendly URLs, Markdown content, and category assignment.
- **Auditing & Timestamps:** Automatic tracking of `CreatedAt` and nullable `UpdatedAt` timestamps.
- **Relational Integrity:** Database-level uniqueness constraints configured via Fluent API in `OnModelCreating`, complemented by application-level validation.
- **Interactive Documentation:** Integrated OpenAPI specification and Scalar API reference.

---

## Architecture & Relational Model

```text
       +--------------+
       |   Category   |
       +-------+------+
               | 1
               |
               | N
       +-------+------+       N       M +--------------+
       |     Post     +-----------------+     Tag      |
       +-------+------+                 +--------------+
               | 1
               |
               | N
       +-------+------+
       |   Comment    |
       +--------------+
```

---

## Project Structure

```text
Blogging-Platform-API/
├── DTO/                     # Data Transfer Objects organized by domain
│   ├── Category/
│   │   ├── CategoryDTO.cs
│   │   └── CreateCategoryDTO.cs
│   ├── Comment/
│   │   ├── CommentDTO.cs
│   │   └── CreateCommentDTO.cs
│   ├── Post/
│   │   ├── CreatePostDTO.cs
│   │   ├── PostDTO.cs
│   │   └── UpdatePostDTO.cs
│   └── Tag/
│       ├── CreateTagDTO.cs
│       └── TagDTO.cs
├── Endpoints/               # Modular Minimal API route groups
│   ├── CategoryEndpoints.cs
│   └── TagEndpoints.cs
├── Models/                  # Relational Entity Framework Core entities
│   ├── Category.cs
│   ├── Comment.cs
│   ├── Post.cs
│   └── Tag.cs
├── Migrations/              # EF Core Code-First database migrations
├── BloggingPlatformDb.cs    # DbContext & Fluent API configuration
├── appsettings.json         # Connection strings & logging settings
└── Program.cs               # Application entry point & dependency injection
```

---

## API Endpoints

### Categories (`/categories`)
| Method | Endpoint | Description |
| :--- | :--- | :--- |
| `GET` | `/categories` | List all available categories |
| `POST` | `/categories` | Create a new unique category |

---

## Getting Started

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/)
- SQLite3

### 1. Clone the repository
```bash
git clone https://github.com/gabrieloide/Blogging-Platform-API.git
cd Blogging-Platform-API
```

### 2. Restore and Build
```bash
dotnet restore
dotnet build
```

### 3. Run Database Migrations
```bash
dotnet ef database update --project Blogging-Platform-API
```

### 4. Run the Application
```bash
dotnet run --project Blogging-Platform-API
```
Navigate to `https://localhost:<port>/scalar/v1` in your browser to explore the interactive API reference.

---

## License
This project is open-source and available under the MIT License.
