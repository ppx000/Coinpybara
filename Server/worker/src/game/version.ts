// Phiên bản luật. Mỗi ván ghi số này lúc tạo; máy chủ dựng lại ván bằng cách PHÁT LẠI chuỗi lệnh, nên ván dở mang
// phiên bản khác thì không phát lại được nữa → báo "ván đã kết thúc do cập nhật" và xoá.
//
// TĂNG số này mỗi lần đổi luật làm khác kết quả (sửa src/rules, đổi bot, đổi kịch bản Hướng dẫn, đổi cách chia số bốc
// thẻ…), rồi mới deploy. Đổi giao diện / nhịp / tin nhắn không đụng luật thì không cần tăng.
// Từ 30/11/2026 mỗi lần deploy đã xoá mọi ván đang chơi (src/game/deploy.ts), nên số này tạm thời không có tác dụng
// riêng — vẫn tăng theo quy ước trên, để khi bỏ cơ chế dọn theo deploy thì không phải nhớ lại.
export const RULES_VERSION = 3;   // 3: Cặp bảo vật — Xung khắc & Cộng hưởng (06/12/2026)
