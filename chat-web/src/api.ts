const fallbackHost =
  typeof window === "undefined" ? "localhost" : window.location.hostname;
const fallbackProtocol =
  typeof window === "undefined" ? "http" : window.location.protocol.replace(":", "");

export const API_BASE =
  import.meta.env.VITE_API_URL?.toString() || `${fallbackProtocol}://${fallbackHost}:5190`;

function getToken() {
  return localStorage.getItem("token");
}

async function apiFetch<T>(
  path: string,
  options: RequestInit = {}
): Promise<T> {
  const headers = new Headers(options.headers);
  if (!headers.has("Content-Type")) {
    headers.set("Content-Type", "application/json");
  }

  const token = getToken();
  if (token) {
    headers.set("Authorization", `Bearer ${token}`);
  }

  const response = await fetch(`${API_BASE}${path}`, {
    ...options,
    headers,
  });

  if (!response.ok) {
    const message = await response.text();
    throw new Error(message || response.statusText);
  }

  if (response.status === 204) {
    return null as T;
  }

  return response.json() as Promise<T>;
}

export type AuthResult = {
  userId: string;
  email: string;
  displayName: string;
  token: string;
};

function parseRoles(token: string): string[] {
  try {
    const parts = token.split(".");
    if (parts.length < 2) {
      return [];
    }
    const payload = parts[1].replace(/-/g, "+").replace(/_/g, "/");
    const padded = payload.padEnd(Math.ceil(payload.length / 4) * 4, "=");
    const json = JSON.parse(atob(padded));
    const roleClaim =
      json.role ??
      json["http://schemas.microsoft.com/ws/2008/06/identity/claims/role"];
    if (Array.isArray(roleClaim)) {
      return roleClaim;
    }
    if (typeof roleClaim === "string") {
      return [roleClaim];
    }
    return [];
  } catch {
    return [];
  }
}

export function saveSession(result: AuthResult) {
  localStorage.setItem("token", result.token);
  localStorage.setItem("userId", result.userId);
  localStorage.setItem("displayName", result.displayName);
  const roles = parseRoles(result.token);
  localStorage.setItem("isAdmin", roles.includes("Admin") ? "1" : "0");
}

export function isAdminSession() {
  return localStorage.getItem("isAdmin") === "1";
}

export type ConversationMember = {
  userId: string;
  displayName: string;
  role: string;
};

export type Conversation = {
  id: string;
  type: number;
  name: string | null;
  createdAt: string;
  members: ConversationMember[];
};

export type UserSummary = {
  id: string;
  displayName: string;
  email: string;
};

export type Message = {
  id: string;
  conversationId: string;
  senderId: string;
  content: string;
  imageUrl?: string | null;
  clientMessageId: string;
  createdAt: string;
  scamScore: number;
  scamLabel: string;
  reasons: string[];
};

export type TopSender = {
  userId: string;
  displayName: string;
  messageCount: number;
};

export type AdminStats = {
  totalUsers: number;
  totalConversations: number;
  totalMessages: number;
  totalScam: number;
  totalClean: number;
  topSenders: TopSender[];
  topScamSenders: TopSender[];
};

export type AdminUser = {
  id: string;
  displayName: string;
  email: string;
  isAdmin: boolean;
  isBanned: boolean;
  isPermanentBanned: boolean;
  bannedUntilUtc?: string | null;
  banReason?: string | null;
  scamCount: number;
};

export type AppealStatus = 0 | 1 | 2;

export type AccountStatus = {
  isBanned: boolean;
  isPermanentBanned: boolean;
  bannedUntilUtc?: string | null;
  banReason?: string | null;
  scamCount: number;
  scamBanThreshold: number;
  appealStatus?: AppealStatus | null;
  appealCreatedAt?: string | null;
  appealReviewedAt?: string | null;
  appealDecisionNote?: string | null;
};

export type AdminAppeal = {
  id: string;
  userId: string;
  displayName: string;
  email: string;
  reason: string;
  status: AppealStatus;
  decisionNote?: string | null;
  createdAt: string;
  reviewedAt?: string | null;
  isBanned: boolean;
  isPermanentBanned: boolean;
  bannedUntilUtc?: string | null;
};

export type AdminReport = {
  id: string;
  messageId: string;
  conversationId: string;
  reporterId: string;
  reporterDisplayName: string;
  reporterEmail: string;
  senderId: string;
  senderDisplayName: string;
  senderEmail: string;
  content: string;
  imageUrl?: string | null;
  createdAt: string;
  messageCreatedAt: string;
  decision: number;
};

export type BanUserRequest = {
  durationMinutes?: number;
  isPermanent: boolean;
  reason?: string;
};

export function login(email: string, password: string) {
  return apiFetch<AuthResult>("/api/auth/login", {
    method: "POST",
    body: JSON.stringify({ email, password }),
  });
}

export function register(email: string, password: string, displayName: string) {
  return apiFetch<AuthResult>("/api/auth/register", {
    method: "POST",
    body: JSON.stringify({ email, password, displayName }),
  });
}

export function getConversations() {
  return apiFetch<Conversation[]>("/api/conversations");
}

export function createConversation(
  type: number,
  name: string | null,
  memberIds: string[]
) {
  return apiFetch<Conversation>("/api/conversations", {
    method: "POST",
    body: JSON.stringify({ type, name, memberIds }),
  });
}

export function startDirectConversation(userId: string) {
  return apiFetch<Conversation>("/api/conversations/direct", {
    method: "POST",
    body: JSON.stringify({ userId }),
  });
}

export function getMessages(conversationId: string) {
  return apiFetch<Message[]>(`/api/conversations/${conversationId}/messages`);
}

export function sendMessage(
  conversationId: string,
  content: string,
  clientMessageId?: string,
  imageUrl?: string | null
) {
  return apiFetch<Message>("/api/messages", {
    method: "POST",
    body: JSON.stringify({
      conversationId,
      content,
      clientMessageId,
      imageUrl,
    }),
  });
}

export function getAdminStats() {
  return apiFetch<AdminStats>("/api/admin/stats");
}

export function getUsers() {
  return apiFetch<UserSummary[]>("/api/users");
}

export function getAdminUsers() {
  return apiFetch<AdminUser[]>("/api/admin/users");
}

export function deleteAdminUser(userId: string) {
  return apiFetch<void>(`/api/admin/users/${userId}`, {
    method: "DELETE",
  });
}

export function banAdminUser(userId: string, payload: BanUserRequest) {
  return apiFetch<void>(`/api/admin/users/${userId}/ban`, {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function unbanAdminUser(userId: string) {
  return apiFetch<void>(`/api/admin/users/${userId}/unban`, {
    method: "POST",
  });
}

export function getAdminAppeals() {
  return apiFetch<AdminAppeal[]>("/api/admin/appeals");
}

export function getAdminReports() {
  return apiFetch<AdminReport[]>("/api/admin/reports");
}

export function banReport(reportId: string, payload: BanUserRequest) {
  return apiFetch<void>(`/api/admin/reports/${reportId}/ban`, {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function dismissReport(reportId: string) {
  return apiFetch<void>(`/api/admin/reports/${reportId}/dismiss`, {
    method: "POST",
  });
}

export function approveAppeal(appealId: string, note?: string) {
  return apiFetch<void>(`/api/admin/appeals/${appealId}/approve`, {
    method: "POST",
    body: JSON.stringify({ note }),
  });
}

export function rejectAppeal(appealId: string, note?: string, makePermanent = false) {
  return apiFetch<void>(`/api/admin/appeals/${appealId}/reject`, {
    method: "POST",
    body: JSON.stringify({ note, makePermanent }),
  });
}

export function getAccountStatus() {
  return apiFetch<AccountStatus>("/api/account/status");
}

export function submitAppeal(reason: string) {
  return apiFetch<void>("/api/appeals", {
    method: "POST",
    body: JSON.stringify({ reason }),
  });
}

export function reportMessage(messageId: string) {
  return apiFetch<void>("/api/reports", {
    method: "POST",
    body: JSON.stringify({ messageId }),
  });
}

export async function uploadImage(file: File) {
  const token = getToken();
  const formData = new FormData();
  formData.append("file", file);

  const headers = new Headers();
  if (token) {
    headers.set("Authorization", `Bearer ${token}`);
  }

  const response = await fetch(`${API_BASE}/api/uploads/image`, {
    method: "POST",
    headers,
    body: formData,
  });

  if (!response.ok) {
    const message = await response.text();
    throw new Error(message || response.statusText);
  }

  return response.json() as Promise<{
    url: string;
    fileName: string;
    contentType: string;
    size: number;
  }>;
}
