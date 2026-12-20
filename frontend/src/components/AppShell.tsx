import React, { useEffect, useState } from 'react';
import { useAuth } from '../context/AuthContext';
import { apiRequest, formatDateTimeVN, labelVaiTro } from '../services/api';
import { ScreenId } from '../types';
import { AlertDialog } from './Dialogs';
import { HelpModal } from './HelpModal';

const SCREEN_TITLES: Record<ScreenId, string> = {
  '02_SV_TuDanhGia': 'Sinh viên: Phiếu tự đánh giá kết quả rèn luyện',
  '03_SV_QuanLyMinhChung': 'Sinh viên: Quản lý minh chứng hoạt động',
  '04_SV_KetQua_KhieuNai': 'Sinh viên: Tra cứu kết quả & Gửi khiếu nại điểm',
  '05_BCS_QuanLyPhieuLop': 'Ban cán sự lớp: Quản lý phiếu đánh giá lớp',
  '06_CVHT_DuyetDiemLop': 'Cố vấn học tập: Duyệt điểm rèn luyện lớp',
  '07_CVHT_XuLyPhucKhao': 'Xử lý phúc khảo / khiếu nại sinh viên',
  '08_CTHSSV_QuanLyDotDanhGia': 'Phòng CTHSSV: Quản lý đợt đánh giá',
  '09_CTHSSV_QuanLyTieuChi': 'Phòng CTHSSV: Quản lý khung tiêu chí đánh giá',
  '10_CTHSSV_DuyetTongHopTruong': 'Phòng CTHSSV: Duyệt tổng hợp điểm toàn trường',
  '11_CTHSSV_ThongKeBaoCao': 'Phòng CTHSSV: Thống kê và Xuất báo cáo điểm rèn luyện',
};

export const AppShell: React.FC<{
  children: React.ReactNode;
  onExportClassExcel?: () => void;
  beforeNavigate?: (nextScreen: ScreenId | 'LOGOUT') => boolean;
}> = ({ children, beforeNavigate }) => {
  const {
    user,
    activeScreen,
    setActiveScreen,
    logout,
    unreadCount,
    notifications,
    refreshNotifications,
  } = useAuth();

  const [sysOpen, setSysOpen] = useState(false);
  const [helpOpen, setHelpOpen] = useState(false);
  const [notifOpen, setNotifOpen] = useState(false);
  const [pwOpen, setPwOpen] = useState(false);
  const [curPw, setCurPw] = useState('');
  const [newPw, setNewPw] = useState('');
  const [cfPw, setCfPw] = useState('');
  const [pwAlert, setPwAlert] = useState<{ open: boolean; msg: string; tone: 'success' | 'danger' }>({
    open: false,
    msg: '',
    tone: 'success',
  });

  useEffect(() => {
    if (user) {
      document.title = `ĐRL HCMUE – ${SCREEN_TITLES[activeScreen]}`;
    }
  }, [user, activeScreen]);

  if (!user) return <>{children}</>;

  const navigate = (screen: ScreenId) => {
    setSysOpen(false);
    if (beforeNavigate && !beforeNavigate(screen)) return;
    setActiveScreen(screen);
  };

  const handleLogout = () => {
    setSysOpen(false);
    if (beforeNavigate && !beforeNavigate('LOGOUT')) return;
    logout();
  };

  const handleChangePassword = async () => {
    if (!curPw || !newPw || !cfPw) {
      setPwAlert({ open: true, msg: 'Vui lòng nhập đầy đủ 3 trường mật khẩu.', tone: 'danger' });
      return;
    }
    if (newPw.length < 6) {
      setPwAlert({ open: true, msg: 'Mật khẩu mới phải có ít nhất 6 ký tự.', tone: 'danger' });
      return;
    }
    if (newPw !== cfPw) {
      setPwAlert({ open: true, msg: 'Mật khẩu xác nhận không khớp.', tone: 'danger' });
      return;
    }
    try {
      await apiRequest('/auth/change-password', {
        method: 'POST',
        body: JSON.stringify({ currentPassword: curPw, newPassword: newPw }),
      });
      setPwOpen(false);
      setCurPw('');
      setNewPw('');
      setCfPw('');
      setPwAlert({ open: true, msg: 'Đổi mật khẩu thành công!', tone: 'success' });
    } catch (e) {
      setPwAlert({ open: true, msg: e instanceof Error ? e.message : 'Đổi mật khẩu thất bại.', tone: 'danger' });
    }
  };

  const markAllRead = async () => {
    try {
      await apiRequest('/thong-bao/doc-tat-ca', { method: 'POST' });
      await refreshNotifications();
    } catch {
      // ignore
    }
  };

  return (
    <div className="app-page">
      <div className="app-window">
        {/* Clean full-width sticky navigation bar */}
        <header className="topbar" aria-label="Thanh điều hướng chính">
          <div className="topbar-left">
            <div className="brand-mark">
              <span className="brand-badge">SP</span>
              <div className="brand-text">
                <span className="brand-title">ĐRL HCMUE</span>
                <span className="brand-sub">Phòng CTCT-HSSV</span>
              </div>
            </div>

            <nav className="menubar-items" aria-label="Menu chức năng">
              <div className="menu-dropdown-wrap">
                <button
                  className="menu-btn"
                  onClick={() => setSysOpen((v) => !v)}
                >
                  Hệ thống ▾
                </button>
              {sysOpen && (
                <div className="menu-dropdown" onMouseLeave={() => setSysOpen(false)}>
                  {user.maSV && (
                    <button
                      onClick={() => {
                        setSysOpen(false);
                        void refreshNotifications();
                        setNotifOpen(true);
                      }}
                    >
                      <span>Thông báo của tôi</span>
                      {unreadCount > 0 && <span className="notif-pill">{unreadCount}</span>}
                    </button>
                  )}
                  <button
                    onClick={() => {
                      setSysOpen(false);
                      setPwOpen(true);
                    }}
                  >
                    Đổi mật khẩu
                  </button>
                  <div className="menu-divider" />
                  <button onClick={handleLogout}>Đăng xuất</button>
                </div>
              )}
            </div>

            {user.vaiTro === 'SinhVien' && (
              <>
                <button
                  className={`menu-btn ${activeScreen === '02_SV_TuDanhGia' ? 'active' : ''}`}
                  onClick={() => navigate('02_SV_TuDanhGia')}
                >
                  Tự đánh giá điểm RL
                </button>
                <button
                  className={`menu-btn ${activeScreen === '03_SV_QuanLyMinhChung' ? 'active' : ''}`}
                  onClick={() => navigate('03_SV_QuanLyMinhChung')}
                >
                  Quản lý minh chứng
                </button>
                <button
                  className={`menu-btn ${activeScreen === '04_SV_KetQua_KhieuNai' ? 'active' : ''}`}
                  onClick={() => navigate('04_SV_KetQua_KhieuNai')}
                >
                  Kết quả & Khiếu nại
                </button>
              </>
            )}

            {user.vaiTro === 'CanSuLop' && (
              <>
                <button
                  className={`menu-btn ${activeScreen === '05_BCS_QuanLyPhieuLop' ? 'active' : ''}`}
                  onClick={() => navigate('05_BCS_QuanLyPhieuLop')}
                >
                  QL phiếu đánh giá lớp
                </button>
                <button
                  className={`menu-btn ${activeScreen === '06_CVHT_DuyetDiemLop' ? 'active' : ''}`}
                  onClick={() => navigate('06_CVHT_DuyetDiemLop')}
                >
                  Duyệt điểm rèn luyện lớp
                </button>
                {user.maSV && (
                  <>
                    <button
                      className={`menu-btn ${activeScreen === '02_SV_TuDanhGia' ? 'active' : ''}`}
                      onClick={() => navigate('02_SV_TuDanhGia')}
                    >
                      Phiếu cá nhân
                    </button>
                    <button
                      className={`menu-btn ${activeScreen === '03_SV_QuanLyMinhChung' ? 'active' : ''}`}
                      onClick={() => navigate('03_SV_QuanLyMinhChung')}
                    >
                      Minh chứng cá nhân
                    </button>
                    <button
                      className={`menu-btn ${activeScreen === '04_SV_KetQua_KhieuNai' ? 'active' : ''}`}
                      onClick={() => navigate('04_SV_KetQua_KhieuNai')}
                    >
                      Kết quả & KN
                    </button>
                  </>
                )}
              </>
            )}

            {user.vaiTro === 'CoVanHocTap' && (
              <>
                <button
                  className={`menu-btn ${activeScreen === '06_CVHT_DuyetDiemLop' ? 'active' : ''}`}
                  onClick={() => navigate('06_CVHT_DuyetDiemLop')}
                >
                  Duyệt điểm rèn luyện lớp
                </button>
                <button
                  className={`menu-btn ${activeScreen === '07_CVHT_XuLyPhucKhao' ? 'active' : ''}`}
                  onClick={() => navigate('07_CVHT_XuLyPhucKhao')}
                >
                  Xử lý phúc khảo SV
                </button>
              </>
            )}

            {user.vaiTro === 'ChuyenVienCTHSSV' && (
              <>
                <button
                  className={`menu-btn ${activeScreen === '08_CTHSSV_QuanLyDotDanhGia' ? 'active' : ''}`}
                  onClick={() => navigate('08_CTHSSV_QuanLyDotDanhGia')}
                >
                  QL đợt đánh giá
                </button>
                <button
                  className={`menu-btn ${activeScreen === '09_CTHSSV_QuanLyTieuChi' ? 'active' : ''}`}
                  onClick={() => navigate('09_CTHSSV_QuanLyTieuChi')}
                >
                  QL khung tiêu chí
                </button>
                <button
                  className={`menu-btn ${activeScreen === '10_CTHSSV_DuyetTongHopTruong' ? 'active' : ''}`}
                  onClick={() => navigate('10_CTHSSV_DuyetTongHopTruong')}
                >
                  Duyệt toàn trường
                </button>
                <button
                  className={`menu-btn ${activeScreen === '07_CVHT_XuLyPhucKhao' ? 'active' : ''}`}
                  onClick={() => navigate('07_CVHT_XuLyPhucKhao')}
                >
                  Xử lý phúc khảo
                </button>
                <button
                  className={`menu-btn ${activeScreen === '11_CTHSSV_ThongKeBaoCao' ? 'active' : ''}`}
                  onClick={() => navigate('11_CTHSSV_ThongKeBaoCao')}
                >
                  Thống kê & Báo cáo
                </button>
              </>
            )}

            <button className="menu-btn" onClick={() => setHelpOpen(true)}>
              Trợ giúp
            </button>
            </nav>
          </div>

          <div className="menubar-right">
            <span className="user-chip" title={`${user.hoTen} · ${labelVaiTro(user.vaiTro)}`}>
              <strong>{user.hoTen}</strong>
              <span className="role-tag">
                · {user.vaiTro === 'ChuyenVienCTHSSV' ? 'CTHSSV' : user.vaiTro === 'CanSuLop' ? 'BCS' : user.vaiTro === 'CoVanHocTap' ? 'CVHT' : 'SV'}
              </span>
            </span>
            {user.maSV && (
              <button
                className="btn btn-sm"
                onClick={() => {
                  void refreshNotifications();
                  setNotifOpen(true);
                }}
              >
                Thông báo {unreadCount > 0 && <span className="notif-pill">{unreadCount}</span>}
              </button>
            )}
            <button className="btn btn-sm" onClick={handleLogout}>
              Đăng xuất
            </button>
          </div>
        </header>

        {children}
      </div>

      {/* Help Modal */}
      <HelpModal open={helpOpen} onClose={() => setHelpOpen(false)} />

      {/* Notifications Modal */}
      {notifOpen && (
        <div className="modal-backdrop" role="dialog" aria-modal="true">
          <div className="modal-box modal-lg">
            <div className="modal-header">
              <span>Thông báo nhắc nhở & phản hồi ({notifications.length})</span>
              <button className="modal-close" onClick={() => setNotifOpen(false)}>×</button>
            </div>
            <div className="modal-body" style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
              {notifications.length === 0 ? (
                <div className="notice-box">Chưa có thông báo nào.</div>
              ) : (
                notifications.map((tb) => (
                  <div key={tb.maTB} className={tb.daDoc ? 'notice-box' : 'notice-warning'}>
                    <div style={{ display: 'flex', justifyContent: 'space-between', fontWeight: 700 }}>
                      <span>{tb.daDoc ? '' : '[Mới] '}{tb.tieuDe}</span>
                      <span className="muted" style={{ fontWeight: 400 }}>{formatDateTimeVN(tb.ngayTao)}</span>
                    </div>
                    <div style={{ marginTop: 4 }}>{tb.noiDung}</div>
                    {tb.tenNguoiGui && (
                      <div className="muted" style={{ marginTop: 3, fontSize: 11.5 }}>
                        Người gửi: {tb.tenNguoiGui}
                      </div>
                    )}
                  </div>
                ))
              )}
            </div>
            <div className="modal-footer">
              {unreadCount > 0 && (
                <button className="btn btn-primary" onClick={() => void markAllRead()}>
                  Đánh dấu đã đọc tất cả
                </button>
              )}
              <button className="btn" onClick={() => setNotifOpen(false)}>Đóng</button>
            </div>
          </div>
        </div>
      )}

      {/* Change Password Modal */}
      {pwOpen && (
        <div className="modal-backdrop" role="dialog" aria-modal="true">
          <div className="modal-box">
            <div className="modal-header">
              <span>Đổi mật khẩu tài khoản</span>
              <button className="modal-close" onClick={() => setPwOpen(false)}>×</button>
            </div>
            <div className="modal-body">
              <div className="form-row">
                <label className="form-label">Mật khẩu hiện tại (*):</label>
                <input
                  type="password"
                  className="input"
                  value={curPw}
                  onChange={(e) => setCurPw(e.target.value)}
                />
              </div>
              <div className="form-row">
                <label className="form-label">Mật khẩu mới (*):</label>
                <input
                  type="password"
                  className="input"
                  value={newPw}
                  onChange={(e) => setNewPw(e.target.value)}
                />
              </div>
              <div className="form-row">
                <label className="form-label">Xác nhận mật khẩu (*):</label>
                <input
                  type="password"
                  className="input"
                  value={cfPw}
                  onChange={(e) => setCfPw(e.target.value)}
                />
              </div>
            </div>
            <div className="modal-footer">
              <button className="btn btn-primary" onClick={() => void handleChangePassword()}>
                Cập nhật mật khẩu
              </button>
              <button className="btn" onClick={() => setPwOpen(false)}>Hủy</button>
            </div>
          </div>
        </div>
      )}

      <AlertDialog
        open={pwAlert.open}
        message={pwAlert.msg}
        tone={pwAlert.tone}
        onClose={() => setPwAlert((p) => ({ ...p, open: false }))}
      />
    </div>
  );
};
