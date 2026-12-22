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
        Rejected,
        Superseded
    }

    public enum PrecheckStatus
    {
        NotRun,
        Passed,
        Failed,
        NeedsReview
    }

    public enum ChecklistStatus
    {
        Pending,
        Uploaded,
        Attested
    }

    public enum VerificationStatus
    {
        VerifiedOnLedger,
        LedgerUnavailable_CacheOnly,
        IntegrityMismatch,
        NotAttested,
        Superseded
    }

    public enum LedgerOutboxEventType
    {
        RegisterDocument,
        AttestDocument,
        RevokeDocument,
        SupersedeDocument,
        ApproveLoadingShipment,
        ResetShipmentLoadingApproval,
        DispatchShipment,
        DeliverShipment,
        AnchorLC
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
