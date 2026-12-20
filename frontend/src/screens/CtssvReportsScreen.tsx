import React, { useEffect, useMemo, useState } from 'react';
import { AlertDialog } from '../components/Dialogs';
import { useAuth } from '../context/AuthContext';
import { apiDownloadBlob, apiRequest, triggerBlobDownload } from '../services/api';
import { DotDanhGia, ThongKeData } from '../types';

interface FilterOptions {
  faculties: string[];
  classes: { khoa: string; lop: string }[];
}

const BAR_COLORS: Record<string, string> = {
  'Xuất sắc': '#198754',
  'Tốt': '#124874',
  'Khá': '#0284C7',
  'Trung bình': '#D97706',
  'Yếu': '#C62828',
  'Kém': '#7F1D1D',
};

export const CtssvReportsScreen: React.FC = () => {
  const { activePeriodId, setActivePeriodId } = useAuth();
  const [periods, setPeriods] = useState<DotDanhGia[]>([]);
  const [filters, setFilters] = useState<FilterOptions>({ faculties: [], classes: [] });
  const [khoa, setKhoa] = useState('ALL');
  const [lop, setLop] = useState('ALL');
  const [xepLoai, setXepLoai] = useState('ALL');
  const [stats, setStats] = useState<ThongKeData | null>(null);
  const [exporting, setExporting] = useState(false);
  const [alert, setAlert] = useState<{ open: boolean; msg: string; tone: 'info' | 'success' | 'danger' }>({
    open: false, msg: '', tone: 'info',
  });

  const buildQuery = (maDot = activePeriodId) => {
    const qs = new URLSearchParams({ maDot });
    if (khoa !== 'ALL') qs.set('khoa', khoa);
    if (lop !== 'ALL') qs.set('lop', lop);
    if (xepLoai !== 'ALL') qs.set('xepLoai', xepLoai);
    return qs.toString();
  };

  const loadStats = async (maDot = activePeriodId) => {
    try {
      const data = await apiRequest<ThongKeData>(`/thong-ke?${buildQuery(maDot)}`);
      setStats(data);
      if (data.tongSV === 0) {
        setAlert({ open: true, msg: 'Không tìm thấy dữ liệu phù hợp với điều kiện lọc (UC 2.16).', tone: 'info' });
      }
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Lỗi tải thống kê.', tone: 'danger' });
    }
  };

  useEffect(() => {
    Promise.all([
      apiRequest<DotDanhGia[]>('/dot-danh-gia'),
      apiRequest<FilterOptions>('/thong-ke/bo-loc'),
    ])
      .then(([dotList, flt]) => {
        setPeriods(dotList);
        setFilters(flt);
        const preferred = dotList.find((d) => d.maDot === activePeriodId)?.maDot || dotList[0]?.maDot;
        if (preferred) {
          setActivePeriodId(preferred);
          void loadStats(preferred);
        }
      })
      .catch(() => undefined);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const filteredClasses = useMemo(
    () => (khoa === 'ALL' ? filters.classes : filters.classes.filter((c) => c.khoa === khoa)),
    [filters.classes, khoa]
  );

  const maxPct = useMemo(
    () => Math.max(10, ...(stats?.phanBoXepLoai.map((r) => r.tyLe) || [10])),
    [stats]
  );

  const handleExport = async (type: 'excel' | 'pdf') => {
    setExporting(true);
    try {
      const path = type === 'excel' ? `/thong-ke/xuat-excel?${buildQuery()}` : `/thong-ke/xuat-pdf?${buildQuery()}`;
      const res = await apiDownloadBlob(path);
      triggerBlobDownload(res.blob, res.fileName);
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : `Xuất ${type.toUpperCase()} thất bại.`, tone: 'danger' });
    } finally {
      setExporting(false);
    }
  };

  return (
    <>
      <div className="hcmue-banner">
        <div>
          <h1>THỐNG KÊ &amp; XUẤT BÁO CÁO KẾT QUẢ RÈN LUYỆN (UC 2.16)</h1>
          <div className="subtitle">
            Lọc dữ liệu theo Đợt, Khoa, Lớp, Xếp loại; hiển thị biểu đồ trực quan và xuất Excel (.xlsx) / PDF thật
          </div>
        </div>
        <div className="right-meta">Tổng số: {stats?.tongSV ?? 0} phiếu</div>
      </div>

      <div className="app-body">
        <div className="groupbox">
          <div className="groupbox-title">Bộ lọc thống kê</div>
          <div className="form-inline" style={{ alignItems: 'center' }}>
            <select
              className="select"
              style={{ width: 245, flex: '0 1 245px' }}
              value={activePeriodId}
              onChange={(e) => setActivePeriodId(e.target.value)}
            >
              {periods.map((d) => (
                <option key={d.maDot} value={d.maDot}>Đợt {d.maDot} – HK{d.hocKy} ({d.namHoc})</option>
              ))}
            </select>
            <select
              className="select"
              style={{ width: 220, flex: '0 1 220px' }}
              value={khoa}
              onChange={(e) => {
                setKhoa(e.target.value);
                setLop('ALL');
              }}
            >
              <option value="ALL">Tất cả Khoa ({filters.faculties.length})</option>
              {filters.faculties.map((f) => <option key={f} value={f}>{f}</option>)}
            </select>
            <select
              className="select"
              style={{ width: 155, flex: '0 1 155px' }}
              value={lop}
              onChange={(e) => setLop(e.target.value)}
            >
              <option value="ALL">Tất cả Lớp</option>
              {filteredClasses.map((c) => <option key={c.lop} value={c.lop}>{c.lop}</option>)}
            </select>
            <select
              className="select"
              style={{ width: 165, flex: '0 1 165px' }}
              value={xepLoai}
              onChange={(e) => setXepLoai(e.target.value)}
            >
              <option value="ALL">Tất cả Xếp loại</option>
              <option value="Xuất sắc">Xuất sắc</option>
              <option value="Tốt">Tốt</option>
              <option value="Khá">Khá</option>
              <option value="Trung bình">Trung bình</option>
              <option value="Yếu">Yếu</option>
              <option value="Kém">Kém</option>
            </select>
            <button className="btn btn-primary" onClick={() => void loadStats()}>Xem thống kê</button>
            <button className="btn" disabled={exporting} onClick={() => void handleExport('excel')}>Xuất Excel</button>
            <button className="btn" disabled={exporting} onClick={() => void handleExport('pdf')}>Xuất PDF</button>
          </div>
        </div>

        <div className="split-2">
          <div className="groupbox">
            <div className="groupbox-title">Biểu đồ phân bố xếp loại rèn luyện (%)</div>
            <div className="bar-chart" style={{ marginTop: 4 }}>
              {(stats?.phanBoXepLoai || []).map((r) => (
                <div className="bar-col" key={r.xepLoai}>
                  <div className="bar-pct" style={{ color: BAR_COLORS[r.xepLoai] || '#124874' }}>
                    {r.tyLe.toFixed(1)}%
                  </div>
                  <div
                    className="bar-rect"
                    style={{
                      height: `${Math.max(2, (r.tyLe / maxPct) * 145)}px`,
                      background: BAR_COLORS[r.xepLoai] || '#124874',
                    }}
                    title={`${r.xepLoai}: ${r.soSV} SV (${r.tyLe.toFixed(1)}%)`}
                  />
                  <div className="bar-label">{r.xepLoai === 'Trung bình' ? 'TB' : r.xepLoai}</div>
                </div>
              ))}
            </div>
          </div>

          <div className="groupbox">
            <div className="groupbox-title">Bảng tổng hợp theo Xếp loại ({activePeriodId})</div>
            <div className="table-wrap" style={{ marginTop: 4 }}>
              <table className="data-table">
                <thead>
                  <tr>
                    <th className="td-left">Xếp loại</th>
                    <th className="td-center">Thang điểm</th>
                    <th className="td-right">Số SV</th>
                    <th className="td-right">Tỷ lệ (%)</th>
                  </tr>
                </thead>
                <tbody>
                  {(stats?.phanBoXepLoai || []).map((r) => (
                    <tr key={r.xepLoai}>
                      <td>{r.xepLoai}</td>
                      <td className="td-center">{r.thangDiem}</td>
                      <td className="td-right">{r.soSV}</td>
                      <td className="td-right">{r.tyLe.toFixed(1)}%</td>
                    </tr>
                  ))}
                  <tr className="row-total">
                    <td>Tổng cộng</td>
                    <td className="td-center">0 - 100</td>
                    <td className="td-right">{stats?.tongSV ?? 0}</td>
                    <td className="td-right">{stats && stats.tongSV > 0 ? '100.0%' : '0.0%'}</td>
                  </tr>
                </tbody>
              </table>
            </div>
          </div>
        </div>

        <div className="groupbox">
          <div className="groupbox-title">Chi tiết kết quả xếp loại theo Khoa tiêu biểu</div>
          <div className="table-wrap" style={{ marginTop: 4 }}>
            <table className="data-table">
              <thead>
                <tr>
                  <th className="td-left">Khoa</th>
                  <th className="td-right">Tổng SV</th>
                  <th className="td-right">Xuất sắc</th>
                  <th className="td-right">Tốt</th>
                  <th className="td-right">Khá</th>
                  <th className="td-right">TB/Yếu/Kém</th>
                  <th className="td-center">Điểm TB</th>
                </tr>
              </thead>
              <tbody>
                {(stats?.theoKhoa || []).length === 0 ? (
                  <tr><td colSpan={7} className="td-center muted">Không có dữ liệu phù hợp.</td></tr>
                ) : (
                  (stats?.theoKhoa || []).map((f) => (
                    <tr key={f.khoa}>
                      <td>{f.khoa}</td>
                      <td className="td-right">{f.tongSV}</td>
                      <td className="td-right">
                        {f.xuatSac} ({f.tongSV > 0 ? ((f.xuatSac * 100) / f.tongSV).toFixed(1) : '0.0'}%)
                      </td>
                      <td className="td-right">
                        {f.tot} ({f.tongSV > 0 ? ((f.tot * 100) / f.tongSV).toFixed(1) : '0.0'}%)
                      </td>
                      <td className="td-right">
                        {f.kha} ({f.tongSV > 0 ? ((f.kha * 100) / f.tongSV).toFixed(1) : '0.0'}%)
                      </td>
                      <td className="td-right">
                        {f.tbYeuKem} ({f.tongSV > 0 ? ((f.tbYeuKem * 100) / f.tongSV).toFixed(1) : '0.0'}%)
                      </td>
                      <td className="td-center"><strong>{f.diemTB.toFixed(1)}</strong></td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>
      </div>

      <AlertDialog
        open={alert.open}
        message={alert.msg}
        tone={alert.tone}
        onClose={() => setAlert((p) => ({ ...p, open: false }))}
      />
    </>
  );
};
