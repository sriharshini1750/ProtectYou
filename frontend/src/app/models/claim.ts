export type ClaimType = 'Motor' | 'Property';
export type ClaimStatus = 'New' | 'AssignedToRepairer' | 'Approved' | 'Revoked';
export type ClaimPriority = 'Low' | 'Medium' | 'High';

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
