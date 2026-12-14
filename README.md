# Blogging Platform API

A RESTful blogging platform API built with .NET 10 Minimal APIs, Entity Framework Core, and SQLite. It provides full CRUD operations for posts, categories, tags, and comments, along with full-text post search, tag/category filtering, pagination, automatic unique slug generation, RFC 7807 ProblemDetails error handling, and interactive OpenAPI documentation via Scalar.

## Features

- **Posts Management:** Create, read, update, delete, search, filter, and paginate blog posts with automatic URL-friendly unique slug generation (`SlugGenerator`) and `CreatedAt` / `UpdatedAt` auditing.
- **Categories & Tags:** Relational 1:N category-to-post mapping and N:M post-to-tag mapping with case-insensitive uniqueness checks and automatic tag resolution on post creation and updates.
- **Comments:** Nested resource endpoints under `/posts/{postId}/comments` for managing article discussions.
- **Validation & RFC 7807 Error Handling:** DataAnnotations input validation (`ValidationHelper`) returning `HttpValidationProblemDetails`, plus a centralized `GlobalExceptionHandler` and status code pages returning standardized `application/problem+json` responses.
- **OpenAPI & Scalar:** Native .NET 10 OpenAPI document generation (`/openapi/v1.json`) paired with Scalar API Reference (`/scalar/v1`).
- **Automated Integration Tests:** End-to-end xUnit test suite using `WebApplicationFactory<Program>` and isolated SQLite databases per test fixture.

## Architecture & Domain Model

![Blogging Platform API Architecture](docs/architecture.png)

## Project Structure

```text
Blogging-Platform-API/
├── Blogging-Platform-API/
│   ├── DTO/                      # Request, response, and pagination DTOs
│   │   ├── Category/
│   │   ├── Comment/
│   │   ├── Post/
│   │   ├── Tag/
│   │   └── PagedResponse.cs
│   ├── Endpoints/                # Modular Minimal API route groups
│   │   ├── CategoryEndpoints.cs
│   │   ├── CommentEndpoints.cs
│   │   ├── PostEndpoints.cs
│   │   └── TagEndpoints.cs
│   ├── Infrastructure/           # Exception handling, validation, and slug utilities
│   │   ├── GlobalExceptionHandler.cs
│   │   ├── SlugGenerator.cs
│   │   └── ValidationHelper.cs
│   ├── Migrations/               # EF Core Code-First SQLite migrations
│   ├── Models/                   # EF Core domain entities
│   │   ├── Category.cs
│   │   ├── Comment.cs
│   │   ├── Post.cs
│   │   └── Tag.cs
│   ├── BloggingPlatformDb.cs     # DbContext and Fluent API index configuration
│   └── Program.cs                # Service registration, middleware, and endpoint mapping
├── Blogging-Platform-API.Tests/  # xUnit + WebApplicationFactory integration tests
├── docs/                         # Architecture diagram and Scalar UI screenshot
└── .github/workflows/ci.yml      # GitHub Actions CI workflow
```

## API Endpoints

### Health
| Method | Endpoint | Description | Status Codes |
| :--- | :--- | :--- | :--- |
| `GET` | `/health` | Service health check | `200` |

### Categories
| Method | Endpoint | Description | Status Codes |
| :--- | :--- | :--- | :--- |
| `GET` | `/categories` | List all categories ordered by name | `200` |
| `GET` | `/categories/{id}` | Get a category by ID | `200`, `404` |
| `POST` | `/categories` | Create a new unique category | `201`, `400`, `409` |
| `PUT` | `/categories/{id}` | Update an existing category | `200`, `400`, `404`, `409` |
| `DELETE` | `/categories/{id}` | Delete an unused category | `204`, `404`, `409` |

### Tags
| Method | Endpoint | Description | Status Codes |
| :--- | :--- | :--- | :--- |
| `GET` | `/tags` | List all tags ordered by name | `200` |
| `GET` | `/tags/{id}` | Get a tag by ID | `200`, `404` |
| `POST` | `/tags` | Create a new unique tag | `201`, `400`, `409` |
| `PUT` | `/tags/{id}` | Update an existing tag | `200`, `400`, `404`, `409` |
| `DELETE` | `/tags/{id}` | Delete a tag | `204`, `404` |

### Posts
| Method | Endpoint | Description | Status Codes |
| :--- | :--- | :--- | :--- |
| `GET` | `/posts` | List posts with `search`, `categoryId`, `tag`, `page`, `pageSize` | `200` |
| `GET` | `/posts/{id}` | Get a post by ID | `200`, `404` |
| `GET` | `/posts/slug/{slug}` | Get a post by its unique slug | `200`, `404` |
| `POST` | `/posts` | Create a post and resolve/create tags | `201`, `400` |
| `PUT` | `/posts/{id}` | Update a post, its slug, and its tags | `200`, `400`, `404` |
| `DELETE` | `/posts/{id}` | Delete a post and its comments | `204`, `404` |

### Comments
| Method | Endpoint | Description | Status Codes |
| :--- | :--- | :--- | :--- |
| `GET` | `/posts/{postId}/comments` | List all comments for a post | `200`, `404` |
| `GET` | `/posts/{postId}/comments/{commentId}` | Get a specific comment on a post | `200`, `404` |
| `POST` | `/posts/{postId}/comments` | Add a comment to a post | `201`, `400`, `404` |
| `PUT` | `/posts/{postId}/comments/{commentId}` | Update an existing comment | `200`, `400`, `404` |
| `DELETE` | `/posts/{postId}/comments/{commentId}` | Delete a comment | `204`, `404` |

## Interactive API Reference

When running in the `Development` environment, Scalar API Reference is available at `/scalar/v1` and the OpenAPI specification at `/openapi/v1.json`.

![Scalar API Reference](docs/scalar-v1.png)

## Getting Started

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/)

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

### 3. Run the Application
EF Core migrations are applied automatically on startup for relational providers.
```bash
dotnet run --project Blogging-Platform-API
```
Open `http://localhost:<port>/scalar/v1` (or `https://localhost:<port>/scalar/v1`) in your browser to explore and test the endpoints.

### 4. Run Automated Tests
```bash
dotnet test
```

## License
This project is open-source and available under the MIT License.
