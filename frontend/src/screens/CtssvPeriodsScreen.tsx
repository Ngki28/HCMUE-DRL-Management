import React, { useEffect, useMemo, useState } from 'react';
import { AlertDialog, DeleteConfirmDialog, DirtyConfirmDialog } from '../components/Dialogs';
import { useAuth } from '../context/AuthContext';
import { apiRequest, formatDateVN, labelTrangThaiDot, toDateInputValue } from '../services/api';
import { DotDanhGia } from '../types';

interface PeriodForm {
  maDot: string;
  tenDot: string;
  hocKy: number;
  namHoc: string;
  ngayBatDau: string;
  ngayKetThuc: string;
  hanKhieuNai: string;
  trangThai: DotDanhGia['trangThai'];
}

const emptyForm = (): PeriodForm => ({
  maDot: '',
  tenDot: '',
  hocKy: 2,
  namHoc: '2026-2027',
  ngayBatDau: '2027-05-15',
  ngayKetThuc: '2027-06-05',
  hanKhieuNai: '2027-06-20',
  trangThai: 'ChuaMo',
});

const toForm = (d: DotDanhGia): PeriodForm => ({
  maDot: d.maDot,
  tenDot: d.tenDot,
  hocKy: d.hocKy,
  namHoc: d.namHoc,
  ngayBatDau: toDateInputValue(d.ngayBatDau),
  ngayKetThuc: toDateInputValue(d.ngayKetThuc),
  hanKhieuNai: toDateInputValue(d.hanKhieuNai),
  trangThai: d.trangThai,
});

export const CtssvPeriodsScreen: React.FC<{
  setDirtyGuard: (isDirty: boolean, saveFn: () => Promise<boolean>) => void;
}> = ({ setDirtyGuard }) => {
  const { user } = useAuth();
  const [list, setList] = useState<DotDanhGia[]>([]);
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [isNew, setIsNew] = useState(false);
  const [form, setForm] = useState<PeriodForm>(emptyForm());
  const [snapshot, setSnapshot] = useState<string>(JSON.stringify(emptyForm()));
  const [deleteTarget, setDeleteTarget] = useState<DotDanhGia | null>(null);
  const [dirtyAction, setDirtyAction] = useState<(() => void) | null>(null);
  const [alert, setAlert] = useState<{ open: boolean; msg: string; tone: 'info' | 'success' | 'danger' }>({
    open: false, msg: '', tone: 'info',
  });

  const isDirty = useMemo(() => JSON.stringify(form) !== snapshot, [form, snapshot]);

  const loadList = async (keepId?: string | null) => {
    try {
      const data = await apiRequest<DotDanhGia[]>('/dot-danh-gia');
      setList(data);
      const target = (keepId ? data.find((d) => d.maDot === keepId) : null)
        || (selectedId ? data.find((d) => d.maDot === selectedId) : null)
        || data[0];
      if (target) {
        setSelectedId(target.maDot);
        setIsNew(false);
        const f = toForm(target);
        setForm(f);
        setSnapshot(JSON.stringify(f));
      }
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Lỗi tải danh sách đợt.', tone: 'danger' });
    }
  };

  useEffect(() => {
    void loadList();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const validateClient = (): string | null => {
    if (!form.maDot.trim()) return 'Mã đợt không được để trống.';
    if (!form.tenDot.trim()) return 'Tên đợt không được để trống.';
    if (!form.namHoc.trim()) return 'Năm học không được để trống.';
    if (!form.ngayBatDau || !form.ngayKetThuc || !form.hanKhieuNai) return 'Vui lòng nhập đầy đủ các mốc thời gian.';
    if (!(form.ngayBatDau < form.ngayKetThuc && form.ngayKetThuc < form.hanKhieuNai)) {
      return 'Mốc thời gian không hợp lệ: bắt buộc Ngày bắt đầu < Ngày kết thúc < Hạn khiếu nại (RBTV1).';
    }
    return null;
  };

  const handleSave = async (): Promise<boolean> => {
    const err = validateClient();
    if (err) {
      setAlert({ open: true, msg: err, tone: 'danger' });
      return false;
    }
    try {
      const payload = {
        maDot: form.maDot.trim().toUpperCase(),
        tenDot: form.tenDot.trim(),
        hocKy: Number(form.hocKy),
        namHoc: form.namHoc.trim(),
        ngayBatDau: `${form.ngayBatDau}T00:00:00`,
        ngayKetThuc: `${form.ngayKetThuc}T23:59:59`,
        hanKhieuNai: `${form.hanKhieuNai}T23:59:59`,
        trangThai: form.trangThai,
      };
      if (isNew) {
        const created = await apiRequest<DotDanhGia>('/dot-danh-gia', { method: 'POST', body: JSON.stringify(payload) });
        await loadList(created.maDot);
        setAlert({ open: true, msg: `Đã thêm mới đợt đánh giá ${created.maDot}.`, tone: 'success' });
      } else {
        const updated = await apiRequest<DotDanhGia>(`/dot-danh-gia/${encodeURIComponent(form.maDot)}`, {
          method: 'PUT',
          body: JSON.stringify(payload),
        });
        await loadList(updated.maDot);
        setAlert({ open: true, msg: `Đã cập nhật cấu hình đợt ${updated.maDot}.`, tone: 'success' });
      }
      return true;
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Lưu cấu hình đợt thất bại.', tone: 'danger' });
      return false;
    }
  };

  useEffect(() => {
    setDirtyGuard(isDirty, handleSave);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [isDirty, form, isNew]);

  const guardSwitch = (action: () => void) => {
    if (isDirty) {
      setDirtyAction(() => action);
    } else {
      action();
    }
  };

  const handleOpenDot = async () => {
    if (!selectedId || isNew) return;
    try {
      await apiRequest(`/dot-danh-gia/${encodeURIComponent(selectedId)}/mo-dot`, { method: 'POST' });
      await loadList(selectedId);
      setAlert({ open: true, msg: `Đã mở đợt đánh giá ${selectedId}.`, tone: 'success' });
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Không thể mở đợt.', tone: 'danger' });
    }
  };

  const handleLockDot = async () => {
    if (!selectedId || isNew) return;
    try {
      await apiRequest(`/dot-danh-gia/${encodeURIComponent(selectedId)}/khoa-dot`, { method: 'POST' });
      await loadList(selectedId);
      setAlert({ open: true, msg: `Đã khóa sổ đợt đánh giá ${selectedId} (RBTV7).`, tone: 'success' });
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Không thể khóa sổ đợt.', tone: 'danger' });
    }
  };

  const confirmDelete = async () => {
    if (!deleteTarget) return;
    try {
      await apiRequest(`/dot-danh-gia/${encodeURIComponent(deleteTarget.maDot)}`, { method: 'DELETE' });
      setDeleteTarget(null);
      await loadList(null);
      setAlert({ open: true, msg: `Đã xóa đợt ${deleteTarget.maDot}.`, tone: 'success' });
    } catch (e) {
      setDeleteTarget(null);
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Không thể xóa đợt.', tone: 'danger' });
    }
  };

  const selectedObj = list.find((d) => d.maDot === selectedId) || null;

  return (
    <>
      <div className="hcmue-banner">
        <div>
          <h1>QUẢN LÝ CÁC ĐỢT ĐÁNH GIÁ ĐIỂM RÈN LUYỆN (UC 2.13)</h1>
          <div className="subtitle">
            Chuyên viên Phòng CTHSSV: {user?.hoTen} | Cấu hình lịch mở/đóng đợt và hạn khiếu nại (RBTV1)
          </div>
        </div>
        <div className="right-meta">Năm học 2026-2027</div>
      </div>

      <div className="app-body">
        <div className="split-left-wide">
          <div className="groupbox">
            <div className="groupbox-title">Danh sách các đợt đánh giá trong hệ thống</div>
            <div className="action-group" style={{ marginTop: 4, marginBottom: 8 }}>
              <button
                className="btn"
                onClick={() =>
                  guardSwitch(() => {
                    setIsNew(true);
                    setSelectedId(null);
                    const f = emptyForm();
                    setForm(f);
                    setSnapshot(JSON.stringify(f));
                  })
                }
              >
                + Thêm đợt mới
              </button>
              <button className="btn" disabled={!selectedId || isNew} onClick={() => void handleOpenDot()}>
                Mở đợt
              </button>
              <button className="btn" disabled={!selectedId || isNew} onClick={() => void handleLockDot()}>
                Khóa sổ đợt
              </button>
              <button
                className="btn btn-danger"
                disabled={!selectedObj || isNew}
                onClick={() => selectedObj && setDeleteTarget(selectedObj)}
              >
                Xóa đợt
              </button>
            </div>

            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th style={{ width: 82 }}>Mã đợt</th>
                    <th>Tên đợt đánh giá</th>
                    <th style={{ width: 132 }}>Thời gian nộp</th>
                    <th style={{ width: 85 }}>Hạn KN</th>
                    <th style={{ width: 96 }}>Trạng thái</th>
                  </tr>
                </thead>
                <tbody>
                  {list.map((d) => (
                    <tr
                      key={d.maDot}
                      className={`clickable ${!isNew && d.maDot === selectedId ? 'selected' : ''}`}
                      onClick={() =>
                        guardSwitch(() => {
                          setIsNew(false);
                          setSelectedId(d.maDot);
                          const f = toForm(d);
                          setForm(f);
                          setSnapshot(JSON.stringify(f));
                        })
                      }
                    >
                      <td className="td-center">{d.maDot}</td>
                      <td>{d.tenDot}</td>
                      <td className="td-center">
                        {formatDateVN(d.ngayBatDau).slice(0, 5)} – {formatDateVN(d.ngayKetThuc)}
                      </td>
                      <td className="td-center">{formatDateVN(d.hanKhieuNai)}</td>
                      <td className="td-center">
                        <span className={
                          d.trangThai === 'DangMo' ? 'status-ok'
                            : d.trangThai === 'DangPhucKhao' ? 'status-info'
                            : 'status-muted'
                        }>
                          {labelTrangThaiDot(d.trangThai)}
                        </span>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>

          <div className="groupbox">
            <div className="groupbox-title">
              {isNew ? 'Thêm mới đợt đánh giá' : `Thông tin cấu hình đợt đánh giá #${form.maDot}`}
            </div>

            <div className="form-row" style={{ marginTop: 4 }}>
              <label className="form-label">Mã đợt (*):</label>
              <input
                className="input"
                disabled={!isNew}
                value={form.maDot}
                placeholder="VD: DOT262"
                onChange={(e) => setForm((p) => ({ ...p, maDot: e.target.value }))}
              />
            </div>
            <div className="form-row">
              <label className="form-label">Tên đợt (*):</label>
              <input
                className="input"
                value={form.tenDot}
                onChange={(e) => setForm((p) => ({ ...p, tenDot: e.target.value }))}
              />
            </div>
            <div className="form-row">
              <label className="form-label">Học kỳ (*):</label>
              <select
                className="select"
                value={form.hocKy}
                onChange={(e) => setForm((p) => ({ ...p, hocKy: Number(e.target.value) }))}
              >
                <option value={1}>Học kỳ 1</option>
                <option value={2}>Học kỳ 2</option>
                <option value={3}>Học kỳ Hè (3)</option>
              </select>
            </div>
            <div className="form-row">
              <label className="form-label">Năm học (*):</label>
              <input
                className="input"
                value={form.namHoc}
                placeholder="2026-2027"
                onChange={(e) => setForm((p) => ({ ...p, namHoc: e.target.value }))}
              />
            </div>
            <div className="form-row">
              <label className="form-label">Ngày bắt đầu (*):</label>
              <input
                type="date"
                className="input"
                value={form.ngayBatDau}
                onChange={(e) => setForm((p) => ({ ...p, ngayBatDau: e.target.value }))}
              />
            </div>
            <div className="form-row">
              <label className="form-label">Ngày kết thúc (*):</label>
              <input
                type="date"
                className="input"
                value={form.ngayKetThuc}
                onChange={(e) => setForm((p) => ({ ...p, ngayKetThuc: e.target.value }))}
              />
            </div>
            <div className="form-row">
              <label className="form-label">Hạn khiếu nại (*):</label>
              <input
                type="date"
                className="input"
                value={form.hanKhieuNai}
                onChange={(e) => setForm((p) => ({ ...p, hanKhieuNai: e.target.value }))}
              />
            </div>
            <div className="form-row">
              <label className="form-label">Trạng thái:</label>
              <select
                className="select"
                value={form.trangThai}
                onChange={(e) => setForm((p) => ({ ...p, trangThai: e.target.value as DotDanhGia['trangThai'] }))}
              >
                <option value="ChuaMo">Chưa mở (ChuaMo)</option>
                <option value="DangMo">Đang mở (DangMo)</option>
                <option value="DangXetDuyet">Đang xét duyệt (DangXetDuyet)</option>
                <option value="DangPhucKhao">Đang phúc khảo (DangPhucKhao)</option>
                <option value="DaKhoaSo">Đã khóa sổ (DaKhoaSo)</option>
              </select>
            </div>

            <div className="notice-box" style={{ marginBottom: 10 }}>
              Ràng buộc RBTV1: Ngày bắt đầu &lt; Ngày kết thúc &lt; Hạn khiếu nại và không trùng lặp cặp (Học kỳ, Năm học).
            </div>

            <div className="action-bar" style={{ justifyContent: 'flex-end' }}>
              <button
                className="btn"
                onClick={() => {
                  const base = isNew ? emptyForm() : selectedObj ? toForm(selectedObj) : emptyForm();
                  setForm(base);
                  setSnapshot(JSON.stringify(base));
                }}
              >
                Hủy bỏ
              </button>
              <button className="btn btn-primary" onClick={() => void handleSave()}>
                Lưu cấu hình
              </button>
            </div>
          </div>
        </div>
      </div>

      <DeleteConfirmDialog
        open={Boolean(deleteTarget)}
        title="Xác nhận xóa đợt đánh giá"
        message={`Bạn có chắc muốn xóa đợt "${deleteTarget?.maDot} – ${deleteTarget?.tenDot}"?\nLưu ý: Hệ thống sẽ chặn xóa nếu đợt đã phát sinh phiếu đánh giá (UC 2.13).`}
        onConfirm={() => void confirmDelete()}
        onCancel={() => setDeleteTarget(null)}
      />

      <DirtyConfirmDialog
        open={Boolean(dirtyAction)}
        onSave={async () => {
          const act = dirtyAction;
          setDirtyAction(null);
          const ok = await handleSave();
          if (ok) act?.();
        }}
        onDiscard={() => {
          const act = dirtyAction;
          setDirtyAction(null);
          act?.();
        }}
        onCancel={() => setDirtyAction(null)}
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
