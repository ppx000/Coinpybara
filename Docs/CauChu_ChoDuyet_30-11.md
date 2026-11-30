# Câu chữ mới chờ duyệt — đợt sửa lỗi 30/11/2026

Các câu dưới đây do Claude và các agent tự đặt trong đợt sửa lỗi 30/11 (Phụ lục 58 và 60 trong `walkthrough.md`). User chưa duyệt. User sẽ xem từng câu khi chạy thử game.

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

## Câu cũ nay đã sai

| # | Câu | Vì sao sai | Trong code | Duyệt | Sửa thành |
|---|---|---|---|---|---|
| 18 | Đấu 3 máy ngay, không cần mạng. (thẻ Chơi với máy ở bảng CHẾ ĐỘ, số máy đổi theo lựa chọn) | Từ 29/11 Chơi với máy chạy trên máy chủ (`POST /v1/solo`), và từ 30/11 không có mạng thì không vào được game. Câu "không cần mạng" không còn đúng. Gợi ý: "Đấu 3 máy ngay, không chờ ghép." | `Editor/OnlineBuilder.cs` (`p.bots.description`, `descriptionFormat`). Sửa xong chạy lại **Dựng giao diện online** | | |

## Ghi chú

- Câu 10 có ở cả app lẫn máy chủ. Đổi thì sửa cả hai chỗ, rồi deploy máy chủ.
- Câu 3, 4, 5, 9 hiện ở màn hình chính (hộp "Phòng đã đóng" hoặc thông báo nhỏ). Câu 6, 16 hiện ở Phòng chờ sau khi cả nhóm về lại.
- Muốn thấy câu 4, 5, 10 khi test trên máy: chạy `npm run dev` trong `Server/worker`, tắt rồi chạy lại cùng thư mục lưu. Máy chủ trên máy coi mỗi lần chạy lại là một lần deploy.
