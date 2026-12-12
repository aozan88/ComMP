import createClient, { type ClientOptions, type Middleware } from 'openapi-fetch';
import type { components, paths } from './schema';

export type { components, paths } from './schema';
export type { Middleware } from 'openapi-fetch';

type Schemas = components['schemas'];
export type SystemStatus = Schemas['SystemStatus'];
export type TokenResponse = Schemas['TokenResponse'];
export type Me = Schemas['MeDto'];
export type Relationship = Schemas['RelationshipDto'];
export type RoleAssignment = Schemas['RoleAssignmentDto'];
export type AuthorizedBranch = Schemas['AuthorizedBranchDto'];
export type OrganizationStructure = Schemas['OrganizationStructureDto'];
export type PersonSummary = Schemas['PersonSummaryDto'];
export type PersonAccess = Schemas['PersonAccessDto'];
export type AuditEvent = Schemas['AuditEventDto'];
export type PersonListItem = Schemas['PersonListItemDto'];
export type PersonCard = Schemas['PersonCardDto'];
export type FollowUp = Schemas['FollowUpDto'];
export type FollowUpOptions = Schemas['FollowUpOptionsDto'];
export type FollowUpChoice = Schemas['FollowUpChoiceDto'];
export type Privacy = Schemas['PrivacyDto'];
export type CreatePersonRequest = Schemas['CreatePersonRequest'];
export type RecordFollowUpRequest = Schemas['RecordFollowUpRequest'];
export type EventSummary = Schemas['EventDto'];
export type MyRegistration = Schemas['MyRegistrationDto'];
export type EventRegistration = Schemas['RegistrationDto'];
export type SaveEventRequest = Schemas['SaveEventRequest'];
export type Course = Schemas['CourseDto'];
export type CourseEnrolment = Schemas['EnrolmentDto'];
export type MyEnrolment = Schemas['MyEnrolmentDto'];
export type FinancePurpose = Schemas['PurposeDto'];
export type DuesPlan = Schemas['DuesPlanDto'];
export type Obligation = Schemas['ObligationDto'];
export type PaymentTransaction = Schemas['TransactionDto'];
export type Checkout = Schemas['CheckoutDto'];
export type PaymentAttempt = Schemas['PaymentAttemptDto'];
export type WebhookDelivery = Schemas['WebhookDeliveryDto'];
export type FinanceSummaryRow = Schemas['FinanceSummaryRow'];
export type PaymentSummaryLine = Schemas['PaymentSummaryLine'];
export type PublishingUnit = Schemas['PublishingUnitDto'];
export type PublicContent = Schemas['PublicContentDto'];
export type ContentSummary = Schemas['ContentSummaryDto'];
export type ContentDetail = Schemas['ContentDetailDto'];
export type ChannelVariant = Schemas['VariantDto'];
export type MediaAsset = Schemas['MediaAssetDto'];
export type SaveContentRequest = Schemas['SaveContentRequest'];

/** Content (slice F). App and Website are native; the others are posted by hand from a package (no WhatsApp Status API). */
export const contentKinds = ['DailyQuote', 'EventPromo', 'Prompt', 'Article'] as const;
export const contentChannels = ['App', 'Website', 'Instagram', 'Facebook', 'WhatsApp'] as const;
export const nativeChannels = ['App', 'Website'] as const;
export const licenceBases = ['OwnWork', 'WrittenPermission', 'PublicDomain', 'CreativeCommons', 'Licensed'] as const;
export const aspectRatios = ['Square', 'Portrait', 'Landscape'] as const;

/** Staff-recorded payment methods. Online payments are confirmed only by the provider webhook (D-09). */
export const manualPaymentMethods = ['Cash', 'Pos', 'BankTransfer'] as const;
export const obligationStatuses = ['Expected', 'PartiallyPaid', 'Overdue', 'Paid', 'Refunded', 'Exempt'] as const;
export const recurrences = ['Once', 'Monthly', 'Yearly'] as const;

/** Money crosses the API as a decimal (number or string); never sum across currencies. */
export function formatMoney(amount: number | string, currency: string, locale: string): string {
  return new Intl.NumberFormat(locale, { style: 'currency', currency }).format(Number(amount));
}

/** EVT-01 event types; labels are translated by each client. */
export const eventTypes = ['seminar', 'workshop', 'debate', 'trip', 'camp', 'concert', 'exhibition', 'sports', 'training', 'custom'] as const;
export const eventVisibilities = ['Public', 'Private', 'Referral'] as const;
export const registrationModes = ['Open', 'RequestApproval', 'InviteOnly', 'MemberOnly'] as const;

/** Permission roles (O-2). Relationships (Attendant, Member, Volunteer) are not roles. */
export const permissionRoles = [
  'Instructor',
  'Editor',
  'EventManager',
  'Finance',
  'BranchAdmin',
  'OrgAdmin',
  'Sysadmin',
  'Owner',
] as const;
export type PermissionRole = (typeof permissionRoles)[number];

export const scopeKinds = ['Organization', 'Branch', 'SubOrganization', 'Course', 'Event'] as const;
export type ScopeKind = (typeof scopeKinds)[number];

/** Browsers send this header on cookie-based refresh and logout (CSRF guard). */
export const webClientHeader = { 'X-Commp-Client': 'web' } as const;

export type ApiClient = ReturnType<typeof createApiClient>;

/**
 * Creates a client for one product's API. The base URL is that product's API, never the other one's.
 * `init` passes fetch defaults such as `credentials: 'include'` for the web refresh cookie.
 */
export function createApiClient(baseUrl: string, fetchImpl?: typeof fetch, init?: Omit<ClientOptions, 'baseUrl' | 'fetch'>) {
  return createClient<paths>({ ...init, baseUrl: baseUrl.replace(/\/+$/, ''), fetch: fetchImpl });
}

/** Error with the HTTP status and the problem-details body, when the API returns one. */
export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly problem?: { title?: string; code?: string },
  ) {
    super(problem?.title ?? `HTTP ${status}`);
    this.name = 'ApiError';
  }
}

/** Unwraps an openapi-fetch result: returns data or throws ApiError. */
export function unwrap<T>(result: { data?: T; error?: unknown; response: Response }): T {
  if (!result.response.ok) {
    throw new ApiError(result.response.status, (result.error ?? undefined) as { title?: string; code?: string } | undefined);
  }
  return result.data as T;
}

export async function getSystemStatus(client: ApiClient, signal?: AbortSignal): Promise<SystemStatus> {
  const { data, response } = await client.GET('/api/system/status', { signal });
  if (!response.ok || data === undefined) {
    throw new Error(`System status request failed with HTTP ${response.status}`);
  }
  return data;
}
