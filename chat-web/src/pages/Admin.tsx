import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import {
  approveAppeal,
  banAdminUser,
  banReport,
  deleteAdminUser,
  getAdminAppeals,
  getAdminReports,
  getAdminStats,
  getAdminUsers,
  dismissReport,
  rejectAppeal,
  unbanAdminUser,
  type AdminAppeal,
  type AdminReport,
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
  const [reports, setReports] = useState<AdminReport[]>([]);
  const [reportsLoading, setReportsLoading] = useState(false);
  const [reportActionId, setReportActionId] = useState<string | null>(null);
  const [banMinutes, setBanMinutes] = useState("60");
  const [banReason, setBanReason] = useState("");
  const [error, setError] = useState("");
  const [actionError, setActionError] = useState("");
  const currentUserId = localStorage.getItem("userId");

  useEffect(() => {
    loadStats();
    loadUsers();
    loadAppeals();
    loadReports();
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

  async function loadReports() {
    setReportsLoading(true);
    setActionError("");
    try {
      const data = await getAdminReports();
      setReports(data);
    } catch (err) {
      setActionError(err instanceof Error ? err.message : "Không thể tải báo cáo.");
    } finally {
      setReportsLoading(false);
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

  function formatReportDecision(decision: number) {
    if (decision === 1) {
      return "Đã ban";
    }
    if (decision === 2) {
      return "Đã bỏ qua";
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

  async function handleReportBan(report: AdminReport, permanent: boolean) {
    setActionError("");
    const minutes = Number.parseInt(banMinutes, 10);
    if (!permanent && (!Number.isFinite(minutes) || minutes <= 0)) {
      setActionError("Thời gian ban phải là số phút dương.");
      return;
    }
    setReportActionId(report.id);
    try {
      await banReport(report.id, {
        durationMinutes: permanent ? undefined : minutes,
        isPermanent: permanent,
        reason: banReason.trim() ? banReason.trim() : undefined,
      });
      await loadReports();
      await loadUsers();
    } catch (err) {
      setActionError(err instanceof Error ? err.message : "Ban thất bại.");
    } finally {
      setReportActionId(null);
    }
  }

  async function handleReportDismiss(report: AdminReport) {
    setActionError("");
    setReportActionId(report.id);
    try {
      await dismissReport(report.id);
      await loadReports();
    } catch (err) {
      setActionError(err instanceof Error ? err.message : "Không thể bỏ qua báo cáo.");
    } finally {
      setReportActionId(null);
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
          <div className="admin-body">
            <section className="admin-kpis">
              <div className="kpi-card">
                <div className="kpi-label">Tổng người dùng</div>
                <div className="kpi-value">{stats.totalUsers}</div>
                <div className="muted">Tài khoản đã đăng ký</div>
              </div>
              <div className="kpi-card">
                <div className="kpi-label">Tổng phòng chat</div>
                <div className="kpi-value">{stats.totalConversations}</div>
                <div className="muted">Bao gồm Community</div>
              </div>
              <div className="kpi-card">
                <div className="kpi-label">Tin nhắn</div>
                <div className="kpi-value">{stats.totalMessages}</div>
                <div className="muted">Tổng số tin gửi</div>
              </div>
              <div className="kpi-card kpi-danger">
                <div className="kpi-label">Tin Scam</div>
                <div className="kpi-value">{stats.totalScam}</div>
                <div className="muted">Nội dung cảnh báo</div>
              </div>
              <div className="kpi-card kpi-success">
                <div className="kpi-label">Tin bình thường</div>
                <div className="kpi-value">{stats.totalClean}</div>
                <div className="muted">Nội dung an toàn</div>
              </div>
            </section>

            <section className="admin-panels">
              <div className="admin-panel">
                <div className="panel-header">
                  <div>
                    <h3>Top người nhắn tin</h3>
                    <div className="muted">Hoạt động nhiều nhất</div>
                  </div>
                  <span className="panel-pill">Top</span>
                </div>
                <div className="panel-body">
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
              </div>

              <div className="admin-panel">
                <div className="panel-header">
                  <div>
                    <h3>Top người gửi Scam</h3>
                    <div className="muted">Cần theo dõi</div>
                  </div>
                  <span className="panel-pill danger">Scam</span>
                </div>
                <div className="panel-body">
                  {stats.topScamSenders.length === 0 && (
                    <div className="muted">Chưa có tin Scam.</div>
                  )}
                  {stats.topScamSenders.map((sender) => (
                    <div key={sender.userId} className="list-row">
                      <div>
                        <div className="title">{sender.displayName}</div>
                        <div className="muted">{sender.userId}</div>
                      </div>
                      <div className="stat-pill danger">{sender.messageCount}</div>
                    </div>
                  ))}
                </div>
              </div>
            </section>

            <section className="admin-workspace">
              <div className="admin-panel admin-users">
                <div className="panel-header">
                  <div>
                    <h3>Quản lý người dùng</h3>
                    <div className="muted">Khóa, mở khóa hoặc xóa tài khoản</div>
                  </div>
                  <span className="panel-pill">{users.length} tổng</span>
                </div>
                <div className="admin-toolbar">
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

              <div className="admin-panel admin-appeals">
                <div className="panel-header">
                  <div>
                    <h3>Khiếu nại</h3>
                    <div className="muted">Xem và xử lý kháng cáo</div>
                  </div>
                  <span className="panel-pill">{appeals.length} tổng</span>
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

              <div className="admin-panel admin-reports">
                <div className="panel-header">
                  <div>
                    <h3>Báo cáo nội dung</h3>
                    <div className="muted">Tin nhắn hoặc ảnh bị report</div>
                  </div>
                  <span className="panel-pill">{reports.length} tổng</span>
                </div>
                {reportsLoading && <div className="muted">Đang tải báo cáo...</div>}
                {!reportsLoading && reports.length === 0 && (
                  <div className="muted">Chưa có báo cáo nào.</div>
                )}
                {!reportsLoading &&
                  reports.map((report) => (
                    <div key={report.id} className="report-item">
                      <div className="report-meta">
                        <div className="title">{report.senderDisplayName}</div>
                        {report.senderEmail && (
                          <div className="muted">Email: {report.senderEmail}</div>
                        )}
                        <div className="muted">
                          Báo cáo bởi: {report.reporterDisplayName}
                          {report.reporterEmail ? ` (${report.reporterEmail})` : ""}
                        </div>
                        <div className="muted">
                          Thời gian tin nhắn:{" "}
                          {new Date(report.messageCreatedAt).toLocaleString()}
                        </div>
                        <div className="muted">
                          Thời gian báo cáo:{" "}
                          {new Date(report.createdAt).toLocaleString()}
                        </div>
                        <div className="muted">
                          Trạng thái: {formatReportDecision(report.decision)}
                        </div>
                      </div>
                      <div className="report-content">
                        {report.content && (
                          <div className="report-text">{report.content}</div>
                        )}
                        {report.imageUrl && (
                          <img
                            className="report-image"
                            src={report.imageUrl}
                            alt="ảnh bị báo cáo"
                          />
                        )}
                      </div>
                      {report.decision === 0 && (
                        <div className="report-actions">
                          <button
                            className="danger"
                            onClick={() => handleReportBan(report, false)}
                            disabled={reportActionId === report.id}
                          >
                            Ban
                          </button>
                          <button
                            className="danger"
                            onClick={() => handleReportBan(report, true)}
                            disabled={reportActionId === report.id}
                          >
                            Ban vĩnh viễn
                          </button>
                          <button
                            onClick={() => handleReportDismiss(report)}
                            disabled={reportActionId === report.id}
                          >
                            Bỏ qua
                          </button>
                        </div>
                      )}
                    </div>
                  ))}
              </div>
            </section>
          </div>
        )}
      </div>
    </div>
  );
}
