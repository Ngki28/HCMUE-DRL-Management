import React, { useEffect, useState } from 'react';
import { apiDownloadBlob, triggerBlobDownload } from '../services/api';

export const FilePreviewModal: React.FC<{
  open: boolean;
  title: string;
  downloadPath: string | null;
  onClose: () => void;
}> = ({ open, title, downloadPath, onClose }) => {
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [objectUrl, setObjectUrl] = useState<string | null>(null);
  const [contentType, setContentType] = useState<string>('');
  const [fileName, setFileName] = useState<string>('tep');
  const [blob, setBlob] = useState<Blob | null>(null);

  useEffect(() => {
    let active = true;
    let createdUrl: string | null = null;

    if (!open || !downloadPath) {
      setObjectUrl(null);
      setError(null);
      setBlob(null);
      return;
    }

    setLoading(true);
    setError(null);
    apiDownloadBlob(downloadPath)
      .then((res) => {
        if (!active) return;
        createdUrl = URL.createObjectURL(res.blob);
        setObjectUrl(createdUrl);
        setContentType(res.contentType);
        setFileName(res.fileName);
        setBlob(res.blob);
      })
      .catch((err) => {
        if (!active) return;
        setError(err instanceof Error ? err.message : 'Không thể tải tệp xem trước.');
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    return () => {
      active = false;
      if (createdUrl) URL.revokeObjectURL(createdUrl);
    };
  }, [open, downloadPath]);

  if (!open) return null;

  const isPdf = contentType.includes('pdf') || fileName.toLowerCase().endsWith('.pdf');
  const isImage = contentType.startsWith('image/');

  return (
    <div className="modal-backdrop" role="dialog" aria-modal="true">
      <div className="modal-box modal-lg">
        <div className="modal-header">
          <span>Xem tệp: {title}</span>
          <button className="modal-close" onClick={onClose} aria-label="Đóng">×</button>
        </div>
        <div className="modal-body" style={{ minHeight: 360 }}>
          {loading && <div className="notice-box">Đang tải dữ liệu tệp từ PostgreSQL...</div>}
          {error && <div className="notice-danger">{error}</div>}
          {!loading && !error && objectUrl && isImage && (
            <div style={{ textAlign: 'center' }}>
              <img src={objectUrl} alt={fileName} style={{ maxWidth: '100%', maxHeight: 520, border: '1px solid #96B2CC' }} />
            </div>
          )}
          {!loading && !error && objectUrl && isPdf && (
            <iframe
              src={objectUrl}
              title={fileName}
              style={{ width: '100%', height: 520, border: '1px solid #96B2CC', background: '#fff' }}
            />
          )}
          {!loading && !error && objectUrl && !isImage && !isPdf && (
            <div className="notice-box">Định dạng tệp không hỗ trợ xem trực tiếp. Vui lòng nhấn Tải xuống.</div>
          )}
        </div>
        <div className="modal-footer">
          {blob && (
            <button className="btn btn-primary" onClick={() => triggerBlobDownload(blob, fileName)}>
              Tải xuống ({fileName})
            </button>
          )}
          <button className="btn" onClick={onClose}>Đóng</button>
        </div>
      </div>
    </div>
  );
};
