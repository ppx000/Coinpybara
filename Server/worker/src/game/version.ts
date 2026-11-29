// Phiên bản luật. Mỗi ván ghi số này lúc tạo; máy chủ dựng lại ván bằng cách PHÁT LẠI chuỗi lệnh, nên ván dở mang
// phiên bản khác thì không phát lại được nữa → báo "ván đã kết thúc do cập nhật" và xoá.
//
// TĂNG số này mỗi lần đổi luật làm khác kết quả (sửa src/rules, đổi bot, đổi kịch bản Hướng dẫn, đổi cách chia số bốc
// thẻ…), rồi mới deploy. Đổi giao diện / nhịp / tin nhắn không đụng luật thì không cần tăng.
export const RULES_VERSION = 2;
