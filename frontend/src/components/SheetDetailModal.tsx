import React, { useEffect, useState } from 'react';
import { apiRequest, formatDateTimeVN, labelTrangThaiMinhChung, labelTrangThaiPhieu } from '../services/api';
import { PhieuDanhGia, UserRole } from '../types';
import { FilePreviewModal } from './FilePreviewModal';

export const SheetDetailModal: React.FC<{
  open: boolean;
  maPhieu: number | null;
  viewerRole: UserRole;
  onClose: () => void;
  onSaved?: () => void;
}> = ({ open, maPhieu, viewerRole, onClose, onSaved }) => {
  const [sheet, setSheet] = useState<PhieuDanhGia | null>(null);
  const [scores, setScores] = useState<Record<string, string>>({});
  const [notes, setNotes] = useState<Record<string, string>>({});
  const [loading, setLoading] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [previewPath, setPreviewPath] = useState<string | null>(null);
  const [previewTitle, setPreviewTitle] = useState<string>('');

  const isRoleAllowed =
    viewerRole === 'CanSuLop' || viewerRole === 'CoVanHocTap' || viewerRole === 'ChuyenVienCTHSSV';
  const canEdit =
    isRoleAllowed &&
    (!sheet ||
      (viewerRole === 'ChuyenVienCTHSSV') ||
      (viewerRole === 'CoVanHocTap' && sheet.trangThai !== 'TruongDaDuyet' && sheet.trangThai !== 'Nhap') ||
      (viewerRole === 'CanSuLop' && sheet.trangThai !== 'CVHTDaDuyet' && sheet.trangThai !== 'TruongDaDuyet'));

  const load = async () => {
    if (!maPhieu) return;
    setLoading(true);
    setError(null);
    setMsg(null);
    try {
      const data = await apiRequest<PhieuDanhGia>(`/phieu-danh-gia/${maPhieu}`);
      setSheet(data);
      const nextScores: Record<string, string> = {};
      const nextNotes: Record<string, string> = {};
      (data.chiTiet || []).forEach((ct) => {
        const val =
          viewerRole === 'CanSuLop'
            ? ct.diemLopDuyet ?? ct.diemSVTuCham
            : ct.diemCVHTDuyet ?? ct.diemLopDuyet ?? ct.diemSVTuCham;
        nextScores[ct.maTC] = String(val);
        nextNotes[ct.maTC] = ct.ghiChu || '';
      });
      setScores(nextScores);
      setNotes(nextNotes);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Không tải được chi tiết phiếu.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    if (open && maPhieu) void load();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open, maPhieu]);

  if (!open) return null;

  const handleSaveScores = async () => {
    if (!sheet) return;
    setSaving(true);
    setError(null);
    setMsg(null);
    try {
      const items = (sheet.chiTiet || []).map((ct) => ({
        maTC: ct.maTC,
        diem: Number(scores[ct.maTC] ?? 0),
        ghiChu: notes[ct.maTC] || '',
      }));
      await apiRequest(`/phieu-danh-gia/${sheet.maPhieu}/diem-duyet`, {
        method: 'PUT',
        body: JSON.stringify({ items }),
      });
      setMsg('Đã lưu điểm duyệt và tự động tính lại tổng điểm (UC 2.17).');
      await load();
      onSaved?.();
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Lỗi lưu điểm duyệt.');
    } finally {
      setSaving(false);
    }
  };

  const handleQuickReviewEvidence = async (maMC: number, status: 'HopLe' | 'KhongHopLe') => {
    try {
      await apiRequest(`/minh-chung/${maMC}/kiem-tra`, {
        method: 'PUT',
        body: JSON.stringify({
          trangThaiKiemTra: status,
          ghiChuKiemTra: status === 'HopLe' ? 'Minh chứng hợp lệ.' : 'Minh chứng không hợp lệ.',
        }),
      });
      await load();
      onSaved?.();
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Lỗi cập nhật trạng thái minh chứng.');
    }
  };

  return (
    <div className="modal-backdrop" role="dialog" aria-modal="true">
      <div className="modal-box modal-xl">
        <div className="modal-header">
          <span>
            Chi tiết phiếu đánh giá {sheet ? `– ${sheet.hoTenSV} (${sheet.maSV}) | ${sheet.lop}` : ''}
          </span>
          <button className="modal-close" onClick={onClose} aria-label="Đóng">×</button>
        </div>
        <div className="modal-body" style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
          {loading && <div className="notice-box">Đang tải chi tiết phiếu...</div>}
          {error && <div className="notice-danger">{error}</div>}
          {msg && <div className="notice-success">{msg}</div>}
          {sheet && (
            <>
              <div className="notice-box">
                <strong>Đợt:</strong> {sheet.tenDot} | <strong>Trạng thái:</strong>{' '}
                {labelTrangThaiPhieu(sheet.trangThai)} | <strong>Tổng điểm:</strong> {sheet.tongDiem} / 100 (
                {sheet.xepLoai || '-'}) | <strong>Nộp lúc:</strong> {formatDateTimeVN(sheet.ngayNop)}
              </div>

              <div className="table-wrap">
                <table className="data-table">
                  <thead>
                    <tr>
                      <th>Mã</th>
                      <th>Nội dung tiêu chí</th>
                      <th>Khung điểm</th>
                      <th>MC</th>
                      <th>SV chấm</th>
                      <th>Lớp duyệt</th>
                      <th>CVHT duyệt</th>
                      {canEdit && <th>Điểm cấp duyệt</th>}
                      {canEdit && <th>Ghi chú</th>}
                    </tr>
                  </thead>
                  <tbody>
                    {(sheet.chiTiet || []).map((ct) => (
                      <tr key={ct.maTC}>
                        <td className="td-center">{ct.maHienThi}</td>
                        <td>{ct.tenTC}</td>
                        <td className="td-center">
                          {ct.diemToiThieu} – {ct.diemToiDa}
                        </td>
                        <td className="td-center">
                          {ct.yeuCauMinhChung ? (
                            <span className={ct.soMinhChungHopLe ? 'status-ok' : 'status-warn'}>
                              {ct.soMinhChungHopLe || 0}/{ct.soMinhChung || 0} hợp lệ
                            </span>
                          ) : (
                            <span className="status-muted">Không BB</span>
                          )}
                        </td>
                        <td className="td-center">{ct.diemSVTuCham}</td>
                        <td className="td-center">{ct.diemLopDuyet ?? '-'}</td>
                        <td className="td-center">{ct.diemCVHTDuyet ?? '-'}</td>
                        {canEdit && (
                          <td className="td-center">
                            <input
                              type="number"
                              className="input input-score"
                              min={ct.diemToiThieu}
                              max={ct.diemToiDa}
                              step={0.5}
                              value={scores[ct.maTC] ?? '0'}
                              onChange={(e) => setScores((p) => ({ ...p, [ct.maTC]: e.target.value }))}
                            />
                          </td>
                        )}
                        {canEdit && (
                          <td>
                            <input
                              className="input"
                              value={notes[ct.maTC] ?? ''}
                              onChange={(e) => setNotes((p) => ({ ...p, [ct.maTC]: e.target.value }))}
                            />
                          </td>
                        )}
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              <div className="groupbox">
                <div className="groupbox-title">Danh sách minh chứng đính kèm ({sheet.minhChung?.length || 0})</div>
                <div className="table-wrap">
                  <table className="data-table">
                    <thead>
                      <tr>
                        <th>Mục</th>
                        <th>Tên tệp</th>
                        <th>Mô tả</th>
                        <th>Dung lượng</th>
                        <th>Trạng thái</th>
                        <th>Thao tác</th>
                      </tr>
                    </thead>
                    <tbody>
                      {(sheet.minhChung || []).length === 0 ? (
                        <tr>
                          <td colSpan={6} className="td-center muted">Chưa có tệp minh chứng.</td>
                        </tr>
                      ) : (
                        (sheet.minhChung || []).map((mc) => (
                          <tr key={mc.maMC}>
                            <td className="td-center">{mc.maHienThi || mc.maTC}</td>
                            <td>{mc.tenTep}</td>
                            <td>{mc.moTaHoatDong || '-'}</td>
                            <td className="td-center">{mc.dungLuongKB} KB</td>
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
                            <td className="td-center">
                              <div className="action-group" style={{ justifyContent: 'center' }}>
                                <button
                                  className="btn btn-sm"
                                  disabled={!mc.coDuLieuTep}
                                  onClick={() => {
                                    setPreviewTitle(mc.tenTep);
                                    setPreviewPath(`/minh-chung/${mc.maMC}/file`);
                                  }}
                                >
                                  Xem
                                </button>
                                {canEdit && (
                                  <>
                                    <button
                                      className="btn btn-sm"
                                      onClick={() => void handleQuickReviewEvidence(mc.maMC, 'HopLe')}
                                    >
                                      Hợp lệ
                                    </button>
                                    <button
                                      className="btn btn-sm btn-danger"
                                      onClick={() => void handleQuickReviewEvidence(mc.maMC, 'KhongHopLe')}
                                    >
                                      Không HL
                                    </button>
                                  </>
                                )}
                              </div>
                            </td>
                          </tr>
                        ))
                      )}
                    </tbody>
                  </table>
                </div>
              </div>
            </>
          )}
        </div>
        <div className="modal-footer">
          {canEdit && sheet && (
            <button className="btn btn-primary" disabled={saving} onClick={() => void handleSaveScores()}>
              {saving ? 'Đang lưu...' : 'Lưu điểm duyệt'}
            </button>
          )}
          <button className="btn" onClick={onClose}>Đóng</button>
        </div>
      </div>

      <FilePreviewModal
        open={Boolean(previewPath)}
        title={previewTitle}
        downloadPath={previewPath}
        onClose={() => setPreviewPath(null)}
      />
    </div>
  );
};
