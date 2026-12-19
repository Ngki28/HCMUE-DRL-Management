import React, { useEffect, useMemo, useRef, useState } from 'react';
import { AlertDialog } from '../components/Dialogs';
import { FilePreviewModal } from '../components/FilePreviewModal';
import {
  apiRequest,
  formatDateVN,
  labelTrangThaiDon,
  rankClass,
} from '../services/api';
import { DonKhieuNai, PhieuDanhGia, TieuChi } from '../types';

export const SvResultAppealScreen: React.FC = () => {
  const [history, setHistory] = useState<PhieuDanhGia[]>([]);
  const [appeals, setAppeals] = useState<DonKhieuNai[]>([]);
  const [criteria, setCriteria] = useState<TieuChi[]>([]);
  const [selectedSheetId, setSelectedSheetId] = useState<number | null>(null);
  const [selectedAppealId, setSelectedAppealId] = useState<number | null>(null);
  const [maTC, setMaTC] = useState<string>('');
  const [content, setContent] = useState('');
  const [file, setFile] = useState<File | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [previewPath, setPreviewPath] = useState<string | null>(null);
  const [previewTitle, setPreviewTitle] = useState('');
  const [alert, setAlert] = useState<{ open: boolean; msg: string; tone: 'info' | 'success' | 'danger' }>({
    open: false, msg: '', tone: 'info',
  });
  const fileRef = useRef<HTMLInputElement>(null);

  const loadAll = async () => {
    try {
      const [h, a, tc] = await Promise.all([
        apiRequest<PhieuDanhGia[]>('/phieu-danh-gia/lich-su-ca-nhan'),
        apiRequest<DonKhieuNai[]>('/don-khieu-nai/ca-nhan'),
        apiRequest<TieuChi[]>('/tieu-chi?onlyActive=true'),
      ]);
      setHistory(h);
      setAppeals(a);
      setCriteria(tc);
      if (!selectedSheetId && h.length > 0) setSelectedSheetId(h[0].maPhieu);
      if (!selectedAppealId && a.length > 0) setSelectedAppealId(a[0].maDon);
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Lỗi tải kết quả & khiếu nại.', tone: 'danger' });
    }
  };

  useEffect(() => {
    void loadAll();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const selectedSheet = history.find((h) => h.maPhieu === selectedSheetId) || null;
  const selectedAppeal = appeals.find((a) => a.maDon === selectedAppealId) || null;
  const leafCriteria = useMemo(() => criteria.filter((c) => Boolean(c.maTCCha)), [criteria]);

  const isAppealOpen = (p: PhieuDanhGia) => {
    const published = p.trangThai === 'TruongDaDuyet' || p.trangThaiDot === 'DangPhucKhao';
    const inWindow = p.hanKhieuNai ? new Date() <= new Date(p.hanKhieuNai) : false;
    return published && inWindow;
  };

  const handleSubmit = async () => {
    if (!selectedSheet) {
      setAlert({ open: true, msg: 'Vui lòng chọn một đợt đánh giá trong bảng trên.', tone: 'danger' });
      return;
    }
    if (!content.trim()) {
      setAlert({ open: true, msg: 'Nội dung giải trình khiếu nại không được để trống (RBTV9).', tone: 'danger' });
      return;
    }
    setSubmitting(true);
    try {
      const fd = new FormData();
      fd.append('maPhieu', String(selectedSheet.maPhieu));
      if (maTC) fd.append('maTC', maTC);
      fd.append('noiDungKhieuNai', content.trim());
      if (file) fd.append('file', file);
      await apiRequest('/don-khieu-nai', { method: 'POST', body: fd });
      setContent('');
      setFile(null);
      if (fileRef.current) fileRef.current.value = '';
      await loadAll();
      setAlert({ open: true, msg: 'Đã gửi đơn khiếu nại / phúc khảo thành công!', tone: 'success' });
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Gửi đơn thất bại.', tone: 'danger' });
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <>
      <div className="hcmue-banner">
        <div>
          <h1>TRA CỨU KẾT QUẢ &amp; GỬI KHIẾU NẠI ĐIỂM RÈN LUYỆN (UC 2.9)</h1>
          <div className="subtitle">
            Xem bảng điểm rèn luyện đã công bố và gửi yêu cầu phúc khảo trong thời hạn quy định (RBTV9)
          </div>
        </div>
        <div className="right-meta">
          Hạn phúc khảo: {selectedSheet ? formatDateVN(selectedSheet.hanKhieuNai) : '-'}
        </div>
      </div>

      <div className="app-body">
        <div className="groupbox">
          <div className="groupbox-title">Bảng kết quả rèn luyện của sinh viên</div>
          <div className="table-wrap" style={{ marginTop: 4 }}>
            <table className="data-table">
              <thead>
                <tr>
                  <th>Đợt đánh giá</th>
                  <th style={{ width: 92 }}>SV tự chấm</th>
                  <th style={{ width: 88 }}>Lớp duyệt</th>
                  <th style={{ width: 92 }}>CVHT duyệt</th>
                  <th style={{ width: 92 }}>Chính thức</th>
                  <th style={{ width: 98 }}>Xếp loại</th>
                  <th style={{ width: 105 }}>Hạn khiếu nại</th>
                  <th style={{ width: 95 }}>Tình trạng KN</th>
                </tr>
              </thead>
              <tbody>
                {history.length === 0 ? (
                  <tr>
                    <td colSpan={8} className="td-center muted">Chưa có kết quả đánh giá.</td>
                  </tr>
                ) : (
                  history.map((p) => {
                    const open = isAppealOpen(p);
                    return (
                      <tr
                        key={p.maPhieu}
                        className={`clickable ${p.maPhieu === selectedSheetId ? 'selected' : ''}`}
                        onClick={() => setSelectedSheetId(p.maPhieu)}
                      >
                        <td>{p.tenDot}</td>
                        <td className="td-center">{p.diemSVTuCham}</td>
                        <td className="td-center">{p.diemLopDuyet ?? '-'}</td>
                        <td className="td-center">{p.diemCVHTDuyet ?? '-'}</td>
                        <td className="td-center"><strong>{p.diemTruongDuyet != null ? p.diemTruongDuyet : '-'}</strong></td>
                        <td className={`td-center ${rankClass(p.xepLoai)}`}>{p.xepLoai || '-'}</td>
                        <td className="td-center">{formatDateVN(p.hanKhieuNai)}</td>
                        <td className="td-center">
                          <span className={open ? 'status-ok' : 'status-muted'}>
                            {open ? 'Đang mở' : p.trangThai !== 'TruongDaDuyet' ? 'Chưa công bố' : 'Đã hết hạn'}
                          </span>
                        </td>
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
          </div>
        </div>

        <div className="split-left-wide">
          <div className="groupbox">
            <div className="groupbox-title">Biểu mẫu gửi đơn khiếu nại / phúc khảo điểm</div>
            <div className="form-row" style={{ marginTop: 4 }}>
              <label className="form-label">Đợt đánh giá:</label>
              <input
                className="input"
                readOnly
                value={selectedSheet ? `${selectedSheet.tenDot} (Điểm hiện tại: ${selectedSheet.diemTruongDuyet ?? selectedSheet.tongDiem})` : ''}
              />
            </div>
            <div className="form-row">
              <label className="form-label">Tiêu chí thắc mắc:</label>
              <select className="select" value={maTC} onChange={(e) => setMaTC(e.target.value)}>
                <option value="">-- Khiếu nại tổng điểm / xếp loại --</option>
                {leafCriteria.map((tc) => (
                  <option key={tc.maTC} value={tc.maTC}>
                    {tc.maHienThi} - {tc.tenTC}
                  </option>
                ))}
              </select>
            </div>
            <div className="form-row form-row-top">
              <label className="form-label">Nội dung giải trình (*):</label>
              <textarea
                className="textarea"
                rows={4}
                placeholder="Trình bày rõ lý do và yêu cầu phúc khảo..."
                value={content}
                onChange={(e) => setContent(e.target.value)}
              />
            </div>
            <div className="form-row">
              <label className="form-label">Minh chứng bổ sung:</label>
              <div style={{ display: 'flex', gap: 6 }}>
                <input className="input" readOnly value={file ? file.name : ''} placeholder="Tùy chọn (JPG/PNG/PDF <= 5MB)" />
                <button type="button" className="btn" onClick={() => fileRef.current?.click()}>Chọn tệp</button>
                <input
                  ref={fileRef}
                  type="file"
                  accept=".jpg,.jpeg,.png,.pdf"
                  style={{ display: 'none' }}
                  onChange={(e) => setFile(e.target.files?.[0] || null)}
                />
              </div>
            </div>
            <div className="action-bar" style={{ justifyContent: 'flex-end', marginTop: 8 }}>
              <button
                className="btn"
                onClick={() => {
                  setContent('');
                  setFile(null);
                  if (fileRef.current) fileRef.current.value = '';
                }}
              >
                Hủy bỏ
              </button>
              <button
                className="btn btn-primary"
                disabled={submitting || !selectedSheet}
                onClick={() => void handleSubmit()}
              >
                {submitting ? 'Đang gửi...' : 'Gửi yêu cầu'}
              </button>
            </div>
          </div>

          <div className="groupbox">
            <div className="groupbox-title">Lịch sử đơn khiếu nại của sinh viên</div>
            <div className="table-wrap" style={{ marginTop: 4 }}>
              <table className="data-table">
                <thead>
                  <tr>
                    <th style={{ width: 78 }}>Mã đơn</th>
                    <th>Tiêu chí</th>
                    <th style={{ width: 92 }}>Ngày gửi</th>
                    <th style={{ width: 100 }}>Trạng thái</th>
                  </tr>
                </thead>
                <tbody>
                  {appeals.length === 0 ? (
                    <tr><td colSpan={4} className="td-center muted">Chưa có đơn khiếu nại nào.</td></tr>
                  ) : (
                    appeals.map((a) => (
                      <tr
                        key={a.maDon}
                        className={`clickable ${a.maDon === selectedAppealId ? 'selected' : ''}`}
                        onClick={() => setSelectedAppealId(a.maDon)}
                      >
                        <td className="td-center">KN-{a.maDon}</td>
                        <td>{a.maHienThiTC ? `Mục ${a.maHienThiTC}` : 'Tổng điểm'}</td>
                        <td className="td-center">{formatDateVN(a.ngayGui)}</td>
                        <td className="td-center">
                          <span className={
                            a.trangThai === 'DaGiaiQuyet' ? 'status-ok'
                              : a.trangThai === 'TuChoi' ? 'status-danger'
                              : 'status-warn'
                          }>
                            {labelTrangThaiDon(a.trangThai)}
                          </span>
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>

            {selectedAppeal && (
              <div style={{ marginTop: 10 }}>
                <div style={{ fontWeight: 700, color: '#124874', marginBottom: 4 }}>
                  Kết quả phản hồi đơn KN-{selectedAppeal.maDon} ({selectedAppeal.maDot}):
                </div>
                <div className="notice-box" style={{ minHeight: 68, whiteSpace: 'pre-line' }}>
                  {selectedAppeal.ketQuaXuLy
                    ? selectedAppeal.ketQuaXuLy
                    : `Đơn đang ở trạng thái '${labelTrangThaiDon(selectedAppeal.trangThai)}'. Nội dung gửi: ${selectedAppeal.noiDungKhieuNai}`}
                </div>
                {selectedAppeal.coDuLieuMinhChung && (
                  <button
                    className="btn btn-sm"
                    style={{ marginTop: 6 }}
                    onClick={() => {
                      setPreviewTitle(selectedAppeal.minhChungTenTep || 'MinhChungBoSung.pdf');
                      setPreviewPath(`/don-khieu-nai/${selectedAppeal.maDon}/file`);
                    }}
                  >
                    Xem minh chứng bổ sung
                  </button>
                )}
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
