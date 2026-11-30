// Chỉ ghi bộ nhớ khi bản lưu thật sự đổi (lỗi 6.1): mỗi lần storage.put tính một dòng ghi (gói Free 100.000 dòng/ngày).
// Lệnh bị từ chối, chat Phòng chờ, nối lại, tin trùng… không đổi gì cần lưu thì khỏi ghi. Cùng kiểu với setAlarm
// (do/common.ts) chỉ đặt hẹn giờ khi đổi. Định dạng lưu giữ nguyên (vẫn put nguyên object như cũ).

/** Kho lưu tối thiểu (DurableObjectStorage có sẵn) — test truyền kho giả. */
export interface PutStore {
  put(key: string, value: unknown): Promise<void>;
}

/** Nhớ chuỗi JSON của lần ghi gần nhất (hoặc của bản vừa nạp) cho MỘT khoá. */
export class SaveGate {
  private last: string | null = null;

  /** Vừa nạp `value` từ bộ nhớ: lần sau giống hệt thì khỏi ghi. null / undefined = bộ nhớ trống. */
  loaded(value: unknown): void {
    this.last = value == null ? null : JSON.stringify(value);
  }

  /** Bộ nhớ vừa bị xoá (deleteAll): lần sau phải ghi. */
  reset(): void {
    this.last = null;
  }

  /** Chuỗi JSON của `value` nếu khác lần ghi trước (cần ghi), null nếu giống hệt. */
  diff(value: unknown): string | null {
    const json = JSON.stringify(value);
    return json === this.last ? null : json;
  }

  /** Đã ghi xong bản có chuỗi JSON này. */
  commit(json: string): void {
    this.last = json;
  }
}

/** Ghi `value` vào khoá `key` nếu khác lần ghi trước. true = đã ghi. Ghi hỏng (ném lỗi) thì lần sau ghi lại. */
export async function putIfChanged(store: PutStore, gate: SaveGate, key: string, value: unknown): Promise<boolean> {
  const json = gate.diff(value);
  if (json == null) return false;
  await store.put(key, value);
  gate.commit(json);
  return true;
}
