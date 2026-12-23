using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.BLL.DTOs.Documents
{
    public class DocumentDto
    {
        public Guid id { get; set; }
        public Guid shipment_id { get; set; }
        public DocumentType document_type { get; set; }
        public string file_name { get; set; } = string.Empty;
        public string file_hash { get; set; } = string.Empty;
        public Guid uploaded_by { get; set; }
        public DateTime uploaded_at { get; set; }
        public string? ledger_tx_id { get; set; }
        public string? attest_tx_id { get; set; }
        public LedgerStatus ledger_status { get; set; }
        public AttestStatus attest_status { get; set; }
        public Guid? attested_by { get; set; }
        public DateTime? attested_at { get; set; }
        public string? rejection_reason { get; set; }
        public string? data_hash { get; set; }
        public bool is_replaced { get; set; }
        public bool requires_manual_review { get; set; }
        public PrecheckStatus precheck_status { get; set; }
        public bool system_data_matched { get; set; }
        public string? discrepancy_summary { get; set; }
        public bool waived_by_buyer { get; set; }
        public Guid? waived_by_user_id { get; set; }
        public DateTime? waived_at { get; set; }
        public string? waiver_note { get; set; }
        public string? content_check_note { get; set; }
        public int? extracted_quantity_pcs { get; set; }
        public int? extracted_cartons { get; set; }
        public decimal? extracted_net_weight_kg { get; set; }
        public decimal? extracted_gross_weight_kg { get; set; }
        public string row_version { get; set; } = string.Empty;
    }
}
