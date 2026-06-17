# CodeRoom

**CodeRoom** is a real-time collaborative coding platform built for education, mentorship, and pair programming. Instructors and students can write code together in the browser, run live previews, chat, join video rooms, and manage project history — without installing external tools.

---

## Features

### Collaborative Workspace
- **Monaco Editor** — VS Code–style editing with syntax highlighting and document formatting
- **Real-time sync** — Live code changes broadcast via SignalR with optimistic versioning and conflict detection
- **Cursor sharing** — See where teammates are editing in the same file
- **Live preview** — Split-pane HTML/CSS/JS preview with auto-run and a developer console
- **File management** — Create, rename, delete, and save project files from the IDE

### Education & Mentorship
- **Role-based access** — `Owner`, `Editor`, and `Viewer` roles per project
- **Invite links** — Share secure join links with a pre-assigned role
- **Snapshots** — Capture and restore project state for lessons, demos, or rollbacks
- **Activity logging** — Track workspace events (joins, snapshots, edits)

### Communication
- **Project chat** — Real-time messaging inside the workspace
- **Video rooms (WebRTC)** — Voice and video calls with media controls, signaled through SignalR
- **Online presence** — See who is currently active in a project

### Project Management
- **Dashboard** — Paginated project list with role and metadata
- **Member management** — Add members by username/email, change roles, remove members
- **Email verification** — ASP.NET Core Identity with confirmed-email sign-in

---

## Tech Stack

| Layer | Technology |
|-------|------------|
| Backend | ASP.NET Core 8.0 (MVC) |
| Database | SQL Server + Entity Framework Core 8 |
| Authentication | ASP.NET Core Identity |
| Real-time | SignalR |
| Editor | Monaco Editor 0.45 |
| Frontend | Bootstrap 5, vanilla JavaScript |
| Video | WebRTC (peer signaling via SignalR) |

---

## Architecture

```
CodeRoom/
├── Controllers/          # MVC controllers (Account, Project, Workspace, Room, Invites)
├── Core/
│   ├── Entities/         # Domain models (Project, FileEntry, Snapshot, Room, etc.)
│   ├── Enums/            # ProjectRole, ActivityActionType
│   └── Extensions/       # Shared helpers
├── Data/
│   ├── Context/          # AppDbContext
│   ├── Configurations/   # EF Core fluent configurations
│   └── Migrations/       # Database migrations
├── Hubs/
│   └── WorkspaceHub.cs   # SignalR hub (sync, chat, WebRTC signaling, presence)
├── Services/
│   ├── Interfaces/       # Service contracts
│   └── Implementations/  # Business logic
├── Views/                # Razor views
└── wwwroot/
    ├── assets/           # CSS & JS (workspace, dashboard, auth)
    └── EmailTemplates/   # HTML email templates
```

### Key Services

| Service | Responsibility |
|---------|----------------|
| `WorkspaceService` | File CRUD and content persistence |
| `FileSyncService` | In-memory file version tracking for conflict resolution |
| `SnapshotService` | Create and revert project snapshots |
| `ChatService` | Project messaging |
| `RoomService` | Video room lifecycle |
| `ProjectInviteService` | Invite token generation and acceptance |
| `ProjectAuthorizationService` | Membership and role checks |
| `ActivityLogger` | Workspace activity audit trail |

---

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [SQL Server](https://www.microsoft.com/sql-server) (LocalDB, Express, or Azure SQL)
- SMTP credentials (for registration email confirmation)

---

## Getting Started

### 1. Clone the repository

```bash
git clone https://github.com/Elvin-Aliyev201/CodeRoom.git
cd CodeRoom
```

### 2. Configure the database

Update the connection string in `appsettings.Development.json` or use **User Secrets** (recommended):

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=CodeRoomDb;Trusted_Connection=True;TrustServerCertificate=True;"
```

Alternatively, import the included `CodeRoombac.bacpac` backup into SQL Server if you want a pre-seeded database.

### 3. Apply database migrations

```bash
dotnet ef database update
```

### 4. Configure email (optional for local dev)

Email confirmation is required at sign-in. Configure SMTP via User Secrets:

```bash
dotnet user-secrets set "EmailSettings:SmtpServer" "smtp.gmail.com"
dotnet user-secrets set "EmailSettings:SmtpPort" "587"
dotnet user-secrets set "EmailSettings:SenderName" "CodeRoom Support"
dotnet user-secrets set "EmailSettings:SenderEmail" "your-email@example.com"
dotnet user-secrets set "EmailSettings:SenderPassword" "your-app-password"
```

> **Security note:** Never commit real credentials to source control. Use User Secrets locally and environment variables or Azure Key Vault in production.

### 5. Run the application

```bash
dotnet run
```

Open [https://localhost:5001](https://localhost:5001) or the URL shown in the terminal.

### Default admin account

On first startup, the app seeds an admin user:

| Field | Value |
|-------|-------|
| Email | `admin@coderoom.com` |
| Username | `admin` |
| Password | `Admin123!` |

Change these credentials before deploying to production.

---

## Usage Overview

1. **Register** — Create an account and confirm your email
2. **Create a project** — From the dashboard, start a new coding project
3. **Invite collaborators** — Generate invite links with Editor or Viewer roles
4. **Open the workspace** — Edit code, preview output, and collaborate in real time
5. **Use snapshots** — Save lesson checkpoints and revert when needed
6. **Start a video room** — Create a room from the sidebar for live instruction

---

## API & Real-time Endpoints

| Endpoint | Description |
|----------|-------------|
| `GET /workspace/{projectId}` | Open the IDE workspace |
| `POST /workspace/{projectId}/file/add` | Create a new file |
| `POST /workspace/{projectId}/file/{fileId}/save` | Persist file content |
| `POST /workspace/{projectId}/snapshots/` | Create a snapshot |
| `POST /workspace/{projectId}/snapshots/{id}/revert` | Restore a snapshot |
| `POST /projects/{projectId}/invite` | Generate an invite link |
| `GET /invite/{token}` | Accept a project invitation |
| `/hubs/workspace` | SignalR hub (code sync, chat, presence, WebRTC) |

---

## Project Roles

| Role | Permissions |
|------|-------------|
| **Owner** | Full control — manage members, invites, files, and settings |
| **Editor** | Read and write code, chat, join rooms |
| **Viewer** | Read-only access — can observe but cannot edit files |

---

## Deployment

The solution includes Azure Web Deploy publish profiles under `Properties/PublishProfiles/`. For production:

1. Provision Azure SQL Database and App Service
2. Set connection strings and email settings as application settings
3. Run EF Core migrations against the production database
4. Disable or rotate the seeded admin credentials

```bash
dotnet publish -c Release -o ./publish
```

---

## Localization

The user interface is primarily in **Azerbaijani (Azərbaycan dili)**, tailored for education and mentorship workflows in that locale.

---

## Contributing

Contributions are welcome. Please open an issue or submit a pull request with a clear description of the change.

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/your-feature`)
3. Commit your changes (`git commit -m "Add your feature"`)
4. Push to the branch (`git push origin feature/your-feature`)
5. Open a Pull Request

---

## License

This project does not include a license file. Contact the repository owner for usage terms.

---

## Author

**Elvin Aliyev** — [GitHub](https://github.com/Elvin-Aliyev201)