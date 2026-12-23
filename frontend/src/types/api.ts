export type UserRole = 'Exporter' | 'Buyer' | 'Bank' | 'Admin';
export type BankType = 'AdvisingDomestic' | 'IssuingForeign';
export type OrderStatus = 'Pending' | 'InProduction' | 'Shipped' | 'Delivered';
export type ShipmentStatus = 'Created' | 'LoadingApproved' | 'Dispatched' | 'Delivered';
export type DocumentType =
  | 'LC'
  | 'CommercialInvoice'
  | 'PackingList'
  | 'BillOfLading'
  | 'CertificateOfOrigin';
export type LedgerStatus = 'Pending' | 'Registered' | 'Failed';
export type AttestStatus = 'Pending' | 'Attested' | 'Rejected' | 'Superseded';
export type PrecheckStatus = 'NotRun' | 'Passed' | 'Failed' | 'NeedsReview';
export type ChecklistStatus = 'Pending' | 'Uploaded' | 'Attested';
export type VerificationStatus =
  | 'VerifiedOnLedger'
  | 'LedgerUnavailable_CacheOnly'
  | 'IntegrityMismatch'
  | 'NotAttested'
  | 'Superseded';

export const DOCUMENT_TYPES: DocumentType[] = [
  'LC',
  'CommercialInvoice',
  'PackingList',
  'BillOfLading',
  'CertificateOfOrigin',
];

export const DOCUMENT_LABELS: Record<DocumentType, string> = {
  LC: 'Letter of Credit (LC)',
  CommercialInvoice: 'Commercial Invoice',
  PackingList: 'Packing List',
  BillOfLading: 'Bill of Lading',
  CertificateOfOrigin: 'Certificate of Origin',
};

export interface UserProfileDto {
  id: string;
  first_name: string | null;
  last_name: string | null;
  address: string | null;
  phone?: string | null;
  user_id: string;
}

export interface UserDto {
  id: string;
  name: string;
  email: string;
  role: UserRole;
  is_active?: boolean;
  two_factor_enabled?: boolean;
  UserProfile: UserProfileDto | null;
}

export interface PagedResultDto<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface ShipmentDocumentDto {
  id: string;
  shipment_id: string;
  document_type: DocumentType;
  status: ChecklistStatus;
  document_id: string | null;
}

export interface ShipmentDto {
  id: string;
  shipment_number: string;
  export_order_id: string;
  order_number: string;
  buyer_name?: string;
  buyer_country?: string | null;
  product_description?: string | null;
  advising_bank_name?: string | null;
  bl_number: string | null;
  vessel: string | null;
  port_of_loading: string | null;
  port_of_discharge: string | null;
  etd: string | null;
  shipment_amount?: number | null;
  loading_approved_at?: string | null;
  loading_approved_by?: string | null;
  lc_number?: string | null;
  lc_amount?: number | null;
  lc_currency?: string | null;
  lc_expiry_date?: string | null;
  lc_partial_shipment_allowed?: boolean | null;
  lc_anchored_by?: string | null;
  lc_anchored_at?: string | null;
  lc_data_hash?: string | null;
  status: ShipmentStatus;
  row_version: string;
  checklist: ShipmentDocumentDto[];
}

export interface MissingDocumentDto {
  document_type: DocumentType;
  checklist_status: ChecklistStatus;
  attest_status: AttestStatus | null;
}

export interface ApproveLoadingResultDto {
  shipment_id: string;
  shipment_number: string;
  loading_approved: boolean;
  shipment_status: ShipmentStatus;
  loading_approved_at: string | null;
  ledger_tx_id: string | null;
  message: string;
  missing_documents: MissingDocumentDto[];
}

export interface DispatchResultDto {
  shipment_id: string;
  shipment_number: string;
  dispatched: boolean;
  shipment_status: ShipmentStatus;
  order_status: OrderStatus;
  ledger_tx_id: string | null;
  message: string;
  missing_documents: MissingDocumentDto[];
}

export interface ShipmentHistoryEventDto {
  event_type: string;
  timestamp: string;
  details: string;
  actor_name?: string | null;
  actor_role?: string | null;
  tx_id: string | null;
}

export interface FabricHistoryEntry {
  txId: string;
  timestamp: string;
  isDelete: boolean;
  value?: {
    docType?: string;
    shipmentId?: string;
    status?: string;
    updatedAt?: string;
  };
}

export interface ShipmentHistoryDto {
  shipment_id: string;
  shipment_number: string;
  source: string;
  ledger_available: boolean;
  ledger_history: FabricHistoryEntry[] | null;
  fallback_events: ShipmentHistoryEventDto[];
}

export interface BankDto {
  id: string;
  user_id: string | null;
  name: string;
  swift_bic: string;
  country: string;
  bank_type: BankType;
  row_version: string;
}

export interface BuyerDto {
  id: string;
  user_id: string | null;
  exporter_user_id?: string | null;
  name: string;
  country: string;
  email: string;
  contact_person: string | null;
  row_version: string;
}

export interface ExportOrderDto {
  id: string;
  order_number: string;
  buyer_id: string;
  buyer_name: string;
  advising_bank_id: string | null;
  advising_bank_name: string | null;
  advising_bank_swift_bic: string | null;
  issuing_bank_name: string | null;
  issuing_swift_bic: string | null;
  product_description: string;
  quantity: number;
  total_amount: number;
  order_date: string;
  status: OrderStatus;
  row_version: string;
}

export interface DocumentDto {
  id: string;
  shipment_id: string;
  document_type: DocumentType;
  file_name: string;
  file_hash: string;
  uploaded_by: string;
  uploaded_at: string;
  ledger_tx_id: string | null;
  attest_tx_id: string | null;
  ledger_status: LedgerStatus;
  attest_status: AttestStatus;
  attested_by: string | null;
  attested_at: string | null;
  rejection_reason?: string | null;
  data_hash?: string | null;
  is_replaced: boolean;
  requires_manual_review?: boolean;
  precheck_status?: PrecheckStatus;
  system_data_matched?: boolean;
  discrepancy_summary?: string | null;
  waived_by_buyer?: boolean;
  waived_by_user_id?: string | null;
  waived_at?: string | null;
  waiver_note?: string | null;
  content_check_note?: string | null;
  extracted_quantity_pcs?: number | null;
  extracted_cartons?: number | null;
  extracted_net_weight_kg?: number | null;
  extracted_gross_weight_kg?: number | null;
  row_version: string;
}

export interface VerifyDocumentResultDto {
  verification_id: string;
  document_id: string;
  document_type: DocumentType;
  computed_hash: string;
  hash_matches: boolean;
  attested: boolean;
  attested_by: string | null;
  status: VerificationStatus;
  verification_source: string;
  message: string;
  verified_at: string;
}
