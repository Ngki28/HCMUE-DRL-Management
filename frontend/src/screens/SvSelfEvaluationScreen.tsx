import React, { useEffect, useMemo, useState } from 'react';
import { AlertDialog, DirtyConfirmDialog } from '../components/Dialogs';
import { useAuth } from '../context/AuthContext';
import {
  apiRequest,
  formatDateVN,
  labelTrangThaiDot,
  labelTrangThaiPhieu,
  rankClass,
  rankFromScore,
} from '../services/api';
import { DotDanhGia, PhieuDanhGia, TieuChi } from '../types';
import { getRubricControl, getSubgroupKey, SUBGROUP_TITLES } from '../utils/rubricControls';

export const SvSelfEvaluationScreen: React.FC<{
  onOpenEvidence: (maTC?: string) => void;
  setDirtyGuard: (isDirty: boolean, saveFn: () => Promise<boolean>) => void;
}> = ({ onOpenEvidence, setDirtyGuard }) => {
  const { user, activePeriodId, setActivePeriodId } = useAuth();
  const [periods, setPeriods] = useState<DotDanhGia[]>([]);
  const [criteria, setCriteria] = useState<TieuChi[]>([]);
  const [sheet, setSheet] = useState<PhieuDanhGia | null>(null);
  const [scores, setScores] = useState<Record<string, number>>({});
  const [scoreDrafts, setScoreDrafts] = useState<Record<string, string>>({});
  const [origScores, setOrigScores] = useState<Record<string, number>>({});
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [collapsed, setCollapsed] = useState<Record<string, boolean>>({});
  const [dirtyDialog, setDirtyDialog] = useState<{ open: boolean; nextPeriod: string | null }>({
    open: false,
    nextPeriod: null,
  });
  const [alert, setAlert] = useState<{ open: boolean; msg: string; tone: 'info' | 'success' | 'danger' | 'warning' }>({
    open: false,
    msg: '',
    tone: 'info',
  });

  const isDirty = useMemo(() => {
    const keys = Object.keys(scores);
    return keys.some((k) => scores[k] !== origScores[k]);
  }, [scores, origScores]);

  const loadData = async (maDot: string) => {
    setLoading(true);
    try {
      const [tcList, p] = await Promise.all([
        apiRequest<TieuChi[]>('/tieu-chi?onlyActive=true'),
        apiRequest<PhieuDanhGia>(`/phieu-danh-gia/ca-nhan?maDot=${encodeURIComponent(maDot)}`),
      ]);
      setCriteria(tcList);
      setSheet(p);
      const map: Record<string, number> = {};
      const draftMap: Record<string, string> = {};
      (p.chiTiet || []).forEach((ct) => {
        map[ct.maTC] = ct.diemSVTuCham;
        draftMap[ct.maTC] = String(ct.diemSVTuCham);
      });
      setScores(map);
      setScoreDrafts(draftMap);
      setOrigScores(map);
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Lỗi tải phiếu đánh giá.', tone: 'danger' });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    apiRequest<DotDanhGia[]>('/dot-danh-gia')
      .then((list) => {
        setPeriods(list);
        const preferred =
          list.find((d) => d.maDot === activePeriodId)?.maDot ||
          list.find((d) => d.trangThai === 'DangMo')?.maDot ||
          list[0]?.maDot;
        if (preferred) {
          setActivePeriodId(preferred);
          void loadData(preferred);
        }
      })
      .catch((e) => setAlert({ open: true, msg: e instanceof Error ? e.message : 'Lỗi tải đợt.', tone: 'danger' }));
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const roots = useMemo(
    () => criteria.filter((c) => !c.maTCCha).sort((a, b) => a.maHienThi.localeCompare(b.maHienThi)),
    [criteria]
  );

  const calc = useMemo(() => {
    const byRoot: Record<string, number> = {};
    let total = 0;
    for (const root of roots) {
      const kids = criteria.filter((c) => c.maTCCha === root.maTC);
      let s = 0;
      for (const k of kids) {
        const val = scores[k.maTC] ?? 0;
        const clamped = Math.max(k.diemToiThieu, Math.min(k.diemToiDa, Number.isNaN(val) ? 0 : val));
        s += clamped;
      }
      const clampedCat = Math.max(0, Math.min(root.diemToiDa, Math.round(s * 100) / 100));
      byRoot[root.maTC] = clampedCat;
      total += clampedCat;
    }
    const finalTotal = Math.max(0, Math.min(100, Math.round(total * 100) / 100));
    return { byRoot, total: finalTotal, rank: rankFromScore(finalTotal) };
  }, [criteria, roots, scores]);

  const handleSave = async (submit: boolean): Promise<boolean> => {
    if (!sheet) return false;
    setSaving(true);
    try {
      const items = Object.entries(scores).map(([maTC, diem]) => ({ maTC, diem }));
      const updated = await apiRequest<PhieuDanhGia>('/phieu-danh-gia/ca-nhan/luu', {
        method: 'POST',
        body: JSON.stringify({ maDot: sheet.maDot, submit, items }),
      });
      setSheet(updated);
      const map: Record<string, number> = {};
      const draftMap: Record<string, string> = {};
      (updated.chiTiet || []).forEach((ct) => {
        map[ct.maTC] = ct.diemSVTuCham;
        draftMap[ct.maTC] = String(ct.diemSVTuCham);
      });
      setScores(map);
      setScoreDrafts(draftMap);
      setOrigScores(map);
      setAlert({
        open: true,
        msg: submit
          ? `Đã nộp phiếu đánh giá thành công! Tổng điểm tự chấm: ${updated.diemSVTuCham}/100 (${rankFromScore(updated.diemSVTuCham)}).`
          : `Đã lưu tạm phiếu đánh giá. Tổng điểm tạm tính: ${updated.diemSVTuCham}/100.`,
        tone: 'success',
      });
      return true;
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Lỗi lưu phiếu.', tone: 'danger' });
      return false;
    } finally {
      setSaving(false);
    }
  };

  useEffect(() => {
    setDirtyGuard(isDirty, () => handleSave(false));
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [isDirty, scores, sheet?.maDot]);

  const setDirectScore = (tc: TieuChi, val: number) => {
    const clamped = Math.max(tc.diemToiThieu, Math.min(tc.diemToiDa, Number.isNaN(val) ? 0 : val));
    setScores((prev) => ({ ...prev, [tc.maTC]: clamped }));
    setScoreDrafts((prev) => ({ ...prev, [tc.maTC]: String(clamped) }));
  };

  const handleScoreChange = (tc: TieuChi, raw: string) => {
    setScoreDrafts((prev) => ({ ...prev, [tc.maTC]: raw }));
    if (raw === '' || raw === '-') {
      setScores((prev) => ({ ...prev, [tc.maTC]: 0 }));
      return;
    }
    const parsed = Number(raw);
    if (Number.isNaN(parsed)) return;
    // UC 2.6: Auto-clamp to [DiemToiThieu, DiemToiDa]
    const clamped = Math.max(tc.diemToiThieu, Math.min(tc.diemToiDa, parsed));
    setScores((prev) => ({ ...prev, [tc.maTC]: clamped }));
  };

  const handleScoreBlur = (tc: TieuChi) => {
    const val = scores[tc.maTC] ?? 0;
    const clamped = Math.max(tc.diemToiThieu, Math.min(tc.diemToiDa, Number.isNaN(val) ? 0 : val));
    setScores((prev) => ({ ...prev, [tc.maTC]: clamped }));
    setScoreDrafts((prev) => ({ ...prev, [tc.maTC]: String(clamped) }));
  };

  const handlePeriodSelect = (nextMaDot: string) => {
    if (isDirty) {
      setDirtyDialog({ open: true, nextPeriod: nextMaDot });
      return;
    }
    setActivePeriodId(nextMaDot);
    void loadData(nextMaDot);
  };

  const evidenceCountFor = (maTC: string) =>
    (sheet?.minhChung || []).filter((m) => m.maTC === maTC);

  const allCollapsed = roots.length > 0 && roots.every((r) => Boolean(collapsed[r.maTC]));
  const toggleAllCategories = () => {
    const next: Record<string, boolean> = {};
    roots.forEach((r) => {
      next[r.maTC] = !allCollapsed;
    });
    setCollapsed(next);
  };
  const toggleCategory = (maTC: string) =>
    setCollapsed((prev) => ({ ...prev, [maTC]: !prev[maTC] }));

  const formatScoreRange = (tc: TieuChi) => `${tc.diemToiThieu} → ${tc.diemToiDa}`;

  const canEdit = Boolean(sheet?.coTheChinhSuaSV);

  return (
    <>
      <div className="hcmue-banner">
        <div>
          <h1>PHIẾU TỰ ĐÁNH GIÁ KẾT QUẢ RÈN LUYỆN (UC 2.6 &amp; UC 2.17)</h1>
          <div className="subtitle">
            Sinh viên: {user?.hoTen} | MSSV: {user?.maSV} | Lớp: {sheet?.lop || user?.lop || '-'} | {sheet?.khoa || user?.donVi}
          </div>
        </div>
        <div className="right-meta">
          <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
            <span>Đợt:</span>
            <select
              className="select"
              style={{ width: 210, fontWeight: 600 }}
              value={activePeriodId}
              onChange={(e) => handlePeriodSelect(e.target.value)}
            >
              {periods.map((d) => (
                <option key={d.maDot} value={d.maDot}>
                  HK{d.hocKy} ({d.namHoc}) – {labelTrangThaiDot(d.trangThai)}
                </option>
              ))}
            </select>
          </div>
        </div>
      </div>

      <div className="app-body">
        <div className="action-bar">
          <div className="meta-line">
            Trạng thái phiếu: <strong>{labelTrangThaiPhieu(sheet?.trangThai)}</strong> | Hạn nộp:{' '}
            <strong>{formatDateVN(sheet?.ngayKetThuc)}</strong> | Quy tắc: Tự động cộng &amp; chặn trần theo từng mặt (RBTV4, RBTV5)
          </div>
          <div className="action-group">
            <button
              type="button"
              className="btn"
              disabled={roots.length === 0}
              onClick={toggleAllCategories}
            >
              {allCollapsed ? 'Mở rộng tất cả' : 'Thu gọn tất cả'}
            </button>
            <button
              className="btn"
              onClick={() => onOpenEvidence()}
              disabled={!sheet}
            >
              Quản lý minh chứng ({sheet?.minhChung?.length || 0})
            </button>
          </div>
        </div>

        {sheet && !canEdit && sheet.lyDoKhoaSV && (
          <div className="notice-warning">
            <strong>Chế độ chỉ đọc:</strong> {sheet.lyDoKhoaSV}
          </div>
        )}

        {loading ? (
          <div className="notice-box">Đang tải khung tiêu chí và phiếu đánh giá...</div>
        ) : (
          <div className="table-wrap">
            <table className="data-table scoring-table">
              <thead>
                <tr>
                  <th style={{ width: 72 }}>Mã TC</th>
                  <th className="td-left">Nội dung tiêu chuẩn / tiêu chí đánh giá (5 mặt – {criteria.filter((c) => Boolean(c.maTCCha)).length} mục – 100đ)</th>
                  <th style={{ width: 92 }}>Khung điểm</th>
                  <th style={{ width: 98 }}>SV tự chấm</th>
                  <th style={{ width: 140 }}>Minh chứng</th>
                  <th style={{ width: 82 }}>Lớp duyệt</th>
                  <th style={{ width: 72 }}>CVHT</th>
                </tr>
              </thead>
              <tbody>
                {roots.map((root) => {
                  const kids = criteria
                    .filter((c) => c.maTCCha === root.maTC)
                    .sort((a, b) => a.maHienThi.localeCompare(b.maHienThi));
                  const isCollapsed = Boolean(collapsed[root.maTC]);
                  const filledCount = kids.filter((k) => (scores[k.maTC] ?? 0) !== 0).length;
                  return (
                    <React.Fragment key={root.maTC}>
                      <tr className="row-category clickable" onClick={() => toggleCategory(root.maTC)}>
                        <td className="td-center">{root.maHienThi}</td>
                        <td>
                          <button
                            type="button"
                            className="category-toggle"
                            onClick={(e) => {
                              e.stopPropagation();
                              toggleCategory(root.maTC);
                            }}
                          >
                            <span className="category-chevron">{isCollapsed ? '▸' : '▾'}</span>
                            <span>
                              {root.tenTC}{' '}
                              <span className="status-muted" style={{ fontWeight: 500, fontSize: 12 }}>
                                ({filledCount}/{kids.length} mục đã chấm)
                              </span>
                            </span>
                          </button>
                        </td>
                        <td className="td-center">0 → {root.diemToiDa}</td>
                        <td className="td-center">{calc.byRoot[root.maTC] ?? 0}</td>
                        <td className="td-center">-</td>
                        <td className="td-center">-</td>
                        <td className="td-center">-</td>
                      </tr>
                      {!isCollapsed && (() => {
                        const groups: { key: string | null; items: TieuChi[] }[] = [];
                        for (const k of kids) {
                          const subKey = getSubgroupKey(k.maHienThi);
                          const effectiveKey = subKey && SUBGROUP_TITLES[subKey] ? subKey : null;
                          const last = groups[groups.length - 1];
                          if (!last || last.key !== effectiveKey) {
                            groups.push({ key: effectiveKey, items: [k] });
                          } else {
                            last.items.push(k);
                          }
                        }

                        return groups.map((group, gIdx) => {
                          const subSvSum = Math.round(
                            group.items.reduce((acc, item) => acc + (scores[item.maTC] ?? 0), 0) * 100
                          ) / 100;
                          const lopVals = group.items
                            .map((item) => sheet?.chiTiet?.find((d) => d.maTC === item.maTC)?.diemLopDuyet)
                            .filter((v): v is number => v != null);
                          const cvhtVals = group.items
                            .map((item) => sheet?.chiTiet?.find((d) => d.maTC === item.maTC)?.diemCVHTDuyet)
                            .filter((v): v is number => v != null);
                          const subLopSum = lopVals.length > 0
                            ? Math.round(lopVals.reduce((acc, v) => acc + v, 0) * 100) / 100
                            : null;
                          const subCvhtSum = cvhtVals.length > 0
                            ? Math.round(cvhtVals.reduce((acc, v) => acc + v, 0) * 100) / 100
                            : null;

                          return (
                            <React.Fragment key={`${root.maTC}-${group.key ?? 'other'}-${gIdx}`}>
                              {group.key && (
                                <tr className="row-subgroup">
                                  <td className="td-center">{group.key}</td>
                                  <td>{SUBGROUP_TITLES[group.key]}</td>
                                  <td className="td-center">-</td>
                                  <td className="td-center">{subSvSum}</td>
                                  <td className="td-center">-</td>
                                  <td className="td-center">{subLopSum ?? '-'}</td>
                                  <td className="td-center">{subCvhtSum ?? '-'}</td>
                                </tr>
                              )}
                              {group.items.map((k) => {
                                const ct = sheet?.chiTiet?.find((d) => d.maTC === k.maTC);
                                const mcs = evidenceCountFor(k.maTC);
                                const validCount = mcs.filter((m) => m.trangThaiKiemTra === 'HopLe').length;
                                const currentVal = scores[k.maTC] ?? 0;
                                const control = getRubricControl(k, currentVal);
                                return (
                                  <tr key={k.maTC}>
                                    <td className="td-center">{k.maHienThi}</td>
                                    <td>
                                      <div>
                                        {k.tenTC}
                                        {k.loaiTieuChi === 'DiemThuong' && <span className="status-ok pill-gap">Điểm cộng</span>}
                                        {k.loaiTieuChi === 'DiemTru' && <span className="status-danger pill-gap">Điểm trừ</span>}
                                      </div>
                                      {k.noiDung && <div className="criterion-hint">{k.noiDung}</div>}
                                      {control.kind === 'radio' && (
                                        <div className="hcmue-radio-group" role="radiogroup" aria-label={k.tenTC}>
                                          {control.options.map((opt) => {
                                            const checked = currentVal === opt.value;
                                            return (
                                              <label
                                                key={opt.value}
                                                className={`hcmue-radio-option${checked ? ' selected' : ''}${!canEdit ? ' disabled' : ''}`}
                                              >
                                                <input
                                                  type="radio"
                                                  name={`radio-${k.maTC}`}
                                                  value={opt.value}
                                                  checked={checked}
                                                  disabled={!canEdit}
                                                  onChange={() => setDirectScore(k, opt.value)}
                                                />
                                                <span>{opt.label}</span>
                                              </label>
                                            );
                                          })}
                                        </div>
                                      )}
                                    </td>
                                    <td className="td-center">{formatScoreRange(k)}</td>
                                    <td className="td-center">
                                      {control.kind === 'checkbox' ? (
                                        <input
                                          type="checkbox"
                                          className={
                                            control.fixedScore < 0
                                              ? 'hcmue-checkbox hcmue-checkbox-penalty'
                                              : 'hcmue-checkbox'
                                          }
                                          checked={currentVal === control.fixedScore}
                                          disabled={!canEdit}
                                          onChange={(e) => setDirectScore(k, e.target.checked ? control.fixedScore : 0)}
                                          aria-label={`Chọn mục ${k.maHienThi}: ${k.tenTC} (${control.fixedScore} điểm)`}
                                        />
                                      ) : control.kind === 'radio' ? (
                                        <span className="score-pill">{currentVal}</span>
                                      ) : (
                                        <input
                                          type="number"
                                          className="input input-score"
                                          min={k.diemToiThieu}
                                          max={k.diemToiDa}
                                          step={0.5}
                                          disabled={!canEdit}
                                          value={scoreDrafts[k.maTC] ?? String(currentVal)}
                                          onChange={(e) => handleScoreChange(k, e.target.value)}
                                          onBlur={() => handleScoreBlur(k)}
                                        />
                                      )}
                                    </td>
                                    <td className="td-center">
                                      {!k.yeuCauMinhChung ? (
                                        <span className="status-muted">Không bắt buộc</span>
                                      ) : mcs.length === 0 ? (
                                        <button className="btn-link" onClick={() => onOpenEvidence(k.maTC)}>
                                          + Tải tệp
                                        </button>
                                      ) : (
                                        <button className="btn-link" onClick={() => onOpenEvidence(k.maTC)}>
                                          {mcs.length} tệp{' '}
                                          {validCount === mcs.length ? '(Hợp lệ)' : '[Sửa]'}
                                        </button>
                                      )}
                                    </td>
                                    <td className="td-center">{ct?.diemLopDuyet ?? '-'}</td>
                                    <td className="td-center">{ct?.diemCVHTDuyet ?? '-'}</td>
                                  </tr>
                                );
                              })}
                            </React.Fragment>
                          );
                        });
                      })()}
                    </React.Fragment>
                  );
                })}
                <tr className="row-total">
                  <td className="td-center">-</td>
                  <td>Tổng điểm đánh giá</td>
                  <td className="td-center">0 → 100</td>
                  <td className="td-center">{calc.total}</td>
                  <td className="td-center">-</td>
                  <td className="td-center">{sheet?.diemLopDuyet ?? '-'}</td>
                  <td className="td-center">{sheet?.diemCVHTDuyet ?? '-'}</td>
                </tr>
                <tr className="row-total">
                  <td className="td-center">-</td>
                  <td>Xếp loại</td>
                  <td className="td-center">-</td>
                  <td className="td-center">{calc.rank}</td>
                  <td className="td-center">-</td>
                  <td className="td-center">{sheet?.diemLopDuyet != null ? rankFromScore(sheet.diemLopDuyet) : '-'}</td>
                  <td className="td-center">{sheet?.diemCVHTDuyet != null ? rankFromScore(sheet.diemCVHTDuyet) : '-'}</td>
                </tr>
              </tbody>
            </table>
          </div>
        )}

        <div className="summary-bar">
          <span>Tổng điểm tự chấm: {calc.total} / 100</span>
          <span className={
            calc.rank === 'Xuất sắc' ? 'rank-text-xs'
              : calc.rank === 'Tốt' ? 'rank-text-tot'
              : calc.rank === 'Khá' ? 'rank-text-kha'
              : calc.rank === 'Trung bình' ? 'rank-text-tb'
              : calc.rank === 'Yếu' ? 'rank-text-yeu'
              : 'rank-text-kem'
          }>
            Xếp loại tạm tính: {calc.rank.toUpperCase()}
          </span>
          <span>Minh chứng: {sheet?.minhChung?.length || 0} tệp</span>
          {sheet?.diemTruongDuyet != null && (
            <span className={rankClass(sheet.xepLoai)} style={{ color: '#A6DBFF' }}>
              Điểm chính thức: {sheet.diemTruongDuyet} ({sheet.xepLoai})
            </span>
          )}
        </div>

        <div className="action-bar" style={{ justifyContent: 'flex-end' }}>
          <button
            className="btn"
            style={{ minWidth: 140 }}
            disabled={!canEdit || saving}
            onClick={() => void handleSave(false)}
          >
            Lưu tạm phiếu
          </button>
          <button
            className="btn btn-primary"
            style={{ minWidth: 165 }}
            disabled={!canEdit || saving}
            onClick={() => void handleSave(true)}
          >
            Nộp phiếu đánh giá
          </button>
        </div>
      </div>

      <DirtyConfirmDialog
        open={dirtyDialog.open}
        onSave={async () => {
          const next = dirtyDialog.nextPeriod;
          setDirtyDialog({ open: false, nextPeriod: null });
          const ok = await handleSave(false);
          if (ok && next) {
            setActivePeriodId(next);
            void loadData(next);
          }
        }}
        onDiscard={() => {
          const next = dirtyDialog.nextPeriod;
          setDirtyDialog({ open: false, nextPeriod: null });
          if (next) {
            setActivePeriodId(next);
            void loadData(next);
          }
        }}
        onCancel={() => setDirtyDialog({ open: false, nextPeriod: null })}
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
