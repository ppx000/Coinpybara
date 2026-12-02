# Câu chữ mới chờ duyệt — đợt sửa lỗi 30/11/2026

Các câu dưới đây do Claude và các agent tự đặt trong đợt sửa lỗi 30/11 (Phụ lục 58 và 60 trong `walkthrough.md`), thêm câu 19 (Phụ lục 62) và 20–21 (Phụ lục 67). User chưa duyệt. User sẽ xem từng câu khi chạy thử game.

Cách dùng: khi chạy thử, gặp câu nào thì đánh dấu ở cột **Duyệt**. Muốn đổi thì ghi câu mới vào cột **Sửa thành**, rồi nhờ Claude sửa đúng file ở cột **Trong code**. Câu nằm trong builder thì sửa xong phải chạy lại menu dựng tương ứng.

`<tên>` là tên người chơi, game tự điền.

## Phòng chờ và ghép bàn (Đợt 3)

| # | Câu | Khi nào hiện | Trong code | Duyệt | Sửa thành |
|---|---|---|---|---|---|
| 1 | Bạn đang ở trong phòng này rồi. | Nhập đúng mã phòng mình đang ở | `Lobby/JoinCodePopup.cs` (`JoinResult.SameRoom`) | | |
| 2 | Không kết nối được máy chủ. | Nhập mã phòng bạn lúc mất mạng | `Lobby/JoinCodePopup.cs` (`JoinResult.NoConnection`) | | |
| 3 | Mất kết nối nên không vào lại được phòng. | Rớt mạng trong Phòng chờ, nối lại thì phòng không nhận nữa | `Online/OnlineMenu.cs` `RoomLostText` | | |
| 4 | Máy chủ vừa cập nhật, phòng đã đóng. | Đang ở Phòng chờ thì máy chủ deploy | `Online/OnlineMenu.cs` `RoomUpdateText` | | |
| 5 | Máy chủ vừa cập nhật, hãy tìm lại. | Đang ghép bàn thì máy chủ deploy | `Online/OnlineMenu.cs` `ServerUpdateText` | | |
| 6 | `<tên>` đã huỷ ghép bàn. / Bạn cùng phòng đã huỷ ghép bàn. | Ghép từ phòng, người cùng phòng bấm HUỶ GHÉP (câu sau khi không rõ tên) | `Online/OnlineMenu.cs` `MateCancelledNotice`, `MateCancelledText` | | |
| 7 | Mất kết nối | Bong bóng trên ghế người đang rớt mạng trong Phòng chờ | `Lobby/LobbySeatView.cs` | | |
| 8 | ĐANG MỞ… | Chữ nút MỞ PHÒNG lúc chờ máy chủ | `Menu/ModeSelectPopup.cs` | | |
| 9 | Không mở được phòng. Kiểm tra mạng rồi thử lại. | MỞ PHÒNG thất bại | `Online/OnlineMenu.cs` `RoomFailedText` | | |
| 10 | Ván đã kết thúc do máy chủ vừa cập nhật. | Đang chơi ván online thì máy chủ deploy, hoặc mở game lại sau deploy | `Net/MatchSession.cs` `OutdatedText` + máy chủ `Server/worker/src/do/matchDO.ts` `OUTDATED` (sửa cả hai) | | |

## Đăng nhập và tên (Đợt 4, 6)

| # | Câu | Khi nào hiện | Trong code | Duyệt | Sửa thành |
|---|---|---|---|---|---|
| 11 | Tiêu đề **CHƯA ĐĂNG NHẬP ĐƯỢC**, nội dung "Không khởi động được dịch vụ đăng nhập. Hãy cập nhật Google Play services rồi thử lại." | Firebase không khởi động được (Android có Google Play services cũ) | `UI/NoticeDialog.cs` `ShowServiceUnavailable`, `Account/AuthTypes.cs` `ServiceUnavailableText` | | |
| 12 | Tài khoản này không còn, đăng ký lại nhé | Màn Xác minh email khi tài khoản đã bị xoá | `Login/VerifyView.cs` | | |
| 13 | Phiên đăng nhập đã hết hạn. Hãy đăng xuất rồi đăng nhập lại nhé | Cài đặt ▸ liên kết, Thêm email khi phiên đã hết hạn | `Account/AuthTypes.cs` `SessionExpiredText` | | |
| 14 | Không đổi được tên. Kiểm tra mạng rồi thử lại. | Đổi tên lúc mất mạng (tắt mạng rồi bấm LƯU) | `Settings/RenameDialog.cs` `OfflineText` | | |
| 15 | Tên có từ không phù hợp | Đặt / đổi tên có từ cấm (vd "Capy dm") | `Account/NameRules.cs` `HintBanned` | | |

## Sửa sau lượt soát Unity (Phụ lục 60)

| # | Câu | Khi nào hiện | Trong code | Duyệt | Sửa thành |
|---|---|---|---|---|---|
| 16 | `<tên>` mất kết nối quá lâu nên ghép bàn đã huỷ. / Bạn cùng phòng mất kết nối quá lâu nên ghép bàn đã huỷ. | Ghép từ phòng, người cùng phòng mất mạng quá 10 phút lúc đang tìm | `Online/OnlineMenu.cs` `MateCancelledNotice`, `MateOfflineText` | | |
| 17 | Bạn vừa mở nhiều ván quá. Chờ 45 giây rồi thử lại nhé! (chờ từ 1 phút trở lên thì "Chờ 3 phút…") | Mở quá 10 ván Chơi với máy / Hướng dẫn trong 10 phút | `Net/SoloMatch.cs` `TooManyText` | | |

## Ghi công FMOD (Phụ lục 62)

| # | Câu | Khi nào hiện | Trong code | Duyệt | Sửa thành |
|---|---|---|---|---|---|
| 19 | Made with FMOD Studio / by Firelight Technologies Pty Ltd. | Cài đặt, chân cột trái ngay trên "Phiên bản" (màn hình chính) — bắt buộc theo giấy phép FMOD miễn phí; để tiếng Anh theo cách ghi công thường thấy | `Editor/SettingsPopupBuilder.cs` `BuildFooter`, chạy lại **Dựng pop-up Cài đặt** | | |

## Thêm email chỉ gắn sau khi xác minh (lỗi 4.10, 02/12/2026 — Phụ lục 67)

| # | Câu | Khi nào hiện | Trong code | Duyệt | Sửa thành |
|---|---|---|---|---|---|
| 20 | Link xác minh đã hết hạn. Bấm Gửi lại thư nhé | Hộp THÊM EMAIL bước 2, bấm XÁC MINH sau hơn **30 phút** kể từ lần gửi thư (rà lỗi 02/12 #30: trước là 24 giờ) | `Settings/LinkEmailDialog.cs` `Submit` | | |
| 21 | Bấm link trong thư, rồi mở lại THÊM EMAIL để hoàn tất liên kết và nhận quà | Thông báo nhỏ khi đóng hộp THÊM EMAIL ở bước 2 (đã gửi thư, chưa xác minh). Thay câu cũ "Xác minh email trong thư để hoàn tất liên kết và nhận quà" (câu cũ đúng khi email đã gắn từ bước 1, nay không còn) | `Settings/SettingsPopup.cs` (`LeftUnverified`) | | |

## Sửa lỗi rà 02/12, Đợt A — tài khoản & phiên (Phụ lục 69)

| # | Câu | Khi nào hiện | Trong code | Duyệt | Sửa thành |
|---|---|---|---|---|---|
| 22 | Tài khoản Google an@gmail.com bị khoá. Cần hỗ trợ, gửi email tới … kèm thông tin tài khoản này. (Email / Facebook tương tự; không biết là tài khoản nào thì "Tài khoản của bạn bị khoá.") | Hộp TÀI KHOẢN BỊ KHOÁ khi đăng nhập ở màn Đăng nhập bằng tài khoản đã bị khoá — chưa có ID nên ghi cách đăng nhập + email (#8). Khi có ID vẫn là câu cũ "Tài khoản ID … bị khoá … kèm ID này." | `UI/NoticeDialog.cs` `ShowBanned`; `Account/FirebaseAccountService.cs` (`bannedWho`) | | |
| 23 | Tài khoản đã gắn email an@gmail.com. Hãy đăng nhập bằng email này nhé. | Màn Đăng nhập, khi khách vừa Thêm email (máy chủ đã gắn) mà app chưa kịp đăng nhập lại (mất mạng, tắt app) rồi mở lại game (#7) | `Login/LoginScreen.cs` `OpenRoutine` | | |

**Mẫu thư xác minh trên Firebase Console (#27, user tự sửa):** Firebase Console ▸ Authentication ▸ Templates ▸ Email address verification ▸ biểu tượng bút. Thêm vào cuối thư: "Nếu bạn không tự thêm email này vào Coinpybara, đừng bấm link — cứ bỏ qua thư này." (Firebase cho sửa tên người gửi, tiêu đề; thân thư có thể bị khoá tuỳ dự án — không sửa được thì báo mình.)

## Câu cũ nay đã sai

| # | Câu | Vì sao sai | Trong code | Duyệt | Sửa thành |
|---|---|---|---|---|---|
| 18 | Đấu 3 máy ngay, không cần mạng. (thẻ Chơi với máy ở bảng CHẾ ĐỘ, số máy đổi theo lựa chọn) | Từ 29/11 Chơi với máy chạy trên máy chủ (`POST /v1/solo`), và từ 30/11 không có mạng thì không vào được game. Câu "không cần mạng" không còn đúng. | `Editor/OnlineBuilder.cs` (`p.bots.description`, `descriptionFormat`). Sửa xong chạy lại **Dựng giao diện online** | ✅ user chốt 02/12 | Đấu 3 máy ngay, không chờ ghép. (đã sửa builder — Phụ lục 70) |

## Sửa lỗi rà 02/12, Đợt B — Phòng chờ, ghép bàn, ván online, Hướng dẫn (Phụ lục 70)

| # | Câu | Khi nào hiện | Trong code | Duyệt | Sửa thành |
|---|---|---|---|---|---|
| 24 | CÓ LỖI XẢY RA / Có lỗi xảy ra. Đang vào lại màn chơi… | Màn Hướng dẫn bắt buộc 1–3 mà máy chủ lỗi / ván không còn (#19): hộp này hiện 2 giây rồi tự qua Loading mở lại đúng màn (không có nút về màn hình chính) | `Core/GameManager.cs` `ForcedTutorialErrorText` | | |
| 25 | Bạn tạm thời bị khóa ghép trận do từ chối ghép trận. Mở lại sau: 4:59 | Phòng chờ, chủ phòng bấm XUẤT PHÁT khi chính mình đang bị khoá ghép (#18). Ghép với câu khoá có sẵn của màn hình chính; người khác bị khoá thì câu máy chủ gửi "… đang bị khoá ghép trận." | `Net/NetRoomService.cs` (tin `error` `banned`) | | |

## Ghi chú

- Câu 10 có ở cả app lẫn máy chủ. Đổi thì sửa cả hai chỗ, rồi deploy máy chủ.
- Câu 3, 4, 5, 9 hiện ở màn hình chính (hộp "Phòng đã đóng" hoặc thông báo nhỏ). Câu 6, 16 hiện ở Phòng chờ sau khi cả nhóm về lại.
- Muốn thấy câu 4, 5, 10 khi test trên máy: chạy `npm run dev` trong `Server/worker`, tắt rồi chạy lại cùng thư mục lưu. Máy chủ trên máy coi mỗi lần chạy lại là một lần deploy.
