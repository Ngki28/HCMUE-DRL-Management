import React, { useEffect, useState } from 'react';
import { AlertDialog } from '../components/Dialogs';
import { HelpModal } from '../components/HelpModal';
import { useAuth } from '../context/AuthContext';
import { apiRequest, formatDateVN } from '../services/api';
import { DotDanhGia, UserRole, UserSession } from '../types';

export const LoginScreen: React.FC = () => {
  const { login } = useAuth();
  const [role, setRole] = useState<UserRole>('SinhVien');
  const [username, setUsername] = useState('50.01.104.081');
  const [password, setPassword] = useState('Hcmue@2026');
  const [remember, setRemember] = useState(true);
  const [loading, setLoading] = useState(false);
  const [banner, setBanner] = useState<DotDanhGia | null>(null);
  const [bannerLoading, setBannerLoading] = useState(true);
  const [helpOpen, setHelpOpen] = useState(false);
  const [alert, setAlert] = useState<{ open: boolean; title: string; msg: string; tone: 'info' | 'danger' }>({
    open: false,
    title: 'Thông báo',
    msg: '',
    tone: 'info',
  });

  const loadBanner = () => {
    setBannerLoading(true);
    apiRequest<DotDanhGia>('/auth/banner-info')
      .then((d) => { if (d) setBanner(d); })
      .catch(() => setBanner(null))
      .finally(() => setBannerLoading(false));
  };

  useEffect(() => {
    loadBanner();
  }, []);

  const handleRoleChange = (nextRole: UserRole) => {
    setRole(nextRole);
    if (nextRole === 'SinhVien') setUsername('50.01.104.081');
    else if (nextRole === 'CanSuLop') setUsername('BCS_CNTT_K50A');
    else if (nextRole === 'CoVanHocTap') setUsername('CVHT_CNTT_K50A');
    else setUsername('CTHSSV_01');
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!username.trim() || !password) {
      setAlert({ open: true, title: 'Thiếu thông tin', msg: 'Vui lòng nhập đầy đủ Tên đăng nhập và Mật khẩu.', tone: 'danger' });
      return;
    }
    setLoading(true);
    try {
      const session = await apiRequest<UserSession>('/auth/login', {
        method: 'POST',
        body: JSON.stringify({ vaiTro: role, username: username.trim(), password }),
      });
      login(session, remember);
    } catch (err) {
      setAlert({
        open: true,
        title: 'Đăng nhập không thành công',
        msg: err instanceof Error ? err.message : 'Không thể kết nối đến máy chủ API.',
        tone: 'danger',
      });
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="login-page">
      <div className="login-card">
        <div className="login-card-header">
          <div className="login-card-header-left">
            <span className="login-brand-badge">SP</span>
            <div>
              <h1>TRƯỜNG ĐẠI HỌC SƯ PHẠM TP.HCM</h1>
              <div className="subtitle">Hệ thống Quản lý Đánh giá Kết quả Rèn luyện Sinh viên</div>
            </div>
          </div>
          <button
            type="button"
            className="login-help-btn"
            onClick={() => setHelpOpen(true)}
            title="Trợ giúp & tài khoản demo"
          >
            ?
          </button>
        </div>

        <form className="login-card-body" onSubmit={(e) => void handleSubmit(e)}>
          <div className="groupbox">
            <div className="groupbox-title">Thông tin đăng nhập hệ thống</div>

            <div className="form-row" style={{ marginTop: 6 }}>
              <label className="form-label" htmlFor="login-role">Vai trò truy cập:</label>
              <select
                id="login-role"
                className="select"
                value={role}
                onChange={(e) => handleRoleChange(e.target.value as UserRole)}
              >
                <option value="SinhVien">Sinh viên chính quy</option>
                <option value="CanSuLop">Ban cán sự lớp</option>
                <option value="CoVanHocTap">Cố vấn học tập</option>
                <option value="ChuyenVienCTHSSV">Chuyên viên Phòng CTHSSV</option>
              </select>
            </div>

            <div className="form-row">
              <label className="form-label" htmlFor="login-user">
                {role === 'SinhVien' ? 'Tên đăng nhập (MSSV):' : 'Mã tài khoản (NQL):'}
              </label>
              <input
                id="login-user"
                className="input"
                value={username}
                onChange={(e) => setUsername(e.target.value)}
                autoComplete="username"
              />
            </div>

            <div className="form-row">
              <label className="form-label" htmlFor="login-pass">Mật khẩu:</label>
              <input
                id="login-pass"
                type="password"
                className="input"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                autoComplete="current-password"
              />
            </div>

            <div className="form-row">
              <div />
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                <label style={{ display: 'flex', alignItems: 'center', gap: 6, cursor: 'pointer' }}>
                  <input
                    type="checkbox"
                    checked={remember}
                    onChange={(e) => setRemember(e.target.checked)}
                  />
                  <span>Ghi nhớ phiên đăng nhập</span>
                </label>
                <button
                  type="button"
                  className="btn-link"
                  onClick={() =>
                    setAlert({
                      open: true,
                      title: 'Quên mật khẩu',
                      msg: 'Vui lòng liên hệ Phòng Công tác Chính trị và Học sinh, Sinh viên (CTCT-HSSV) qua email cthssv@hcmue.edu.vn hoặc nhấn nút "?" để xem thông tin tài khoản demo.',
                      tone: 'info',
                    })
                  }
                >
                  Quên mật khẩu?
                </button>
              </div>
            </div>

            <div className="form-row" style={{ marginTop: 12, marginBottom: 4 }}>
              <div />
              <div className="action-group">
                <button type="submit" className="btn btn-primary" style={{ minWidth: 155 }} disabled={loading}>
                  {loading ? 'Đang xác thực...' : 'Đăng nhập'}
                </button>
                <button
                  type="button"
                  className="btn"
                  style={{ minWidth: 125 }}
                  onClick={() => {
                    setUsername('');
                    setPassword('');
                  }}
                >
                  Làm mới
                </button>
              </div>
            </div>
          </div>

          <div className="notice-box">
            {bannerLoading ? (
              'Đang kết nối máy chủ và tải thông tin đợt đánh giá (lần mở đầu tiên trên Render có thể mất 30–50 giây)...'
            ) : banner ? (
              <>
                Thông báo: Đợt đánh giá <strong>{banner.tenDot}</strong> hiện{' '}
                {banner.trangThai === 'DangMo'
                  ? `đang mở từ ${formatDateVN(banner.ngayBatDau)} đến ${formatDateVN(banner.ngayKetThuc)}.`
                  : banner.trangThai === 'DangPhucKhao'
                    ? `đang phúc khảo đến ${formatDateVN(banner.hanKhieuNai)}.`
                    : `ở trạng thái ${banner.trangThai}.`}
              </>
            ) : (
              <>
                Chưa kết nối được máy chủ API hoặc CSDL Neon PostgreSQL. Nếu dịch vụ Render vừa khởi động lại, vui lòng chờ vài giây rồi thử lại.{' '}
                <button type="button" className="btn-link" onClick={loadBanner}>
                  Thử kết nối lại
                </button>
              </>
            )}
          </div>
        </form>

        <div className="login-footer-note">
          Phòng Công tác Chính trị và Học sinh, Sinh viên (CTCT-HSSV) · HCMUE
        </div>
      </div>

      <HelpModal open={helpOpen} onClose={() => setHelpOpen(false)} />
      <AlertDialog
        open={alert.open}
        title={alert.title}
        message={alert.msg}
        tone={alert.tone}
        onClose={() => setAlert((p) => ({ ...p, open: false }))}
      />
    </div>
  );
};
