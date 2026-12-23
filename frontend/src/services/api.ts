function resolveApiBase(raw?: string): string {
  const cleaned = (raw || '').trim().replace(/\/+$/, '');
  if (!cleaned) return '/api';
  if ((cleaned.startsWith('http://') || cleaned.startsWith('https://')) && !cleaned.toLowerCase().endsWith('/api')) {
    return `${cleaned}/api`;
  }
  return cleaned;
}

const API_BASE = resolveApiBase(import.meta.env.VITE_API_BASE_URL as string | undefined);

let authToken: string | null = null;
let unauthorizedHandler: (() => void) | null = null;

export function setApiToken(token: string | null) {
  authToken = token;
}

export function setUnauthorizedHandler(handler: (() => void) | null) {
  unauthorizedHandler = handler;
}

export function getApiToken(): string | null {
  return authToken;
}

export class ApiError extends Error {
  status: number;
  constructor(message: string, status: number) {
    super(message);
    this.status = status;
  }
}

async function parseErrorMessage(res: Response): Promise<string> {
  try {
    const data = await res.json();
    if (data?.message) return String(data.message);
    if (data?.title) return String(data.title);
    if (typeof data === 'string') return data;
  } catch {
    // ignore JSON parse failure
  }
  if (res.status === 401) return 'Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.';
  if (res.status === 403) return 'Bạn không có quyền thực hiện thao tác này.';
  return `Lỗi máy chủ (HTTP ${res.status}).`;
}

export async function apiRequest<T>(
  path: string,
  options: RequestInit = {}
): Promise<T> {
  const headers = new Headers(options.headers || {});
  if (authToken) {
    headers.set('Authorization', `Bearer ${authToken}`);
  }
  if (!(options.body instanceof FormData) && options.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }

  const res = await fetch(`${API_BASE}${path}`, {
    ...options,
    headers,
  });

  if (!res.ok) {
    if (res.status === 401 && !path.startsWith('/auth/login')) {
      authToken = null;
      unauthorizedHandler?.();
    }
    throw new ApiError(await parseErrorMessage(res), res.status);
  }
  if (res.status === 204) {
    return undefined as T;
  }
  const text = await res.text();
  if (!text) return undefined as T;
  return JSON.parse(text) as T;
}

export async function apiDownloadBlob(
  path: string
): Promise<{ blob: Blob; contentType: string; fileName: string }> {
  const headers = new Headers();
  if (authToken) {
    headers.set('Authorization', `Bearer ${authToken}`);
  }
  const res = await fetch(`${API_BASE}${path}`, { headers });
  if (!res.ok) {
    if (res.status === 401 && !path.startsWith('/auth/login')) {
      authToken = null;
      unauthorizedHandler?.();
    }
    throw new ApiError(await parseErrorMessage(res), res.status);
  }
  const blob = await res.blob();
  const contentType = res.headers.get('Content-Type') || blob.type || 'application/octet-stream';
  const disposition = res.headers.get('Content-Disposition') || '';
  let fileName = 'tai-xuong';
  const utf8Match = disposition.match(/filename\*=UTF-8''([^;]+)/i);
  const plainMatch = disposition.match(/filename="?([^";]+)"?/i);
  if (utf8Match) {
    fileName = decodeURIComponent(utf8Match[1]);
  } else if (plainMatch) {
    fileName = plainMatch[1];
  }
  return { blob, contentType, fileName };
}

export function formatDateVN(iso?: string | null): string {
  if (!iso) return '-';
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return iso;
  const dd = String(d.getDate()).padStart(2, '0');
  const mm = String(d.getMonth() + 1).padStart(2, '0');
  const yyyy = d.getFullYear();
  return `${dd}/${mm}/${yyyy}`;
}

export function formatDateTimeVN(iso?: string | null): string {
  if (!iso) return '-';
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return iso;
  const dd = String(d.getDate()).padStart(2, '0');
  const mm = String(d.getMonth() + 1).padStart(2, '0');
  const yyyy = d.getFullYear();
  const hh = String(d.getHours()).padStart(2, '0');
  const mi = String(d.getMinutes()).padStart(2, '0');
  return `${dd}/${mm}/${yyyy} ${hh}:${mi}`;
}

export function toDateInputValue(iso?: string | null): string {
  if (!iso) return '';
  return iso.slice(0, 10);
}

export function labelTrangThaiPhieu(status?: string | null): string {
  switch (status) {
    case 'Nhap': return 'Đang nhập';
    case 'DaNop': return 'Chờ rà soát';
    case 'LopDaDuyet': return 'Lớp đã duyệt';
    case 'YeuCauChinhSua': return 'Yêu cầu chỉnh sửa';
    case 'CVHTDaDuyet': return 'CVHT đã duyệt';
    case 'TruongDaDuyet': return 'Trường đã duyệt';
    default: return 'Chưa nộp phiếu';
  }
}

export function labelTrangThaiDot(status?: string | null): string {
  switch (status) {
    case 'ChuaMo': return 'Chưa mở';
    case 'DangMo': return 'Đang mở';
    case 'DangXetDuyet': return 'Đang xét duyệt';
    case 'DangPhucKhao': return 'Đang phúc khảo';
    case 'DaKhoaSo': return 'Đã khóa';
    default: return status || '-';
  }
}

export function labelTrangThaiMinhChung(status?: string | null): string {
  switch (status) {
    case 'HopLe': return 'Hợp lệ';
    case 'KhongHopLe': return 'Không hợp lệ';
    case 'ChoKiemTra': return 'Chờ kiểm tra';
    default: return status || '-';
  }
}

export function labelTrangThaiDon(status?: string | null): string {
  switch (status) {
    case 'ChoXuLy': return 'Chờ xử lý';
    case 'DangXuLy': return 'Đang xử lý';
    case 'DaGiaiQuyet': return 'Đã giải quyết';
    case 'TuChoi': return 'Từ chối';
    default: return status || '-';
  }
}

export function labelVaiTro(role?: string | null): string {
  switch (role) {
    case 'SinhVien': return 'Sinh viên chính quy';
    case 'CanSuLop': return 'Ban cán sự lớp';
    case 'CoVanHocTap': return 'Cố vấn học tập';
    case 'ChuyenVienCTHSSV': return 'Chuyên viên Phòng CTHSSV';
    default: return role || '';
  }
}

export function rankFromScore(score: number): string {
  if (score >= 90) return 'Xuất sắc';
  if (score >= 80) return 'Tốt';
  if (score >= 65) return 'Khá';
  if (score >= 50) return 'Trung bình';
  if (score >= 35) return 'Yếu';
  return 'Kém';
}

export function rankClass(rank?: string | null): string {
  switch (rank) {
    case 'Xuất sắc': return 'status-ok';
    case 'Tốt': return 'status-info';
    case 'Khá': return 'status-primary';
    case 'Trung bình': return 'status-warn';
    case 'Yếu': return 'status-danger';
    case 'Kém': return 'status-critical';
    default: return 'status-muted';
  }
}

export function triggerBlobDownload(blob: Blob, fileName: string) {
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = fileName;
  document.body.appendChild(a);
  a.click();
  a.remove();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}
