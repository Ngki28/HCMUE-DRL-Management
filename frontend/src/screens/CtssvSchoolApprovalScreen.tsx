import React, { useEffect, useState } from 'react';
import { AlertDialog } from '../components/Dialogs';
import { useAuth } from '../context/AuthContext';
import { apiRequest, labelTrangThaiDot } from '../services/api';
import { DotDanhGia, PendingClassRow, SchoolSummaryRow } from '../types';

interface SummaryResponse {
  totalFaculties: number;
  approvedClasses: number;
  totalClasses: number;
  totalStudents: number;
  avgScore: number;
  faculties: SchoolSummaryRow[];
  pendingClasses: PendingClassRow[];
}

export const CtssvSchoolApprovalScreen: React.FC<{
  onGoToReports: () => void;
}> = ({ onGoToReports }) => {
  const { activePeriodId, setActivePeriodId } = useAuth();
  const [periods, setPeriods] = useState<DotDanhGia[]>([]);
  const [data, setData] = useState<SummaryResponse | null>(null);
  const [search, setSearch] = useState('');
  const [showPending, setShowPending] = useState(false);
  const [busy, setBusy] = useState(false);
  const [alert, setAlert] = useState<{ open: boolean; msg: string; tone: 'info' | 'success' | 'danger' }>({
    open: false, msg: '', tone: 'info',
  });

  const loadSummary = async (maDot = activePeriodId, q = search) => {
    try {
      const qs = new URLSearchParams({ maDot });
      if (q.trim()) qs.set('search', q.trim());
      const res = await apiRequest<SummaryResponse>(`/duyet-truong/tong-hop?${qs.toString()}`);
      setData(res);
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Lỗi tải tổng hợp cấp trường.', tone: 'danger' });
    }
  };

  useEffect(() => {
    apiRequest<DotDanhGia[]>('/dot-danh-gia')
      .then((list) => {
        setPeriods(list);
        const preferred = list.find((d) => d.maDot === activePeriodId)?.maDot || list.find((d) => d.trangThai === 'DangMo')?.maDot || list[0]?.maDot;
        if (preferred) {
          setActivePeriodId(preferred);
          void loadSummary(preferred, '');
        }
      })
      .catch(() => undefined);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const handlePublish = async () => {
    setBusy(true);
    try {
      const res = await apiRequest<{ message: string }>(`/duyet-truong/phe-duyet-cong-bo?maDot=${encodeURIComponent(activePeriodId)}`, {
        method: 'POST',
      });
      const updatedPeriods = await apiRequest<DotDanhGia[]>('/dot-danh-gia');
      setPeriods(updatedPeriods);
      await loadSummary();
      setAlert({ open: true, msg: res.message, tone: 'success' });
    } catch (e) {
      setAlert({ open: true, msg: e instanceof Error ? e.message : 'Phê duyệt thất bại.', tone: 'danger' });
    } finally {
      setBusy(false);
    }
  };

  const currentPeriod = periods.find((d) => d.maDot === activePeriodId);
  const pct = data && data.totalClasses > 0 ? Math.round((data.approvedClasses * 1000) / data.totalClasses) / 10 : 0;

  return (
    <>
      <div className="hcmue-banner">
        <div>
          <h1>DUYỆT TỔNG HỢP ĐIỂM RÈN LUYỆN TOÀN TRƯỜNG &amp; CÔNG BỐ (UC 2.15)</h1>
          <div className="subtitle">
            Kiểm tra tiến độ duyệt theo Khoa/Lớp, phê duyệt tổng hợp cấp Trường và công bố kết quả (RBTV7, RBTV9)
          </div>
        </div>
        <div className="right-meta">
          <select
            className="select"
            style={{ width: 215, fontWeight: 600 }}
            value={activePeriodId}
            onChange={(e) => {
              setActivePeriodId(e.target.value);
              void loadSummary(e.target.value, search);
            }}
          >
            {periods.map((d) => (
              <option key={d.maDot} value={d.maDot}>
                HK{d.hocKy} ({d.namHoc}) – {labelTrangThaiDot(d.trangThai)}
              </option>
            ))}
          </select>
        </div>
      </div>

      <div className="app-body">
        <div className="kpi-grid">
          <div className="kpi-card">
            <div className="kpi-label">Tổng số khoa</div>
            <div className="kpi-value">{data?.totalFaculties ?? 0}</div>
            <div className="kpi-sub">Đơn vị có dữ liệu</div>
          </div>
          <div className="kpi-card success">
            <div className="kpi-label">Lớp CVHT đã duyệt</div>
            <div className="kpi-value">{data ? `${data.approvedClasses} / ${data.totalClasses}` : '0 / 0'}</div>
            <div className="kpi-sub">Đạt {pct}% toàn trường</div>
          </div>
          <div className="kpi-card info">
            <div className="kpi-label">Tổng số sinh viên</div>
            <div className="kpi-value">{data?.totalStudents ?? 0}</div>
            <div className="kpi-sub">Hệ đại học chính quy</div>
          </div>
          <div className="kpi-card warning">
            <div className="kpi-label">Điểm RL trung bình</div>
            <div className="kpi-value">{data ? data.avgScore.toFixed(1) : '0.0'}</div>
            <div className="kpi-sub">Trạng thái: {labelTrangThaiDot(currentPeriod?.trangThai)}</div>
          </div>
        </div>

        <div className="action-bar notice-warning" style={{ padding: '10px 12px' }}>
          <span>
            <strong>Cảnh báo công bố (RBTV7 &amp; RBTV9):</strong> Khi nhấn Phê duyệt tổng hợp cấp trường, các phiếu đã duyệt CVHT chuyển sang{' '}
            <em>TruongDaDuyet</em> (khóa chỉnh sửa SV), và đợt chuyển sang <em>DangPhucKhao</em> (mở nhận khiếu nại đến hạn).
          </span>
          <button className="btn btn-primary" disabled={busy} onClick={() => void handlePublish()}>
            {busy ? 'Đang phê duyệt...' : 'Phê duyệt tổng hợp cấp trường & Công bố'}
          </button>
        </div>

        <div className="groupbox">
          <div className="groupbox-title">Tiến độ và kết quả tổng hợp theo Khoa / Đơn vị</div>
          <div className="action-bar" style={{ marginTop: 4, marginBottom: 8 }}>
            <div className="form-inline">
              <input
                className="input"
                style={{ width: 220 }}
                placeholder="Tìm tên khoa / đơn vị..."
                value={search}
                onChange={(e) => setSearch(e.target.value)}
              />
              <button className="btn" onClick={() => void loadSummary(activePeriodId, search)}>Tìm kiếm</button>
            </div>
            <button className="btn" onClick={() => setShowPending(true)}>
              Xem lớp chưa duyệt ({data?.pendingClasses.length ?? 0})
            </button>
          </div>

          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Khoa / Đơn vị</th>
                  <th style={{ width: 120 }}>Lớp đã duyệt</th>
                  <th style={{ width: 75 }}>Số SV</th>
                  <th style={{ width: 85 }}>Điểm TB</th>
                  <th style={{ width: 112 }}>Tỷ lệ Khá - XS</th>
                  <th style={{ width: 165 }}>Trạng thái cấp Trường</th>
                  <th style={{ width: 80 }}>Chi tiết</th>
                </tr>
              </thead>
              <tbody>
                {(data?.faculties || []).map((f) => (
                  <tr key={f.khoa}>
                    <td>{f.khoa}</td>
                    <td className="td-center">
                      {f.lopDaDuyetCVHT} / {f.tongLop} ({f.tongLop > 0 ? Math.round((f.lopDaDuyetCVHT * 100) / f.tongLop) : 0}%)
                    </td>
                    <td className="td-right">{f.tongSV}</td>
                    <td className="td-center">{f.diemTB.toFixed(1)}</td>
                    <td className="td-center">{f.tyLeKhaXS.toFixed(1)}%</td>
                    <td className="td-center">
                      <span className={
                        f.trangThaiCapTruong.includes('Đã công bố') ? 'status-ok'
                          : f.trangThaiCapTruong === 'Sẵn sàng duyệt' ? 'status-info'
                          : 'status-warn'
                      }>
                        {f.trangThaiCapTruong}
                      </span>
                    </td>
                    <td className="td-center">
                      <button className="btn-link" onClick={onGoToReports}>Xem</button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      </div>

      {showPending && (
        <div className="modal-backdrop" role="dialog" aria-modal="true">
          <div className="modal-box modal-lg">
            <div className="modal-header">
              <span>Danh sách lớp chưa hoàn tất duyệt cấp CVHT ({data?.pendingClasses.length || 0})</span>
              <button className="modal-close" onClick={() => setShowPending(false)}>×</button>
            </div>
            <div className="modal-body">
              <div className="table-wrap">
                <table className="data-table">
                  <thead>
                    <tr>
                      <th>Khoa</th>
                      <th>Lớp</th>
                      <th>Sĩ số</th>
                      <th>Đã nộp</th>
                      <th>Lớp duyệt</th>
                      <th>CVHT duyệt</th>
                      <th>Tình trạng</th>
                    </tr>
                  </thead>
                  <tbody>
                    {(data?.pendingClasses || []).length === 0 ? (
                      <tr><td colSpan={7} className="td-center status-ok">Tất cả các lớp đã hoàn tất duyệt CVHT!</td></tr>
                    ) : (
                      (data?.pendingClasses || []).map((c) => (
                        <tr key={c.lop}>
                          <td>{c.khoa}</td>
                          <td className="td-center">{c.lop}</td>
                          <td className="td-center">{c.tongSV}</td>
                          <td className="td-center">{c.daNop}</td>
                          <td className="td-center">{c.daDuyetLop}</td>
                          <td className="td-center">{c.daDuyetCVHT}</td>
                          <td className="td-center status-warn">{c.trangThai}</td>
                        </tr>
                      ))
                    )}
                  </tbody>
                </table>
              </div>
            </div>
            <div className="modal-footer">
              <button className="btn btn-primary" onClick={() => setShowPending(false)}>Đóng</button>
            </div>
          </div>
        </div>
      )}

      <AlertDialog
        open={alert.open}
        message={alert.msg}
        tone={alert.tone}
        onClose={() => setAlert((p) => ({ ...p, open: false }))}
      />
    </>
  );
};
