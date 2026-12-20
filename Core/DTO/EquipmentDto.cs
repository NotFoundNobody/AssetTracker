using System;

namespace Core.DTO
{
    public class EquipmentDto
    {
        public Guid EquipmentID { get; set; }
        public long EquipmentAssetNumber { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }

        public Guid EquipmentTypeID { get; set; }
        public string TypeName { get; set; } = string.Empty;

        public Guid EquipmentStatusID { get; set; }
        public string StatusName { get; set; } = string.Empty;

        // Current holder, filled from the latest assign transaction.
        public Guid? HolderPersonID { get; set; }
        public string HolderName { get; set; } = string.Empty;
        public DateTime? AssignedAt { get; set; }
        public string Condition { get; set; } = string.Empty;
    }

    public class LookupDto
    {
        public Guid ID { get; set; }
        public string Name { get; set; } = string.Empty;

        public override string ToString() => Name;
    }

    public class TransactionDto
    {
        public Guid TransactionID { get; set; }
        public string ModeName { get; set; } = string.Empty;
        public string EquipmentName { get; set; } = string.Empty;
        public string PersonName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime DateCreate { get; set; }
    }
}
