import { useEffect, useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import {
  getConversations,
  getAccountStatus,
  getMessages,
  getUsers,
  uploadImage,
  sendMessage,
  reportMessage,
  submitAppeal,
  isAdminSession,
  startDirectConversation,
  type Conversation,
  type Message,
  type AccountStatus,
  type UserSummary,
} from "../api";
import {
  ensureHub,
  getOnlineUsers,
  joinConversation,
  leaveConversation,
  onNewMessage,
  onPresenceUpdate,
} from "../signalr";

export default function Chat() {
  const navigate = useNavigate();
  const [conversations, setConversations] = useState<Conversation[]>([]);
  const [users, setUsers] = useState<UserSummary[]>([]);
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [messages, setMessages] = useState<Message[]>([]);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [loading, setLoading] = useState(false);
  const [messageText, setMessageText] = useState("");
  const [accountStatus, setAccountStatus] = useState<AccountStatus | null>(null);
  const [appealText, setAppealText] = useState("");
  const [appealSending, setAppealSending] = useState(false);
  const [imageUrl, setImageUrl] = useState<string | null>(null);
  const [imageUploading, setImageUploading] = useState(false);
  const [reportingId, setReportingId] = useState<string | null>(null);
  const fileInputRef = useRef<HTMLInputElement | null>(null);
  const selectedRef = useRef<string | null>(null);
  const joinedRef = useRef<string | null>(null);
  const [onlineIds, setOnlineIds] = useState<string[]>([]);
  const currentUserId = localStorage.getItem("userId");
  const currentName =
    localStorage.getItem("displayName") ||
    currentUserId ||
    "Người dùng";
  const selectedConversation = conversations.find((c) => c.id === selectedId);
  const communityConversation = conversations.find(
    (c) => c.type === 1 && c.name?.toLowerCase() === "community"
  );
  const memberMap = new Map<string, string>();
  if (selectedConversation) {
    selectedConversation.members.forEach((member) => {
      if (member.displayName) {
        memberMap.set(member.userId, member.displayName);
      }
    });
  }
  users.forEach((user) => {
    if (!memberMap.has(user.id)) {
      memberMap.set(user.id, user.displayName || user.email);
    }
  });

  function getSenderName(senderId: string) {
    if (senderId === currentUserId) {
      return "Bạn";
    }
    return memberMap.get(senderId) || "Không rõ";
  }

  useEffect(() => {
    loadConversations();
    loadUsers();
    loadAccountStatus();
    setupRealtime();
  }, []);

  useEffect(() => {
    selectedRef.current = selectedId;
  }, [selectedId]);

  useEffect(() => {
    if (!selectedId) {
      return;
    }

    joinSelected(selectedId);
  }, [selectedId]);

  async function loadConversations() {
    setLoading(true);
    setError("");
    try {
      const data = await getConversations();
      setConversations(data);
      const community = data.find(
        (c) => c.type === 1 && c.name?.toLowerCase() === "community"
      );
      const initial = community ?? data[0];
      if (initial) {
        setSelectedId(initial.id);
        await loadMessages(initial.id);
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : "Không thể tải cuộc trò chuyện.");
    } finally {
      setLoading(false);
    }
  }

  async function loadUsers() {
    try {
      const data = await getUsers();
      setUsers(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Không thể tải người dùng.");
    }
  }

  async function loadAccountStatus() {
    try {
      const data = await getAccountStatus();
      setAccountStatus(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Không thể tải trạng thái tài khoản.");
    }
  }

  async function setupRealtime() {
    try {
      await ensureHub();
      setOnlineIds(await getOnlineUsers());
      onNewMessage((payload) => {
        const msg = payload as Message;
        if (!selectedRef.current || msg.conversationId !== selectedRef.current) {
          return;
        }
        setMessages((prev) => {
          if (prev.some((m) => m.id === msg.id)) {
            return prev;
          }
          return [...prev, msg];
        });
      });
      onPresenceUpdate((userIds) => {
        setOnlineIds(userIds);
      });
    } catch (err) {
      setError(err instanceof Error ? err.message : "Kết nối realtime thất bại.");
    }
  }

  async function joinSelected(conversationId: string) {
    try {
      await ensureHub();
      if (joinedRef.current && joinedRef.current !== conversationId) {
        await leaveConversation(joinedRef.current);
      }
      await joinConversation(conversationId);
      joinedRef.current = conversationId;
    } catch (err) {
      setError(err instanceof Error ? err.message : "Không thể vào cuộc trò chuyện.");
    }
  }

  async function loadMessages(conversationId: string) {
    setError("");
    try {
      const data = await getMessages(conversationId);
      setMessages(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Không thể tải tin nhắn.");
    }
  }

  async function handleSelect(conversationId: string) {
    setSelectedId(conversationId);
    await loadMessages(conversationId);
  }

  async function handleSend() {
    if (accountStatus?.isBanned) {
      setError("Tài khoản bị khóa. Hãy gửi khiếu nại cho Admin.");
      return;
    }

    if (!selectedId || (!messageText.trim() && !imageUrl)) {
      return;
    }

    setError("");
    try {
      const msg = await sendMessage(
        selectedId,
        messageText.trim(),
        Date.now().toString(),
        imageUrl
      );
      setMessages((prev) => {
        if (prev.some((m) => m.id === msg.id)) {
          return prev;
        }
        return [...prev, msg];
      });
      setMessageText("");
      setImageUrl(null);
      if (fileInputRef.current) {
        fileInputRef.current.value = "";
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : "Không thể gửi tin nhắn.");
      await loadAccountStatus();
    }
  }

  async function handleStartDirect(userId: string) {
    setError("");
    try {
      const conversation = await startDirectConversation(userId);
      setConversations((prev) => {
        if (prev.some((c) => c.id === conversation.id)) {
          return prev;
        }
        return [conversation, ...prev];
      });
      setSelectedId(conversation.id);
      await loadMessages(conversation.id);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Không thể bắt đầu chat.");
    }
  }

  function handleLogout() {
    localStorage.removeItem("token");
    localStorage.removeItem("userId");
    localStorage.removeItem("displayName");
    localStorage.removeItem("isAdmin");
    navigate("/login");
  }

  async function handleAppealSubmit() {
    if (!appealText.trim()) {
      setError("Cần nội dung khiếu nại.");
      return;
    }

    setAppealSending(true);
    setError("");
    try {
      await submitAppeal(appealText.trim());
      setAppealText("");
      await loadAccountStatus();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Không thể gửi khiếu nại.");
    } finally {
      setAppealSending(false);
    }
  }

  async function handlePickImage(file: File | null | undefined) {
    if (!file) {
      return;
    }

    setError("");
    setImageUploading(true);
    try {
      const result = await uploadImage(file);
      setImageUrl(result.url);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Không thể tải ảnh.");
    } finally {
      setImageUploading(false);
    }
  }

  async function handleReport(message: Message) {
    if (message.senderId === currentUserId) {
      return;
    }
    const confirmed = window.confirm("Báo cáo tin nhắn này cho Admin?");
    if (!confirmed) {
      return;
    }

    setError("");
    setNotice("");
    setReportingId(message.id);
    try {
      await reportMessage(message.id);
      setNotice("Đã gửi báo cáo đến Admin.");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Không thể gửi báo cáo.");
    } finally {
      setReportingId(null);
    }
  }

  function getConversationTitle(conversation: Conversation) {
    if (conversation.type !== 0) {
      if (conversation.name && conversation.name.toLowerCase() === "community") {
        return "Cộng đồng";
      }
      return conversation.name || "Chat chưa đặt tên";
    }

    const other = conversation.members.find((m) => m.userId !== currentUserId);
    return other?.displayName || "Chat riêng";
  }

  const filteredUsers = users;
  const isBanned = accountStatus?.isBanned ?? false;
  const appealPending = accountStatus?.appealStatus === 0;

  return (
    <div className="chat-layout">
      <aside className="sidebar">
        <div className="sidebar-header">
          <h2>Trò chuyện</h2>
          <div className="sidebar-actions">
            {isAdminSession() && (
              <button onClick={() => navigate("/admin")} className="ghost">
                Admin
              </button>
            )}
            <button onClick={handleLogout} className="ghost">
              Đăng xuất
            </button>
          </div>
        </div>
        <div className="current-user">
          <div className="current-label">Đăng nhập với</div>
          <div className="current-name">{currentName}</div>
        </div>

        <div className="community-section">
          <div className="section-title">Cộng đồng</div>
          {communityConversation ? (
            <button
              className={`list-item ${selectedId === communityConversation.id ? "active" : ""}`}
              onClick={() => handleSelect(communityConversation.id)}
            >
              <div className="title">Cộng đồng</div>
              <div className="meta">{communityConversation.members.length} thành viên</div>
            </button>
          ) : (
            <div className="muted">Phòng Cộng đồng chưa sẵn sàng.</div>
          )}
        </div>

        <div className="people">
          <div className="people-header">
            <h3>Người dùng</h3>
          </div>
          <div className="list">
            {filteredUsers.map((user) => {
              const isOnline = onlineIds.includes(user.id);
              return (
                <button
                  key={user.id}
                  className="list-item"
                  onClick={() => handleStartDirect(user.id)}
                >
                  <div className="title">
                    <span className={`status-dot ${isOnline ? "online" : ""}`} />
                    {user.displayName || user.email}
                  </div>
                  <div className="meta">{user.email}</div>
                </button>
              );
            })}
            {users.length === 0 && (
              <div className="muted">
                Chưa có người dùng khác. Đăng ký thêm tài khoản trong cửa sổ incognito.
              </div>
            )}
            {users.length > 0 && filteredUsers.length === 0 && (
              <div className="muted">Không tìm thấy người dùng.</div>
            )}
          </div>
        </div>
      </aside>

      <main className="chat-main">
        {selectedConversation && (
          <div className="chat-header">
            <div>
              <div className="chat-title">
                {getConversationTitle(selectedConversation)}
              </div>
              <div className="chat-subtitle">
                {selectedConversation.members.length} thành viên
              </div>
            </div>
          </div>
        )}
        {isBanned && (
          <div className="ban-banner">
            <div className="ban-title">Tài khoản bị khóa</div>
            <div className="ban-meta">
              {accountStatus?.isPermanentBanned
                ? "Khóa vĩnh viễn"
                : accountStatus?.bannedUntilUtc
                ? `Bị khóa đến ${new Date(
                    accountStatus.bannedUntilUtc
                  ).toLocaleString()}`
                : "Đang bị khóa"}
              {accountStatus?.banReason ? ` · ${accountStatus.banReason}` : ""}
            </div>
            {appealPending && (
              <div className="muted">Khiếu nại đang chờ Admin xử lý.</div>
            )}
            {!appealPending && accountStatus?.appealDecisionNote && (
              <div className="muted">
                Lần xử lý gần nhất: {accountStatus.appealDecisionNote}
              </div>
            )}
            {!appealPending && (
              <div className="appeal-form">
                <input
                  type="text"
                  placeholder="Nội dung khiếu nại gửi Admin..."
                  value={appealText}
                  onChange={(e) => setAppealText(e.target.value)}
                />
                <button onClick={handleAppealSubmit} disabled={appealSending}>
                  {appealSending ? "Đang gửi..." : "Gửi khiếu nại"}
                </button>
              </div>
            )}
          </div>
        )}
        <div className="messages">
          {messages.map((m) => (
            <div
              key={m.id}
              className={`message ${m.senderId === currentUserId ? "mine" : ""}`}
            >
              {m.senderId !== currentUserId && (
                <div className="sender">{getSenderName(m.senderId)}</div>
              )}
              <div className="bubble">
                {m.imageUrl && (
                  <img className="message-image" src={m.imageUrl} alt="ảnh đính kèm" />
                )}
                {m.content && <div className="message-text">{m.content}</div>}
              </div>
              <div className="message-meta">
                <span>{new Date(m.createdAt).toLocaleTimeString()}</span>
                {m.scamLabel === "Scam" && (
                  <span className="tag scam">Scam</span>
                )}
                {m.senderId !== currentUserId && (
                  <button
                    type="button"
                    className="report-btn"
                    onClick={() => handleReport(m)}
                    disabled={reportingId === m.id}
                  >
                    {reportingId === m.id ? "Đang gửi..." : "Báo cáo"}
                  </button>
                )}
              </div>
            </div>
          ))}
          {selectedId && messages.length === 0 && (
            <div className="muted">Chưa có tin nhắn.</div>
          )}
          {!selectedId && <div className="muted">Chọn cuộc trò chuyện.</div>}
        </div>
        {selectedId && !isBanned && (
          <div className="composer">
            <button
              type="button"
              className="attach"
              onClick={() => fileInputRef.current?.click()}
              disabled={imageUploading}
            >
              {imageUploading ? "Đang tải..." : "Ảnh"}
            </button>
            <input
              ref={fileInputRef}
              type="file"
              accept="image/*"
              className="file-input"
              onChange={(e) => handlePickImage(e.target.files?.[0])}
            />
            <input
              type="text"
              placeholder="Nhập tin nhắn..."
              value={messageText}
              onChange={(e) => setMessageText(e.target.value)}
              onKeyDown={(e) => {
                if (e.key === "Enter") {
                  handleSend();
                }
              }}
            />
            {imageUrl && (
              <div className="attachment-chip">
                <span>Đã đính kèm ảnh</span>
                <button
                  type="button"
                  className="ghost"
                  onClick={() => {
                    setImageUrl(null);
                    if (fileInputRef.current) {
                      fileInputRef.current.value = "";
                    }
                  }}
                >
                  Gỡ bỏ
                </button>
              </div>
            )}
            <button onClick={handleSend} disabled={imageUploading}>
              Gửi
            </button>
          </div>
        )}
        {notice && <div className="notice">{notice}</div>}
        {error && <div className="error">{error}</div>}
      </main>
    </div>
  );
}
