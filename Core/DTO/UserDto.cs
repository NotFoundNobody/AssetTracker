using System;
using System.Collections.Generic;

namespace Core.DTO
{
    public class UserDto
    {
        public Guid UserID { get; set; }
        public string Username { get; set; } = string.Empty;
        public Guid PersonID { get; set; }
        public string PersonName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public Guid? RoleID { get; set; }
        public int PermissionCount { get; set; }
        public string AccessSummary { get; set; } = string.Empty;
    }

    public class ProfileDto
    {
        public string Username { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string CellPhone { get; set; } = string.Empty;
    }

    public class ProfileDto
    {
        public string Username { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string CellPhone { get; set; } = string.Empty;
    }

    public class RoleDto
    {
        public Guid RoleID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int UserCount { get; set; }
        public int PermissionCount { get; set; }

        public override string ToString() => Name;
    }

    public class PermissionDto
    {
        public Guid PermissionID { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class CategoryItemDto
    {
        public Guid ID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int UsageCount { get; set; }
    }

    public class ReportRowDto
    {
        public string Name { get; set; } = string.Empty;
        public string Detail { get; set; } = string.Empty;
        public int Count { get; set; }
    }
}
