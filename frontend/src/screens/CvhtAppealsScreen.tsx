import React, { useEffect, useState } from 'react';
import { AlertDialog } from '../components/Dialogs';
import { FilePreviewModal } from '../components/FilePreviewModal';
import { useAuth } from '../context/AuthContext';
import { apiRequest, formatDateVN, labelTrangThaiDon, rankFromScore } from '../services/api';
import { DonKhieuNai } from '../types';

export const CvhtAppealsScreen: React.FC = () => {
  const { user } = useAuth();
  const [list, setList] = useState<DonKhieuNai[]>([]);
  const [statusFilter, setStatusFilter] = useState('ALL');
  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [decision, setDecision] = useState<'accept' | 'keep'>('accept');
  const [newScore, setNewScore] = useState('');
  const [resultText, setResultText] = useState('');
  const [busy, setBusy] = useState(false);
  const [previewPath, setPreviewPath] = useState<string | null>(null);
  const [previewTitle, setPreviewTitle] = useState('');
  const [alert, setAlert] = useState<{ open: boolean; msg: string; tone: 'info' | 'success' | 'danger' }>({
    open: false, msg: '', tone: 'info',
  });

  const loadList = async (st = statusFilter) => {
    try {
      const q = st && st !== 'ALL' ? `?trangThai=${encodeURIComponent(st)}` : '';
      const data = await apiRequest<DonKhieuNai[]>(`/don-khieu-nai/quan-ly${q}`);
      setList(data);
      if (data.length > 0 && !data.some((d) => d.maDon === selectedId)) {
        selectItem(data[0]);
      }
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Lỗi tải danh sách đơn phúc khảo.', tone: 'danger' });
    }
  };

  const selectItem = (d: DonKhieuNai) => {
    setSelectedId(d.maDon);
    setDecision('accept');
    setNewScore(d.diemHienTaiTC != null ? String(d.diemHienTaiTC) : '');
    setResultText(d.ketQuaXuLy || '');
  };

  useEffect(() => {
    void loadList('ALL');
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const selected = list.find((d) => d.maDon === selectedId) || null;
  const isFinalized = selected?.trangThai === 'DaGiaiQuyet' || selected?.trangThai === 'TuChoi';
  const pendingCount = list.filter((d) => d.trangThai === 'ChoXuLy' || d.trangThai === 'DangXuLy').length;

  const estimatedTotal = (() => {
    if (!selected || selected.tongDiemHienTai == null || selected.diemHienTaiTC == null) return null;
    const val = Number(newScore);
    if (Number.isNaN(val)) return null;
    const clampedTotal = Math.max(0, Math.min(100, selected.tongDiemHienTai - selected.diemHienTaiTC + val));
    return `${clampedTotal} – ${rankFromScore(clampedTotal)}`;
  })();

  const handleResolve = async (chapNhan: boolean) => {
    if (!selected || isFinalized) return;
    if (!resultText.trim()) {
      setAlert({ open: true, msg: 'Vui lòng nhập đầy đủ nội dung kết quả xử lý (RBTV9).', tone: 'danger' });
      return;
    }
    if (chapNhan && decision === 'accept' && selected.maTC) {
      const parsed = Number(newScore);
      const min = selected.diemToiThieuTC ?? 0;
      const max = selected.diemToiDaTC ?? 100;
      if (newScore.trim() === '' || Number.isNaN(parsed) || parsed < min || parsed > max) {
        setAlert({ open: true, msg: `Điểm điều chỉnh phải nằm trong khoảng [${min}, ${max}] (RBTV4).`, tone: 'danger' });
        return;
      }
    }
    setBusy(true);
    try {
      const payload = {
        chapNhan,
        ketQuaXuLy: resultText.trim(),
        diemMoi: chapNhan && decision === 'accept' && selected.maTC && newScore !== '' ? Number(newScore) : null,
      };
      await apiRequest(`/don-khieu-nai/${selected.maDon}/xu-ly`, {
        method: 'POST',
        body: JSON.stringify(payload),
      });
      await loadList();
      setAlert({
        open: true,
        msg: chapNhan
          ? `Đã giải quyết đơn KN-${selected.maDon} và cập nhật điểm rèn luyện (nếu có điều chỉnh).`
          : `Đã từ chối đơn KN-${selected.maDon}.`,
        tone: 'success',
      });
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Xử lý đơn thất bại.', tone: 'danger' });
    } finally {
      setBusy(false);
    }
  };

  return (
    <>
      <div className="hcmue-banner">
        <div>
          <h1>TIẾP NHẬN &amp; XỬ LÝ PHÚC KHẢO / KHIẾU NẠI SINH VIÊN (UC 2.12)</h1>
          <div className="subtitle">
            Xem xét nội dung đơn khiếu nại, minh chứng bổ sung và cập nhật quyết định xử lý (RBTV9)
          </div>
        </div>
        <div className="right-meta">Đơn chờ xử lý: {pendingCount} đơn</div>
      </div>

      <div className="app-body">
        <div className="split-right-wide">
          <div className="groupbox">
            <div className="groupbox-title">
              Danh sách đơn khiếu nại {user?.lopPhuTrach ? `lớp ${user.lopPhuTrach}` : 'toàn trường'}
            </div>
            <div className="form-inline" style={{ marginTop: 4, marginBottom: 8 }}>
              <select
                className="select"
                style={{ width: 210 }}
                value={statusFilter}
                onChange={(e) => setStatusFilter(e.target.value)}
              >
                <option value="ALL">Tất cả trạng thái ({list.length} đơn)</option>
                <option value="ChoXuLy">Chờ xử lý</option>
                <option value="DaGiaiQuyet">Đã giải quyết</option>
                <option value="TuChoi">Từ chối</option>
              </select>
              <button className="btn" onClick={() => void loadList(statusFilter)}>Lọc đơn</button>
            </div>

            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th style={{ width: 76 }}>Mã đơn</th>
                    <th>Sinh viên (Mục)</th>
                    <th style={{ width: 100 }}>Trạng thái</th>
                  </tr>
                </thead>
                <tbody>
                  {list.length === 0 ? (
                    <tr><td colSpan={3} className="td-center muted">Không có đơn khiếu nại.</td></tr>
                  ) : (
                    list.map((d) => (
                      <tr
                        key={d.maDon}
                        className={`clickable ${d.maDon === selectedId ? 'selected' : ''}`}
                        onClick={() => selectItem(d)}
                      >
                        <td className="td-center">KN-{d.maDon}</td>
                        <td>
                          {d.hoTenSV} ({d.maHienThiTC || 'Tổng'})
                        </td>
                        <td className="td-center">
                          <span className={
                            d.trangThai === 'DaGiaiQuyet' ? 'status-ok'
                              : d.trangThai === 'TuChoi' ? 'status-danger'
                              : 'status-info'
                          }>
                            {labelTrangThaiDon(d.trangThai)}
                          </span>
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>
          </div>

          <div className="groupbox">
            <div className="groupbox-title">
              Chi tiết &amp; Giải quyết đơn khiếu nại {selected ? `#KN-${selected.maDon}` : ''}
            </div>
            {!selected ? (
              <div className="notice-box" style={{ marginTop: 4 }}>Vui lòng chọn một đơn khiếu nại bên trái.</div>
            ) : (
              <div style={{ display: 'flex', flexDirection: 'column', gap: 9, marginTop: 4 }}>
                <div style={{ display: 'flex', justifyContent: 'space-between', flexWrap: 'wrap', gap: 6 }}>
                  <strong style={{ color: '#124874' }}>
                    Sinh viên: {selected.hoTenSV} ({selected.maSV}) – {selected.lop}
                  </strong>
                  <span className="status-ok">Ngày gửi: {formatDateVN(selected.ngayGui)}</span>
                </div>
                <div style={{ fontWeight: 700 }}>
                  Tiêu chí khiếu nại:{' '}
                  {selected.maHienThiTC
                    ? `${selected.maHienThiTC} – ${selected.tenTC} (Tối đa ${selected.diemToiDaTC}đ)`
                    : 'Tổng điểm / Xếp loại chung'}
                </div>

                <div className="notice-box">
                  <strong>Nội dung SV giải trình:</strong> {selected.noiDungKhieuNai}
                </div>

                <div className="form-row">
                  <label className="form-label">Minh chứng bổ sung:</label>
                  <div style={{ display: 'flex', gap: 6 }}>
                    <input
                      className="input"
                      readOnly
                      value={selected.minhChungTenTep || 'Không có tệp bổ sung'}
                    />
                    <button
                      className="btn"
                      disabled={!selected.coDuLieuMinhChung}
                      onClick={() => {
                        setPreviewTitle(selected.minhChungTenTep || 'MinhChungBoSung.pdf');
                        setPreviewPath(`/don-khieu-nai/${selected.maDon}/file`);
                      }}
                    >
                      Xem tệp
                    </button>
                  </div>
                </div>

                {isFinalized && (
                  <div className="notice-success">
                    Đơn đã hoàn tất xử lý ({labelTrangThaiDon(selected.trangThai)})
                    {selected.tenNQL ? ` bởi ${selected.tenNQL}` : ''}
                    {selected.ngayXuLy ? ` ngày ${formatDateVN(selected.ngayXuLy)}` : ''}. Không thể chỉnh sửa lại quyết định (RBTV9).
                  </div>
                )}

                <div className="form-row">
                  <label className="form-label">Quyết định xử lý (*):</label>
                  <select
                    className="select"
                    disabled={isFinalized}
                    value={decision}
                    onChange={(e) => setDecision(e.target.value as 'accept' | 'keep')}
                  >
                    <option value="accept">Chấp nhận – Điều chỉnh điểm rèn luyện</option>
                    <option value="keep">Chấp nhận giải trình – Giữ nguyên điểm</option>
                  </select>
                </div>

                {selected.maTC && decision === 'accept' && (
                  <div className="form-row">
                    <label className="form-label">Điểm mục {selected.maHienThiTC} mới:</label>
                    <div className="form-inline">
                      <input
                        type="number"
                        className="input input-score"
                        disabled={isFinalized}
                        min={selected.diemToiThieuTC ?? 0}
                        max={selected.diemToiDaTC ?? 100}
                        step={0.5}
                        value={newScore}
                        onChange={(e) => setNewScore(e.target.value)}
                      />
                      <span className="status-ok">
                        (Điểm cũ: {selected.diemHienTaiTC ?? '-'}đ
                        {estimatedTotal ? ` -> Tổng dự kiến: ${estimatedTotal}` : ''})
                      </span>
                    </div>
                  </div>
                )}

                <div>
                  <label className="form-label" style={{ display: 'block', marginBottom: 4 }}>
                    Nội dung kết quả xử lý (Bắt buộc – RBTV9):
                  </label>
                  <textarea
                    className="textarea"
                    rows={4}
                    disabled={isFinalized}
                    value={resultText}
                    onChange={(e) => setResultText(e.target.value)}
                    placeholder="Ghi rõ căn cứ, điểm điều chỉnh (nếu có) hoặc lý do giữ nguyên/từ chối..."
                  />
                </div>

                <div className="action-bar" style={{ justifyContent: 'flex-end' }}>
                  <button className="btn btn-danger" disabled={busy || isFinalized} onClick={() => void handleResolve(false)}>
                    Từ chối đơn
                  </button>
                  <button className="btn btn-primary" disabled={busy || isFinalized} onClick={() => void handleResolve(true)}>
                    Xác nhận giải quyết
                  </button>
                </div>
              </div>
            )}
          </div>
        </div>
      </div>

      <FilePreviewModal
        open={Boolean(previewPath)}
        title={previewTitle}
        downloadPath={previewPath}
        onClose={() => setPreviewPath(null)}
      />

      <AlertDialog
        open={alert.open}
        message={alert.msg}
        tone={alert.tone}
        onClose={() => setAlert((p) => ({ ...p, open: false }))}
      />
    </>
  );
};
