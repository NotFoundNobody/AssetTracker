# AssetTracker

Windows Forms desktop app for managing people, equipment, assignment,
and returns. Built with .NET 10, EF Core, and a local SQLite database.

## Features

- Login with BCrypt passwords, roles, and permissions
  (seeded roles: Admin, Operator, Viewer)
- Forced password change on first login with the seed password
- Live dashboard: metric cards, 6-month transaction chart,
  status donut, recent activity, click-through navigation, refresh
- People management with national-code and cell-phone validation
- Equipment management with auto or manual asset numbers
- Assign / return flow with double-assignment protection and history
- Categories: equipment types and statuses with usage guards
- Users & roles: create users, activate/deactivate, reset passwords,
  assign roles, edit role permissions
- Reports: by status, by type, by holder, open assignments,
  transaction history, CSV export (Excel-friendly)
- Settings: database backup/restore, logs folder, change password,
  recent audit log view
- File logging with daily log files; errors are caught and logged
  instead of closing the app

## Projects

- `Core` - entities, DTOs, interfaces, models
- `Data` - EF Core DbContext, migrations, seed data
- `Services` - business services (dashboard, equipment, transactions,
  people, categories, users, reports, authentication)
- `UI` - Windows Forms interface

## Run

Open `AssetTracker.sln` in Visual Studio and run the `UI` project.
On first start the app creates the SQLite database in a `Database`
folder next to the executable, applies migrations, and seeds
statuses, types, transaction modes, permissions, and roles.

Sign in with the seeded admin account. The app forces a password
change on the first login.

Logs are written to a `Logs` folder next to the executable
(`app-YYYYMMDD.log`).

## Publish

Use the included publish profile:

```powershell
dotnet publish UI\UI.csproj -p:PublishProfile=win-x64
```

Output goes to `UI\bin\Release\net10.0-windows7.0\publish\win-x64\`.

## Roadmap

See `docs/ROADMAP-PHASES.md` for the phase plan and status.
