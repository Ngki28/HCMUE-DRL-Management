import React, { useEffect, useState } from 'react';
import { AlertDialog } from '../components/Dialogs';
import { FilePreviewModal } from '../components/FilePreviewModal';
import { SheetDetailModal } from '../components/SheetDetailModal';
import { useAuth } from '../context/AuthContext';
import { apiRequest, formatDateVN, labelTrangThaiMinhChung, labelTrangThaiPhieu } from '../services/api';
import { ClassSheetRow, DotDanhGia, MinhChung } from '../types';

export const BcsClassSheetsScreen: React.FC<{
  onGoToApprove: () => void;
}> = ({ onGoToApprove }) => {
  const { user, activePeriodId, setActivePeriodId } = useAuth();
  const [periods, setPeriods] = useState<DotDanhGia[]>([]);
  const [allRows, setAllRows] = useState<ClassSheetRow[]>([]);
  const [rows, setRows] = useState<ClassSheetRow[]>([]);
  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState('ALL');
  const [selectedSv, setSelectedSv] = useState<string | null>(null);
  const [evidences, setEvidences] = useState<MinhChung[]>([]);
  const [selectedMcId, setSelectedMcId] = useState<number | null>(null);
  const [reviewNote, setReviewNote] = useState('');
  const [detailSheetId, setDetailSheetId] = useState<number | null>(null);
  const [previewPath, setPreviewPath] = useState<string | null>(null);
  const [previewTitle, setPreviewTitle] = useState('');
  const [alert, setAlert] = useState<{ open: boolean; msg: string; tone: 'info' | 'success' | 'danger' }>({
    open: false, msg: '', tone: 'info',
  });

  const loadRows = async (maDot = activePeriodId, q = search, st = statusFilter) => {
    try {
      const hasFilter = Boolean(q.trim()) || st !== 'ALL';
      const qs = new URLSearchParams({ maDot });
      if (q.trim()) qs.set('search', q.trim());
      if (st !== 'ALL') qs.set('trangThai', st);
      const list = await apiRequest<ClassSheetRow[]>(`/quan-ly-lop/phieu?${qs.toString()}`);
      setRows(list);
      if (!hasFilter) {
        setAllRows(list);
      } else {
        const fullList = await apiRequest<ClassSheetRow[]>(`/quan-ly-lop/phieu?maDot=${encodeURIComponent(maDot)}`);
        setAllRows(fullList);
      }
      if (list.length > 0 && !list.some((r) => r.maSV === selectedSv)) {
        setSelectedSv(list[0].maSV);
      }
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Lỗi tải danh sách phiếu lớp.', tone: 'danger' });
    }
  };

  useEffect(() => {
    apiRequest<DotDanhGia[]>('/dot-danh-gia')
      .then((list) => {
        setPeriods(list);
        const preferred = list.find((d) => d.maDot === activePeriodId)?.maDot || list.find((d) => d.trangThai === 'DangMo')?.maDot || list[0]?.maDot;
        if (preferred) {
          setActivePeriodId(preferred);
          void loadRows(preferred, '', 'ALL');
        }
      })
      .catch(() => undefined);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const selectedRow = rows.find((r) => r.maSV === selectedSv) || null;
  const selectedMc = evidences.find((m) => m.maMC === selectedMcId) || null;

  useEffect(() => {
    if (!selectedRow?.maPhieu) {
      setEvidences([]);
      setSelectedMcId(null);
      setReviewNote('');
      return;
    }
    apiRequest<MinhChung[]>(`/minh-chung/phieu/${selectedRow.maPhieu}`)
      .then((list) => {
        setEvidences(list);
        if (list.length > 0) {
          setSelectedMcId(list[0].maMC);
          setReviewNote(list[0].ghiChuKiemTra || '');
        } else {
          setSelectedMcId(null);
          setReviewNote('');
        }
      })
      .catch(() => setEvidences([]));
  }, [selectedRow?.maPhieu]);

  const kpiSource = allRows.length > 0 ? allRows : rows;
  const totalCount = kpiSource.length;
  const submittedCount = kpiSource.filter((r) => r.maPhieu && r.trangThaiPhieu !== 'Nhap').length;
  const notSubmittedCount = totalCount - submittedCount;
  const pendingMcCount = kpiSource.reduce((acc, r) => acc + r.soMinhChungCho, 0);
  const pct = totalCount > 0 ? Math.round((submittedCount * 1000) / totalCount) / 10 : 0;

  const handleRemind = async () => {
    try {
      const res = await apiRequest<{ message: string }>('/quan-ly-lop/nhac-chua-nop', {
        method: 'POST',
        body: JSON.stringify({ maDot: activePeriodId }),
      });
      setAlert({ open: true, msg: res.message, tone: 'success' });
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Lỗi gửi nhắc nhở.', tone: 'danger' });
    }
  };

  const handleReviewMc = async (status: 'HopLe' | 'KhongHopLe') => {
    if (!selectedMc) {
      setAlert({ open: true, msg: 'Vui lòng chọn một tệp minh chứng để rà soát.', tone: 'danger' });
      return;
    }
    try {
      await apiRequest(`/minh-chung/${selectedMc.maMC}/kiem-tra`, {
        method: 'PUT',
        body: JSON.stringify({ trangThaiKiemTra: status, ghiChuKiemTra: reviewNote.trim() }),
      });
      if (selectedRow?.maPhieu) {
        const refreshed = await apiRequest<MinhChung[]>(`/minh-chung/phieu/${selectedRow.maPhieu}`);
        setEvidences(refreshed);
      }
      await loadRows();
      setAlert({ open: true, msg: `Đã cập nhật trạng thái minh chứng thành '${labelTrangThaiMinhChung(status)}'.`, tone: 'success' });
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Lỗi lưu kết quả rà soát.', tone: 'danger' });
    }
  };

  const handleSendFeedback = async () => {
    if (!selectedRow) return;
    if (!reviewNote.trim()) {
      setAlert({ open: true, msg: 'Vui lòng nhập nội dung ghi chú phản hồi trước khi gửi.', tone: 'danger' });
      return;
    }
    try {
      const res = await apiRequest<{ message: string }>('/quan-ly-lop/gui-phan-hoi', {
        method: 'POST',
        body: JSON.stringify({ maSV: selectedRow.maSV, maDot: activePeriodId, noiDung: reviewNote.trim() }),
      });
      setAlert({ open: true, msg: res.message, tone: 'success' });
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Lỗi gửi phản hồi.', tone: 'danger' });
    }
  };

  return (
    <>
      <div className="hcmue-banner">
        <div>
          <h1>QUẢN LÝ PHIẾU ĐÁNH GIÁ RÈN LUYỆN CẤP LỚP (UC 2.10)</h1>
          <div className="subtitle">
            Ban cán sự: {user?.hoTen} | Phụ trách lớp: {user?.lopPhuTrach} | {user?.donVi}
          </div>
        </div>
        <div className="right-meta">
          <select
            className="select"
            style={{ width: 200, fontWeight: 600 }}
            value={activePeriodId}
            onChange={(e) => {
              setActivePeriodId(e.target.value);
              void loadRows(e.target.value, search, statusFilter);
            }}
          >
            {periods.map((d) => (
              <option key={d.maDot} value={d.maDot}>HK{d.hocKy} – {d.namHoc}</option>
            ))}
          </select>
        </div>
      </div>

      <div className="app-body">
        <div className="kpi-grid">
          <div className="kpi-card">
            <div className="kpi-label">Tổng sĩ số lớp</div>
            <div className="kpi-value">{totalCount}</div>
            <div className="kpi-sub">Lớp {user?.lopPhuTrach}</div>
          </div>
          <div className="kpi-card success">
            <div className="kpi-label">Đã nộp phiếu</div>
            <div className="kpi-value">{submittedCount}</div>
            <div className="kpi-sub">Đạt {pct}% tiến độ</div>
          </div>
          <div className="kpi-card danger">
            <div className="kpi-label">Chưa nộp phiếu</div>
            <div className="kpi-value">{notSubmittedCount}</div>
            <div className="kpi-sub">Cần gửi thông báo nhắc</div>
          </div>
          <div className="kpi-card warning">
            <div className="kpi-label">Chờ rà soát MC</div>
            <div className="kpi-value">{pendingMcCount}</div>
            <div className="kpi-sub">Minh chứng cần đối chiếu</div>
          </div>
        </div>

        <div className="split-left-wide">
          <div className="groupbox">
            <div className="groupbox-title">Danh sách phiếu sinh viên lớp {user?.lopPhuTrach}</div>
            <div className="form-inline" style={{ marginTop: 4, marginBottom: 8 }}>
              <input
                className="input"
                style={{ width: 170 }}
                placeholder="Tìm MSSV / họ tên..."
                value={search}
                onChange={(e) => setSearch(e.target.value)}
              />
              <select
                className="select"
                style={{ width: 145 }}
                value={statusFilter}
                onChange={(e) => setStatusFilter(e.target.value)}
              >
                <option value="ALL">Tất cả trạng thái</option>
                <option value="ChuaNop">Chưa nộp phiếu</option>
                <option value="DaNop">Chờ rà soát</option>
                <option value="LopDaDuyet">Lớp đã duyệt</option>
                <option value="YeuCauChinhSua">Yêu cầu chỉnh sửa</option>
                <option value="CVHTDaDuyet">CVHT đã duyệt</option>
              </select>
              <button className="btn" onClick={() => void loadRows(activePeriodId, search, statusFilter)}>Lọc</button>
              <button className="btn" onClick={() => void handleRemind()}>Nhắc SV chưa nộp</button>
            </div>

            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th>MSSV</th>
                    <th>Họ và tên</th>
                    <th style={{ width: 65 }}>Tự chấm</th>
                    <th style={{ width: 78 }}>Minh chứng</th>
                    <th style={{ width: 115 }}>Trạng thái</th>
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
                      <td className="td-center">{r.soMinhChung} tệp</td>
                      <td className="td-center">
                        <span className={
                          r.trangThaiPhieu === 'LopDaDuyet' || r.trangThaiPhieu === 'CVHTDaDuyet' || r.trangThaiPhieu === 'TruongDaDuyet' ? 'status-ok'
                            : r.trangThaiPhieu === 'YeuCauChinhSua' || !r.maPhieu ? 'status-danger'
                            : 'status-info'
                        }>
                          {labelTrangThaiPhieu(r.trangThaiPhieu)}
                        </span>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <div className="action-bar" style={{ marginTop: 10 }}>
              <button
                className="btn"
                disabled={!selectedRow?.maPhieu}
                onClick={() => selectedRow?.maPhieu && setDetailSheetId(selectedRow.maPhieu)}
              >
                Xem chi tiết phiếu SV
              </button>
              <button className="btn" onClick={onGoToApprove}>
                Chuyển sang Duyệt điểm lớp
              </button>
            </div>
          </div>

          <div className="groupbox">
            <div className="groupbox-title">
              Rà soát minh chứng {selectedRow ? `– ${selectedRow.hoTen} (${selectedRow.maSV})` : ''}
            </div>
            <div style={{ marginTop: 4, marginBottom: 8, fontWeight: 700, color: '#0C3354' }}>
              SV tự chấm: {selectedRow?.diemSVTuCham ?? '-'}/100 ({selectedRow?.xepLoai || '-'}) | Ngày nộp:{' '}
              {formatDateVN(selectedRow?.ngayNop)}
            </div>

            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th style={{ width: 52 }}>Mục</th>
                    <th>Tên tệp minh chứng</th>
                    <th style={{ width: 100 }}>Đánh giá</th>
                  </tr>
                </thead>
                <tbody>
                  {evidences.length === 0 ? (
                    <tr><td colSpan={3} className="td-center muted">Không có tệp minh chứng.</td></tr>
                  ) : (
                    evidences.map((mc) => (
                      <tr
                        key={mc.maMC}
                        className={`clickable ${mc.maMC === selectedMcId ? 'selected' : ''}`}
                        onClick={() => {
                          setSelectedMcId(mc.maMC);
                          setReviewNote(mc.ghiChuKiemTra || '');
                        }}
                      >
                        <td className="td-center">{mc.maHienThi || mc.maTC}</td>
                        <td>
                          {mc.tenTep}{' '}
                          {mc.coDuLieuTep && (
                            <button
                              type="button"
                              className="btn-link"
                              style={{ marginLeft: 4, fontSize: 11.5 }}
                              onClick={(e) => {
                                e.stopPropagation();
                                setPreviewTitle(mc.tenTep);
                                setPreviewPath(`/minh-chung/${mc.maMC}/file`);
                              }}
                            >
                              [Xem]
                            </button>
                          )}
                        </td>
                        <td className="td-center">
                          <span className={
                            mc.trangThaiKiemTra === 'HopLe' ? 'status-ok'
                              : mc.trangThaiKiemTra === 'KhongHopLe' ? 'status-danger'
                              : 'status-warn'
                          }>
                            {labelTrangThaiMinhChung(mc.trangThaiKiemTra)}
                          </span>
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>

            <div style={{ marginTop: 8 }}>
              <label className="form-label" style={{ display: 'block', marginBottom: 4 }}>
                Ghi chú kiểm tra của Ban cán sự:
              </label>
              <textarea
                className="textarea"
                rows={3}
                value={reviewNote}
                onChange={(e) => setReviewNote(e.target.value)}
                placeholder="Ghi nhận lý do minh chứng hợp lệ / mờ / không đúng học kỳ..."
              />
            </div>

            <div className="action-bar" style={{ marginTop: 8, justifyContent: 'flex-end' }}>
              <button className="btn" onClick={() => void handleSendFeedback()} disabled={!selectedRow}>
                Gửi phản hồi SV
              </button>
              <button className="btn btn-danger" onClick={() => void handleReviewMc('KhongHopLe')} disabled={!selectedMc}>
                Không hợp lệ
              </button>
              <button className="btn btn-primary" onClick={() => void handleReviewMc('HopLe')} disabled={!selectedMc}>
                Lưu hợp lệ
              </button>
            </div>
          </div>
        </div>
      </div>

      <SheetDetailModal
        open={Boolean(detailSheetId)}
        maPhieu={detailSheetId}
        viewerRole={user?.vaiTro || 'CanSuLop'}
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
