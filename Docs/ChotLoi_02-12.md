# Chốt cách sửa lỗi — đợt rà 02/12/2026

Rà bằng đọc code (10 vùng, 132 tác tử, mỗi lỗi có người kiểm chứng độc lập): 49 lỗi mới (#1–#49), 43 mục đã biết còn mở (K1–K43). User chốt từng mục ngày 02/12. Mọi kết luận là đọc code, chưa chạy trong Unity.

Báo cáo đầy đủ (vị trí, ví dụ, hướng sửa từng lỗi): `Docs/BaoCao_RaLoi_02-12.md`.

Thứ tự làm (user chốt): **A → B → C → D → E → F**, rồi tới **dự án máy chủ giữ dữ liệu**. Mỗi đợt: test máy chủ, kiểm biên dịch, Phụ lục mới trong walkthrough.md, deploy khi cần (user cho phép, không cần hỏi). Làm xong mục nào thì đánh dấu ✅ ở đây.

Cần deploy thì cứ làm, không coi là điểm trừ khi chọn cách sửa (user 02/12: "không phải sợ deploy").

> **Cập nhật 03/12 tối: Đợt D (Phụ lục 72), E, F (Phụ lục 73) xong, F đã deploy (7041e287). Dự án máy chủ giữ dữ liệu: Đợt 0–3 code xong, làm tiếp từ Đợt 4 — xem `Docs/BanGiao_03-12.md`.** (Ghi chú dừng 02/12 tối:) xong A (Phụ lục 69), B (70), C (71); máy chủ đã deploy bản `5de4e1bc` (A + B), dự
> án FMOD đã đồng bộ + build. Chưa chạy thử trong Unity. Việc user còn treo trước khi thử: chạy **Coinpybara ▸ Âm thanh ▸ FMOD:
> đồng bộ + build**, **Dựng giao diện online**, **Dựng màn Loading + Đăng nhập**; sửa mẫu thư xác minh trên Firebase Console
> (#27); nghe thử theo Phụ lục 71.

## Đợt A — Tài khoản & phiên (xong 02/12, Phụ lục 69 — đã deploy bản 16847776, chưa chạy thử trong Unity)

- [x] ✅ **#4, #5, #6** Bị đẩy ra (cùng tài khoản vào ở máy khác) lúc đang ở ván online, màn Loading hay Phòng chờ: gửi lệnh rời phòng / huỷ vé TRƯỚC khi đăng xuất, rồi chuyển ngay về scene Loading; hộp ĐĂNG NHẬP Ở MÁY KHÁC hiện ở đó.
- [x] ✅ **#24** Mọi lệnh nhận 403 `kicked` (Chơi với máy, vào phòng, ghép bàn, nối ván) đều xử như bị đẩy ra như trên; kết nối WebSocket hỏng lúc bắt tay thì kiểm phiên ngay.
- [x] ✅ **#25** Máy đã bị đẩy ra thì không tự đăng nhập lại sau khi máy chủ gắn email xong (`FinishLinkEmail`).
- [x] ✅ **#26** Mọi chỗ tự đăng xuất (ResumeSession: hết phiên, bị khoá) đều ngắt kết nối phiên + dừng đồng bộ như nút Đăng xuất.
- [x] ✅ **#7** Khách bị thu hồi vé (máy chủ đã gắn email mà app chưa kịp đăng nhập lại) thì coi là hết phiên, báo "Hãy đăng nhập bằng email vừa gắn". Phần quà liên kết bị mất: để dự án máy chủ (máy chủ tặng quà ngay lúc gắn email).
- [x] ✅ **#8** Hộp TÀI KHOẢN BỊ KHOÁ: lấy ID trước khi đăng xuất; ở màn Đăng nhập (không có ID) ghi email / cách đăng nhập vừa dùng thay ID.
- [x] ✅ **#27** Chấp nhận kẽ hở "chủ thật của email lỡ bấm link"; ghi vào mục Đã biết (README + phụ lục). Mình viết sẵn chữ cho mẫu thư xác minh, user tự sửa trên Firebase Console: "Nếu bạn không tự thêm email này vào Coinpybara, đừng bấm link".
- [x] ✅ **#28** Máy chủ đổi lỗi `INVALID_EMAIL` của Firebase thành mã `invalid_email` (app đã có câu báo). Thêm test.
- [x] ✅ **#29** Chỉ ghi `verified` sau khi xoá tài khoản tạm thành công; lần thử lại vẫn tra tài khoản tạm, không còn nguyên thì báo `taken`. Thêm test.
- [x] ✅ **#30** Hạn chờ xác minh email đổi **24 giờ → 30 phút**, tính từ lần gửi thư gần nhất (ghi mốc lên tài khoản tạm để người sau đọc được). Sửa README / câu chữ nào nhắc 24 giờ. Thêm test.
- [x] ✅ **#31** Hộp THÊM EMAIL: mỗi lần mở có số lượt riêng, bỏ qua trả lời của lượt cũ.
- [x] ✅ **K4** Giới hạn Thêm email: mỗi tài khoản tối đa 5 thư / giờ (đếm trên PlayerDO), quá thì `too_many`.
- [x] ✅ **#32** Đăng ký, TÔI ĐÃ XÁC MINH, BẮT ĐẦU ở màn Đăng nhập cũng bị chặn khi bảo trì / bắt cập nhật.
- [x] ✅ **#33** Đọc JSON của /v1/health không tự đổi chữ thành ngày giờ (`DateParseHandling.None`).
- [x] ✅ **#34** Bảo trì: máy chủ từ chối mọi lệnh (trừ /v1/health); app nhận lời từ chối ở đâu cũng **về màn Loading, GIỮ đăng nhập**, hiện hộp BẢO TRÌ (không vào game được; hết bảo trì thì vào thẳng). Bắt cập nhật (MIN_APP_VERSION) **giống hệt** với hộp CÓ BẢN MỚI (máy chủ từ chối app cũ). Không đăng xuất: khách bị đăng xuất là mất hẳn tài khoản (user chốt lại 02/12). Sửa README cho khớp.
- [x] ✅ **K22** Máy chủ tự kiểm tài khoản bị khoá (hỏi Firebase) khi nhận phiên và định kỳ; bị khoá thì đẩy ra ngay với hộp TÀI KHOẢN BỊ KHOÁ.
- [x] ✅ **K24** Bỏ đường cũ cho app cũ: `?token=`, `POST /v1/rooms`, lệnh không kèm mã phiên. Sửa test e2e. APK cũ phải cài bản mới.

## Đợt B — Phòng chờ, ghép bàn, ván online, Hướng dẫn (xong 02/12, Phụ lục 70 — đã deploy bản 5de4e1bc, chưa chạy thử trong Unity; user chạy lại Dựng giao diện online cho K3)

- [x] ✅ **#15** Người đã có ghế nối lại một phòng đã XUẤT PHÁT thì máy chủ gửi lại `goMatchmaking` (kèm mã vé) hoặc `goMatch`.
- [x] ✅ **#16** HUỶ GHÉP ngay sau TÌM VÁN: app chặn kết nối đã bỏ gửi `queue`; máy chủ chỉ xếp vé khi kết nối còn mở, kết nối đóng thì huỷ vé.
- [x] ✅ **#17** Nhận tin vào ghép bàn khi đang mở Kho đồ / Hồ sơ trong Phòng chờ: tự đóng (đồ đã đổi vẫn giữ), mở màn ghép và xác nhận ngay.
- [x] ✅ **#18** Máy chủ từ chối vì đang bị khoá ghép: hiện câu khoá có sẵn (kèm thời gian còn lại) ở Phòng chờ và TÌM VÁN; app cập nhật giờ khoá theo máy chủ.
- [x] ✅ **#48** So hạn khoá ghép với giờ máy chủ (ServerClock), không dùng giờ điện thoại.
- [x] ✅ **#49** Rời phòng khi kết nối phòng đang nối lại: app huỷ kết nối đó trước khi gửi lệnh rời; máy chủ không cho kết nối cũ của người vừa rời vào lại.
- [x] ✅ **K35** (lỗi 3.7) Tạo ván xong mới báo "ghép xong"; tạo hỏng thì đưa cả bàn về hàng chờ, không khoá ai.
- [x] ✅ **#14** Lớp mờ "bày lại bàn": ẩn và gỡ khung chữ ngay trước khi nhân bản (OnlineMatchHud.cs).
- [x] ✅ **#39** Vào lại ván từ màn Loading: chạy hộp ĐANG ĐƯA BẠN VỀ BÀN xong rồi mới mở phiên ván và báo `loaded`.
- [x] ✅ **#41** Rời ván Chơi với máy khi kết nối chưa mở: gửi lệnh rời qua HTTP (thêm đường máy chủ).
- [x] ✅ **#40** Sửa README (dòng ~224) và chú thích matchHost.ts: Chơi với máy CÓ bước chờ load 60 s; ghi hệ quả với app cũ vào Đã biết.
- [x] ✅ **#47** Ảnh chụp ván của máy chủ kèm cờ "đã từng vào tù" cho từng ghế; app đọc lại khi dựng bàn (thành tựu Ra Tù Làm Vua).
- [x] ✅ **#19** Màn Hướng dẫn bắt buộc 1–3: hai hộp VÁN ĐÃ KẾT THÚC / CHƯA VÀO ĐƯỢC VÁN hiện "Có lỗi xảy ra" rồi tự qua Loading mở lại đúng màn đó (không có lối về màn chính).
- [x] ✅ **K8** Đào gốc chuyện thanh thời gian chạy ngầm dưới bảng BẮT ĐẦU của Hướng dẫn.
- [x] ✅ **K3** Câu thẻ Chơi với máy đổi thành "Đấu 3 máy ngay, không chờ ghép." (builder; user chạy lại Dựng giao diện online).
- [x] ✅ **K7** Mở lại game giữa màn Đặt tên: vẫn điền sẵn tên gợi ý từ Google / Facebook.

## Đợt C — FMOD (6 lỗi + Đợt 4 + Đợt 3) (xong 02/12, Phụ lục 71 — dự án FMOD đã đồng bộ + build; chưa chạy thử trong Unity, chưa nghe; user chạy menu FMOD: đồng bộ + build)

- [x] ✅ **#9** Giao việc to dần / nhỏ dần nhạc cho FMOD (AHDSR trên từng bài, dừng kiểu ALLOWFADEOUT), bỏ crossfade bằng coroutine; không bài nào bị quên.
- [x] ✅ **#10** Dựng lại bàn giữa minigame: phát nhạc minigame và nhớ nhạc ván như thường; "quay về" mà chưa nhớ bài nào thì phát nhạc ván.
- [x] ✅ **#35** Tiếng bấm nút thành thành phần riêng trên nút (bắt cú chạm), không bị `RemoveAllListeners` xoá.
- [x] ✅ **#36** FMOD khởi tạo lỗi: thử 3 lần cách 1 s; vẫn hỏng thì chạy không tiếng (ghi log); thử lại ở lần Loading sau và lúc quay lại từ nền.
- [x] ✅ **#37** Sidechain hạ nhạc khi có giọng đọc lấy tín hiệu SAU mức Hiệu ứng (tắt Hiệu ứng thì không hạ nhạc). Làm cùng Đợt 3.
- [x] ✅ **#38** Sự kiện tự tạo lúc dựng lại bàn được đánh dấu, MatchAudio không phát tiếng; ảnh chụp ván gửi kèm giá sàn để cao độ tiếng đặt giá đúng.
- [x] ✅ **K14** Xu bay về cao dần theo từng đồng như Ngọc.
- [x] ✅ Đợt 4 (K10, K11) và Đợt 3 như kế hoạch FMOD đã chốt: thông số từng âm vào FMOD, SoundCatalog chỉ giữ mã, bỏ MainMixer, menu build bank + menu kiểm tra sự kiện; sidechain giọng đọc; Tension 5 s cuối lượt đặt giá của mình. Không làm snapshot pop-up (K12 đóng); hạ nhạc cho âm lớn (K13) chờ chơi thử.

## Đợt D — Công cụ Editor (xong 03/12, Phụ lục 72 — chưa chạy thử trong Unity)

- [x] ✅ **#11–#13, #42–#46** Sửa cả 8 lỗi công cụ Bake lại texture mô hình nhân vật (UV gốc lấy sai lúc, mipmap bị tắt lại, thiếu khai báo phụ thuộc, file dở dang, nhận diện theo thư mục, menu nhắc ModelUvInset không tồn tại…). User chạy menu Bake rồi xem Capy Gà.
- [x] ✅ **K5** FigmaSkin ghi số theo chuẩn cố định để .meta không đổi qua lại giữa hai máy (kiểm nguyên nhân trước).
- [x] ✅ **K29** Log đo thời gian diễn từng loại sự kiện (Editor / bản dev). User chơi vài ván gửi log, mình chỉnh pacing.ts.

## Đợt E — Tài liệu (xong 03/12)

- [x] ✅ 13 chỗ tài liệu sai và 13 mục đã xong nhưng tài liệu vẫn ghi chưa (Docs/BaoCao_RaLoi_02-12.md, mục 4 và 5).
- [x] ✅ **#1** Ghi Đã biết: máy có dữ liệu bản trước 01/12 mà đăng nhập ở màn Đăng nhập lần đầu thì dữ liệu trên máy bị xoá. Chỉ máy thử dính; không sửa.
- [x] ✅ **K9** Ghi README: không dùng deploy từng phần (gradual deployment).
- [x] ✅ **K34** Ghi vào handoff Xếp hạng: người Rời ván **thua thì vẫn bị trừ điểm, thắng thì không được cộng**; người còn lại tính điểm như thường (thay quyết định cũ "không tính điểm ván có người rời").

## Đợt F — Tính năng mới (xong 03/12, Phụ lục 73 — đã deploy bản 7041e287, chưa chạy thử trong Unity)

- [x] ✅ **K19** (user chốt 03/12: giống hệt từng chữ mới là trùng — hoa/thường, dấu khác là tên khác) Tên duy nhất: máy chủ giữ danh bạ tên (Durable Object); đặt / đổi tên thì kiểm và giữ chỗ, xoá tài khoản thì trả tên. Hỏi khi làm: so trùng có phân biệt hoa / thường, dấu không.
- [x] ✅ **K20** (user chốt 03/12: đọc bằng `npm run feedback`) Góp ý gửi lên máy chủ (giới hạn số lần gửi), cất trong Durable Object. Hỏi khi làm: user đọc góp ý bằng cách nào.
- [x] ✅ **K33** (user chốt 03/12: giữ hộp VÁN ĐÃ KẾT THÚC, thêm Hồ sơ ▸ LỊCH SỬ ĐẤU 20 ván, không chấm đỏ) Khung Lịch sử đấu cho ván kết thúc lúc vắng: dữ liệu + code + giao diện tạm, sau này chỉ gắn assets / đổi UI. Đề xuất 2–3 phương án thiết kế khi làm.

## Dự án máy chủ giữ dữ liệu (sau F)

Bỏ mức "Lưu hộ" (đổi quyết định 01/12): Cửa hàng, Rung Cây (ngẫu nhiên + pity trên máy chủ), quà 7 ngày, gói ưu đãi, nạp Ngọc, nhiệm vụ, thành tựu, hộp thư, mở tính năng, trang bị, tiến độ Hướng dẫn đều thành lệnh gửi máy chủ; app chỉ hiển thị. Gồm luôn:

- ✅ **#2, #3, #20–#23** lỗi đồng bộ lưu hộ (tự hết khi bỏ lưu hộ; trước đó không sửa). Xong 04/12 (code + deploy, chưa chạy thử Unity — Phụ lục 74–75).
- ✅ **#7** phần quà liên kết; **K16, K17, K21** (409 không cập nhật giao diện, khách xoá game mất dữ liệu, quà do máy tự tạo). Xong 04/12 (code + deploy, chưa chạy thử Unity — Phụ lục 74–75).
- ✅ **K27** hồ sơ người khác có số liệu thật; **K32** xoá thư; **K38** bỏ kiểm "mức 1". Xong 04/12 (code + deploy, chưa chạy thử Unity — Phụ lục 74–75).
- **K40** nạp Ngọc thật (Google Play Billing, máy chủ xác nhận hoá đơn): làm sau dự án này, trước khi phát hành.

## Không sửa / đóng / để sau

- **#1** không sửa (xem Đợt E). **K2** đóng (không bao giờ có xu 3 chữ số). **K12** đóng. **K18** đóng (chỉ tài khoản thử). **K25** đóng (không cần số lá chồng bài). **K28** không thưởng Quýt / Ngọc khi thắng ván. **K37** che từ cấm vậy là đủ.
- Để sau: **K1** texture bục bẩn; **K6** treo "Đang mở Google…" trong Editor; **K13** hạ nhạc cho âm lớn (chờ chơi thử); **K23** chốt chặn (bật Rate limiting rule miễn phí của Cloudflare khi gần phát hành); **K26** hai bước giả ở Loading; **K30** đồng hồ bảng chọn đối thủ / bảo vật; **K31** Xung khắc / Cộng hưởng (hỏi 9 câu sau các đợt sửa); **K36** deploy đẩy mọi người ra (tới khi phát hành); **K39** máy ẩn danh chỉ giấu trên giao diện; **K41** Xếp hạng, bạn bè; **K42** Trang phục, Mặt thẻ, tiếng Anh, Thông báo; **K43** Apple / iOS.

## Việc của user khi chơi thử

- **K15** Nghe gacha_legend và claw, thấy dài thì báo.
- **K29** Chơi vài ván online có bật log đo nhịp (sau Đợt D), gửi log.
- Sau Đợt A: sửa mẫu thư xác minh trên Firebase Console (#27).
- 38 việc khác cần user làm (chạy thử Phụ lục 56–68, build APK mới, duyệt câu chữ, chọn âm…) nằm trong Docs/BaoCao_RaLoi_02-12.md mục 3, chưa xét lại.
