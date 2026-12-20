using System;

namespace Core.Entities
{
    // One row per handover or return condition check.
    public class AssetConditionHistory : BaseEntity
    {
        public Guid AssetConditionHistoryID { get; set; } =
            Guid.CreateVersion7();

        public required Guid EquipmentID { get; set; }
        public required Equipment Equipment { get; set; }

        public Guid? PersonID { get; set; }
        public Person? Person { get; set; }

        public Guid? TransactionID { get; set; }
        public Transaction? Transaction { get; set; }

        // Assign or Return.
        public string Direction { get; set; } = string.Empty;

        // Healthy, damaged, needs repair, worn, incomplete.
        public string Condition { get; set; } = string.Empty;

        public string? Note { get; set; }
    }
}
