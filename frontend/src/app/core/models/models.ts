export type ClaimType = 'Motor' | 'Property';

export type ClaimStatus =
  | 'Submitted'
  | 'UnderReview'
  | 'AdditionalInformationRequired'
  | 'Approved'
  | 'Rejected'
  | 'Settled';

export type UserRole = 'Claimant' | 'Officer' | 'Manager';

export interface UserProfile {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  fullName: string;
  roles: UserRole[];
}

export interface AuthResponse {
  token: string;
  expiresAt: string;
  user: UserProfile;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  email: string;
  password: string;
  firstName: string;
  lastName: string;
  role: UserRole;
}

export interface SubmitClaimRequest {
  type: ClaimType;
  title: string;
  description: string;
  incidentDate: string;
  incidentLocation: string;
  estimatedAmount: number;
}

export interface ClaimSummary {
  id: number;
  reference: string;
  type: ClaimType;
  status: ClaimStatus;
  title: string;
  estimatedAmount: number;
  assignedOfficerName?: string | null;
  incidentDate: string;
  createdAt: string;
  updatedAt: string;
}

export interface StatusHistory {
  fromStatus?: ClaimStatus | null;
  toStatus: ClaimStatus;
  remarks?: string | null;
  changedByName: string;
  changedAt: string;
}

export interface AssignmentHistory {
  action: string;
  fromOfficerName?: string | null;
  toOfficerName?: string | null;
  performedByName: string;
  performedAt: string;
}

export interface InformationRequest {
  id: number;
  message: string;
  requestedAt: string;
  response?: string | null;
  respondedAt?: string | null;
}

export interface DocumentInfo {
  id: number;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  uploadedAt: string;
}

export interface ClaimDetail extends ClaimSummary {
  description: string;
  incidentLocation: string;
  currentReviewRemarks?: string | null;
  claimantId: string;
  claimantName: string;
  assignedOfficerId?: string | null;
  assignedAt?: string | null;
  decidedAt?: string | null;
  settledAt?: string | null;
  statusHistory: StatusHistory[];
  assignmentHistory: AssignmentHistory[];
  informationRequests: InformationRequest[];
  documents: DocumentInfo[];
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface LiabilityExposure {
  totalExposure: number;
  outstandingClaimCount: number;
  exposureByStatus: Record<string, number>;
  note: string;
}

export interface ClaimsByStatus {
  status: string;
  count: number;
  estimatedAmount: number;
}

export interface OutstandingSummary {
  outstandingCount: number;
  outstandingEstimatedAmount: number;
  awaitingPickupCount: number;
  awaitingClaimantInfoCount: number;
  byStatus: ClaimsByStatus[];
}

export interface OfficerWorkload {
  officerId: string;
  officerName: string;
  totalAssigned: number;
  underReview: number;
  additionalInformationRequired: number;
  approved: number;
  settled: number;
  rejected: number;
  assignedExposure: number;
}

export interface OfficerOption {
  id: string;
  fullName: string;
  email: string;
}

export interface ApiError {
  error: string;
  message: string;
  errors?: Record<string, string[]>;
}

export const STATUS_LABELS: Record<ClaimStatus, string> = {
  Submitted: 'Submitted',
  UnderReview: 'Under Review',
  AdditionalInformationRequired: 'Additional Info Required',
  Approved: 'Approved',
  Rejected: 'Rejected',
  Settled: 'Settled'
};

export const STATUS_ORDER: ClaimStatus[] = [
  'Submitted',
  'UnderReview',
  'AdditionalInformationRequired',
  'Approved',
  'Rejected',
  'Settled'
];

export const CLAIM_TYPES: ClaimType[] = ['Motor', 'Property'];
