import React, { useEffect, useMemo, useState } from 'react';
import { AlertDialog, DeleteConfirmDialog, DirtyConfirmDialog } from '../components/Dialogs';
import { apiRequest } from '../services/api';
import { TieuChi } from '../types';

const newChildForm = (parentMaTC: string): TieuChi => ({
  maTC: '',
  maTCCha: parentMaTC,
  maHienThi: '',
  tenTC: '',
  noiDung: '',
  loaiTieuChi: 'TieuChiCon',
  diemToiThieu: 0,
  diemToiDa: 2,
  yeuCauMinhChung: false,
  trangThai: true,
});

export const CtssvCriteriaScreen: React.FC<{
  setDirtyGuard: (isDirty: boolean, saveFn: () => Promise<boolean>) => void;
}> = ({ setDirtyGuard }) => {
  const [list, setList] = useState<TieuChi[]>([]);
  const [expanded, setExpanded] = useState<Record<string, boolean>>({});
  const [searchText, setSearchText] = useState('');
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [isNew, setIsNew] = useState(false);
  const [form, setForm] = useState<TieuChi>(newChildForm('TC_I'));
  const [snapshot, setSnapshot] = useState(JSON.stringify(newChildForm('TC_I')));
  const [deleteTarget, setDeleteTarget] = useState<TieuChi | null>(null);
  const [dirtyAction, setDirtyAction] = useState<(() => void) | null>(null);
  const [alert, setAlert] = useState<{ open: boolean; msg: string; tone: 'info' | 'success' | 'danger' }>({
    open: false, msg: '', tone: 'info',
  });

  const isDirty = useMemo(() => JSON.stringify(form) !== snapshot, [form, snapshot]);

  const loadList = async (keepId?: string | null) => {
    try {
      const data = await apiRequest<TieuChi[]>('/tieu-chi');
      setList(data);
      const exp: Record<string, boolean> = { ...expanded };
      data.filter((x) => !x.maTCCha).forEach((r) => {
        if (exp[r.maTC] === undefined) exp[r.maTC] = true;
      });
      setExpanded(exp);

      const pick = (keepId ? data.find((x) => x.maTC === keepId) : null)
        || data.find((x) => x.maHienThi === 'III.a.3' || x.maHienThi === '3.1')
        || data.find((x) => x.maTCCha)
        || data[0];
      if (pick) {
        setIsNew(false);
        setSelectedId(pick.maTC);
        setForm({ ...pick });
        setSnapshot(JSON.stringify(pick));
      }
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Lỗi tải khung tiêu chí.', tone: 'danger' });
    }
  };

  useEffect(() => {
    void loadList();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const roots = useMemo(
    () => list.filter((x) => !x.maTCCha).sort((a, b) => a.maHienThi.localeCompare(b.maHienThi)),
    [list]
  );

  const rootTotal = useMemo(
    () => roots.filter((r) => r.trangThai).reduce((sum, r) => sum + r.diemToiDa, 0),
    [roots]
  );

  const parentStats = useMemo(() => {
    const pid = form.maTCCha;
    if (!pid) return null;
    const parent = roots.find((r) => r.maTC === pid);
    if (!parent) return null;
    const subSum = list
      .filter((x) => x.maTCCha === pid && x.loaiTieuChi === 'TieuChiCon' && x.trangThai)
      .reduce((acc, x) => acc + x.diemToiDa, 0);
    return { parent, subSum };
  }, [form.maTCCha, list, roots]);

  const handleSave = async (): Promise<boolean> => {
    if (!form.maHienThi.trim() || !form.tenTC.trim()) {
      setAlert({ open: true, msg: 'Mã hiển thị và Tên tiêu chí không được để trống.', tone: 'danger' });
      return false;
    }
    if (form.diemToiThieu > form.diemToiDa) {
      setAlert({ open: true, msg: 'Điểm tối thiểu không được lớn hơn điểm tối đa (RBTV3).', tone: 'danger' });
      return false;
    }
    try {
      if (isNew) {
        const created = await apiRequest<TieuChi>('/tieu-chi', { method: 'POST', body: JSON.stringify(form) });
        await loadList(created.maTC);
        setAlert({ open: true, msg: `Đã thêm tiêu chí '${created.maHienThi}' thành công.`, tone: 'success' });
      } else {
        const updated = await apiRequest<TieuChi>(`/tieu-chi/${encodeURIComponent(form.maTC)}`, {
          method: 'PUT',
          body: JSON.stringify(form),
        });
        await loadList(updated.maTC);
        setAlert({ open: true, msg: `Đã cập nhật tiêu chí '${updated.maHienThi}' thành công.`, tone: 'success' });
      }
      return true;
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Lưu tiêu chí thất bại.', tone: 'danger' });
      return false;
    }
  };

  useEffect(() => {
    setDirtyGuard(isDirty, handleSave);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [isDirty, form, isNew]);

  const guardSwitch = (action: () => void) => {
    if (isDirty) setDirtyAction(() => action);
    else action();
  };

  const confirmDelete = async () => {
    if (!deleteTarget) return;
    try {
      await apiRequest(`/tieu-chi/${encodeURIComponent(deleteTarget.maTC)}`, { method: 'DELETE' });
      setDeleteTarget(null);
      await loadList(null);
      setAlert({ open: true, msg: `Đã xóa tiêu chí ${deleteTarget.maHienThi}.`, tone: 'success' });
    } catch (e) {
      setDeleteTarget(null);
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Không thể xóa tiêu chí.', tone: 'danger' });
    }
  };

  const normalizedSearch = searchText.trim().toLowerCase();
  const visibleTree = useMemo(() => {
    return roots
      .map((root) => {
        const allKids = list
          .filter((x) => x.maTCCha === root.maTC)
          .sort((a, b) => a.maHienThi.localeCompare(b.maHienThi));
        if (!normalizedSearch) return { root, kids: allKids };
        const rootMatch =
          root.maHienThi.toLowerCase().includes(normalizedSearch) ||
          root.tenTC.toLowerCase().includes(normalizedSearch);
        if (rootMatch) return { root, kids: allKids };
        const matchedKids = allKids.filter(
          (k) =>
            k.maHienThi.toLowerCase().includes(normalizedSearch) ||
            k.tenTC.toLowerCase().includes(normalizedSearch) ||
            (k.noiDung || '').toLowerCase().includes(normalizedSearch)
        );
        return { root, kids: matchedKids };
      })
      .filter((entry) => {
        if (!normalizedSearch) return true;
        return (
          entry.root.maHienThi.toLowerCase().includes(normalizedSearch) ||
          entry.root.tenTC.toLowerCase().includes(normalizedSearch) ||
          entry.kids.length > 0
        );
      });
  }, [roots, list, normalizedSearch]);

  const selectedObj = list.find((x) => x.maTC === selectedId) || null;

  return (
    <>
      <div className="hcmue-banner">
        <div>
          <h1>QUẢN LÝ KHUNG TIÊU CHUẨN &amp; TIÊU CHÍ ĐÁNH GIÁ (UC 2.14)</h1>
          <div className="subtitle">
            Cấu hình cây 5 mặt đánh giá, thang điểm tối đa, điểm thưởng/trừ và yêu cầu minh chứng (Tổng trần: {rootTotal} / 100đ – RBTV3)
          </div>
        </div>
        <div className="right-meta">Tổng điểm 5 mặt: {rootTotal} / 100đ</div>
      </div>

      <div className="app-body">
        <div className="split-right-wide">
          <div className="groupbox">
            <div className="groupbox-title">Cây thư mục 5 mặt đánh giá &amp; tiêu chí con ({list.length} mục)</div>
            <div style={{ display: 'flex', gap: 6, marginTop: 4, marginBottom: 8 }}>
              <input
                className="input"
                placeholder="Tìm nhanh theo mã (VD: II.c, V.c.4) hoặc từ khóa..."
                value={searchText}
                onChange={(e) => setSearchText(e.target.value)}
              />
              {searchText && (
                <button type="button" className="btn" onClick={() => setSearchText('')}>
                  Xóa
                </button>
              )}
            </div>
            <div className="tree-box">
              {visibleTree.length === 0 ? (
                <div className="muted" style={{ padding: 12, textAlign: 'center' }}>
                  Không tìm thấy tiêu chí phù hợp với "{searchText}".
                </div>
              ) : (
                visibleTree.map(({ root, kids }) => {
                  const isOpen = Boolean(normalizedSearch) || expanded[root.maTC] !== false;
                  return (
                    <div className="tree-root" key={root.maTC}>
                      <div
                        className={`tree-node tree-node-root ${!isNew && selectedId === root.maTC ? 'selected' : ''}`}
                        onClick={() =>
                          guardSwitch(() => {
                            setIsNew(false);
                            setSelectedId(root.maTC);
                            setForm({ ...root });
                            setSnapshot(JSON.stringify(root));
                          })
                        }
                      >
                        <button
                          type="button"
                          className="tree-toggle"
                          onClick={(e) => {
                            e.stopPropagation();
                            setExpanded((p) => ({ ...p, [root.maTC]: !isOpen }));
                          }}
                        >
                          {isOpen ? '−' : '+'}
                        </button>
                        <span className="tree-icon-folder" />
                        <span>
                          {root.maHienThi}. {root.tenTC} (Tối đa {root.diemToiDa}đ)
                        </span>
                      </div>
                      {isOpen && (
                        <div className="tree-children">
                          {kids.map((k) => (
                            <div
                              key={k.maTC}
                              className={`tree-node ${!isNew && selectedId === k.maTC ? 'selected' : ''}`}
                              onClick={() =>
                                guardSwitch(() => {
                                  setIsNew(false);
                                  setSelectedId(k.maTC);
                                  setForm({ ...k });
                                  setSnapshot(JSON.stringify(k));
                                })
                              }
                            >
                              <span className="tree-icon-leaf" />
                              <span>
                                {k.maHienThi} {k.tenTC} (
                                {k.loaiTieuChi === 'DiemTru' ? `${k.diemToiThieu} → ${k.diemToiDa}đ` : `0 → ${k.diemToiDa}đ`}
                                {k.loaiTieuChi === 'DiemThuong' ? ' – Điểm cộng' : ''}
                                {k.loaiTieuChi === 'DiemTru' ? ' – Điểm trừ' : ''}
                                {k.yeuCauMinhChung ? ' – MC' : ''}
                                {!k.trangThai ? ' – Ngưng' : ''})
                              </span>
                            </div>
                          ))}
                        </div>
                      )}
                    </div>
                  );
                })
              )}
            </div>
            <div className="action-group" style={{ marginTop: 10 }}>
              <button
                className="btn"
                onClick={() =>
                  guardSwitch(() => {
                    const defaultParent = form.maTCCha || form.maTC || roots[0]?.maTC || 'TC_I';
                    const f = newChildForm(defaultParent);
                    setIsNew(true);
                    setSelectedId(null);
                    setForm(f);
                    setSnapshot(JSON.stringify(f));
                  })
                }
              >
                + Thêm tiêu chí
              </button>
              <button
                className="btn btn-danger"
                disabled={!selectedObj || isNew || !selectedObj.maTCCha}
                onClick={() => selectedObj && setDeleteTarget(selectedObj)}
              >
                Xóa tiêu chí
              </button>
            </div>
          </div>

          <div className="groupbox">
            <div className="groupbox-title">
              {isNew ? 'Thêm mới tiêu chí' : `Cập nhật chi tiết tiêu chí [${form.maHienThi}]`}
            </div>

            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 10, marginTop: 4, marginBottom: 8 }}>
              <div>
                <label className="form-label">Mã hiển thị (*):</label>
                <input
                  className="input"
                  value={form.maHienThi}
                  placeholder="VD: 3.3 hoặc 1.T"
                  onChange={(e) => setForm((p) => ({ ...p, maHienThi: e.target.value }))}
                />
              </div>
              <div>
                <label className="form-label">Loại tiêu chí:</label>
                <select
                  className="select"
                  disabled={!isNew && !form.maTCCha}
                  value={form.loaiTieuChi}
                  onChange={(e) => {
                    const val = e.target.value as TieuChi['loaiTieuChi'];
                    setForm((p) => ({
                      ...p,
                      loaiTieuChi: val,
                      diemToiThieu: val === 'DiemTru' ? -5 : 0,
                      diemToiDa: val === 'DiemTru' ? 0 : Math.max(1, p.diemToiDa),
                    }));
                  }}
                >
                  {!isNew && !form.maTCCha && <option value="TieuChuanChinh">Tiêu chuẩn chính (Gốc)</option>}
                  <option value="TieuChiCon">Tiêu chí con</option>
                  <option value="DiemThuong">Điểm thưởng</option>
                  <option value="DiemTru">Điểm trừ</option>
                </select>
              </div>
            </div>

            {form.loaiTieuChi !== 'TieuChuanChinh' && (
              <div className="form-row">
                <label className="form-label">Tiêu chuẩn cha:</label>
                <select
                  className="select"
                  value={form.maTCCha || ''}
                  onChange={(e) => setForm((p) => ({ ...p, maTCCha: e.target.value }))}
                >
                  {roots.map((r) => (
                    <option key={r.maTC} value={r.maTC}>
                      {r.maHienThi}. {r.tenTC} ({r.diemToiDa}đ)
                    </option>
                  ))}
                </select>
              </div>
            )}

            <div className="form-row">
              <label className="form-label">Tên tiêu chí (*):</label>
              <input
                className="input"
                value={form.tenTC}
                onChange={(e) => setForm((p) => ({ ...p, tenTC: e.target.value }))}
              />
            </div>

            <div className="form-row form-row-top">
              <label className="form-label">Mô tả quy định:</label>
              <textarea
                className="textarea"
                rows={4}
                value={form.noiDung || ''}
                onChange={(e) => setForm((p) => ({ ...p, noiDung: e.target.value }))}
              />
            </div>

            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 10, marginBottom: 10 }}>
              <div>
                <label className="form-label">Điểm tối thiểu:</label>
                <input
                  type="number"
                  className="input"
                  step={0.5}
                  value={form.diemToiThieu}
                  onChange={(e) => setForm((p) => ({ ...p, diemToiThieu: Number(e.target.value) }))}
                />
              </div>
              <div>
                <label className="form-label">Điểm tối đa (*):</label>
                <input
                  type="number"
                  className="input"
                  step={0.5}
                  value={form.diemToiDa}
                  onChange={(e) => setForm((p) => ({ ...p, diemToiDa: Number(e.target.value) }))}
                />
              </div>
            </div>

            <div className="form-inline" style={{ marginBottom: 10, gap: 22 }}>
              <label style={{ display: 'flex', alignItems: 'center', gap: 6, cursor: 'pointer' }}>
                <input
                  type="checkbox"
                  checked={form.yeuCauMinhChung}
                  onChange={(e) => setForm((p) => ({ ...p, yeuCauMinhChung: e.target.checked }))}
                />
                <span>Bắt buộc đính kèm minh chứng</span>
              </label>
              <label style={{ display: 'flex', alignItems: 'center', gap: 6, cursor: 'pointer' }}>
                <input
                  type="checkbox"
                  checked={form.trangThai}
                  onChange={(e) => setForm((p) => ({ ...p, trangThai: e.target.checked }))}
                />
                <span>Đang áp dụng (TrangThai = 1)</span>
              </label>
            </div>

            <div className={rootTotal === 100 ? 'notice-success' : 'notice-danger'} style={{ marginBottom: 10 }}>
              {parentStats ? (
                <>
                  Kiểm tra RBTV3: Tổng điểm tiêu chí con Mặt {parentStats.parent.maHienThi} ={' '}
                  {parentStats.subSum} / {parentStats.parent.diemToiDa} điểm.{' '}
                </>
              ) : null}
              Tổng 5 mặt toàn khung = {rootTotal} / 100 điểm.
            </div>

            <div className="action-bar" style={{ justifyContent: 'flex-end' }}>
              <button
                className="btn"
                onClick={() => {
                  const base = JSON.parse(snapshot) as TieuChi;
                  setForm(base);
                }}
              >
                Hủy bỏ
              </button>
              <button className="btn btn-primary" onClick={() => void handleSave()}>
                {isNew ? 'Thêm tiêu chí' : 'Cập nhật'}
              </button>
            </div>
          </div>
        </div>
      </div>

      <DeleteConfirmDialog
        open={Boolean(deleteTarget)}
        title="Xác nhận xóa tiêu chí"
        message={`Bạn có chắc muốn xóa tiêu chí "${deleteTarget?.maHienThi} – ${deleteTarget?.tenTC}"?\nHệ thống sẽ chặn xóa nếu tiêu chí đã có dữ liệu phiếu/minh chứng tham chiếu.`}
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
