// Mã bản deploy (user chốt 30/11/2026, bản demo thử nghiệm): MỖI LẦN DEPLOY đưa mọi người ra, xoá ván đang chơi, phòng
// chờ, vé ghép bàn — không ghi nhận gì (không tính hạng, không khoá). Khoá ghép trận, hồ sơ, chat Thế giới giữ nguyên.
//
// Mã = id phiên bản Worker do Cloudflare cấp (binding version_metadata trong wrangler.jsonc → env.CF_VERSION_METADATA.id).
// MatchDO / RoomDO / MatchmakerDO ghi mã này cùng trạng thái của mình; lúc nạp mà mã khác bản đang chạy (hoặc bản lưu
// chưa có mã — lưu trước khi có cơ chế này) thì coi như hết hiệu lực và dọn. `wrangler dev` cấp mã ngẫu nhiên mỗi lần
// chạy. Test Node không có binding: mã là hằng LOCAL_DEPLOY, coi như không đổi.

export const LOCAL_DEPLOY = 'local';

/** Mã bản deploy đang chạy. Không có binding (test Node) thì LOCAL_DEPLOY. */
export function deployId(meta: { id?: string } | null | undefined): string {
  return meta?.id || LOCAL_DEPLOY;
}

/** Trạng thái đã lưu thuộc bản deploy khác bản đang chạy (kể cả bản lưu chưa ghi mã) → hết hiệu lực. */
export function staleDeploy(saved: string | null | undefined, current: string): boolean {
  return saved !== current;
}

// ------------------------------------------------------------
//  Dấu "đã xoá vì máy chủ cập nhật" (lỗi soát Unity #2, 30/11/2026)
// ------------------------------------------------------------
// Phòng / ván bị dọn ở lần đầu có người nối tới sau deploy — chỉ kết nối ĐÓ nhận lý do "máy chủ cập nhật". Những người
// nối lại sau (cùng phòng / cùng ván) trước đây nhận "không có phòng / ván" → máy báo "Mất kết nối…" / "Ván này không
// còn…" sai lý do. Nên lúc dọn để lại một khoá nhỏ GONE_KEY (lúc dọn) trong GONE_KEEP_MS, có hẹn giờ tự xoá
// (src/do/common.ts markGoneForUpdate / goneForUpdate).

export const GONE_KEY = 'gone';
/** Giữ dấu bấy lâu — đủ cho mọi người nối lại sau deploy (máy nối lại sau 2 s; mở lại game trong 10 phút). */
export const GONE_KEEP_MS = 10 * 60_000;

/** Dấu ghi lúc `at` còn hạn ở thời điểm `now`. */
export function goneStill(at: number | undefined, now: number): boolean {
  return at != null && now < at + GONE_KEEP_MS;
}
