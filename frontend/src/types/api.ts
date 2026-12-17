export type UserRole = 'Exporter' | 'Buyer' | 'Bank' | 'Admin';
export type DocumentType =
  | 'LC'
  | 'CommercialInvoice'
  | 'PackingList'
  | 'BillOfLading'
  | 'CertificateOfOrigin';
export type LedgerStatus = 'Pending' | 'Registered' | 'Failed';
export type AttestStatus = 'Pending' | 'Attested' | 'Rejected';
export type ChecklistStatus = 'Pending' | 'Uploaded' | 'Attested';
export type VerificationStatus = 'Verified' | 'Tampered' | 'NotAttested';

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
  user_id: string;
}

export interface UserDto {
  id: string;
  name: string;
  email: string;
  role: UserRole;
  UserProfile: UserProfileDto | null;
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
  is_replaced: boolean;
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
