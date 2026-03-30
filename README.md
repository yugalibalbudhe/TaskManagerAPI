# 🗂️ Task Manager REST API

A production-structured **Task Management REST API** built with ASP.NET Core 8, demonstrating clean architecture, JWT authentication, EF Core with LINQ, and full xUnit test coverage.

> Built as a hands-on learning project covering the full .NET backend stack.

---

## 🛠️ Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core 8 |
| ORM | Entity Framework Core 8 + SQLite |
| Querying | LINQ (filtering, sorting, pagination) |
| Authentication | JWT Bearer Tokens + BCrypt |
| Testing | xUnit + Moq + EF InMemory |
| Documentation | Swagger / OpenAPI |

---

## 🏗️ Architecture

```
TaskManagerAPI/
├── Controllers/        # HTTP endpoints (Auth, Tasks, Projects)
├── Services/           # Business logic with interfaces
├── Data/               # EF Core DbContext + entity configuration
├── Models/             # Database entities (User, TaskItem, Project)
├── DTOs/               # Request/response shapes (never expose entities directly)
├── Helpers/            # JWT token generation
├── Middleware/         # Global exception handler
└── Tests/              # 21 xUnit tests
```

**Key patterns used:**
- **Service layer** — controllers are thin, all logic lives in services
- **Interface + implementation** — every service has an interface (`ITaskService`) for testability
- **Dependency injection** — ASP.NET's built-in DI wires everything together
- **Soft deletes** — records are never hard-deleted; EF global query filters hide them automatically
- **DTO separation** — API never exposes database entities directly (no `PasswordHash` leaks)

---

## 🔐 Authentication Flow

```
POST /api/auth/register  →  Creates account, returns JWT
POST /api/auth/login     →  Validates credentials, returns JWT
GET  /api/auth/me        →  Returns current user profile (requires token)
```

All protected endpoints require:
```
Authorization: Bearer <your_jwt_token>
```

Role-based access: `Admin` users see all tasks; `User` role sees only their own.

---

## 📋 API Endpoints

### Auth
| Method | Route | Auth | Description |
|--------|-------|------|-------------|
| POST | `/api/auth/register` | ❌ | Register new user |
| POST | `/api/auth/login` | ❌ | Login, receive JWT |
| GET | `/api/auth/me` | ✅ | Get own profile |

### Tasks
| Method | Route | Auth | Description |
|--------|-------|------|-------------|
| GET | `/api/tasks` | ✅ | List tasks (filtered, paginated) |
| GET | `/api/tasks/{id}` | ✅ | Get single task |
| POST | `/api/tasks` | ✅ | Create task |
| PUT | `/api/tasks/{id}` | ✅ | Update task |
| PATCH | `/api/tasks/{id}/status` | ✅ | Update status only |
| DELETE | `/api/tasks/{id}` | ✅ | Soft delete task |
| GET | `/api/tasks/stats` | ✅ | Task statistics |

### Projects
| Method | Route | Auth | Description |
|--------|-------|------|-------------|
| GET | `/api/projects` | ✅ | List projects |
| GET | `/api/projects/{id}` | ✅ | Get single project |
| POST | `/api/projects` | ✅ | Create project |
| PUT | `/api/projects/{id}` | ✅ | Update project |
| DELETE | `/api/projects/{id}` | ✅ | Soft delete project |

### Query Parameters (GET /api/tasks)
```
?status=Todo
?priority=High
?projectId=1
?search=bug
?sortBy=dueDate&descending=true
?page=1&pageSize=10
```

---

## 🚀 Running Locally

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- Visual Studio 2022 or VS Code

### Steps

```bash
# 1. Clone the repository
git clone https://github.com/YOUR_USERNAME/TaskManagerAPI.git
cd TaskManagerAPI

# 2. Restore packages
dotnet restore

# 3. Run the API
dotnet run --project TaskManagerAPI

# 4. Open Swagger UI
# Navigate to: https://localhost:7xxx/swagger
```

The SQLite database (`taskmanager.db`) is created automatically on first run — no setup needed.

### Running Tests

```bash
dotnet test
```

Expected output:
```
Passed! - 21 tests passed
```

---

## 🔧 Configuration

Edit `appsettings.json` to change JWT settings:

```json
{
  "ConnectionStrings": {
    "Default": "Data Source=taskmanager.db"
  },
  "Jwt": {
    "Key": "YourSuperSecretKeyThatIsAtLeast32CharactersLong!",
    "Issuer": "TaskManagerAPI",
    "Audience": "TaskManagerClients",
    "ExpiryHours": "8"
  }
}
```

> ⚠️ Change the JWT key before any production deployment.

---

## 📦 Example Requests

### Register
```json
POST /api/auth/register
{
  "username": "alice",
  "email": "alice@example.com",
  "password": "SecurePass123!"
}
```

### Create Task
```json
POST /api/tasks
Authorization: Bearer <token>

{
  "title": "Implement dark mode",
  "description": "Add toggle in settings",
  "priority": "High",
  "dueDate": "2025-12-31T00:00:00Z",
  "projectId": 1,
  "tags": ["frontend", "ui"]
}
```

### Stats Response
```json
GET /api/tasks/stats

{
  "total": 12,
  "todo": 5,
  "inProgress": 3,
  "done": 4,
  "cancelled": 0,
  "overdue": 2,
  "dueToday": 1,
  "byPriority": {
    "Low": 2,
    "Medium": 4,
    "High": 5,
    "Critical": 1
  }
}
```

---

## 🧪 Test Coverage

| Test Class | Tests | Coverage |
|---|---|---|
| `AuthServiceTests` | 7 | Register, login, duplicates, hashing, not found |
| `TaskServiceTests` | 11 | CRUD, role isolation, search, pagination, soft delete, stats |
| `JwtHelperTests` | 3 | Token generation, format, uniqueness |
| **Total** | **21** | |

---

## 🎯 Key Design Decisions

**Soft deletes** — Tasks and Projects set `IsDeleted = true` instead of being removed. EF Core global query filters (`HasQueryFilter`) hide them from all queries automatically — zero risk of forgetting a WHERE clause.

**Role-based data isolation** — enforced at the service layer, not the controller. Admin sees everything; User sees only their own records.

**LINQ deferred execution** — queries are built up as `IQueryable<T>` with chained `.Where()`, `.OrderBy()`, `.Skip()`, `.Take()` calls. A single SQL query is generated and executed only when `ToListAsync()` is called.

**Enum as string** — task status and priority stored as `"Todo"`, `"High"` etc. rather than integers, making the database human-readable.

---

## 📄 License

MIT
