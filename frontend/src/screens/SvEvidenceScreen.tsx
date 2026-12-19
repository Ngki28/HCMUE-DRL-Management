import React, { useEffect, useMemo, useRef, useState } from 'react';
import { AlertDialog, DeleteConfirmDialog } from '../components/Dialogs';
import { FilePreviewModal } from '../components/FilePreviewModal';
import { useAuth } from '../context/AuthContext';
import { apiRequest, labelTrangThaiMinhChung } from '../services/api';
import { MinhChung, PhieuDanhGia, TieuChi } from '../types';

export const SvEvidenceScreen: React.FC<{
  initialMaTC?: string;
  onBackToSheet: () => void;
}> = ({ initialMaTC, onBackToSheet }) => {
  const { activePeriodId } = useAuth();
  const [sheet, setSheet] = useState<PhieuDanhGia | null>(null);
  const [criteria, setCriteria] = useState<TieuChi[]>([]);
  const [list, setList] = useState<MinhChung[]>([]);
  const [filterTC, setFilterTC] = useState<string>('');
  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [maTC, setMaTC] = useState<string>(initialMaTC || '');
  const [moTa, setMoTa] = useState('');
  const [pickedFile, setPickedFile] = useState<File | null>(null);
  const [uploading, setUploading] = useState(false);
  const [previewPath, setPreviewPath] = useState<string | null>(null);
  const [previewTitle, setPreviewTitle] = useState('');
  const [deleteTarget, setDeleteTarget] = useState<MinhChung | null>(null);
  const [alert, setAlert] = useState<{ open: boolean; msg: string; tone: 'info' | 'success' | 'danger' }>({
    open: false, msg: '', tone: 'info',
  });
  const fileRef = useRef<HTMLInputElement>(null);

  const leafCriteria = useMemo(() => criteria.filter((c) => Boolean(c.maTCCha)), [criteria]);

  const loadAll = async (tcFilter = filterTC) => {
    try {
      const [tcList, p] = await Promise.all([
        apiRequest<TieuChi[]>('/tieu-chi?onlyActive=true'),
        apiRequest<PhieuDanhGia>(`/phieu-danh-gia/ca-nhan?maDot=${encodeURIComponent(activePeriodId)}`),
      ]);
      setCriteria(tcList);
      setSheet(p);
      const leaves = tcList.filter((c) => Boolean(c.maTCCha));
      if (!maTC && leaves.length > 0) {
        setMaTC(initialMaTC || leaves.find((c) => c.maHienThi === '3.1')?.maTC || leaves[0].maTC);
      }
      const q = tcFilter ? `?maTC=${encodeURIComponent(tcFilter)}` : '';
      const mcList = await apiRequest<MinhChung[]>(`/minh-chung/phieu/${p.maPhieu}${q}`);
      setList(mcList);
      if (mcList.length > 0 && !mcList.some((m) => m.maMC === selectedId)) {
        setSelectedId(mcList[0].maMC);
      }
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Lỗi tải danh sách minh chứng.', tone: 'danger' });
    }
  };

  useEffect(() => {
    void loadAll('');
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [activePeriodId]);

  const selected = list.find((m) => m.maMC === selectedId) || null;
  const canEdit = Boolean(sheet?.coTheChinhSuaSV);

  const fileValidationMsg = useMemo(() => {
    if (!pickedFile) {
      return 'Quy định tệp hợp lệ (RBTV8): Định dạng JPG, JPEG, PNG, PDF; dung lượng tối đa 5 MB (5120 KB).';
    }
    const ext = pickedFile.name.split('.').pop()?.toUpperCase() || '';
    const kb = Math.ceil(pickedFile.size / 1024);
    const validExt = ['JPG', 'JPEG', 'PNG', 'PDF'].includes(ext);
    const validSize = kb > 0 && kb <= 5120;
    if (!validExt || !validSize) {
      return `Tệp không hợp lệ (${pickedFile.name} – ${kb.toLocaleString('vi-VN')} KB). Yêu cầu JPG/JPEG/PNG/PDF <= 5120 KB.`;
    }
    return `Quy định tệp hợp lệ (RBTV8): Định dạng JPG, JPEG, PNG, PDF; dung lượng tối đa 5 MB (5120 KB). Tệp hiện chọn: ${kb.toLocaleString('vi-VN')} KB (Hợp lệ).`;
  }, [pickedFile]);

  const handleUpload = async () => {
    if (!sheet) return;
    if (!maTC) {
      setAlert({ open: true, msg: 'Vui lòng chọn tiêu chí đánh giá.', tone: 'danger' });
      return;
    }
    if (!pickedFile) {
      setAlert({ open: true, msg: 'Vui lòng chọn tệp minh chứng từ thiết bị.', tone: 'danger' });
      return;
    }
    setUploading(true);
    try {
      const fd = new FormData();
      fd.append('maTC', maTC);
      fd.append('moTaHoatDong', moTa.trim());
      fd.append('file', pickedFile);
      await apiRequest(`/minh-chung/phieu/${sheet.maPhieu}`, { method: 'POST', body: fd });
      setMoTa('');
      setPickedFile(null);
      if (fileRef.current) fileRef.current.value = '';
      await loadAll();
      setAlert({ open: true, msg: 'Đã tải lên minh chứng và tự động cập nhật lại điểm tạm tính.', tone: 'success' });
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Tải lên thất bại.', tone: 'danger' });
    } finally {
      setUploading(false);
    }
  };

  const handleReplace = async () => {
    if (!selected) {
      setAlert({ open: true, msg: 'Vui lòng chọn một minh chứng trong bảng để thay thế.', tone: 'danger' });
      return;
    }
    if (!pickedFile) {
      setAlert({ open: true, msg: 'Vui lòng bấm "Chọn tệp" bên trái để chọn tệp mới trước khi thay thế.', tone: 'danger' });
      return;
    }
    setUploading(true);
    try {
      const fd = new FormData();
      if (moTa.trim()) fd.append('moTaHoatDong', moTa.trim());
      fd.append('file', pickedFile);
      await apiRequest(`/minh-chung/${selected.maMC}/thay-the`, { method: 'PUT', body: fd });
      setPickedFile(null);
      if (fileRef.current) fileRef.current.value = '';
      await loadAll();
      setAlert({ open: true, msg: 'Đã thay thế tệp minh chứng thành công (trạng thái chuyển về Chờ kiểm tra).', tone: 'success' });
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Thay thế thất bại.', tone: 'danger' });
    } finally {
      setUploading(false);
    }
  };

  const confirmDelete = async () => {
    if (!deleteTarget) return;
    try {
      await apiRequest(`/minh-chung/${deleteTarget.maMC}`, { method: 'DELETE' });
      setDeleteTarget(null);
      setSelectedId(null);
      await loadAll();
      setAlert({ open: true, msg: 'Đã xóa minh chứng thành công.', tone: 'success' });
    } catch (e) {
      setDeleteTarget(null);
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Không thể xóa minh chứng.', tone: 'danger' });
    }
  };

  return (
    <>
      <div className="hcmue-banner">
        <div>
          <h1>QUẢN LÝ MINH CHỨNG HOẠT ĐỘNG (UC 2.7 &amp; UC 2.8)</h1>
          <div className="subtitle">
            Thêm, cập nhật thay thế và xóa tệp minh chứng gắn với từng tiêu chí (JPG, JPEG, PNG, PDF &lt;= 5 MB – RBTV8)
          </div>
        </div>
        <div className="right-meta">
          Phiếu #{sheet ? `${sheet.maDot}-${sheet.maPhieu}` : '-'}
        </div>
      </div>

      <div className="app-body">
        {sheet && !canEdit && sheet.lyDoKhoaSV && (
          <div className="notice-warning"><strong>Chế độ chỉ đọc:</strong> {sheet.lyDoKhoaSV}</div>
        )}

        <div className="split-right-wide">
          <div className="groupbox">
            <div className="groupbox-title">Tải lên / Thay thế minh chứng</div>

            <div style={{ marginTop: 4, marginBottom: 8 }}>
              <label className="form-label" style={{ display: 'block', marginBottom: 3 }}>Tiêu chí đánh giá (*):</label>
              <select
                className="select"
                value={maTC}
                disabled={!canEdit}
                onChange={(e) => setMaTC(e.target.value)}
              >
                {leafCriteria.map((tc) => (
                  <option key={tc.maTC} value={tc.maTC}>
                    {tc.maHienThi} - {tc.tenTC}
                  </option>
                ))}
              </select>
            </div>

            <div style={{ marginBottom: 8 }}>
              <label className="form-label" style={{ display: 'block', marginBottom: 3 }}>Mô tả hoạt động:</label>
              <input
                className="input"
                placeholder="VD: GCN Chiến dịch Xuân Tình Nguyện 2026"
                value={moTa}
                disabled={!canEdit}
                onChange={(e) => setMoTa(e.target.value)}
              />
            </div>

            <div style={{ marginBottom: 8 }}>
              <label className="form-label" style={{ display: 'block', marginBottom: 3 }}>Đường dẫn tệp minh chứng (*):</label>
              <div style={{ display: 'flex', gap: 6 }}>
                <input
                  className="input"
                  readOnly
                  value={pickedFile ? pickedFile.name : ''}
                  placeholder="Chưa chọn tệp..."
                />
                <button
                  type="button"
                  className="btn"
                  disabled={!canEdit}
                  onClick={() => fileRef.current?.click()}
                >
                  Chọn tệp
                </button>
                <input
                  ref={fileRef}
                  type="file"
                  accept=".jpg,.jpeg,.png,.pdf"
                  style={{ display: 'none' }}
                  onChange={(e) => setPickedFile(e.target.files?.[0] || null)}
                />
              </div>
            </div>

            <div className="notice-box" style={{ marginBottom: 10 }}>{fileValidationMsg}</div>

            <div className="action-group">
              <button className="btn btn-primary" disabled={!canEdit || uploading} onClick={() => void handleUpload()}>
                {uploading ? 'Đang tải...' : 'Tải lên minh chứng'}
              </button>
              <button
                className="btn"
                onClick={() => {
                  setMoTa('');
                  setPickedFile(null);
                  if (fileRef.current) fileRef.current.value = '';
                }}
              >
                Làm mới
              </button>
            </div>
          </div>

          <div className="groupbox">
            <div className="groupbox-title">Danh sách minh chứng đã đính kèm ({list.length} tệp)</div>

            <div className="form-inline" style={{ marginTop: 4, marginBottom: 8 }}>
              <span className="form-label">Lọc theo mục:</span>
              <select
                className="select"
                style={{ width: 220 }}
                value={filterTC}
                onChange={(e) => setFilterTC(e.target.value)}
              >
                <option value="">Tất cả tiêu chí</option>
                {leafCriteria.map((tc) => (
                  <option key={tc.maTC} value={tc.maTC}>
                    {tc.maHienThi} - {tc.tenTC}
                  </option>
                ))}
              </select>
              <button className="btn" onClick={() => void loadAll(filterTC)}>Lọc</button>
            </div>

            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th style={{ width: 58 }}>Mã TC</th>
                    <th>Tên tệp minh chứng</th>
                    <th style={{ width: 58 }}>Loại</th>
                    <th style={{ width: 88 }}>Dung lượng</th>
                    <th style={{ width: 120 }}>Trạng thái KT</th>
                  </tr>
                </thead>
                <tbody>
                  {list.length === 0 ? (
                    <tr>
                      <td colSpan={5} className="td-center muted">Chưa có tệp minh chứng nào.</td>
                    </tr>
                  ) : (
                    list.map((mc) => (
                      <tr
                        key={mc.maMC}
                        className={`clickable ${mc.maMC === selectedId ? 'selected' : ''}`}
                        onClick={() => setSelectedId(mc.maMC)}
                      >
                        <td className="td-center">{mc.maHienThi || mc.maTC}</td>
                        <td>
                          {mc.tenTep}
                          {mc.ghiChuKiemTra && mc.trangThaiKiemTra === 'KhongHopLe' && (
                            <div style={{ fontSize: 11, color: '#C62828' }}>{mc.ghiChuKiemTra}</div>
                          )}
                        </td>
                        <td className="td-center">{mc.dinhDang}</td>
                        <td className="td-right">{mc.dungLuongKB.toLocaleString('vi-VN')} KB</td>
                        <td className="td-center">
                          <span
                            className={
                              mc.trangThaiKiemTra === 'HopLe'
                                ? 'status-ok'
                                : mc.trangThaiKiemTra === 'KhongHopLe'
                                  ? 'status-danger'
                                  : 'status-warn'
                            }
                          >
                            {labelTrangThaiMinhChung(mc.trangThaiKiemTra)}
                          </span>
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>

            <div className="action-group" style={{ marginTop: 10 }}>
              <button
                className="btn"
                disabled={!selected || !selected.coDuLieuTep}
                onClick={() => {
                  if (!selected) return;
                  setPreviewTitle(selected.tenTep);
                  setPreviewPath(`/minh-chung/${selected.maMC}/file`);
                }}
              >
                Xem tệp
              </button>
              <button
                className="btn"
                disabled={!canEdit || !selected || uploading}
                onClick={() => void handleReplace()}
              >
                Thay thế tệp đã chọn
              </button>
              <button
                className="btn btn-danger"
                disabled={!canEdit || !selected}
                onClick={() => setDeleteTarget(selected)}
              >
                Xóa minh chứng
              </button>
            </div>

            <div className="meta-line" style={{ marginTop: 8 }}>
              Lưu ý: Khi thay thế hoặc xóa minh chứng, hệ thống tự động gọi UC Tính điểm tự động để cập nhật điểm tạm tính.
            </div>
          </div>
        </div>

        <div className="action-bar" style={{ justifyContent: 'flex-end' }}>
          <button className="btn" onClick={onBackToSheet}>Quay lại Phiếu tự ĐG</button>
        </div>
      </div>

      <FilePreviewModal
        open={Boolean(previewPath)}
        title={previewTitle}
        downloadPath={previewPath}
        onClose={() => setPreviewPath(null)}
      />

      <DeleteConfirmDialog
        open={Boolean(deleteTarget)}
        title="Xác nhận xóa minh chứng"
        message={`Bạn có chắc muốn xóa minh chứng "${deleteTarget?.tenTep}"?\nThao tác này không thể hoàn tác.`}
        onConfirm={() => void confirmDelete()}
        onCancel={() => setDeleteTarget(null)}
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
