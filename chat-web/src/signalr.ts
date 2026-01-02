import {
  HubConnectionBuilder,
  HubConnectionState,
  type HubConnection,
} from "@microsoft/signalr";
import { API_BASE } from "./api";

let connection: HubConnection | null = null;
let lastConversationId: string | null = null;
const messageHandlers = new Set<(message: unknown) => void>();
const presenceHandlers = new Set<(userIds: string[]) => void>();

function getToken() {
  return localStorage.getItem("token") || "";
}

export async function ensureHub() {
  if (connection) {
    if (connection.state === HubConnectionState.Connected) {
      return connection;
    }
    if (connection.state === HubConnectionState.Connecting) {
      await waitForConnection();
      return connection;
    }
    if (connection.state === HubConnectionState.Disconnected) {
      try {
        await connection.start();
        return connection;
      } catch (err) {
        connection = null;
        throw err;
      }
    }
  }

  connection = new HubConnectionBuilder()
    .withUrl(`${API_BASE}/hubs/chat`, {
      accessTokenFactory: () => getToken(),
    })
    .withAutomaticReconnect()
    .build();

  messageHandlers.forEach((handler) => {
    connection?.on("message:new", handler);
  });
  presenceHandlers.forEach((handler) => {
    connection?.on("presence:update", handler);
  });

  connection.onreconnected(async () => {
    if (lastConversationId) {
      await connection?.invoke("JoinConversation", lastConversationId);
    }
  });

  connection.onclose(() => {
    connection = null;
  });

  try {
    await connection.start();
  } catch (err) {
    connection = null;
    throw err;
  }

  return connection;
}

export async function joinConversation(conversationId: string) {
  const hub = await ensureHub();
  lastConversationId = conversationId;
  await hub.invoke("JoinConversation", conversationId);
}

export async function leaveConversation(conversationId: string) {
  if (!connection) {
    return;
  }
  if (lastConversationId === conversationId) {
    lastConversationId = null;
  }
  await connection.invoke("LeaveConversation", conversationId);
}

export function onNewMessage(handler: (message: unknown) => void) {
  messageHandlers.add(handler);
  connection?.on("message:new", handler);
  return () => {
    messageHandlers.delete(handler);
    connection?.off("message:new", handler);
  };
}

export async function getOnlineUsers() {
  const hub = await ensureHub();
  return (await hub.invoke("GetOnlineUsers")) as string[];
}

export function onPresenceUpdate(handler: (userIds: string[]) => void) {
  presenceHandlers.add(handler);
  connection?.on("presence:update", handler);
  return () => {
    presenceHandlers.delete(handler);
    connection?.off("presence:update", handler);
  };
}

async function waitForConnection() {
  if (!connection) {
    return;
  }

  while (connection.state === HubConnectionState.Connecting) {
    await new Promise((resolve) => setTimeout(resolve, 150));
  }
}
