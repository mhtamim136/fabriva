using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExportDocTrackerPlatform.DAL.Model
{
    [Table("shipment_documents")]
    public class ShipmentDocument
    {
        [Key]
        public Guid id { get; set; }

        public Guid shipment_id { get; set; }

        public Shipment? Shipment { get; set; }

        public DocumentType document_type { get; set; }

        public ChecklistStatus status { get; set; } = ChecklistStatus.Pending;

        public Guid? document_id { get; set; }

        public Document? Document { get; set; }
    }
}
