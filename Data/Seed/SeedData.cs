using AssetTracker.Data;
using Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Data.Seed;

public static class SeedData
{
    // Seed password for the first login; the app forces a change.
    public const string DefaultAdminPassword = "123456";

    public static async Task InitializeAsync(AppDbContext context)
    {
        await SeedLookupsAsync(context);

        // --------------------
        // Permissions
        // --------------------
        var permissionNames = new[]
        {
            "Person.View",
            "Person.Create",
            "Person.Edit",
            "Person.Delete",

            "Equipment.View",
            "Equipment.Create",
            "Equipment.Edit",
            "Equipment.Delete",
            "Equipment.Assign",
            "Equipment.Return",
            "Equipment.Export",

            "EquipmentType.View",
            "EquipmentType.Create",
            "EquipmentType.Edit",
            "EquipmentType.Delete",

            "EquipmentStatus.View",
            "EquipmentStatus.Create",
            "EquipmentStatus.Edit",
            "EquipmentStatus.Delete",

            "User.View",
            "User.Create",
            "User.Edit",
            "User.Delete",
            "User.ChangePassword",

            "Role.View",
            "Role.Create",
            "Role.Edit",
            "Role.Delete",
            "Role.AssignPermissions",

            "Report.View",
            "Report.Export",

            "System.Settings",
            "System.AuditLog",
            "System.Backup",
            "System.Restore",

            "Dashboard.View",

            "Profile.View",
            "Profile.Edit",
            "Profile.ChangePassword",

            "Equipment.History",
            "User.AssignRole"
        };

        foreach (var permissionName in permissionNames)
        {
            var exists = await context.Permissions
                .AnyAsync(x => x.Name == permissionName);

            if (!exists)
            {
                await context.Permissions.AddAsync(new Permission
                {
                    PermissionID = Guid.CreateVersion7(),
                    Name = permissionName,
                    Description = permissionName
                });
            }
        }

        await context.SaveChangesAsync();

        // --------------------
        // Admin Role
        // --------------------

        var adminRole = await context.Roles
            .FirstOrDefaultAsync(x => x.Name == "Admin");

        if (adminRole == null)
        {
            adminRole = new Role
            {
                RoleID = Guid.CreateVersion7(),
                Name = "Admin",
                Description = "System Administrator"
            };

            await context.Roles.AddAsync(adminRole);
            await context.SaveChangesAsync();
        }

        // --------------------
        // Assign Permissions To Admin
        // --------------------

        var permissions = await context.Permissions.ToListAsync();

        foreach (var permission in permissions)
        {
            var exists = await context.RolePermissions.AnyAsync(x =>
                x.RoleID == adminRole.RoleID &&
                x.PermissionID == permission.PermissionID);

            if (!exists)
            {
                await context.RolePermissions.AddAsync(new RolePermission
                {
                    RoleID = adminRole.RoleID,
                    PermissionID = permission.PermissionID
                });
            }
        }

        await context.SaveChangesAsync();

        await SeedExtraRolesAsync(context);

        // --------------------
        // Admin Person 
        // --------------------

        var adminPerson = await context.Persons
.FirstOrDefaultAsync(x => x.FirstName == "admin");

        if (adminPerson == null)
        {
            adminPerson = new Person
            {
                PersonID = Guid.CreateVersion7(),
                FirstName = "admin",
                LastName= "admin",
                CellPhone ="0",
                NationaleCode="0" ,
                IsDeleted=false
                  
            };

            await context.Persons.AddAsync(adminPerson);
            await context.SaveChangesAsync();
        }
        // --------------------
        // Admin User
        // --------------------

        var adminUser = await context.Users
            .FirstOrDefaultAsync(x => x.Username == "admin");

        if (adminUser == null)
        {
            adminUser = new User
            {
                UserID = Guid.CreateVersion7(),
                Username = "admin",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(DefaultAdminPassword, 12),
                 PersonID=adminPerson.PersonID,
                 Person=adminPerson,
                IsActive = true
            };

            await context.Users.AddAsync(adminUser);
            await context.SaveChangesAsync();
        }

        // --------------------
        // Assign Admin Role To User
        // --------------------

        var userRoleExists = await context.UserRoles.AnyAsync(x =>
            x.UserID == adminUser.UserID &&
            x.RoleID == adminRole.RoleID);

        if (!userRoleExists)
        {
            await context.UserRoles.AddAsync(new UserRole
            {
                UserID = adminUser.UserID,
                RoleID = adminRole.RoleID
            });

            await context.SaveChangesAsync();
        }
    }

    // Lookup names are stored in Persian in the database.
    private static async Task SeedLookupsAsync(AppDbContext context)
    {
        var statusRenames = new Dictionary<string, string>
        {
            ["Available"] = "موجود",
            ["Assigned"] = "تحویل‌شده",
            ["Maintenance"] = "در تعمیر",
            ["Retired"] = "از رده خارج",
            ["Damaged"] = "آسیب‌دیده",
            ["Disposed"] = "امحا شده",
            ["In Use"] = "در حال استفاده",
            ["Lost"] = "گم‌شده",
            ["Missing"] = "مفقود",
            ["Pending Disposal"] = "در انتظار امحا",
            ["Reserved"] = "رزرو شده",
            ["Under Repair"] = "در حال تعمیر"
        };

        // Rename English rows, merging duplicates into the
        // Persian row and repointing equipment/transactions.
        foreach (var rename in statusRenames)
        {
            var rows = await context.EquipmentStatuses
                .Where(x => x.Name == rename.Key || x.Name == rename.Value)
                .ToListAsync();

            var target = rows.FirstOrDefault(x => x.Name == rename.Value)
                ?? rows.FirstOrDefault();

            if (target == null)
                continue;

            target.Name = rename.Value;
            target.Description = StatusDescription(rename.Value);

            foreach (var duplicate in rows.Where(x => x != target))
            {
                var equipments = await context.Equipments
                    .IgnoreQueryFilters()
                    .Where(e => e.EquipmentStatusID ==
                                duplicate.EquipmentStatusID)
                    .ToListAsync();

                foreach (var equipment in equipments)
                    equipment.EquipmentStatusID = target.EquipmentStatusID;

                var transactions = await context.Transactions
                    .IgnoreQueryFilters()
                    .Where(t => t.EquipmentStatusID ==
                                duplicate.EquipmentStatusID)
                    .ToListAsync();

                foreach (var transaction in transactions)
                    transaction.EquipmentStatusID = target.EquipmentStatusID;

                context.EquipmentStatuses.Remove(duplicate);
            }
        }

        foreach (string name in new[]
                 { "موجود", "تحویل‌شده", "در تعمیر", "از رده خارج" })
        {
            if (!await context.EquipmentStatuses.AnyAsync(x => x.Name == name))
            {
                await context.EquipmentStatuses.AddAsync(new EquipmentStatus
                {
                    EquipmentStatusID = Guid.CreateVersion7(),
                    Name = name,
                    Description = StatusDescription(name)
                });
            }
        }

        var typeRenames = new Dictionary<string, string>
        {
            ["Access Point"] = "اکسس پوینت",
            ["Desktop"] = "کامپیوتر رومیزی",
            ["Firewall"] = "فایروال",
            ["IP Phone"] = "تلفن تحت شبکه",
            ["Laptop"] = "لپ‌تاپ",
            ["Monitor"] = "مانیتور",
            ["Network"] = "شبکه",
            ["Other"] = "سایر",
            ["Phone"] = "تلفن",
            ["Printer"] = "چاپگر",
            ["Router"] = "روتر",
            ["Scanner"] = "اسکنر",
            ["Server"] = "سرور",
            ["Switch"] = "سوییچ",
            ["UPS"] = "یو‌پی‌اس"
        };

        foreach (var rename in typeRenames)
        {
            var rows = await context.EquipmentTypes
                .Where(x => x.Name == rename.Key || x.Name == rename.Value)
                .ToListAsync();

            var target = rows.FirstOrDefault(x => x.Name == rename.Value)
                ?? rows.FirstOrDefault();

            if (target == null)
                continue;

            target.Name = rename.Value;
            target.Description = TypeDescription(rename.Value);

            foreach (var duplicate in rows.Where(x => x != target))
            {
                var equipments = await context.Equipments
                    .IgnoreQueryFilters()
                    .Where(e => e.EquipmentTypeID ==
                                duplicate.EquipmentTypeID)
                    .ToListAsync();

                foreach (var equipment in equipments)
                    equipment.EquipmentTypeID = target.EquipmentTypeID;

                context.EquipmentTypes.Remove(duplicate);
            }
        }

        foreach (string name in new[]
                 {
                     "لپ‌تاپ", "کامپیوتر رومیزی", "مانیتور", "چاپگر",
                     "شبکه", "تلفن", "سایر"
                 })
        {
            if (!await context.EquipmentTypes.AnyAsync(x => x.Name == name))
            {
                await context.EquipmentTypes.AddAsync(new EquipmentType
                {
                    EquipmentTypeID = Guid.CreateVersion7(),
                    Name = name,
                    Description = TypeDescription(name),
                    DateCreate = DateTime.Now,
                    IsDeleted = false
                });
            }
        }

        string[] modeNames = { "Assign", "Return" };

        foreach (string name in modeNames)
        {
            if (!await context.TransactionModes.AnyAsync(x => x.Name == name))
            {
                await context.TransactionModes.AddAsync(new TransactionMode
                {
                    TransactionModeID = Guid.CreateVersion7(),
                    Name = name
                });
            }
        }

        await context.SaveChangesAsync();
    }

    private static string StatusDescription(string name) => name switch
    {
        "موجود" => "آماده تحویل به کاربر",
        "تحویل‌شده" => "در اختیار کاربر است",
        "در تعمیر" => "برای تعمیر ارسال شده است",
        "از رده خارج" => "دیگر قابل استفاده نیست",
        "آسیب‌دیده" => "دچار آسیب شده است",
        "امحا شده" => "از چرخه دارایی خارج و امحا شده است",
        "در حال استفاده" => "هم‌اکنون در حال استفاده است",
        "گم‌شده" => "محل تجهیز مشخص نیست",
        "مفقود" => "تجهیز پیدا نشده است",
        "در انتظار امحا" => "منتظر انجام فرایند امحا است",
        "رزرو شده" => "برای استفاده بعدی رزرو شده است",
        "در حال تعمیر" => "تعمیر آن در حال انجام است",
        _ => name
    };

    private static string TypeDescription(string name) => name switch
    {
        "اکسس پوینت" => "تجهیز شبکه بی‌سیم",
        "کامپیوتر رومیزی" => "رایانه رومیزی کاربر",
        "فایروال" => "تجهیز امنیت شبکه",
        "تلفن تحت شبکه" => "تلفن VoIP سازمانی",
        "لپ‌تاپ" => "رایانه قابل حمل کاربر",
        "مانیتور" => "نمایشگر رایانه",
        "شبکه" => "تجهیز زیرساخت شبکه",
        "سایر" => "سایر تجهیزات",
        "تلفن" => "تلفن سازمانی",
        "چاپگر" => "چاپگر سازمانی",
        "روتر" => "مسیریاب شبکه",
        "اسکنر" => "اسکنر اسناد",
        "سرور" => "سرور سازمانی",
        "سوییچ" => "سوییچ شبکه",
        "یو‌پی‌اس" => "منبع تغذیه بدون وقفه",
        _ => name
    };

    // Ready-made roles so permissions are usable from day one.
    private static async Task SeedExtraRolesAsync(AppDbContext context)
    {
        var rolePermissions = new Dictionary<string, string[]>
        {
            ["Operator"] = new[]
            {
                "Equipment.View", "Equipment.Create", "Equipment.Edit",
                "Equipment.Assign", "Equipment.Return",
                "EquipmentType.View", "EquipmentStatus.View",
                "Person.View", "Person.Create", "Person.Edit",
                "Report.View", "Report.Export", "Dashboard.View",
                "Profile.View", "Profile.Edit",
                "Profile.ChangePassword", "Equipment.History"
            },
            ["Viewer"] = new[]
            {
                "Equipment.View", "EquipmentType.View",
                "EquipmentStatus.View", "Person.View", "Report.View",
                "Dashboard.View", "Profile.View", "Profile.Edit",
                "Profile.ChangePassword"
            }
        };

        foreach (var pair in rolePermissions)
        {
            var role = await context.Roles
                .FirstOrDefaultAsync(r => r.Name == pair.Key);

            if (role == null)
            {
                role = new Role
                {
                    RoleID = Guid.CreateVersion7(),
                    Name = pair.Key,
                    Description = "Seeded role"
                };

                await context.Roles.AddAsync(role);
                await context.SaveChangesAsync();
            }

            foreach (string permissionName in pair.Value)
            {
                var permission = await context.Permissions
                    .FirstOrDefaultAsync(p => p.Name == permissionName);

                if (permission == null)
                    continue;

                bool exists = await context.RolePermissions.AnyAsync(rp =>
                    rp.RoleID == role.RoleID &&
                    rp.PermissionID == permission.PermissionID);

                if (!exists)
                {
                    await context.RolePermissions.AddAsync(
                        new RolePermission
                        {
                            RoleID = role.RoleID,
                            PermissionID = permission.PermissionID
                        });
                }
            }
        }

        await context.SaveChangesAsync();
    }
}
