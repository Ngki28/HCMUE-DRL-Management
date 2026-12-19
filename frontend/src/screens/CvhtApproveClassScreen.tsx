import React, { useEffect, useState } from 'react';
import { AlertDialog } from '../components/Dialogs';
import { FilePreviewModal } from '../components/FilePreviewModal';
import { SheetDetailModal } from '../components/SheetDetailModal';
import { useAuth } from '../context/AuthContext';
import {
  apiDownloadBlob,
  apiRequest,
  formatDateTimeVN,
  labelTrangThaiPhieu,
  rankClass,
  triggerBlobDownload,
} from '../services/api';
import { ClassSheetRow, DotDanhGia, LichSuDuyet, PhieuDanhGia } from '../types';

export const CvhtApproveClassScreen: React.FC = () => {
  const { user, activePeriodId, setActivePeriodId } = useAuth();
  const [periods, setPeriods] = useState<DotDanhGia[]>([]);
  const [rows, setRows] = useState<ClassSheetRow[]>([]);
  const [selectedSv, setSelectedSv] = useState<string | null>(null);
  const [history, setHistory] = useState<LichSuDuyet[]>([]);
  const [note, setNote] = useState('');
  const [minutesFile, setMinutesFile] = useState<File | null>(null);
  const [detailSheetId, setDetailSheetId] = useState<number | null>(null);
  const [previewPath, setPreviewPath] = useState<string | null>(null);
  const [previewTitle, setPreviewTitle] = useState('');
  const [busy, setBusy] = useState(false);
  const [alert, setAlert] = useState<{ open: boolean; msg: string; tone: 'info' | 'success' | 'danger' }>({
    open: false, msg: '', tone: 'info',
  });

  const isBcs = user?.vaiTro === 'CanSuLop';
  const isCvht = user?.vaiTro === 'CoVanHocTap';

  const loadRows = async (maDot = activePeriodId) => {
    try {
      const list = await apiRequest<ClassSheetRow[]>(`/quan-ly-lop/phieu?maDot=${encodeURIComponent(maDot)}`);
      setRows(list);
      if (list.length > 0 && !list.some((r) => r.maSV === selectedSv)) {
        const withSheet = list.find((r) => r.maPhieu) || list[0];
        setSelectedSv(withSheet.maSV);
      }
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Lỗi tải bảng điểm lớp.', tone: 'danger' });
    }
  };

  useEffect(() => {
    apiRequest<DotDanhGia[]>('/dot-danh-gia')
      .then((list) => {
        setPeriods(list);
        const preferred = list.find((d) => d.maDot === activePeriodId)?.maDot || list.find((d) => d.trangThai === 'DangMo')?.maDot || list[0]?.maDot;
        if (preferred) {
          setActivePeriodId(preferred);
          void loadRows(preferred);
        }
      })
      .catch(() => undefined);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const selectedRow = rows.find((r) => r.maSV === selectedSv) || null;

  useEffect(() => {
    if (!selectedRow?.maPhieu) {
      setHistory([]);
      return;
    }
    apiRequest<PhieuDanhGia>(`/phieu-danh-gia/${selectedRow.maPhieu}`)
      .then((p) => setHistory(p.lichSuDuyet || []))
      .catch(() => setHistory([]));
  }, [selectedRow?.maPhieu]);

  const handleUploadMinutes = async (file: File) => {
    setBusy(true);
    try {
      const fd = new FormData();
      fd.append('maDot', activePeriodId);
      fd.append('file', file);
      const res = await apiRequest<{ message: string }>('/quan-ly-lop/bien-ban', { method: 'POST', body: fd });
      setMinutesFile(null);
      await loadRows();
      setAlert({ open: true, msg: res.message, tone: 'success' });
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Lỗi tải biên bản.', tone: 'danger' });
    } finally {
      setBusy(false);
    }
  };

  const handleApproveClass = async () => {
    setBusy(true);
    try {
      const res = await apiRequest<{ message: string }>('/quan-ly-lop/duyet-cap-lop', {
        method: 'POST',
        body: JSON.stringify({ maDot: activePeriodId, ghiChu: note.trim() }),
      });
      setNote('');
      await loadRows();
      setAlert({ open: true, msg: res.message, tone: 'success' });
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Duyệt cấp lớp thất bại.', tone: 'danger' });
    } finally {
      setBusy(false);
    }
  };

  const handleApproveCvht = async () => {
    setBusy(true);
    try {
      const res = await apiRequest<{ message: string }>('/quan-ly-lop/duyet-cap-cvht', {
        method: 'POST',
        body: JSON.stringify({ maDot: activePeriodId, ghiChu: note.trim() }),
      });
      setNote('');
      await loadRows();
      setAlert({ open: true, msg: res.message, tone: 'success' });
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Xác nhận CVHT thất bại.', tone: 'danger' });
    } finally {
      setBusy(false);
    }
  };

  const handleRequestRevision = async () => {
    if (!note.trim()) {
      setAlert({ open: true, msg: 'Vui lòng nhập lý do yêu cầu chỉnh sửa vào ô ghi chú bên dưới.', tone: 'danger' });
      return;
    }
    setBusy(true);
    try {
      const res = await apiRequest<{ message: string }>('/quan-ly-lop/yeu-cau-chinh-sua', {
        method: 'POST',
        body: JSON.stringify({ maDot: activePeriodId, ghiChu: note.trim() }),
      });
      setNote('');
      await loadRows();
      setAlert({ open: true, msg: res.message, tone: 'success' });
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Không thể trả hồ sơ.', tone: 'danger' });
    } finally {
      setBusy(false);
    }
  };

  const handleExportExcel = async () => {
    try {
      const res = await apiDownloadBlob(`/quan-ly-lop/xuat-excel?maDot=${encodeURIComponent(activePeriodId)}`);
      triggerBlobDownload(res.blob, res.fileName);
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Xuất bảng điểm lớp thất bại.', tone: 'danger' });
    }
  };

  const currentMinutesRow = rows.find((r) => r.bienBanTenTep);

  return (
    <>
      <div className="hcmue-banner">
        <div>
          <h1>DUYỆT BẢNG ĐIỂM RÈN LUYỆN CẤP LỚP &amp; XÁC NHẬN CVHT (UC 2.11)</h1>
          <div className="subtitle">
            {isBcs ? 'Ban cán sự lớp' : 'Cố vấn học tập'}: {user?.hoTen} | Lớp phụ trách: {user?.lopPhuTrach} | {user?.donVi}
          </div>
        </div>
        <div className="right-meta">
          <select
            className="select"
            style={{ width: 200, fontWeight: 600 }}
            value={activePeriodId}
            onChange={(e) => {
              setActivePeriodId(e.target.value);
              void loadRows(e.target.value);
            }}
          >
            {periods.map((d) => (
              <option key={d.maDot} value={d.maDot}>HK{d.hocKy} – {d.namHoc}</option>
            ))}
          </select>
        </div>
      </div>

      <div className="app-body">
        <div className="groupbox">
          <div className="groupbox-title">
            Bảng tổng hợp điểm rèn luyện lớp {user?.lopPhuTrach} (Tự động tính tổng &amp; xếp loại – UC 2.17)
          </div>
          <div className="table-wrap" style={{ marginTop: 4 }}>
            <table className="data-table">
              <thead>
                <tr>
                  <th>MSSV</th>
                  <th>Họ và tên</th>
                  <th style={{ width: 88 }}>SV tự chấm</th>
                  <th style={{ width: 85 }}>Lớp duyệt</th>
                  <th style={{ width: 88 }}>CVHT duyệt</th>
                  <th style={{ width: 85 }}>Tổng điểm</th>
                  <th style={{ width: 95 }}>Xếp loại</th>
                  <th style={{ width: 125 }}>Trạng thái phiếu</th>
                </tr>
              </thead>
              <tbody>
                {rows.map((r) => (
                  <tr
                    key={r.maSV}
                    className={`clickable ${r.maSV === selectedSv ? 'selected' : ''}`}
                    onClick={() => setSelectedSv(r.maSV)}
                  >
                    <td className="td-center">{r.maSV}</td>
                    <td>{r.hoTen}</td>
                    <td className="td-center">{r.diemSVTuCham ?? '-'}</td>
                    <td className="td-center">{r.diemLopDuyet ?? '-'}</td>
                    <td className="td-center">{r.diemCVHTDuyet ?? '-'}</td>
                    <td className="td-center"><strong>{r.tongDiem ?? '-'}</strong></td>
                    <td className={`td-center ${rankClass(r.xepLoai)}`}>{r.xepLoai || '-'}</td>
                    <td className="td-center">{labelTrangThaiPhieu(r.trangThaiPhieu)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="action-bar" style={{ marginTop: 10 }}>
            <div className="action-group">
              <button
                className="btn"
                disabled={!selectedRow?.maPhieu}
                onClick={() => selectedRow?.maPhieu && setDetailSheetId(selectedRow.maPhieu)}
              >
                Xem chi tiết phiếu SV
              </button>
              <button className="btn" onClick={() => void handleExportExcel()}>
                Xuất bảng điểm lớp (Excel)
              </button>
            </div>
            <div className="action-group">
              {isBcs && (
                <button className="btn btn-primary" disabled={busy} onClick={() => void handleApproveClass()}>
                  Duyệt điểm cấp lớp
                </button>
              )}
              {isCvht && (
                <>
                  <button className="btn" disabled={busy} onClick={() => void handleRequestRevision()}>
                    Yêu cầu chỉnh sửa (Trả BCS)
                  </button>
                  <button className="btn btn-primary" disabled={busy} onClick={() => void handleApproveCvht()}>
                    Xác nhận duyệt cấp CVHT
                  </button>
                </>
              )}
            </div>
          </div>
        </div>

        <div className="split-2">
          <div className="groupbox">
            <div className="groupbox-title">Biên bản họp lớp đính kèm (Bắt buộc – RBTV6)</div>
            <div style={{ marginTop: 4, marginBottom: 8 }}>
              <div style={{ fontWeight: 600, marginBottom: 4 }}>Tệp biên bản họp lớp hiện tại:</div>
              <div style={{ display: 'flex', gap: 6 }}>
                <input
                  className="input"
                  readOnly
                  value={currentMinutesRow?.bienBanTenTep || 'Chưa đính kèm biên bản họp lớp'}
                />
                <button
                  className="btn"
                  disabled={!currentMinutesRow?.maPhieu || !currentMinutesRow.coDuLieuBienBan}
                  onClick={() => {
                    if (!currentMinutesRow?.maPhieu) return;
                    setPreviewTitle(currentMinutesRow.bienBanTenTep || 'BienBanHopLop.pdf');
                    setPreviewPath(`/phieu-danh-gia/${currentMinutesRow.maPhieu}/bien-ban`);
                  }}
                >
                  Xem PDF
                </button>
              </div>
              <div style={{ display: 'flex', gap: 6, marginTop: 6, alignItems: 'center' }}>
                <input
                  type="file"
                  accept=".pdf"
                  onChange={(e) => setMinutesFile(e.target.files?.[0] || null)}
                />
                <button
                  className="btn btn-sm"
                  disabled={!minutesFile || busy}
                  onClick={() => minutesFile && void handleUploadMinutes(minutesFile)}
                >
                  Tải biên bản PDF
                </button>
              </div>
            </div>

            <label className="form-label" style={{ display: 'block', marginBottom: 4 }}>
              Ghi chú xác nhận / Lý do yêu cầu chỉnh sửa:
            </label>
            <textarea
              className="textarea"
              rows={3}
              value={note}
              onChange={(e) => setNote(e.target.value)}
              placeholder="Nhập ghi chú duyệt điểm hoặc lý do yêu cầu chỉnh sửa..."
            />
          </div>

          <div className="groupbox">
            <div className="groupbox-title">
              Lịch sử xét duyệt {selectedRow ? `– ${selectedRow.maSV}` : '(LichSuDuyetPhieu)'}
            </div>
            <div className="table-wrap" style={{ marginTop: 4 }}>
              <table className="data-table">
                <thead>
                  <tr>
                    <th style={{ width: 92 }}>Cấp duyệt</th>
                    <th>Người thực hiện</th>
                    <th style={{ width: 120 }}>Thời gian</th>
                    <th style={{ width: 112 }}>Trạng thái</th>
                  </tr>
                </thead>
                <tbody>
                  {history.length === 0 ? (
                    <tr><td colSpan={4} className="td-center muted">Chưa có lượt xét duyệt nào.</td></tr>
                  ) : (
                    history.map((ls) => (
                      <tr key={ls.maLichSuDuyet}>
                        <td className="td-center">
                          {ls.capDuyet === 'CapLop' ? 'Cấp Lớp' : ls.capDuyet === 'CapCVHT' ? 'Cấp CVHT' : 'Cấp Trường'}
                        </td>
                        <td>
                          {ls.tenNQL || ls.maNQL}
                          {ls.ghiChu && <div className="muted" style={{ fontSize: 11.2 }}>{ls.ghiChu}</div>}
                        </td>
                        <td className="td-center">{formatDateTimeVN(ls.thoiGianDuyet)}</td>
                        <td className="td-center">
                          <span className={ls.trangThaiDuyet === 'DaDuyet' ? 'status-ok' : 'status-danger'}>
                            {ls.trangThaiDuyet === 'DaDuyet' ? 'Đã duyệt' : 'Yêu cầu sửa'}
                          </span>
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      </div>

      <SheetDetailModal
        open={Boolean(detailSheetId)}
        maPhieu={detailSheetId}
        viewerRole={user?.vaiTro || 'CoVanHocTap'}
        onClose={() => setDetailSheetId(null)}
        onSaved={() => void loadRows()}
      />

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
