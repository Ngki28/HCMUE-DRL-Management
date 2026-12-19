import React, { useEffect, useRef } from 'react';

/**
 * Chương 8 - Hộp thoại thông báo / kiểm tra hợp lệ dữ liệu.
 */
export const AlertDialog: React.FC<{
  open: boolean;
  title?: string;
  message: string;
  tone?: 'info' | 'success' | 'warning' | 'danger';
  onClose: () => void;
}> = ({ open, title = 'Thông báo hệ thống', message, tone = 'info', onClose }) => {
  const okRef = useRef<HTMLButtonElement>(null);
  useEffect(() => {
    if (open) okRef.current?.focus();
  }, [open]);

  if (!open) return null;
  const boxClass =
    tone === 'success' ? 'notice-success'
    : tone === 'warning' ? 'notice-warning'
    : tone === 'danger' ? 'notice-danger'
    : 'notice-box';

  return (
    <div className="modal-backdrop" role="dialog" aria-modal="true">
      <div className="modal-box">
        <div className="modal-header">
          <span>{title}</span>
          <button className="modal-close" onClick={onClose} aria-label="Đóng">×</button>
        </div>
        <div className="modal-body">
          <div className={boxClass} style={{ whiteSpace: 'pre-line' }}>{message}</div>
        </div>
        <div className="modal-footer">
          <button ref={okRef} className="btn btn-primary" onClick={onClose}>Đóng</button>
        </div>
      </div>
    </div>
  );
};

/**
 * Chương 8 - Hộp thoại xác nhận Xóa (tối thiểu 2 nút OK/Hủy, focus MẶC ĐỊNH = "Hủy").
 */
export const DeleteConfirmDialog: React.FC<{
  open: boolean;
  title?: string;
  message: string;
  confirmLabel?: string;
  onConfirm: () => void;
  onCancel: () => void;
}> = ({ open, title = 'Xác nhận xóa dữ liệu', message, confirmLabel = 'Xóa (OK)', onConfirm, onCancel }) => {
  const cancelRef = useRef<HTMLButtonElement>(null);

  useEffect(() => {
    if (open) {
      // Chương 8 slide 20: Default option for Delete MUST be Cancel ("Hủy")
      setTimeout(() => cancelRef.current?.focus(), 0);
    }
  }, [open]);

  if (!open) return null;
  return (
    <div className="modal-backdrop" role="dialog" aria-modal="true">
      <div className="modal-box">
        <div className="modal-header">
          <span>{title}</span>
          <button className="modal-close" onClick={onCancel} aria-label="Đóng">×</button>
        </div>
        <div className="modal-body">
          <div className="notice-warning" style={{ whiteSpace: 'pre-line' }}>{message}</div>
        </div>
        <div className="modal-footer">
          <button className="btn btn-danger" onClick={onConfirm}>{confirmLabel}</button>
          <button ref={cancelRef} className="btn btn-primary" onClick={onCancel}>Hủy</button>
        </div>
      </div>
    </div>
  );
};

/**
 * Chương 8 slides 20-21 - Hộp thoại xác nhận dữ liệu chưa lưu (3 nút: Lưu / Không lưu / Hủy).
 * Mặc định focus = "Lưu".
 */
export const DirtyConfirmDialog: React.FC<{
  open: boolean;
  title?: string;
  message?: string;
  onSave: () => void;
  onDiscard: () => void;
  onCancel: () => void;
}> = ({
  open,
  title = 'Dữ liệu chưa được lưu',
  message = 'Nội dung trên biểu mẫu đã thay đổi nhưng chưa được lưu. Bạn có muốn lưu trước khi tiếp tục không?',
  onSave,
  onDiscard,
  onCancel,
}) => {
  const saveRef = useRef<HTMLButtonElement>(null);
  useEffect(() => {
    if (open) setTimeout(() => saveRef.current?.focus(), 0);
  }, [open]);

  if (!open) return null;
  return (
    <div className="modal-backdrop" role="dialog" aria-modal="true">
      <div className="modal-box">
        <div className="modal-header">
          <span>{title}</span>
          <button className="modal-close" onClick={onCancel} aria-label="Đóng">×</button>
        </div>
        <div className="modal-body">
          <div className="notice-warning">{message}</div>
        </div>
        <div className="modal-footer">
          <button ref={saveRef} className="btn btn-primary" onClick={onSave}>Lưu</button>
          <button className="btn" onClick={onDiscard}>Không lưu</button>
          <button className="btn" onClick={onCancel}>Hủy</button>
        </div>
      </div>
    </div>
  );
};
