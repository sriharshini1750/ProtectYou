export type ClaimType = 'Motor' | 'Property';
export type ClaimStatus = 'New' | 'AssignedToRepairer' | 'Approved' | 'Revoked';
export type ClaimPriority = 'Low' | 'Medium' | 'High';

export const CLAIM_STATUSES: ClaimStatus[] = ['New', 'AssignedToRepairer', 'Approved', 'Revoked'];
export const CLAIM_PRIORITIES: ClaimPriority[] = ['Low', 'Medium', 'High'];
export const CLAIM_TYPES: ClaimType[] = ['Motor', 'Property'];

export interface ClaimUpdate {
  status?: ClaimStatus;
  priority?: ClaimPriority;
  claimantName?: string;
  claimantEmail?: string;
  description?: string;
  estimatedAmount?: number;
  repairerId?: string;
}

export const humanize = (value: string): string => value.replace(/([a-z])([A-Z])/g, '$1 $2');

export interface Claim {
  id: string;
  claimNumber: string;
  type: ClaimType;
  status: ClaimStatus;
  priority: ClaimPriority;
  market?: string | null;
  currency?: string | null;
  policyNumber?: string | null;
  claimantName: string;
  claimantEmail?: string | null;
  incidentDate: string;
  description?: string | null;
  estimatedAmount?: number | null;
  assignedAdjusterId: string;
  repairerId?: string | null;
  createdAt: string;
  updatedAt: string;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export type ClaimSortBy = 'UpdatedAt' | 'CreatedAt' | 'IncidentDate' | 'ClaimNumber' | 'Priority';

export interface ClaimQuery {
  search?: string;
  status?: ClaimStatus;
  priority?: ClaimPriority;
  type?: ClaimType;
  market?: string;
  sortBy?: ClaimSortBy;
  descending?: boolean;
  page?: number;
  pageSize?: number;
}

export interface Repairer {
  id: string;
  name: string;
  type: ClaimType;
  market?: string | null;
  email?: string | null;
  phone?: string | null;
}

export type ClaimEventType =
  | 'ClaimCreated'
  | 'StatusChanged'
  | 'PriorityChanged'
  | 'RepairerAssigned'
  | 'EstimateChanged'
  | 'ClaimantUpdated'
  | 'FileUploaded'
  | 'MessageSent'
  | 'MessageReceived';

export interface ClaimEvent {
  id: string;
  claimId: string;
  type: ClaimEventType;
  description: string;
  fromValue?: string | null;
  toValue?: string | null;
  actorId: string;
  occurredAt: string;
}

export type MessageDirection = 'ToRepairer' | 'FromRepairer';

export interface ClaimMessage {
  id: string;
  claimId: string;
  repairerId: string;
  direction: MessageDirection;
  body: string;
  sentBy: string;
  sentAt: string;
}

export interface ClaimFile {
  id: string;
  claimId: string;
  name: string;
  mimeType: string;
  sizeBytes: number;
  uploadedBy: string;
  uploadedAt: string;
  contentUrl: string;
}

export interface CaseloadSummary {
  totalClaims: number;
  openClaims: number;
  highPriorityOpen: number;
  openWithoutEstimate: number;
  exposure: { currency: string; amount: number; claims: number }[];
  byStatus: { status: ClaimStatus; count: number }[];
}
