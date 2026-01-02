import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import {
  approveAppeal,
  banAdminUser,
  deleteAdminUser,
  getAdminAppeals,
  getAdminStats,
  getAdminUsers,
  rejectAppeal,
  unbanAdminUser,
  type AdminAppeal,
  type AdminStats,
  type AdminUser,
  type AppealStatus,
} from "../api";

export default function Admin() {
  const navigate = useNavigate();
  const [stats, setStats] = useState<AdminStats | null>(null);
  const [users, setUsers] = useState<AdminUser[]>([]);
  const [usersLoading, setUsersLoading] = useState(false);
  const [appeals, setAppeals] = useState<AdminAppeal[]>([]);
  const [appealsLoading, setAppealsLoading] = useState(false);
  const [banMinutes, setBanMinutes] = useState("60");
  const [banReason, setBanReason] = useState("");
  const [error, setError] = useState("");
  const [actionError, setActionError] = useState("");
  const currentUserId = localStorage.getItem("userId");

  useEffect(() => {
    loadStats();
    loadUsers();
    loadAppeals();
  }, []);

  async function loadStats() {
    setError("");
    try {
      const data = await getAdminStats();
      setStats(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Không thể tải thống kê.");
    }
  }

  async function loadUsers() {
    setUsersLoading(true);
    setActionError("");
    try {
      const data = await getAdminUsers();
      setUsers(data);
    } catch (err) {
      setActionError(err instanceof Error ? err.message : "Không thể tải người dùng.");
    } finally {
      setUsersLoading(false);
    }
  }

  async function loadAppeals() {
    setAppealsLoading(true);
    setActionError("");
    try {
      const data = await getAdminAppeals();
      setAppeals(data);
    } catch (err) {
      setActionError(err instanceof Error ? err.message : "Không thể tải khiếu nại.");
    } finally {
      setAppealsLoading(false);
    }
  }

  function formatAppealStatus(status: AppealStatus) {
    if (status === 1) {
      return "Đã duyệt";
    }
    if (status === 2) {
      return "Đã từ chối";
    }
    return "Đang chờ";
  }

  async function handleBan(user: AdminUser, permanent: boolean) {
    if (user.isAdmin || user.id === currentUserId) {
      return;
    }
    setActionError("");
    const minutes = Number.parseInt(banMinutes, 10);
    if (!permanent && (!Number.isFinite(minutes) || minutes <= 0)) {
      setActionError("Thời gian ban phải là số phút dương.");
      return;
    }
    try {
      await banAdminUser(user.id, {
        durationMinutes: permanent ? undefined : minutes,
        isPermanent: permanent,
        reason: banReason.trim() ? banReason.trim() : undefined,
      });
      await loadUsers();
      await loadAppeals();
    } catch (err) {
      setActionError(err instanceof Error ? err.message : "Ban thất bại.");
    }
  }

  async function handleUnban(user: AdminUser) {
    setActionError("");
    try {
      await unbanAdminUser(user.id);
      await loadUsers();
      await loadAppeals();
    } catch (err) {
      setActionError(err instanceof Error ? err.message : "Gỡ ban thất bại.");
    }
  }

  async function handleDelete(user: AdminUser) {
    if (user.isAdmin || user.id === currentUserId) {
      return;
    }
    const confirmed = window.confirm(
      `Xóa người dùng ${user.displayName || user.email}?`
    );
    if (!confirmed) {
      return;
    }
    setActionError("");
    try {
      await deleteAdminUser(user.id);
      setUsers((prev) => prev.filter((u) => u.id !== user.id));
      await loadStats();
    } catch (err) {
      setActionError(err instanceof Error ? err.message : "Xóa thất bại.");
    }
  }

  async function handleApproveAppeal(appeal: AdminAppeal) {
    setActionError("");
    try {
      await approveAppeal(appeal.id);
      await loadAppeals();
      await loadUsers();
    } catch (err) {
      setActionError(err instanceof Error ? err.message : "Không thể duyệt khiếu nại.");
    }
  }

  async function handleRejectAppeal(appeal: AdminAppeal) {
    setActionError("");
    try {
      await rejectAppeal(appeal.id, undefined, true);
      await loadAppeals();
      await loadUsers();
    } catch (err) {
      setActionError(
        err instanceof Error ? err.message : "Không thể từ chối khiếu nại."
      );
    }
  }

  function handleLogout() {
    localStorage.removeItem("token");
    localStorage.removeItem("userId");
    localStorage.removeItem("displayName");
    localStorage.removeItem("isAdmin");
    navigate("/login");
  }

  return (
    <div className="page admin-page">
      <div className="card admin-card">
        <div className="admin-header">
          <div>
            <h1>Bảng điều khiển Admin</h1>
            <p className="muted">Tổng quan hệ thống và thống kê hoạt động.</p>
          </div>
          <div className="admin-actions">
            <button className="ghost" onClick={() => navigate("/chat")}>
              Chat
            </button>
            <button className="ghost" onClick={handleLogout}>
              Đăng xuất
            </button>
          </div>
        </div>

        {error && <div className="error">{error}</div>}
        {actionError && <div className="error">{actionError}</div>}
        {!stats && !error && <div className="muted">Đang tải...</div>}

        {stats && (
          <div className="admin-grid">
            <div className="stat-box">
              <div className="stat-label">Người dùng</div>
              <div className="stat-value">{stats.totalUsers}</div>
            </div>
            <div className="stat-box">
              <div className="stat-label">Phòng chat</div>
              <div className="stat-value">{stats.totalConversations}</div>
            </div>
            <div className="stat-box">
              <div className="stat-label">Tin nhắn</div>
              <div className="stat-value">{stats.totalMessages}</div>
            </div>
            <div className="stat-box">
              <div className="stat-label">Scam</div>
              <div className="stat-value">{stats.totalScam}</div>
            </div>
            <div className="stat-box">
              <div className="stat-label">Bình thường</div>
              <div className="stat-value">{stats.totalClean}</div>
            </div>

            <div className="stat-list">
              <h3>Top người nhắn tin</h3>
              {stats.topSenders.length === 0 && (
                <div className="muted">Chưa có tin nhắn.</div>
              )}
              {stats.topSenders.map((sender) => (
                <div key={sender.userId} className="list-row">
                  <div>
                    <div className="title">{sender.displayName}</div>
                    <div className="muted">{sender.userId}</div>
                  </div>
                  <div className="stat-pill">{sender.messageCount}</div>
                </div>
              ))}
            </div>

            <div className="stat-list">
              <h3>Top người gửi Scam</h3>
              {stats.topScamSenders.length === 0 && (
                <div className="muted">Chưa có tin Scam.</div>
              )}
              {stats.topScamSenders.map((sender) => (
                <div key={sender.userId} className="list-row">
                  <div>
                    <div className="title">{sender.displayName}</div>
                    <div className="muted">{sender.userId}</div>
                  </div>
                  <div className="stat-pill">{sender.messageCount}</div>
                </div>
              ))}
            </div>

            <div className="admin-users">
              <div className="admin-users-header">
                <h3>Người dùng</h3>
                <div className="muted">{users.length} tổng</div>
              </div>
              <div className="admin-users-controls">
                <input
                  type="number"
                  min="1"
                  placeholder="Số phút ban"
                  value={banMinutes}
                  onChange={(e) => setBanMinutes(e.target.value)}
                />
                <input
                  type="text"
                  placeholder="Lý do ban (tùy chọn)"
                  value={banReason}
                  onChange={(e) => setBanReason(e.target.value)}
                />
              </div>
              {usersLoading && <div className="muted">Đang tải danh sách...</div>}
              {!usersLoading && users.length === 0 && (
                <div className="muted">Không có người dùng.</div>
              )}
              {!usersLoading &&
                users.map((user) => (
                  <div key={user.id} className="user-row">
                    <div>
                      <div className="title">{user.displayName || user.email}</div>
                      <div className="muted">{user.email}</div>
                      <div className="muted">Tin Scam: {user.scamCount}</div>
                    </div>
                    <div className="user-actions">
                      {user.id === currentUserId && (
                        <span className="badge">Bạn</span>
                      )}
                      {user.isAdmin && <span className="badge">Admin</span>}
                      {user.isBanned && <span className="badge danger">Bị ban</span>}
                      {user.isBanned && user.bannedUntilUtc && (
                        <span className="muted">
                          Đến {new Date(user.bannedUntilUtc).toLocaleString()}
                        </span>
                      )}
                      {user.isBanned ? (
                        <button onClick={() => handleUnban(user)}>Gỡ ban</button>
                      ) : (
                        <>
                          <button
                            className="danger"
                            disabled={user.isAdmin || user.id === currentUserId}
                            onClick={() => handleBan(user, false)}
                          >
                            Ban
                          </button>
                          <button
                            className="danger"
                            disabled={user.isAdmin || user.id === currentUserId}
                            onClick={() => handleBan(user, true)}
                          >
                            Vĩnh viễn
                          </button>
                        </>
                      )}
                      <button
                        className="danger"
                        disabled={user.isAdmin || user.id === currentUserId}
                        onClick={() => handleDelete(user)}
                      >
                        Xóa
                      </button>
                    </div>
                  </div>
                ))}
            </div>

            <div className="admin-appeals">
              <div className="admin-users-header">
                <h3>Khiếu nại</h3>
                <div className="muted">{appeals.length} tổng</div>
              </div>
              {appealsLoading && <div className="muted">Đang tải khiếu nại...</div>}
              {!appealsLoading && appeals.length === 0 && (
                <div className="muted">Chưa có khiếu nại.</div>
              )}
              {!appealsLoading &&
                appeals.map((appeal) => (
                  <div key={appeal.id} className="user-row">
                    <div>
                      <div className="title">{appeal.displayName || appeal.email}</div>
                      <div className="muted">{appeal.email}</div>
                      <div className="muted">Lý do: {appeal.reason}</div>
                      <div className="muted">
                        Trạng thái: {formatAppealStatus(appeal.status)}
                      </div>
                    </div>
                    <div className="user-actions">
                      {appeal.status === 0 && (
                        <>
                          <button onClick={() => handleApproveAppeal(appeal)}>
                            Duyệt
                          </button>
                          <button
                            className="danger"
                            onClick={() => handleRejectAppeal(appeal)}
                          >
                            Từ chối + Ban vĩnh viễn
                          </button>
                        </>
                      )}
                    </div>
                  </div>
                ))}
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
