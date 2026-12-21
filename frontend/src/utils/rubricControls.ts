import { TieuChi } from '../types';

export const SUBGROUP_TITLES: Record<string, string> = {
  'I.a': 'a. Tinh thần và thái độ trong học tập (3 điểm)',
  'I.b': 'b. Tham gia các hoạt động học thuật, nghiên cứu khoa học',
  'I.c': 'c. Tham gia các kỳ thi, cuộc thi học thuật',
  'I.d': 'd. Kết quả học tập của học kỳ (10 điểm)',
  'I.e': 'e. Tinh thần vượt khó, phấn đấu vươn lên trong học tập (3 điểm)',
  'I.f': 'f. Khen thưởng thành tích học thuật & Điểm trừ vi phạm',
  'II.a': 'a. Chấp hành nội quy, quy chế, quy định trong Trường',
  'II.b': 'b. Tham gia Tuần Sinh hoạt công dân – Sinh viên (10 điểm)',
  'II.c': 'c. Ý thức thực hiện đánh giá kết quả rèn luyện',
  'II.d': 'd. Tham gia sinh hoạt lớp định kỳ (5 điểm)',
  'III.a': 'a. Tham gia CLB, hoạt động chính trị – xã hội, VH-VN, TDTT',
  'III.b': 'b. Hiến máu, công ích hoặc an sinh xã hội',
  'III.c': 'c. Tuyên truyền phòng chống tội phạm và tệ nạn xã hội',
  'III.d': 'd. Kết nạp Đoàn Thanh niên Cộng sản Hồ Chí Minh',
  'III.e': 'e. Kết nạp Đảng Cộng sản Việt Nam',
  'III.f': 'f. Khen thưởng hoạt động CT-XH, VH-VN, TDTT',
  'IV.a': 'a. Chấp hành chủ trương của Đảng, chính sách pháp luật (5 điểm)',
  'IV.b': 'b. Tham gia các hoạt động tình nguyện vì cộng đồng',
  'IV.c': 'c. Khen thưởng hoạt động tình nguyện vì cộng đồng',
  'V.a': 'a. Hỗ trợ và tham gia các hoạt động chung của lớp, tập thể, Trường (3 điểm)',
  'V.b': 'b. Thực hiện nhiệm vụ BCS lớp, Đoàn – Hội, CLB, Ban tự quản KTX',
  'V.c': 'c. Thành tích đặc biệt được khen thưởng các cấp',
};

export function getSubgroupKey(maHienThi: string): string | null {
  const m = maHienThi.trim().match(/^([IVX]+\.[a-z])(?:\.\d+)?$/i);
  return m ? m[1] : null;
}

export interface RadioOption {
  label: string;
  value: number;
}

export type RubricControl =
  | { kind: 'checkbox'; fixedScore: number }
  | { kind: 'radio'; options: RadioOption[] }
  | { kind: 'number' };

const CHECKBOX_SCORES: Record<string, number> = {
  TC_I_A1: 1.5,
  TC_I_A2: 1.5,
  TC_II_A1: 2,
  TC_II_A2: 3,
  TC_II_A3: 2,
  TC_II_A4: 3,
  TC_II_A8: -5,
  TC_II_C1: 2,
  TC_III_D: 2,
  TC_III_E: 3,
  TC_IV_A1: 2.5,
  TC_IV_A2: 2.5,
  TC_IV_B1: 3,
  TC_V_A: 3,
  TC_V_C1: 4,
  TC_V_C2: 5,
  TC_V_C3: 6,
  TC_V_C4: 7,
};

const RADIO_OPTIONS: Record<string, RadioOption[]> = {
  TC_I_D: [
    { label: 'Xuất sắc (10đ)', value: 10 },
    { label: 'Giỏi (8đ)', value: 8 },
    { label: 'Khá (6đ)', value: 6 },
    { label: 'Trung bình (5đ)', value: 5 },
    { label: 'Yếu (3đ)', value: 3 },
    { label: 'Kém (0đ)', value: 0 },
  ],
  TC_II_B: [
    { label: 'Đạt (10đ)', value: 10 },
    { label: 'Không đạt (0đ)', value: 0 },
  ],
  TC_V_B1: [
    { label: 'Không (0đ)', value: 0 },
    { label: 'Hoàn thành (1đ)', value: 1 },
    { label: 'Tốt (2đ)', value: 2 },
    { label: 'Xuất sắc (3đ)', value: 3 },
  ],
  TC_V_B2: [
    { label: 'Không (0đ)', value: 0 },
    { label: 'Hoàn thành (2đ)', value: 2 },
    { label: 'Tốt (3đ)', value: 3 },
    { label: 'Xuất sắc (4đ)', value: 4 },
  ],
  TC_V_B3: [
    { label: 'Không vi phạm (0đ)', value: 0 },
    { label: 'Nhóm BCS/CLB (-3đ)', value: -3 },
    { label: 'Nhóm Bí thư/UV BCH (-5đ)', value: -5 },
  ],
};

export function getRubricControl(
  tc: Pick<TieuChi, 'maTC' | 'diemToiThieu' | 'diemToiDa'>,
  currentValue?: number
): RubricControl {
  const fixedScore = CHECKBOX_SCORES[tc.maTC];
  if (fixedScore !== undefined) {
    if (
      currentValue !== undefined &&
      !Number.isNaN(currentValue) &&
      currentValue !== 0 &&
      currentValue !== fixedScore
    ) {
      return { kind: 'number' };
    }
    return { kind: 'checkbox', fixedScore };
  }

  const options = RADIO_OPTIONS[tc.maTC];
  if (options) {
    if (
      currentValue !== undefined &&
      !Number.isNaN(currentValue) &&
      !options.some((o) => o.value === currentValue)
    ) {
      return { kind: 'number' };
    }
    return { kind: 'radio', options };
  }

  return { kind: 'number' };
}
