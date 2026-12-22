namespace ExportDocTrackerPlatform.DAL.Model
{
    public enum UserRole
    {
        Exporter,
        Buyer,
        Bank,
        Admin
    }

    public enum OrderStatus
    {
        Pending,
        InProduction,
        Shipped,
        Delivered
    }

    public enum ShipmentStatus
    {
        Created,
        LoadingApproved,
        Dispatched,
        Delivered
    }

    public enum DocumentType
    {
        LC,
        CommercialInvoice,
        PackingList,
        BillOfLading,
        CertificateOfOrigin
    }

    public enum LedgerStatus
    {
        Pending,
        Registered,
        Failed
    }

    public enum AttestStatus
    {
        Pending,
        Attested,
        Rejected
    }

    public enum ChecklistStatus
    {
        Pending,
        Uploaded,
        Attested
    }

    public enum VerificationStatus
    {
        Verified,
        Tampered,
        NotAttested
    }

    public enum LedgerOutboxEventType
    {
        RegisterDocument,
        AttestDocument,
        ApproveLoadingShipment,
        DispatchShipment,
        DeliverShipment
    }

    public enum BankType
    {
        AdvisingDomestic,
        IssuingForeign
    }

    public enum LedgerOutboxStatus
    {
        Pending,
        Processing,
        Completed,
        Failed
    }
}
