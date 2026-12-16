<div align="center">
  <img src="docs/assets/icon.png" alt="AssetTracker icon" width="96" />
  <br />
  <img src="docs/assets/assettracker-banner.svg" alt="AssetTracker — asset and people management dashboard concept" width="100%" />

  <h1>AssetTracker</h1>
  <p><strong>A desktop workspace for people and asset management.</strong></p>
  <p>
    A C# Windows Forms application featuring a dashboard-style interface, authentication, people management, and a local SQLite database.
  </p>

  <p>
    <img src="https://img.shields.io/badge/C%23-WinForms-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt="C sharp WinForms" />
    <img src="https://img.shields.io/badge/Entity%20Framework-Core-68217A?style=for-the-badge&logo=dotnet&logoColor=white" alt="Entity Framework Core" />
    <img src="https://img.shields.io/badge/Database-SQLite-003B57?style=for-the-badge&logo=sqlite&logoColor=white" alt="SQLite" />
    <img src="https://img.shields.io/badge/Status-In%20Development-F59E0B?style=for-the-badge" alt="In development" />
  </p>

  <p>
    <a href="#features">Features</a> ·
    <a href="#demo-preview">Screenshots</a> ·
    <a href="#tech-stack">Tech Stack</a> ·
    <a href="#getting-started">Getting Started</a> ·
    <a href="#project-structure">Structure</a>
  </p>
</div>

---

## Overview

**AssetTracker** is a Windows desktop application designed to bring people records and asset operations into one workspace. The interface uses a dashboard layout with a navigation sidebar, metric cards, charts, recent activity, and quick actions.

The application targets **.NET 10 for Windows** and uses a local SQLite database file. Data access is handled by the `Data` class library, while application service methods are organized in `Services`. The WinForms UI calls these services directly; there is no separate API or backend server.

> **Current implementation status:** All main flows are connected to live data. The dashboard shows real metrics and charts, and Assets, Categories, Users & Roles, Reports, and Settings are fully working pages. The interface is bilingual (English/Persian with full RTL and Jalali dates), each user has a separate My profile page, and security includes login lockout, idle session lock, audit logging, and AES-encrypted backups. Access is permission-based: users only see and use what their role allows.

## Download

Every merge to `master` automatically builds a compressed Windows installer and publishes it in [Releases](https://github.com/NotFoundNobody/AssetTracker/releases) as `AssetTracker-v<version>-setup.exe`. Download it, run it, and AssetTracker installs (or updates in place) with a Start menu and optional desktop shortcut. No .NET installation is required, and the release contains only the installer, not the source code.

## Features

<table>
  <tr>
    <td width="50%" valign="top">
      <h3>Authentication</h3>
      Sign in through the authentication service and keep the current user in the in-memory application session. Passwords are hashed with BCrypt, inactive users cannot sign in, and the first login with the seed password forces a password change.
    </td>
    <td width="50%" valign="top">
      <h3>People management</h3>
      A dedicated People view backed by the person service for loading records and supporting person operations, with national-code and cell-phone validation, duplicate checks, and a per-person view of held assets.
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <h3>Dashboard overview</h3>
      Live KPI cards, a monthly activity bar chart, an asset-status donut chart, recent activity, and quick actions. Cards and charts are clickable and navigate to their pages, with a refresh button to reload data.
    </td>
    <td width="50%" valign="top">
      <h3>Workspace navigation</h3>
      A sidebar with active-page styling and a shared content area for switching views. Pages the signed-in user has no permission for are hidden.
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <h3>User context</h3>
      The signed-in user's name and role are displayed in the dashboard header.
    </td>
    <td width="50%" valign="top">
      <h3>Sign out</h3>
      Clear the in-memory user reference and return to the login flow.
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <h3>Local database</h3>
      Store application data in a SQLite database file on the local machine without requiring a separate database server.
    </td>
    <td width="50%" valign="top">
      <h3>Service-based architecture</h3>
      Separate UI, core models, data access, and application services into dedicated projects.
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <h3>Equipment management</h3>
      Add, edit, and delete equipment with automatic or manual asset numbers, search, current-holder tracking, and full assignment history.
    </td>
    <td width="50%" valign="top">
      <h3>Assign and return</h3>
      Assign equipment to a person and return it later, with double-assignment protection and status updates handled by the transaction service.
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <h3>Categories</h3>
      Manage equipment types and statuses with usage counts; items in use and the system statuses cannot be deleted.
    </td>
    <td width="50%" valign="top">
      <h3>Users, roles, and permissions</h3>
      Create users, activate or deactivate them, reset passwords, assign roles, and edit role permissions. Seeded roles are Admin, Operator, and Viewer, and each user's group and effective permissions are visible in the Users page.
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <h3>Reports</h3>
      Reports by status, type, and holder, open assignments, and transaction history by date range, each with a bar chart and CSV or Excel (.xlsx) export.
    </td>
    <td width="50%" valign="top">
      <h3>Settings, backup, and logs</h3>
      AES-encrypted database backup and restore, logs folder, and audit log view. Errors are logged to daily files instead of closing the app.
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <h3>My profile</h3>
      Separate from Settings: edit your own name and cell phone, change your password, and pick your display language. Language is saved per user, outside the database.
    </td>
    <td width="50%" valign="top">
      <h3>Persian / English</h3>
      Full translation loop with right-to-left layout and Jalali dates in Persian. Database data is shown exactly as stored; only fixed app texts translate.
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <h3>Security</h3>
      Login lockout after repeated failures, idle session lock, single running copy, stronger password policy with BCrypt cost 12, and audit lines that record who did each action.
    </td>
    <td width="50%" valign="top">
      <h3>Automatic releases</h3>
      A GitHub Actions workflow builds a compressed single-file app and an Inno Setup installer on every merge and publishes it to Releases.
    </td>
  </tr>
</table>

## Demo Preview

The animated walkthrough below illustrates the intended visual style and navigation flow. It is a **designed mockup with sample content**, not a screen recording of the running application. Dashboard values and people records are illustrative.

<p align="center">
  <img src="docs/assets/screenshots/demo.gif" alt="AssetTracker illustrative walkthrough: login, dashboard, and people management" width="100%" />
</p>

<div align="center">
  <table>
    <tr>
      <td align="center" width="50%">
        <strong>Login concept</strong><br />
        <img src="docs/assets/screenshots/login.png" alt="Illustrative AssetTracker login UI" width="100%" />
      </td>
      <td align="center" width="50%">
        <strong>Dashboard concept</strong><br />
        <img src="docs/assets/screenshots/dashboard.png" alt="Illustrative AssetTracker dashboard UI" width="100%" />
      </td>
    </tr>
    <tr>
      <td align="center" colspan="2">
        <strong>People management concept</strong><br />
        <img src="docs/assets/screenshots/people.png" alt="Illustrative people list UI" width="100%" />
      </td>
    </tr>
  </table>
</div>

> These visuals are design previews created for the README. Replace them with captures from the running WinForms application when you are ready to show the exact implemented UI.

## Tech Stack

| Layer | Technology |
|---|---|
| Desktop UI | C# / Windows Forms |
| Target framework | .NET 10 for Windows |
| Core models and contracts | `Core` class library |
| Data access | `Data` class library, Entity Framework Core |
| Database | SQLite (local database file) |
| Application services | `Services` class library |
| Dependency injection | `Microsoft.Extensions.DependencyInjection` |
| Application hosting | `Microsoft.Extensions.Hosting` |
| Password hashing | BCrypt |
| Logging | Daily file logs next to the executable (`Logs/app-YYYYMMDD.log`) |
| Reports export | CSV and Excel (.xlsx, written as OpenXML without extra packages) |
| Charts | Custom GDI+ drawing in WinForms; no chart package required for the current dashboard |

## Architecture

AssetTracker is a local desktop application. The UI uses application services, which rely on the data-access layer and Entity Framework Core to work with SQLite.

```mermaid
flowchart TD
    UI[Windows Forms UI] --> Services[Services]
    Services --> Core[Core models and contracts]
    Services --> Data[Data access]
    Data --> EF[Entity Framework Core]
    EF --> SQLite[(Local SQLite database file)]
```

- **UI:** Windows Forms screens, navigation, and user interactions.
- **Core:** Shared application models and contracts.
- **Services:** Application operations called by the UI.
- **Data:** Database context and data-access implementation.
- **SQLite:** Stores application data in a local file.

No separate API, backend server, or SQL Server installation is required.

## Getting Started

### Prerequisites

- Windows
- Visual Studio with the **.NET desktop development** workload
- .NET 10 SDK

A separate database server is not required because SQLite stores data in a local file.

### Run locally

1. Clone the repository:

   ```bash
   git clone https://github.com/NotFoundNobody/AssetTracker.git
   cd AssetTracker
   ```

2. Open `AssetTracker.sln` in Visual Studio.
3. Restore NuGet packages.
4. Check `UI/appsettings.json` and verify the SQLite connection string:

   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Data Source=Database/assettracker.db;"
     }
   }
   ```

5. Set `UI` as the startup project.
6. Build and run the solution.

On first start the app creates the `Database` folder next to the executable, applies EF Core migrations, and seeds equipment statuses, types, transaction modes, permissions, and the Admin, Operator, and Viewer roles. Sign in with the seeded admin account; the app forces a password change on the first login.

### Publish

A win-x64 publish profile is included:

```powershell
dotnet publish UI\UI.csproj -p:PublishProfile=win-x64
```

Output goes to `UI\bin\Release\net10.0-windows7.0\publish\win-x64\`.

## Local Database

AssetTracker uses SQLite through Entity Framework Core.

- The configured database file is `Database/assettracker.db`.
- The database runs locally; no database server needs to be installed or managed.
- The `Data` project references `Microsoft.EntityFrameworkCore.Sqlite`.
- The Settings page can back up the database file and restore it later; restore keeps a safety copy of the current file and needs an app restart.
- Logs are written to a `Logs` folder next to the executable.
- Avoid committing real user data or a populated local database file to source control.

## Project Structure

The solution contains four application projects and a `test` project:

```text
AssetTracker/
├── Core/
│   └── Core.csproj
├── Data/
│   └── Data.csproj
├── Services/
│   └── Services.csproj
├── UI/
│   ├── UI.csproj
│   ├── appsettings.json
│   └── Database/
├── test/
├── docs/
│   └── assets/
├── AssetTracker.sln
├── LICENSE
└── README.md
```

Project responsibilities:

- `Core`: Shared models and application contracts.
- `Data`: Entity Framework Core and SQLite data access.
- `Services`: Application service implementations and references to `Core` and `Data`.
- `UI`: Windows Forms desktop application and dependency-injection setup.
- `test`: Additional project in the solution.

## Roadmap

- [x] Modern login screen and dashboard shell
- [x] People view navigation
- [x] Sample dashboard charts and metrics
- [x] In-memory sign-out flow
- [x] Connect dashboard metrics to live data
- [x] Implement Assets and Categories views
- [x] Add reporting and settings workflows
- [x] Add application logging
- [ ] Add automated tests
- [x] Add illustrative README mockups and an animated preview
- [ ] Replace mockups with screenshots captured from the running application

## Demo Assets

The illustrative GIF and PNG previews are stored in `docs/assets/screenshots/`. To show the exact application UI instead, capture the running WinForms forms and replace these mockup files with those screenshots.

## Contributing

Issues and suggestions are welcome. Before opening a pull request, build the solution and describe the changes and any required configuration updates.

## License

This project is licensed under a custom **All Rights Reserved** license.

- Personal and non-commercial use is permitted.
- Commercial use requires prior written permission.
- Modification and redistribution are prohibited without prior written permission.

See the [LICENSE](LICENSE) file for the complete terms.

---

<div align="center">
  <sub>Built with C# and Windows Forms · AssetTracker</sub>
</div>
