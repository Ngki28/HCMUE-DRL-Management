import React from 'react';

export const HelpModal: React.FC<{ open: boolean; onClose: () => void }> = ({ open, onClose }) => {
  if (!open) return null;
  return (
    <div className="modal-backdrop" role="dialog" aria-modal="true">
      <div className="modal-box modal-lg">
        <div className="modal-header">
          <span>Trợ giúp – Hệ thống Quản lý Điểm rèn luyện HCMUE</span>
          <button className="modal-close" onClick={onClose} aria-label="Đóng">×</button>
        </div>
        <div className="modal-body" style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
          <div className="notice-box">
            <strong>Quy trình xét duyệt chuẩn HCMUE (RBTV1 – RBTV9):</strong>
            <br />1. Sinh viên tự đánh giá (UC 2.6, 2.17) và đính kèm minh chứng JPG/JPEG/PNG/PDF ≤ 5 MB (UC 2.7, 2.8).
            <br />2. Ban cán sự lớp rà soát minh chứng, nhắc SV chưa nộp, đính kèm biên bản họp lớp PDF và duyệt cấp lớp (UC 2.10, 2.11).
            <br />3. Cố vấn học tập kiểm tra, yêu cầu chỉnh sửa hoặc xác nhận duyệt cấp CVHT và xử lý phúc khảo (UC 2.11, 2.12).
            <br />4. Phòng CTHSSV quản lý đợt (UC 2.13), khung tiêu chí (UC 2.14), duyệt tổng hợp & công bố (UC 2.15), thống kê & xuất Excel/PDF (UC 2.16).
          </div>
          <div className="groupbox">
            <div className="groupbox-title">Thang xếp loại rèn luyện (RBTV5)</div>
            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th>Xuất sắc</th>
                    <th>Tốt</th>
                    <th>Khá</th>
                    <th>Trung bình</th>
                    <th>Yếu</th>
                    <th>Kém</th>
                  </tr>
                </thead>
                <tbody>
                  <tr className="td-center">
                    <td className="status-ok">90 – 100</td>
                    <td className="status-info">80 – &lt;90</td>
                    <td className="status-primary">65 – &lt;80</td>
                    <td className="status-warn">50 – &lt;65</td>
                    <td className="status-danger">35 – &lt;50</td>
                    <td className="status-critical">0 – &lt;35</td>
                  </tr>
                </tbody>
              </table>
            </div>
          </div>
          <div className="groupbox">
            <div className="groupbox-title">Tài khoản Demo (mật khẩu chung: Hcmue@2026)</div>
            <ul style={{ margin: '4px 0', paddingLeft: 18 }}>
              <li><strong>Sinh viên:</strong> <code>50.01.104.081</code> (Ngô Gia Kiệt – CNTT.K50A)</li>
              <li><strong>Ban cán sự lớp:</strong> <code>BCS_CNTT_K50A</code> (Nguyễn Minh Nhật – liên kết SV 50.01.104.109)</li>
              <li><strong>Cố vấn học tập:</strong> <code>CVHT_CNTT_K50A</code> (ThS. Trần Minh Hoàng – CNTT.K50A)</li>
              <li><strong>Phòng CTHSSV:</strong> <code>CTHSSV_01</code> (CN. Lê Thị Thu Hà)</li>
            </ul>
          </div>
        </div>
        <div className="modal-footer">
          <button className="btn btn-primary" onClick={onClose}>Đóng</button>
        </div>
      </div>
    </div>
  );
};
