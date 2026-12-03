# Lỗi tồn đọng Coinpybara — rà ngày 02/12/2026

Mọi kết luận là từ đọc code, chưa chạy trong Unity, chưa build, chưa thử trên Android.

Tổng: 49 lỗi mới đã kiểm chứng (2 mức cao, 17 mức vừa, 30 mức thấp), 43 mục đã biết còn mở, 38 việc cần bạn làm hoặc quyết, 13 chỗ tài liệu cần sửa, 13 mục đã xong nhưng tài liệu vẫn ghi là chưa.

## 1. Lỗi mới đã kiểm chứng

### Lưu hộ hồ sơ trên máy chủ

**#1 [CAO] Lần đồng bộ đầu tiên, đăng nhập lại đúng tài khoản cũ ở màn Đăng nhập (vd CHƠI NGAY trả lại khách cũ) thì toàn bộ tiến trình trên máy bị xoá**

- Ở đâu: Assets/Scripts/Loading/LoadingScreenController.cs:361 (Enter → CloudSaveStep(false)); Assets/Scripts/Account/CloudSave.cs:90-117 (Decide)
- Vì sao: Mọi đường qua màn Đăng nhập tải hồ sơ với allowMigrate = false. Máy chưa đồng bộ lần nào (KOwner rỗng) mà máy chủ chưa có hồ sơ thì Decide rơi vào nhánh ResetAll() rồi đẩy bản rỗng lên máy chủ, trái với lỗi 4.2 (user chốt 'CHƠI NGAY vào lại đúng khách cũ') và Phụ lục 65 ('dữ liệu bản cũ đưa lên một lần').
- Ví dụ: Khách có Quýt, Ngọc, đồ từ bản trước 01/12 cập nhật app. Lần mở đầu, Firebase nạp phiên chậm hơn 3 s nên ra màn Đăng nhập. Bấm CHƠI NGAY thì Firebase trả lại đúng khách cũ, CloudSave.Load(uid, false) gọi ResetAll và PUT bản rỗng lên thành rev 1, không lấy lại được. Rất dễ gặp ngay lần chạy thử đầu trong Editor.
- Hướng sửa: Khi SignIn(Guest) trả lại khách cũ thì AuthResult mang cờ 'phiên có sẵn' và Enter truyền allowMigrate = true. Với đường Google/Email đăng nhập lại thì cần user quyết.

**#2 [CAO] Mất trả lời của PUT /v1/profile (mạng chập, hết 15 s) thì lần gửi lại bị 409 bởi chính lần ghi trước, máy nạp lại bản cũ của mình và mất mọi thay đổi sau đó**

- Ở đâu: Assets/Scripts/Account/CloudSave.cs:273 (OnConflict → Take); CloudSave.cs:241-244 (nhánh mã 0); Server/worker/src/game/profile.ts:157-161 (applyPut)
- Vì sao: Máy chủ không nhận ra lần ghi trùng. Nó đã ghi rev r+1 nhưng máy nhận mã 0 nên vẫn giữ KRev = r, 10 s sau gửi lại baseRev r và nhận 409 kèm chính bản vừa gửi. OnConflict coi đó là 'máy khác vừa lưu' rồi Take ghi đè PlayerPrefs. Lúc mở lại game, Decide cũng Take bản cũ vì Rev lệch, nên có thể mất cả buổi chơi lúc mất mạng.
- Ví dụ: Thắng ván, máy chủ ghi rev 6 đúng lúc điện thoại đổi Wi-Fi sang 4G nên máy báo mã 0. Trong 10 s chờ, người chơi quay Rung Cây 10 lượt và mua đồ. Lần gửi lại nhận 409 {rev 6, bản cũ}: nhân vật vừa quay và món vừa mua biến mất, log ghi 'Tài khoản vừa được lưu từ máy khác'.
- Hướng sửa: Nhớ chuỗi đã gửi mà chưa có trả lời; nếu 409 trả về đúng chuỗi đó thì xử như 200 (SetMeta) rồi gửi tiếp. Cách khác: cho máy chủ nhận một mã ghi để bỏ qua lần ghi trùng.

**#3 [VỪA] Bị đẩy ra đúng lúc đang tải hồ sơ: lời trả GET về muộn vẫn chạy Decide/Begin cho tài khoản đã đăng xuất, đăng nhập lại thì bỏ qua bước tải**

- Ở đâu: Assets/Scripts/Account/CloudSave.cs:86 (callback Load không kiểm lượt); CloudSave.cs:149 (Halt); Assets/Scripts/Account/CloudSaveStep.cs:52
- Vì sao: Halt() chỉ đặt activeUid = null. GET đang chạy vẫn trả về, ghi PlayerPrefs (Take/ResetAll), đặt KOwner và Begin(uid) cho tài khoản đã đăng xuất. Đăng nhập lại đúng tài khoản đó thì CloudSave.Loaded = true nên vào game bằng bản cũ. Đăng nhập tài khoản khác trước khi GET cũ về thì dữ liệu tài khoản cũ có thể đè lên máy, và đồng bộ của tài khoản mới dừng.
- Ví dụ: Máy 1 vừa nhận phiên, GET /v1/profile đang chạy thì máy 2 đăng nhập cùng tài khoản. Máy 1 bị đẩy ra, GET về và chạy Begin(A); máy 2 chơi tiếp lên bản N+3. Máy 1 bấm ĐĂNG NHẬP LẠI vào A thì không tải lại, hiện bản N. Lần PUT đầu bị 409 và mất số Quýt vừa thắng.
- Hướng sửa: Halt và Load tăng một số lượt; callback của GET so lại lượt đó và kiểm uid == PlayerId trước khi Decide/Begin.

**#20 [THẤP] Menu Editor 'Xoá tiến trình người chơi' ghi là chỉ xoá PlayerPrefs của máy này nhưng thực ra xoá luôn bản lưu hộ trên máy chủ**

- Ở đâu: Assets/Editor/MainMenuBuilder.cs:101-108; Assets/Scripts/Tutorial/PlayerProfile.cs:327-358
- Vì sao: PlayerProfile.ResetAll() không xoá coinpybara.save.owner/rev/synced. Lần Play sau, CloudSave coi hồ sơ rỗng là 'thay đổi chưa gửi' và PUT lên máy chủ thật (Editor mặc định dùng máy chủ thật). Câu '(PlayerPrefs của máy này)' trong hộp thoại vì thế sai.
- Ví dụ: User dùng menu này để giả lập 'cài lại vẫn còn đủ đồ' trong Editor, với tài khoản đã đồng bộ tới rev 7. Bấm Play, log ghi 'Trên máy có thay đổi chưa gửi (bản 7)', rồi máy chủ lên rev 8 rỗng: mất Quýt, Ngọc, đồ trên máy chủ.
- Hướng sửa: Sửa câu trong hộp thoại cho rõ là xoá cả bản lưu hộ, hoặc tách thành hai menu: xoá cả máy chủ / chỉ giả lập cài lại (xoá thêm ba khoá coinpybara.save.*).

**#21 [THẤP] Đăng xuất không chặn bấm lặp: lời trả của lần gửi hồ sơ cũ về muộn lại gọi Logout và về Loading, đăng xuất luôn tài khoản vừa đăng nhập**

- Ở đâu: Assets/Scripts/Settings/SettingsPopup.cs:455-463 (LeaveToLoading(false)); Assets/Scripts/Account/CloudSave.cs:155-162, 206-220
- Vì sao: Nhánh Đăng xuất gọi FlushThen mà không có cờ 'đang xử lý' và không kiểm this == null. Bấm lần hai khi PUT còn treo thì Logout chạy ngay; sau đó lời trả của PUT đầu về muộn và chạy lại done cũ: Logout và GoLoading lần nữa. Nếu người chơi đã kịp đăng nhập lại, tài khoản mới bị đăng xuất và phiên bị đóng.
- Ví dụ: Mạng yếu, đang có thay đổi chưa gửi. Bấm ĐĂNG XUẤT không thấy gì nên bấm lại, lần này thoát ra màn Đăng nhập. Đăng nhập Google lại trong khoảng 10 s. PUT đầu hết hạn 15 s, và người chơi vừa vào lại bị đăng xuất kèm toast 'Đã đăng xuất'.
- Hướng sửa: Khoá nút Đăng xuất trong lúc FlushThen; callback chỉ chạy một lần và bỏ qua nếu đã có lượt đăng nhập mới.

**#22 [THẤP] 'Chuyển ra ngoài / tắt game thì gửi ngay' không thật sự gửi trên điện thoại vì lấy vé phải chờ luồng chính**

- Ở đâu: Assets/Scripts/Account/CloudSave.cs:283-288; Assets/Scripts/Account/FirebaseAccountService.cs:95-110 (TokenAsync.ContinueWithOnMainThread)
- Vì sao: OnApplicationPause(true) và OnApplicationQuit có gọi Send, nhưng UnityWebRequest chỉ được tạo trong callback lấy vé Firebase, mà callback này phải chờ luồng chính lúc đó đã dừng. Trên máy chủ thật, PUT không đi trước khi app bị treo hoặc tắt, trái với lời hứa ở CloudSave.cs:15 và Phụ lục 65.
- Ví dụ: Trên điện thoại, nhận thưởng +Ngọc rồi trong 2 s bấm Home và vuốt tắt app. Đăng nhập trên máy tính bảng và chơi tiếp, máy chủ lên rev mới. Hôm sau mở điện thoại thì máy Take bản máy chủ: phần Ngọc vừa nhận mất trên cả hai máy.
- Hướng sửa: Giữ sẵn một vé còn hạn để lúc ra nền gửi được ngay mà không chờ callback, hoặc sửa tài liệu cho đúng.

**#23 [THẤP] Xoá tài khoản mà máy không nhận được trả lời: máy tiếp tục lưu và tạo lại hồ sơ trên máy chủ cho tài khoản đã xoá**

- Ở đâu: Assets/Scripts/Account/CloudSave.cs:265-269 (OnConflict với profile null); Assets/Scripts/Account/FirebaseAccountService.cs:660-683 (AfterServerDelete)
- Vì sao: Máy chủ đã xoá tài khoản Firebase và wipe PlayerDO, nhưng máy nhận mã 0 nên không gọi Forget(). Vé cũ còn hạn tới 1 giờ; lần PUT sau nhận 409 {rev 0, null}, OnConflict đặt SetMeta(0, '') rồi PUT baseRev 0 được nhận. Hồ sơ của tài khoản đã xoá nằm lại máy chủ mãi, trái với README 'Xoá tài khoản xoá luôn hồ sơ'.
- Ví dụ: Bấm Xoá tài khoản (hoặc khách bấm Đăng xuất) lúc mạng chập chờn. Máy hiện toast mất mạng và người chơi vẫn ở trong game. Chơi một ván thì PUT tạo lại rev 1 trên PlayerDO của uid đã bị xoá.
- Hướng sửa: Nhánh xoá gọi CloudSave.Halt trước khi gửi lệnh; gặp 409 kèm profile null thì dừng đồng bộ thay vì đặt lại rev 0.

### Mỗi tài khoản một máy (bị đẩy ra)

**#4 [VỪA] Bị đẩy ra giữa ván online rồi quay lại app sau ≥ 3 s: Dựng lại bàn làm mất hộp ĐĂNG NHẬP Ở MÁY KHÁC, ván kẹt 'Đang kết nối lại…' hoặc nối lại không kèm mã phiên và chơi song song với máy mới**

- Ở đâu: Assets/Scripts/Core/GameManager.cs:505 (Rebuild); Assets/Scripts/Account/SessionLink.cs:126-136 (Kicked); Assets/Scripts/UI/NoticeDialog.cs:57-73
- Vì sao: Rebuild không xét máy đã bị đẩy ra. Hộp đẩy ra nằm trong NoticeDialog của scene cũ nên bị huỷ khi nạp lại scene. Nếu Logout chạy trước thì phiên ván mới không có vé, bị đóng 4401 mãi và RỜI TRẬN cũng treo. Nếu vé được lấy trước lúc Kicked xoá SessionId thì bắt tay không gửi header phiên, máy chủ cho vào và hai máy cùng giữ một ghế.
- Ví dụ: Điện thoại A đang ván online thì khoá màn hình, người chơi đăng nhập cùng tài khoản trên máy B. Mở khoá A sau vài giây: hộp biến mất, sân kẹt 'Đang kết nối lại…', người chơi không biết mình đã bị đẩy ra.
- Hướng sửa: Rebuild bỏ qua khi phiên đã bị đẩy ra, hộp đẩy ra phải sống qua lần đổi scene, và Kicked giữ lại mã phiên cũ thay vì đặt về null.

**#5 [VỪA] Bị đẩy ra lúc màn Loading còn chạy: Loading vẫn kích hoạt scene đích, hộp ĐĂNG NHẬP Ở MÁY KHÁC bị huỷ; máy đã đăng xuất vào màn hình chính hoặc vào ván bằng kết nối mở sẵn**

- Ở đâu: Assets/Scripts/Loading/LoadingScreenController.cs:343-348 (Activate); Assets/Scripts/Account/SessionLink.cs:126-136
- Vì sao: Vòng lặp Loading không xét máy vừa bị đẩy ra. Kết nối ván mở sẵn (ReportLoaded, PrepareTutorial) vẫn sống vì máy chủ chỉ chặn lúc bắt tay, nên máy cũ vào sân và giữ cùng ghế với máy mới. Nếu đích là màn hình chính thì người chơi vào với PlayerId '0000-0000', không còn lưu hộ và không có lời giải thích; trường hợp hiếm thì hộp MẤT KẾT NỐI lặp mãi.
- Ví dụ: A bấm Ghép nhanh, Loading dừng ở 80% chờ cả bàn. Người chơi đăng nhập ở máy B, A hiện hộp đẩy ra. Máy chủ phát 'draw', Loading chuyển vào Gameplay, hộp biến mất và A đánh tiếp, trong khi B cũng được hỏi Vào lại đúng ván đó.
- Hướng sửa: Kicked đặt một cờ để màn Loading dừng hẳn (không Activate) và đóng phiên ván đã mở; hộp đẩy ra phải sống qua lần đổi scene.

**#6 [VỪA] Bị đẩy ra lúc ở Phòng chờ hoặc đang ghép từ phòng: app đăng xuất ngay nên lệnh rời phòng lúc gỡ scene bị NoToken, phòng giữ 'ghế ma'**

- Ở đâu: Assets/Scripts/Account/SessionLink.cs:134 (Logout trong Kicked); Assets/Scripts/Net/NetRoomService.cs:286-329 (Leave/SendLeave)
- Vì sao: LobbyScene.OnUnloaded và MatchmakingOverlay.OnDestroy gọi Rooms.Leave() khi app đã Logout, nên ServerHttp trả NoToken (-1), lệnh không được gửi và cũng không thử lại. RoomDO coi như người chơi rớt mạng: giữ ghế, bỏ Sẵn sàng. Từ Phụ lục 66, quyết định user chốt 27/11 'bị đẩy ra thì rời phòng' không còn chạy.
- Ví dụ: A là chủ phòng có 2 bạn. Người chơi đăng nhập cùng tài khoản ở máy B, A bấm ĐĂNG NHẬP LẠI. Log ghi '[Phòng] Máy chủ không nhận lệnh rời phòng … (mã -1)', ghế A vẫn hiện 'Mất kết nối'. Hai bạn không XUẤT PHÁT được cho tới khi vương miện chuyển sau 60 s rồi mời A ra. Khi chạy máy chủ trên máy, lỗi bị che.
- Hướng sửa: Trong Kicked, gửi lệnh rời phòng/huỷ vé trước khi Logout, hoặc giữ lại vé cũ để gửi lệnh rời.

**#24 [THẤP] 403 'kicked' khi mở ván một người, vào phòng, ghép bàn hay nối ván không được coi là bị đẩy ra: báo 'mã 403' hoặc nối lại vô ích, hộp đẩy ra hiện trễ tới khoảng 30 s**

- Ở đâu: Assets/Scripts/Net/SoloMatch.cs:119-132 (Reason); Assets/Scripts/Net/ServerSocket.cs:100 (403 lúc bắt tay thành 1006)
- Vì sao: Chỉ CloudSave và luồng gắn email gọi SessionLink.KickedByServer khi gặp 403 'kicked'. SoloMatch báo 'Máy chủ đang gặp lỗi (mã 403)'; WebSocket bị 403 lúc bắt tay thì thành mã 1006, nên ván, ghép bàn và phòng tự nối lại vô ích. Hộp đẩy ra chỉ hiện khi kết nối phiên tự nối lại.
- Ví dụ: A mất mạng khoảng 1 phút, trong lúc đó B đăng nhập cùng tài khoản. Có mạng lại, A bấm Chơi với máy và thấy CHƯA VÀO ĐƯỢC VÁN 'mã 403'; bấm THỬ LẠI vẫn 403. Phải đợi phiên nối lại mới hiện ĐĂNG NHẬP Ở MÁY KHÁC.
- Hướng sửa: Các lệnh HTTP bị chặn theo phiên mà nhận 403 'kicked' thì gọi KickedByServer; WebSocket hỏng lúc bắt tay thì cho SessionLink nối lại ngay.

**#25 [THẤP] Bị đẩy ra đúng lúc máy chủ đang hoàn tất Thêm email: app tự đăng nhập lại, bấm ĐĂNG NHẬP LẠI là vào thẳng game và đẩy máy mới ra**

- Ở đâu: Assets/Scripts/Account/FirebaseAccountService.cs:548-551 (FinishLinkEmail gọi SignInWithEmailAndPasswordAsync)
- Vì sao: Máy chủ chỉ kiểm phiên ở đầu lệnh /v1/account/email/finish. Nếu máy bị đẩy ra trong 1–3 s máy chủ đang gọi Firebase, app vẫn tự đăng nhập lại sau khi Kicked() đã Logout. Trái với quyết định user chốt 01/12: máy bị đẩy ra phải đăng nhập lại từ đầu.
- Ví dụ: A (đã liên kết Google) bấm XÁC MINH đúng lúc người chơi đăng nhập Google ở máy B. A nhận 'kicked', sau đó finish trả 200 và A tự đăng nhập lại. Bấm ĐĂNG NHẬP LẠI thì A vào thẳng game và đẩy B ra.
- Hướng sửa: Trước khi đăng nhập lại, nếu User == null hoặc !SessionLink.ReadyFor(uid) thì không đăng nhập lại mà trả Kicked.

**#26 [THẤP] Đăng xuất do ResumeSession (phiên hết hạn / bị khoá) không gọi SessionLink.Stop: đăng nhập lại đúng tài khoản thì không nhận phiên và bị đẩy ra thay vì đẩy máy kia**

- Ở đâu: Assets/Scripts/Account/FirebaseAccountService.cs:225-233 (SignOut trong ResumeSession); Assets/Scripts/Account/SessionLink.cs:35 (ReadyFor)
- Vì sao: Gặp phiên hết hạn hoặc bị khoá, ResumeSession chỉ SignOut, không gọi SessionLink.Stop hay CloudSave.Halt. Đăng nhập lại đúng tài khoản thì ReadyFor và Loaded vẫn true, nên không nhận phiên và không tải hồ sơ. Nếu trong lúc đó máy khác đã nhận phiên thì máy này bị đẩy ra, ngược với quy tắc 'đăng nhập xong thì nhận phiên lại'.
- Ví dụ: Đổi mật khẩu tài khoản email X qua Quên mật khẩu. Máy A qua Loading thì gặp UserTokenExpired, ra màn Đăng nhập và mất mạng một lúc. Người chơi đăng nhập X ở máy B. Đăng nhập lại X ở A thì vào thẳng, vài giây sau A bị đẩy ra còn B giữ tài khoản.
- Hướng sửa: Mọi nhánh SignOut trong ResumeSession đều gọi SessionLink.Stop() và CloudSave.Halt(), giống đường Đăng xuất.

### Thêm email (lỗi 4.10, sửa hôm nay)

**#7 [VỪA] Máy chủ đã gắn email nhưng app chưa kịp đăng nhập lại (mất mạng, hết 15 s, tắt app): mất hẳn quà liên kết, mở lại game thì bị đăng xuất không báo hoặc giữ phiên đã bị thu hồi**

- Ở đâu: Assets/Scripts/Account/FirebaseAccountService.cs:564 (AddGift chỉ ở đây); FirebaseAccountService.cs:228-229 (ResumeSession)
- Vì sao: Luồng mới không ghi cờ KPendingLinkGiftFor, nên quà 300 Ngọc chỉ được tặng ngay sau lần đăng nhập lại thành công trong FinishLinkEmail; đứt ở khe này là mất quà, kể cả khi sau đó đăng nhập bằng email. ResumeSession vẫn coi tài khoản là khách (IsAnonymous trong bản lưu = true), nên lỗi UserTokenExpired không được báo là hết phiên.
- Ví dụ: Bấm XÁC MINH, máy chủ gắn xong và trả 200, nhưng SignInWithEmailAndPasswordAsync gặp mất mạng nên app hiện MẤT KẾT NỐI. Người chơi tắt app. Mở lại thì ra màn Đăng nhập mà không có lời báo, hoặc vào game với phiên hỏng mà Cài đặt vẫn ghi 'Khách'. Quà liên kết không bao giờ tới.
- Hướng sửa: Ghi cờ quà chờ trước khi gọi finish (hoặc để máy chủ đánh dấu quà). ResumeSession coi khách bị thu hồi vé là hết phiên và báo người chơi đăng nhập bằng email.

**#27 [THẤP] Chủ thật của email chỉ cần bấm link xác minh là email vẫn được gắn vào tài khoản khách, về sau chiếm được tài khoản (lỗi 4.10 chưa kín)**

- Ở đâu: Server/worker/src/game/emailLink.ts:382 (finish); emailLink.ts:303-310 (start trả verified)
- Vì sao: Máy chủ lấy emailVerified của tài khoản tạm làm bằng chứng sở hữu, nhưng thư xác minh lại tới hộp thư của chủ thật. Khách gõ nhầm email người khác mà người đó bấm link thì email vẫn gắn vào tài khoản khách, và chủ thật chỉ cần Quên mật khẩu là vào được. Phụ lục 67 và README chưa ghi kẽ hở này; code không có chỗ sửa nhỏ, cần user quyết chấp nhận hay đổi cách làm.
- Ví dụ: Khách gõ nhầm email của anh Bình. Bình bấm link trong thư 'Xác minh email cho Coinpybara'. Khách bấm XÁC MINH, liên kết xong và nhận quà. Ít hôm sau Bình bấm Quên mật khẩu và vào được tài khoản khách cùng toàn bộ Quýt, Ngọc, đồ.
- Hướng sửa: Ghi rủi ro còn lại vào Phụ lục 67 và README để user quyết: chấp nhận, hoặc quay lại xác minh bằng mã.

**#28 [THẤP] Email mà Firebase coi là sai dạng (vd 'an@gmail..com') bị báo 'Có lỗi xảy ra' thay vì 'Email chưa đúng dạng'**

- Ở đâu: Server/worker/src/game/emailLink.ts:199, 214, 293, 322-323 (admin/googleCode); Assets/Scripts/Account/FirebaseAccountService.cs:603-621
- Vì sao: Regex của app và máy chủ đều cho qua những email như 'an@gmail..com'. Firebase trả 400 INVALID_EMAIL, máy chủ đổi thành 'upstream' (502), và app hiện câu lỗi chung. Đây là lỗi lùi từ khi sửa 4.10 (cách cũ báo đúng), trái với README '400 invalid_email'.
- Ví dụ: Khách gõ 'an@gmail..com' rồi bấm TIẾP TỤC: app hiện 'Có lỗi xảy ra, thử lại sau nhé', ô email không báo đỏ, bấm lại bao nhiêu lần cũng vậy.
- Hướng sửa: Trong admin()/googleCode, đổi message INVALID_EMAIL thành mã 'invalid_email' (app đã có sẵn nhánh cho mã này).

**#29 [THẤP] Đã đánh dấu verified thì start/finish bỏ bước kiểm 'còn nguyên': lần thử lại có thể xoá tài khoản mà chủ email đã chiếm**

- Ở đâu: Server/worker/src/game/emailLink.ts:372, 383-385, 291
- Vì sao: finish ghi verified: true trước khi xoá tài khoản tạm. Nếu bước xoá hỏng (Google 5xx, 401), các lần sau start trả verified ngay, còn finish bỏ qua bước kiểm 'còn nguyên' và xoá thẳng tài khoản tạm. Nếu lúc đó chủ thật đã đặt lại mật khẩu hoặc đăng nhập Google vào tài khoản tạm, tài khoản của họ bị xoá, trái với README.
- Ví dụ: Bình (chủ email) bấm link. Khách bấm XÁC MINH nhưng accounts:delete trả 503. Bình dùng Quên mật khẩu rồi chơi bằng tài khoản mailcheck_…. Khách bấm XÁC MINH lần nữa: tài khoản của Bình bị xoá và email được gắn cho khách.
- Hướng sửa: Chỉ ghi verified sau khi remove thành công; hoặc ở lần thử lại vẫn tra tài khoản tạm, nếu còn mà không còn nguyên thì báo taken.

**#30 [THẤP] Luật xoá tài khoản tạm 'quá hạn' của người khác tính từ lúc tạo chứ không từ lần gửi thư gần nhất, nên xoá cả lượt chờ còn hạn**

- Ở đâu: Server/worker/src/game/emailLink.ts:314 (stale theo holder.createdAt)
- Vì sao: Lượt chờ sống 24 giờ tính từ lần gửi thư gần nhất. Nhưng khi người khác bắt đầu với cùng email, máy chủ xét tài khoản tạm 'quá hạn' theo createdAt, mà mốc này không đổi khi gửi lại thư. Vì vậy tài khoản tạm của một lượt chờ còn hạn bị xoá, trái với README.
- Ví dụ: A bắt đầu với x@gmail.com lúc 9:00 ngày 1 và gửi lại thư lúc 8:00 ngày 2. Lúc 9:30 ngày 2, B gõ nhầm đúng email đó: tài khoản tạm của A bị xoá. A bấm XÁC MINH thì báo hết hạn, bấm Gửi lại thư thì báo email đã thuộc tài khoản khác.
- Hướng sửa: Lưu mốc gửi thư gần nhất ở chỗ người sau đọc được (vd trên tài khoản tạm) và tính quá hạn theo mốc đó.

**#31 [THẤP] Bấm HUỶ khi lệnh đang chạy rồi mở lại THÊM EMAIL: trả lời cũ đẩy hộp mới sang bước 2 với ô mật khẩu trống, XÁC MINH luôn báo 'Có lỗi xảy ra'**

- Ở đâu: Assets/Scripts/Settings/LinkEmailDialog.cs:63-71 (Show đặt lại busy), 76-81 (Close), 217-239 (Run)
- Vì sao: Nút HUỶ không bị khoá khi lệnh đang chạy, Show() đặt lại busy và xoá trắng các ô, còn callback cũ không kiểm hộp đã được mở lại hay chưa. Trả lời cũ đưa hộp mới sang bước 2 với mật khẩu rỗng, nên XÁC MINH luôn nhận 400 weak_password. Các biến thể: hai thông báo ngược nhau, hoặc hai lệnh start chạy chồng tự báo 'Email này đã thuộc tài khoản khác'.
- Ví dụ: Mạng chậm, bấm TIẾP TỤC rồi bấm HUỶ, sau đó mở lại THÊM EMAIL. Lệnh start cũ trả Ok, hộp nhảy sang XÁC MINH EMAIL. Bấm XÁC MINH bao nhiêu lần cũng ra 'Có lỗi xảy ra', cho tới khi đóng hộp và gõ lại từ đầu.
- Hướng sửa: Gắn số lượt cho mỗi lần mở hộp và bỏ qua callback của lượt cũ.

### Bảo trì / bắt cập nhật / bỏ bản giả (hôm nay)

**#8 [VỪA] Hộp TÀI KHOẢN BỊ KHOÁ ở màn Loading và màn Đăng nhập luôn ghi ID 0000-0000, nay lại kèm email hỗ trợ thật**

- Ở đâu: Assets/Scripts/Loading/LoadingScreenController.cs:258; Assets/Scripts/Account/FirebaseAccountService.cs:225, 118; Assets/Scripts/Login/LoginScreen.cs:277
- Vì sao: Gặp UserDisabled, ResumeSession gọi SignOut trước khi trả kết quả, nên PlayerId đọc sau đó là '0000-0000'. Ở màn Đăng nhập, lần đăng nhập vừa hỏng nên cũng không có User. Từ Phụ lục 68, hộp bảo người chơi gửi email hỗ trợ 'kèm ID này', vậy là họ gửi một ID không tra ra được tài khoản.
- Ví dụ: Admin vô hiệu tài khoản X trên Firebase Console. X mở game và thấy 'Tài khoản ID 0000-0000 bị khoá. Cần hỗ trợ, gửi email tới … kèm ID này.' Đường Cài đặt có ID đúng, nhưng bấm ĐÃ HIỂU thì về Loading và hiện hộp thứ hai ghi 0000-0000.
- Hướng sửa: Lấy PlayerId trước khi SignOut và đưa vào AuthResult; ở màn Đăng nhập thì ghi email hoặc cách đăng nhập thay cho ID.

**#32 [THẤP] Đăng ký / TÔI ĐÃ XÁC MINH / BẮT ĐẦU ở màn Đăng nhập không xét bảo trì và bắt cập nhật, trái README**

- Ở đâu: Assets/Scripts/Account/FirebaseAccountService.cs:387, 399, 438 (Run(…, false)); Assets/Scripts/Loading/LoadingScreenController.cs:352-418 (Enter); Server/README.md:276
- Vì sao: RegisterEmail, CheckEmailVerified và CreateProfile gọi Run với serverGate = false, và Enter sau màn Đăng nhập không xét lại. Ai đang ở màn Đăng nhập đúng lúc bật MAINTENANCE_UNTIL hay MIN_APP_VERSION vẫn đăng ký được và vào ván Hướng dẫn, trong khi README ghi mọi nút ở màn Đăng nhập đều được xét.
- Ví dụ: Người chơi mới đã qua Loading và đang ở màn Đăng nhập thì admin deploy MIN_APP_VERSION = '0.2.0'. Người chơi Đăng ký, xác minh, đặt tên và vào ván Hướng dẫn bằng app cũ mà không thấy hộp CÓ BẢN MỚI.
- Hướng sửa: Cho ba lệnh này dùng serverGate = true, hoặc sửa README cho khớp với code.

**#33 [THẤP] Ghi MAINTENANCE_UNTIL dạng giờ ISO có giây (vd 2026-12-03T15:00:00) thì app bỏ qua, không hiện bảo trì**

- Ở đâu: Assets/Scripts/Net/ServerStatus.cs:41, 51-52 (Text chỉ nhận JTokenType.String); Assets/Scripts/Net/ServerClock.cs:51 (NetJson.Parse)
- Vì sao: Theo mặc định, JObject.Parse đọc chuỗi dạng ISO 8601 có giây thành JTokenType.Date. Text() vì thế trả null, MaintenanceUntil = null, và bảo trì tắt hẳn mà không có log nào. Các dạng '15:00 hôm nay' hay '2026-12-03 15:00' không bị.
- Ví dụ: Admin đặt MAINTENANCE_UNTIL = '2026-12-03T15:00:00' rồi deploy: không ai thấy hộp MÁY CHỦ ĐANG BẢO TRÌ, mọi người vẫn vào game bình thường.
- Hướng sửa: Cho Text nhận thêm JTokenType.Date, hoặc đọc JSON với DateParseHandling.None.

**#34 [THẤP] Bảo trì / bắt cập nhật chặn cả người đang chơi ở mọi lần qua màn Loading, trái README; người vừa được ghép bàn bị kẹt ở Loading**

- Ở đâu: Assets/Scripts/Account/FirebaseAccountService.cs:212, 728 (ResumeSession → Run(…, true) → ServerStatus.Refresh); Assets/Scripts/Loading/LoadingScreenController.cs:105-113, 247-254
- Vì sao: Mỗi lần nạp scene Loading (vào ván online, Chơi với máy, Hướng dẫn) đều chạy AuthStep, tức ResumeSession có xét bảo trì và gọi thêm một GET /v1/health. README ghi khác: chỉ xét lúc mở game, người đang trong game được chơi tiếp, 'không thêm lượt gọi'. Người vừa được ghép bàn có thể kẹt ở Loading với hộp chỉ có THỬ LẠI, hoặc hộp CÓ BẢN MỚI không đóng được.
- Ví dụ: Đặt MAINTENANCE_UNTIL rồi deploy. Người đang ở màn chính bấm Ghép nhanh và được ghép, vào Loading thì hiện MÁY CHỦ ĐANG BẢO TRÌ. Scene ván không nạp, ghế của họ bỏ trống, và họ không về được màn chính.
- Hướng sửa: Chỉ xét bảo trì ở lần Loading đầu tiên của mỗi lần mở game, hoặc sửa README; user cần quyết chọn cách nào.

### Âm thanh FMOD

**#9 [VỪA] Tắt nhạc giữa lúc đang crossfade thì bài đang nhỏ dần bị bỏ quên: thắng nhờ bảo vật lấy trong minigame thì nhạc minigame lặp mãi ở màn thắng**

- Ở đâu: Assets/Scripts/Audio/AudioService.cs:307 (StopCoroutine(fadeRoutine) trong SwitchMusic)
- Vì sao: SwitchMusic(null) cắt ngang crossfade đang chạy và chỉ dọn tracks[current]. Bài 'from' của crossfade cũ vẫn bật mà không ai gọi StopTrack, nên kêu tiếp ở mức âm lượng dở dang. Logic này chép nguyên từ bản Unity Audio, trái với mô tả StopMusic 'tắt nhạc dần'.
- Ví dụ: Minigame Sấp hay Ngửa / Con số may mắn / Ranh giới định mệnh trao bảo vật cuối cùng, và GameWon tới khoảng 0,37 s sau MinigameFinished. StopMusic chỉ tắt nhạc ván, còn mus_minigame (có LoopRegion) lặp mãi suốt bục trao giải, đè lên tiếng game_win.
- Hướng sửa: Khi dừng hay đổi nhạc giữa lúc crossfade, fade và StopTrack luôn cả slot còn lại.

**#10 [VỪA] Vào lại ván / dựng lại bàn giữa lúc minigame đang chạy: hết minigame thì PopMusic chạy mà không có PushMusic, nhạc ván tắt tới hết trận**

- Ở đâu: Assets/Scripts/Audio/MatchAudio.cs:136; Assets/Scripts/Audio/AudioService.cs:283-286 (PopMusic)
- Vì sao: Bày bàn theo ảnh chụp không phát lại MinigameStarted, nên savedMusic là null (app mới mở, hoặc lần PopMusic trước đã xoá). MinigameFinished gọi PopMusic(null), tức là StopMusic, và LoopSong không chạy lại. Hệ quả phụ: nếu đang ở trong minigame lúc dựng lại, nhạc ván thay chỗ nhạc minigame.
- Ví dụ: Ván online, người chơi chuyển app ≥ 3 s đúng lúc lá minigame được rút. Quay lại thì Rebuild chạy, Attach phát mus_game_base. Khi MinigameFinished tới, nhạc nhỏ dần rồi tắt hẳn cho tới khi về màn chính.
- Hướng sửa: MatchAudio chỉ gọi PopMusic khi ván này đã PushMusic (dùng cờ như miniTracking); nếu không có bài đã nhớ thì giữ nguyên nhạc ván.

**#35 [THẤP] Âm bấm nút (ui_tap) mất hẳn trên các nút chính trong ván vì code game gọi RemoveAllListeners sau khi UiClickSound đã gắn âm**

- Ở đâu: Assets/Scripts/Audio/UiClickSound.cs:57-62 (hooked chỉ gắn một lần); RemoveAllListeners ở TabletopUIManager.cs:128,134, DiceRollPrompt.cs:79, CardOfferPrompt.cs:93,98, CardZoomView.cs:133, VictoryPodiumView.cs:74, TargetSelectionUI.cs:100, TraySelectView.cs:93
- Vì sao: UiClickSound gắn âm lúc sceneLoaded (trước Start) và chỉ gắn một lần cho mỗi nút. Các hàm Start và hàm hiện bảng gọi RemoveAllListeners nên xoá luôn listener âm, và không ai gắn lại. Trái với bàn giao Âm thanh Đợt 1: 'Bấm mọi nút thường: ui_tap'.
- Ví dụ: Trong ván, bấm BỎ, Tung, MUA/BỎ QUA, đóng phóng to thẻ, chọn đối thủ, chọn bảo vật hay chạm bục thắng đều không có tiếng, trong khi nút Cài đặt và menu vẫn kêu.
- Hướng sửa: Phát âm ở một lớp không bị RemoveAllListeners xoá, vd IPointerClickHandler gắn trên nút.

**#36 [THẤP] FMOD khởi tạo lỗi thì màn Loading treo mãi, không có hộp báo, thay vì chạy tiếp không có tiếng**

- Ở đâu: Assets/Scripts/Audio/AudioService.cs:86-88 (Init); Assets/Scripts/Loading/SettingsApplyStep.cs:29
- Vì sao: Nếu RuntimeManager khởi tạo lỗi, SystemNotInitializedException ném xuyên qua AudioService.Create và làm coroutine SettingsApplyStep chết giữa chừng. Done không bao giờ thành true nên màn Loading đứng ở 99%. Với cấu hình hiện tại khó xảy ra, nhưng Android và BlueStacks chưa thử lần nào.
- Ví dụ: Cài APK lên một máy không khởi tạo được FMOD: màn Loading kẹt mãi, không có nút THỬ LẠI, không vào được game.
- Hướng sửa: Bọc try/catch quanh RuntimeManager.StudioSystem và AudioService.Create; gặp lỗi thì chạy tiếp không có tiếng.

**#37 [THẤP] Đã tắt Hiệu ứng âm thanh mà nhạc vẫn bị hạ 4 dB mỗi lần có giọng đọc (đang câm)**

- Ở đâu: Assets/Scripts/Audio/AudioService.cs:374
- Vì sao: Việc hạ nhạc khi đọc chỉ dựa vào sự kiện giọng đọc đang phát. Khi Hiệu ứng bị tắt hoặc kéo về 0, VCA SFX = 0 nên câu đọc không nghe thấy, nhưng nhạc vẫn bị hạ 4 dB rồi trả lại. Lỗi có từ bản Unity Audio.
- Ví dụ: Tắt Hiệu ứng, để nhạc 80. Mỗi lần xúc xắc hay đồng xu nằm yên, hoặc tới lượt mình, nhạc nền tụt xuống rồi lên lại, nghe nhấp nhô vô cớ.
- Hướng sửa: Chỉ hạ nhạc khi Playing(voice) và đồng thời !SfxMuted && SfxVolume > 0.

**#38 [THẤP] Dựng lại bàn giữa lúc đấu giá thì phát lại tiếng rút thẻ và mở đấu giá; cao độ tiếng đặt giá tính lại từ giá hiện tại thay vì giá sàn**

- Ở đâu: Assets/Scripts/Audio/MatchAudio.cs:119, 142-147; Assets/Scripts/Core/GameManager.cs:366-381
- Vì sao: CardDrawn và AuctionStarted tự tạo khi bày bàn theo ảnh chụp vẫn đi qua MatchFeed, nên card_draw và auction_open phát lại. auctionStartBid lấy currentBid (giá đang cao nhất) thay vì giá sàn, nên tiếng đặt giá tụt giọng giữa phiên.
- Ví dụ: Phiên đấu giá có giá sàn 3, đã có người trả 7. Chuyển app ≥ 3 s rồi quay lại: nghe lại tiếng rút thẻ và mở đấu giá. Đặt giá 8 thì tiếng chỉ cao 1 nửa cung thay vì 4.
- Hướng sửa: MatchAudio bỏ qua các sự kiện dựng lại (đánh dấu sự kiện tự tạo), và ảnh chụp gửi kèm giá sàn.

### Ván online, bốc thẻ, vào lại ván

**#14 [VỪA] Lớp mờ 'Dựng lại bàn' chép nguyên hộp 'Đang kết nối lại…' kèm chữ, vì nhân bản cùng khung với lệnh Destroy**

- Ở đâu: Assets/Scripts/Online/OnlineMatchHud.cs:286 (CloneResyncCover); OnlineMatchHud.cs:253-276 (SetResyncing)
- Vì sao: Lần đầu chạy, SetResyncing tạo resyncCover rồi Destroy khối con 'Panel'. Destroy chỉ xoá thật ở cuối khung, nên lệnh Instantiate ngay sau đó chép luôn tiêu đề 'Đang kết nối lại…' và câu 'capy của bạn đang được đánh hộ'. Trái với quyết định user chốt 29/11: chỉ lớp mờ và vòng xoay, không có chữ.
- Ví dụ: Ván online, chuyển app ≥ 3 s rồi quay lại (hoặc máy trễ hơn máy chủ quá 10 s). Suốt lúc nạp lại scene, có khi tới 20 s, màn hình hiện hộp 'Đang kết nối lại…' dù mạng vẫn tốt.
- Hướng sửa: Dùng DestroyImmediate hoặc SetActive(false) cho Panel trước khi nhân bản, hoặc nhân bản ở khung sau.

**#39 [THẤP] Vào lại ván online dở từ màn Loading: hộp ĐANG ĐƯA BẠN VỀ BÀN (≥ 5,4 s) chạy sau khi phiên ván đã mở, ăn mất giờ bốc thẻ và giờ của lượt đang tới**

- Ở đâu: Assets/Scripts/Loading/LoadingScreenController.cs:342 (view.Run sau ReportLoaded ở dòng 276); Assets/Scripts/Online/ResumeMatchView.cs:78-86
- Vì sao: Ở đường vào lại ván, Loading mở phiên ván và báo 'loaded' ngay ở mốc 80%, nên máy chủ coi người chơi đã có mặt: bắt đầu bốc thẻ, hoặc trả lại lượt và thôi đánh hộ. Nhưng hộp Vào lại còn giữ thêm ít nhất 1,35 × 4 = 5,4 s rồi mới hiện bàn. Pop-up Bốc thẻ vì thế mở khi chỉ còn ≤ 0,5 s, lượt tung 5 s bị tung hộ, lượt đặt giá chỉ còn khoảng 10 s, và câu 'bạn không lỡ lượt nào đâu' thành sai.
- Ví dụ: B tắt app lúc ở Loading (hoặc giữa ván) rồi mở lại trong vòng 60 s. B nhận 'draw', hộp chạy 5,4 s, và pop-up Bốc thẻ mở ra khi thẻ đã lật. Hoặc tới lượt tung của B trong lúc hộp đang hiện, máy chủ tung hộ vì hết giờ.
- Hướng sửa: Chạy hộp Vào lại trước khi mở phiên ván và báo 'loaded', hoặc cắt ngắn hộp khi phiên đã sẵn sàng.

**#40 [THẤP] Server/README và chú thích matchHost.ts vẫn ghi Chơi với máy 'Không có bước chờ load 60 s'; chuyện app cũ đứng sân 60 s chưa ghi ở mục 'Đã biết'**

- Ở đâu: Server/README.md:224; Server/worker/src/game/matchHost.ts:21
- Vì sao: Từ Phụ lục 64, MatchHost.create đặt hạn chờ load 60 s cho Chơi với máy và chỉ bốc thẻ khi nhận 'loaded' (matchHost.ts:226, 610), nhưng README và chú thích đầu file chưa sửa. App mới chạy đúng; đây là tài liệu lệch với code. Hệ quả chưa được ghi: app build trước tối 30/11 không gửi 'loaded' nên đứng sân 60 s.
- Ví dụ: Người dùng APK cũ bấm Chơi với máy: sân hiện ra 60 s không có gì để bấm, rồi mới có pop-up Bốc thẻ. Ai đọc README để tìm nguyên nhân sẽ tìm sai chỗ.
- Hướng sửa: Sửa README dòng 224 và chú thích matchHost.ts:21, rồi thêm hệ quả với app cũ vào mục 'Đã biết'.

**#41 [THẤP] Rời ván một người lúc WebSocket chưa mở thì lệnh 'leave' bị bỏ: ván Chơi với máy treo trên máy chủ (chờ load 60 s, tự bốc thẻ, rồi nằm 1 giờ)**

- Ở đâu: Assets/Scripts/Core/GameManager.cs:183 (session.Leave khi this == null); Assets/Scripts/Net/ServerSocket.cs:115-121 (SendText bỏ tin khi ws null hoặc chưa Open)
- Vì sao: MatchSession.Leave() chỉ gửi qua socket. SendText bỏ tin khi WebSocket chưa mở, và Dispose chặn luôn việc gửi bù. Rời ván Chơi với máy lúc POST /v1/solo còn chờ hoặc đang bắt tay thì máy chủ không nhận 'leave'. Ván mồ côi chạy hết vòng đời, tốn thêm khoảng chục lần ghi Durable Object trên hạn mức gói Free.
- Ví dụ: Bấm Chơi với máy, POST /v1/solo đang chờ thì bấm MENU. Callback thấy this == null và gọi Leave, nhưng ws còn null nên tin bị bỏ. MatchDO giữ ván, 60 s sau tự bốc thẻ rồi chạy bot.
- Hướng sửa: Khi phiên chưa mở thì gửi lệnh rời bằng HTTP, hoặc giữ cờ leave để gửi ngay khi Opened.

**#47 [THẤP] Dựng lại bàn / vào lại ván làm mất cờ 'đã từng vào tù', thắng xong không được thành tựu 'Ra Tù Làm Vua'**

- Ở đâu: Assets/Scripts/Quests/QuestGameTracker.cs:28 (Attach đặt humanWasJailed = false); Assets/Scripts/Core/GameManager.cs:145
- Vì sao: Attach chạy ở mọi lần GameManager.Start, kể cả khi Dựng lại bàn, và xoá cờ 'đã từng vào tù'. Ảnh chụp không phát lại sự kiện cũ, còn trạng thái tù được nạp trước khi có người nghe, nên cờ không bật lại.
- Ví dụ: Ván online: vào tù ở vòng 3 rồi ra. Sau đó chuyển app 5 s rồi quay lại, bàn được dựng lại. Cuối ván thắng nhưng JailWinner không được báo.
- Hướng sửa: Không xoá cờ khi dựng lại cùng một ván (giữ theo matchId), hoặc lấy cờ từ ảnh chụp của máy chủ.

### Phòng chờ, ghép bàn

**#15 [VỪA] Khách lỡ tin 'goMatchmaking' / 'goMatch' vì kết nối phòng chết ngầm đúng lúc chủ XUẤT PHÁT: vào lại phòng không được báo lại, kẹt ở Phòng chờ rồi bị khoá oan**

- Ở đâu: Server/worker/src/game/room.ts:104-108 (join khi đã có ghế); room.ts:296-300 (view); Server/worker/src/do/roomDO.ts:242
- Vì sao: Tin này chỉ được gửi một lần tới các kết nối đang mở. Kết nối chết ngầm vẫn được tính là online và Sẵn sàng, nên chủ vẫn XUẤT PHÁT được. Khách nối lại thì join chỉ trả 'joined' và 'room', không kèm cờ departed hay mã vé, nên máy không gửi join(ticketId). Vé nhóm vẫn chạy (không có offlineAt), và khách bị expelled SelfNotReady kèm khoá.
- Ví dụ: Khách G đã Sẵn sàng thì máy chuyển Wi-Fi sang 4G, đúng lúc chủ H bấm XUẤT PHÁT. G nối lại và thấy Phòng chờ như bình thường. 30 s sau máy vào ghế, hết 15 s xác nhận thì G bị khoá 5 phút mà không biết, còn H bị MateNotReady. Nếu phòng đủ ghế, G nhận NotFound trong khi ván có ghế của G vẫn đang chạy.
- Hướng sửa: Khi người đã có ghế nối lại một phòng đã departed, máy chủ gửi lại goMatchmaking (kèm mã vé) hoặc goMatch.

**#16 [VỪA] HUỶ GHÉP ngay sau TÌM VÁN: kết nối vừa bỏ vẫn gửi 'queue' sau lệnh huỷ HTTP, tạo vé mồ côi rồi bị khoá oan**

- Ở đâu: Assets/Scripts/Net/NetMatchmakingService.cs:126 (Opened → Send(first)); NetMatchmakingService.cs:327-373; Server/worker/src/do/matchmakerDO.ts:108-110
- Vì sao: Stop() chỉ gán socket = null, 0,3 s sau mới Dispose. Nếu WebSocket mở xong trong khoảng đó, Opened vẫn gửi 'queue' mà không kiểm đây còn là kết nối hiện tại. POST /v1/mm/cancel tới trước (hoặc chen vào lúc DO đang chờ RPC currentBan) nên không thấy vé; sau đó vé mới được tạo và chạy tới hết giờ xác nhận.
- Ví dụ: Trên mạng di động chậm, bấm TÌM VÁN rồi bấm HUỶ GHÉP ngay khi chưa nhận 'queued', về màn chính làm việc khác. 30 s sau máy vào ghế, 15 s sau người chơi bị expelled SelfNotReady và khoá 5 phút. Lần TÌM VÁN sau hiện 'Bạn tạm thời bị khóa ghép trận…'.
- Hướng sửa: Trong Opened, kiểm s == socket (hoặc so epoch) trước khi Send.

**#17 [VỪA] Khách đang ở Kho đồ (mở từ Hồ sơ trong Phòng chờ) khi chủ XUẤT PHÁT: màn ghép bị hoãn tới khi đóng Kho đồ, hết giờ xác nhận nên bị khoá**

- Ở đâu: Assets/Scripts/Lobby/LobbyController.cs:256-260 (Close cất pendingExit)
- Vì sao: Khi Kho đồ đang mở, tin goMatchmaking chỉ được cất vào pendingExit: không mở màn ghép, không gửi join(ticketId), không báo gì. Vé nhóm vẫn chạy nên khách bị expelled SelfNotReady kèm vi phạm và cả nhóm bị MateNotReady. Đóng Kho đồ thì màn ghép chớp lên rồi đóng, khách bị đưa ra khỏi phòng mà không có lời báo.
- Ví dụ: Khách bấm Sẵn sàng, chạm capy để vào Hồ sơ rồi ĐỔI ĐỒ, xem khoảng 1 phút. Chủ XUẤT PHÁT khi còn ghế trống. Khách quay ra thì về màn chính và đã bị khoá ghép 5 phút; những người khác thấy 'Bạn cùng phòng từ chối ghép trận.'
- Hướng sửa: Nhận goMatchmaking thì đóng Kho đồ (hoặc mở màn ghép đè lên) và gửi join(ticketId) ngay.

**#18 [VỪA] Máy chủ từ chối vì đang bị khoá mà người chơi không thấy gì: XUẤT PHÁT chỉ ghi log, TÌM VÁN đóng màn ghép lặng lẽ**

- Ở đâu: Assets/Scripts/Net/NetRoomService.cs:173-175; Assets/Scripts/Net/NetMatchmakingService.cs:167-171; Assets/Scripts/Online/OnlineMenu.cs:197-199
- Vì sao: Tin lỗi 'banned' của RoomDO chỉ được Debug.LogWarning, không có sự kiện nào báo lên Phòng chờ. Tin 'banned' trả cho 'queue' bị đổi thành Expelled(SelfNotReady), và OnlineMenu không hiện gì. Lỗi xảy ra khi khách bị khoá vẫn ở trong phòng (qua các lỗi phòng ở trên), hoặc khi bản khoá trên máy chưa có hay đã cũ.
- Ví dụ: G bị khoá, còn một mình trong phòng nên thành chủ. Một bạn vào lại và Sẵn sàng. G bấm XUẤT PHÁT nhiều lần, nút vẫn sáng mà không đi đâu; câu 'G đang bị khoá ghép trận.' chỉ nằm trong Console.
- Hướng sửa: Thêm sự kiện lỗi cho IRoomService để Phòng chờ hiện toast; khi xếp hàng nhận 'banned' thì hiện câu báo khoá kèm thời gian còn lại.

**#48 [THẤP] Khoá ghép trận so với giờ máy (DateTime.Now) chứ không theo giờ máy chủ: máy chậm giờ bị chặn lâu hơn, máy nhanh giờ thì TÌM VÁN chớp tắt**

- Ở đâu: Assets/Scripts/Net/NetMatchmakingService.cs:47; Assets/Scripts/Online/OnlineTypes.cs:163; Assets/Scripts/Net/NetParse.cs:50
- Vì sao: Hạn khoá là mốc giờ máy chủ nhưng bị so với DateTime.Now của máy, dù Phụ lục 60 (5.1/5.2) đã quyết không tin giờ máy và đã có ShopClock.TryNow. Máy chậm giờ thì bị chặn thêm và đếm ngược sai; máy nhanh giờ thì mỗi lần bấm TÌM VÁN màn ghép lại chớp tắt mà không báo gì.
- Ví dụ: Điện thoại chỉnh giờ tay chậm 10 phút, bị khoá 5 phút: toast hiện 'Mở lại sau: 14:59', và TÌM VÁN / Lập đội bị chặn 15 phút.
- Hướng sửa: So hạn khoá với giờ máy chủ (ShopClock.TryNow hoặc ServerClock).

**#49 [THẤP] Rời phòng hoặc chuyển phòng khi kết nối phòng đang nối lại dở: kết nối đó có thể vào lại phòng sau lệnh rời HTTP, để lại 'ghế ma'**

- Ở đâu: Assets/Scripts/Net/NetRoomService.cs:286-297 (Leave), 245-259 (SwitchToJoined), 315-317
- Vì sao: Leave() và SwitchToJoined() để kết nối đang nối lại sống tới lúc HTTP trả lời. Nếu lần nâng cấp WebSocket tới RoomDO sau leaveBy, RoomLogic.join coi đó là người mới và đưa vào lại phòng. Sau đó Dispose làm ghế thành 'Mất kết nối'.
- Ví dụ: Kết nối phòng của khách vừa rớt và đang nối lại thì khách bấm RỜI PHÒNG. POST /leave tới trước, WebSocket tới sau và vào lại phòng. Ghế 'Mất kết nối' chưa Sẵn sàng khiến chủ không XUẤT PHÁT được cho tới khi Mời ra.
- Hướng sửa: Huỷ ngay kết nối đang nối lại trước khi gửi POST rời phòng.

### Hướng dẫn

**#19 [VỪA] Người chơi đang ở màn Hướng dẫn bắt buộc 1–3 vẫn về được màn hình chính qua hộp 'VÁN ĐÃ KẾT THÚC' / 'CHƯA VÀO ĐƯỢC VÁN'**

- Ở đâu: Assets/Scripts/Core/GameManager.cs:768 (GoHome); GameManager.cs:187, 762; Assets/Scripts/Tutorial/TutorialManager.cs:600-613
- Vì sao: Hai hộp báo lỗi máy chủ có nút VỀ MÀN HÌNH CHÍNH, gọi GoHome rồi TutorialManager.GoToMenu mà không xét người chơi đang ở màn bắt buộc; MainMenuController cũng không kiểm InOnboarding. Trái với quyết định user chốt ở Phụ lục 38: trong màn 1–3 phải ẩn cả hai lối về màn hình chính.
- Ví dụ: Tài khoản mới đang ở màn 2. Máy chủ vừa deploy nên phiên nhận 'outdated' (hoặc POST /v1/solo quá 15 s, hoặc bị 429). Bấm VỀ MÀN HÌNH CHÍNH là vào được màn chính, chơi Chế độ Thường và ghép bàn dù chưa xong màn 3.
- Hướng sửa: Khi đang ở màn bắt buộc, hai nút này mở lại đúng màn đó (LoadLevel(level.levelIndex) qua Loading).

### Công cụ bake lại texture capy

**#11 [VỪA] ModelRebakeImport lấy UV gốc trước khi trải UV mới nên kênh UV3 không bao giờ được ghi: menu Bake lại texture luôn thất bại cả 6 mô hình**

- Ở đâu: Assets/Editor/ModelRebake.cs:285 (GetUVs(0) trước GenerateSecondaryUVSet ở dòng 287); ModelRebake.cs:292, 91-96
- Vì sao: GenerateSecondaryUVSet tách đỉnh theo đường nối UV mới, nên SetUVs(3, orig) nhận danh sách sai độ dài; Unity báo 'Mesh.uv4 is out of bounds' và không ghi kênh 3 (Editor-prev.log 30/11 cho thấy đủ 6 FBX bị như vậy). Bake vì thế báo lỗi cho cả 6 mô hình, và cách sửa user chốt 30/11 cho vệt hở và đốm trắng ở capy Gà chưa chạy được lần nào.
- Ví dụ: Chạy Coinpybara ▸ Công cụ lẻ ▸ Bake lại texture mô hình nhân vật: mỗi FBX in lỗi đỏ ở ModelRebake.cs:292, cuối cùng ra 'Bake lại 0 mô hình, 6 lỗi'. Import lại FBX theo lời nhắn vẫn ra đúng kết quả đó.
- Hướng sửa: Gọi GetUVs(0, …) sau GenerateSecondaryUVSet rồi mới gọi SetUVs(3, …).

**#12 [VỪA] Chạy 'Gắn mô hình capy' (bước mà menu Bake bảo chạy tiếp) tắt lại mipmap của texture vừa bake**

- Ở đâu: Assets/Editor/ModelTextureFixer.cs:95-97; Assets/Editor/CapyModelBuilder.cs:85; Assets/Editor/ModelRebake.cs:73-74, 229
- Vì sao: ModelTextureFixer.Apply duyệt mọi texture của vật liệu Lit trong Assets/Model, coi <tên>_texture_baked.png là texture màu và đặt mipmapEnabled = false, trong khi bật lại mipmap chính là mục đích của bake. Hiện chưa xảy ra vì bake chưa thành công lần nào (lỗi UV3), nhưng sẽ lộ ra ngay khi lỗi đó được sửa.
- Ví dụ: Sau khi bake thành công, làm theo câu báo và chạy Gắn mô hình capy. Log ghi '…_texture_baked.png: Color — tắt mipmap', và capy ở sân, Phòng chờ, avatar lại lấm tấm răng cưa.
- Hướng sửa: Cho ModelTextureFixer bỏ qua các texture *_texture_baked.

**#13 [VỪA] Kết quả import FBX phụ thuộc file _texture_baked.png nhưng không khai báo phụ thuộc: máy kia pull về không import lại FBX nên capy loạn texture**

- Ở đâu: Assets/Editor/ModelRebake.cs:293 (File.Exists, không gọi context.DependsOnSourceAsset)
- Vì sao: Unity chỉ import lại FBX khi chính FBX, file .meta hoặc GetVersion thay đổi. Bake chỉ thêm PNG và sửa Material.001.mat, nên máy thứ hai vẫn giữ UV0 gốc trong khi vật liệu đọc texture xếp theo UV mới. User làm việc trên hai máy, nên bản build từ máy kia có thể mang capy loạn màu tới người chơi.
- Ví dụ: Máy A bake rồi commit. Máy B pull và mở Unity: vật liệu đã trỏ texture bake nhưng FBX không được import lại, mở ván thấy capy xáo màu, build APK từ máy B cũng vậy. Xoá hay revert file bake cũng không làm FBX import lại.
- Hướng sửa: Gọi context.DependsOnSourceAsset(ModelRebake.BakedPath(dir, name)) trước dòng 293, hoặc tăng Version trong cùng commit bake.

**#42 [THẤP] Bake lỗi giữa chừng vẫn để lại _texture_baked.png; lần import FBX sau đổi UV0 sang UV mới trong khi vật liệu còn dùng texture gốc, capy loạn màu**

- Ở đâu: Assets/Editor/ModelRebake.cs:144-158 (ghi PNG trước tự kiểm và SwitchMaterial); ModelRebake.cs:293
- Vì sao: Bake ghi <tên>_texture_baked.png trước bước tự kiểm màu và đổi vật liệu. Gặp lỗi thì trả false nhưng vẫn giữ file, trong khi postprocessor chỉ dựa vào File.Exists để đổi UV0. Lần import FBX sau, mesh dùng UV mới còn vật liệu vẫn đọc texture gốc. Hiện chưa xảy ra vì bị lỗi UV3 chặn trước.
- Ví dụ: Sau khi sửa lỗi UV3, bake mô hình X bị lệch 15/255 nên báo lỗi. Chạy lại menu Bake hoặc Sửa mép texture thì FBX import lại, và capy X loạn màu khắp thân dù log ghi 'KHÔNG đổi vật liệu'.
- Hướng sửa: Ghi PNG ra đường dẫn tạm và chỉ đổi tên sau khi SwitchMaterial thành công.

**#43 [THẤP] Sau khi bake, xoá file <tên>_texture.png gốc (trông như thừa) thì lần import sau âm thầm trả UV0 về UV gốc trong khi vật liệu vẫn dùng texture bake**

- Ở đâu: Assets/Editor/ModelRebake.cs:43-50 (IsCharacterModel đòi _texture.png), 278
- Vì sao: Sau khi bake, không vật liệu nào còn dùng texture gốc, nhưng IsCharacterModel vẫn cần file đó để đổi UV0. Xoá file (hoặc đổi tên thư mục) thì lần import sau trả UV0 về gốc mà không có log nào.
- Ví dụ: Bake Capybara_Fish, commit, rồi dọn xoá Capybara_Fish_texture.png. Máy hiện tại vẫn hiện đúng nhờ Library cũ; clone sang máy khác hoặc xoá Library thì capy cá loạn texture trong bản build.
- Hướng sửa: Cho IsCharacterModel nhận khi có _texture.png hoặc _texture_baked.png, hoặc báo lỗi khi có ảnh bake mà thiếu ảnh gốc.

**#44 [THẤP] Texture bake không gắn với bố cục UV mà nó được bake cho: thay FBX hoặc đổi thiết lập import là capy dùng texture bake cũ trên UV mới**

- Ở đâu: Assets/Editor/ModelRebake.cs:287-296
- Vì sao: UV mới được sinh lại ở mỗi lần import FBX, và UV0 bị thay miễn là _texture_baked.png còn trên đĩa. Nhưng texture bake là ảnh chụp theo bố cục UV của lần bake trước, và không có hash, phiên bản hay cảnh báo nào nối hai thứ này với nhau. Thay FBX cùng tên, hoặc đổi Weld Vertices, Normals, Keep Quads, là texture lệch mà không ai biết.
- Ví dụ: Đã bake Capybara_Chicken. User tạo lại capy Gà trên Meshy và chép đè FBX. Unity import lại, đặt UV0 bằng UV mới của mesh mới, trong khi vật liệu vẫn trỏ texture bake cũ: capy Gà loạn màu, không có cảnh báo.
- Hướng sửa: Lưu hash mesh/UV cùng file bake và cảnh báo khi không khớp; ghi rõ trong tài liệu là thay FBX thì phải bake lại.

**#45 [THẤP] Nhận diện mô hình theo tên thư mục: mọi FBX trong một thư mục nhân vật đều bị trải UV lại và dùng chung một file <thư mục>_texture_baked.png**

- Ở đâu: Assets/Editor/ModelRebake.cs:46-49 (name lấy từ tên thư mục), 144
- Vì sao: IsCharacterModel lấy tên từ thư mục mà không so với tên FBX. Vì vậy mọi FBX trong Assets/Model/<tên>/ đều bị trải UV lại và bake ra cùng một file, file sau ghi đè file trước. Hiện mỗi thư mục chỉ có một FBX nên lỗi chưa xảy ra.
- Ví dụ: Thêm Capybara_Fish_v2.fbx vào thư mục Capybara_Fish rồi chạy Bake: ảnh bake của v2 ghi đè lên ảnh của bản chính, và Capybara_Fish.fbx hiện texture theo bố cục UV của v2.
- Hướng sửa: Ở IsCharacterModel thêm điều kiện Path.GetFileNameWithoutExtension(p) == name.

**#46 [THẤP] Menu 'Sửa mép texture mô hình nhân vật' báo đã import lại để ModelUvInset thu mép UV, nhưng ModelUvInset không tồn tại**

- Ở đâu: Assets/Editor/ModelTextureFixer.cs:35, 39
- Vì sao: Cả repo lẫn lịch sử git đều không có lớp ModelUvInset. Bộ xử lý import duy nhất là ModelRebakeImport, vốn không thu mép UV. Câu log khiến user tưởng đốm trắng ở capy Gà đã được xử lý phía UV, trong khi Phụ lục 63 còn để ngỏ đúng câu hỏi đó.
- Ví dụ: Chạy Công cụ lẻ ▸ Sửa mép texture mô hình nhân vật, Console in '… import lại 6 mô hình để thu mép UV (ModelUvInset)'. Capy Gà vẫn đốm, và user đoán sai nguyên nhân.
- Hướng sửa: Sửa câu log và chú thích ở dòng 35 và 39 cho đúng việc menu thực sự làm.

## 2. Lỗi / việc đã biết còn mở

1. **[lỗi] Texture bục thắng bị bẩn, chưa sửa (cần ảnh)** — Vật liệu bục (Arena_DaCot.mat, Arena_DaLat.mat) không đổi từ 08/11 và không phụ lục nào nhắc lại. Cần user chụp ảnh chỗ bẩn thì mới sửa được. _(Nguồn: Docs/walkthrough.md Phụ lục 55, dòng 3847)_
2. **[lỗi] Viên số xu dài (từ 3 chữ số) có thể chạm chỉ báo ping trong bảng góc** — Chỉ báo ping đặt cố định cách mép phải 12 điểm, không tính tới độ rộng viên xu. Tài liệu tự ghi đây là giới hạn đã biết; chưa thấy gặp trong ván thật. _(Nguồn: Docs/walkthrough.md Phụ lục 55, dòng 3859; Assets/Scripts/Online/OnlineMatchHud.cs:164)_
3. **[lỗi] Thẻ Chơi với máy vẫn ghi 'Đấu 3 máy ngay, không cần mạng.'** — Chơi với máy chạy trên máy chủ, không có mạng thì không vào được game, nên câu này sai. Đang chờ user duyệt câu thay (gợi ý 'Đấu 3 máy ngay, không chờ ghép.'); sửa xong phải chạy lại Dựng giao diện online. _(Nguồn: Docs/CauChu_ChoDuyet_30-11.md câu 18; Assets/Editor/OnlineBuilder.cs:166-167; Assets/Resources/Online/OnlineMenu.prefab:7804)_
4. **[lỗi] Lệnh gắn email POST /v1/account/email/start không giới hạn số lần gọi** — Hai đường gắn email không qua chốt giới hạn nào. Kẻ xấu có thể dùng máy chủ gửi thư xác minh tới email bất kỳ, chiếm chỗ email của người khác trong lúc tài khoản tạm còn, hoặc đốt hạn mức gửi thư của Firebase. Mục 'Đã biết' trong README chưa nhắc. _(Nguồn: Server/worker/src/index.ts:132-159; Server/worker/src/game/emailLink.ts:283-329 (tìm ra khi đọc code))_
5. **[lỗi] Ảnh UI do FigmaSkin sinh bị coi là đã đổi mỗi khi dựng ở máy kia (.meta đổi qua đổi lại)** — Mã băm userData trong *.png.meta đổi qua lại giữa hai máy dù PNG không đổi. Nghi do ToString() số thực không cố định văn hoá, chưa kiểm. Hệ quả: dựng ở máy kia là vẽ lại toàn bộ ảnh và commit hàng loạt .meta thừa. _(Nguồn: Assets/Editor/FigmaSkin.cs:284-301, 62, 104; các commit 560c762 → e3d211e → 8e5a79e)_
6. **[lỗi] Editor: bấm Google rồi đóng trình duyệt thì treo 'Đang mở Google…' tới 3 phút** — Code chỉ dựa vào Application.focusChanged để biết người chơi đã huỷ; nghi Simulator view không báo đổi focus. Tự huỷ sau 180 s, chỉ ảnh hưởng Editor và bản Windows. _(Nguồn: Docs/walkthrough.md Phụ lục 41, dòng 3166; Assets/Scripts/Account/DesktopOAuth.cs:206-217)_
7. **[lỗi] Mở lại game giữa màn Đặt tên (tài khoản Google / Facebook) thì ô tên không điền sẵn** — Có phiên mà chưa đặt tên thì code gọi ToProfile(null), và ResumeSession không trả tên gợi ý. Lỗi nhỏ, người chơi vẫn tự gõ tên được. _(Nguồn: Docs/walkthrough.md Phụ lục 41, dòng 3168; Assets/Scripts/Login/LoginScreen.cs:133)_
8. **[lỗi] Đồng hồ chạy dưới bảng BẮT ĐẦU của Hướng dẫn (chưa rõ)** — Mới chặn thẳng bằng WaitWhilePopupOpen, chưa tìm ra vì sao ván tới được chỗ hỏi khi bảng còn mở, và chưa chạy thử sau khi chặn. Cần chạy màn 1–3 xem thanh thời gian còn bị trừ không. _(Nguồn: Docs/walkthrough.md Phụ lục 54, dòng 3767, 3817; Assets/Scripts/Core/GameManager.cs:596, 631)_
9. **[việc chưa làm] Chưa thử gradual deployment với cơ chế dọn theo mã deploy** — Đây là lưu ý vận hành, không phải lỗi. Cứ deploy bằng npm run deploy thì không bị ảnh hưởng. _(Nguồn: Docs/walkthrough.md Phụ lục 58, dòng 3973; Server/README mục Deploy)_
10. **[việc chưa làm] FMOD Đợt 4 chưa làm: SoundCatalog còn trỏ AudioClip, MainMixer và ô mixer còn đó, Unity Audio chưa tắt** — 42 mục trong SoundCatalog vẫn giữ clips nên APK mang cả file âm Unity lẫn bank FMOD, phần âm nặng gấp đôi. MainMixer.mixer, AudioMixerBuilder.cs và ô mixer ở màn Loading vẫn còn, AudioManager.asset vẫn để m_DisableAudio: 0. _(Nguồn: Docs/HANDOFF_Coinpybara_FMOD.md §6 Đợt 1 (dòng 145), Đợt 4 (dòng 172–173); Docs/walkthrough.md Phụ lục 62 (dòng 4149); Assets/Scripts/Audio/SoundCatalog.cs:15; Assets/Scripts/Loading/LoadingScreenController.cs:85, 87)_
11. **[việc chưa làm] FMOD Đợt 4: chưa có menu Kiểm tra sự kiện FMOD** — Chưa có menu đối chiếu mã trong danh mục với sự kiện và bank. Hiện 42 mã đang khớp; menu cần để giữ khớp mỗi lần thêm âm. _(Nguồn: Docs/HANDOFF_Coinpybara_FMOD.md §6 Đợt 4 (dòng 174), §7)_
12. **[việc chưa làm] FMOD Đợt 3: lọc nhạc khi mở pop-up (snapshot Popup)** — Dự án FMOD chưa có snapshot nào, code cũng không gọi snapshot. _(Nguồn: Docs/HANDOFF_Coinpybara_FMOD.md §6 Đợt 3 (dòng 163))_
13. **[việc chưa làm] Chưa hạ nhạc khi phát âm lớn / quan trọng (DUCK cho stinger)** — Nhạc chỉ hạ 4 dB khi có giọng đọc; các âm như game_win, gacha_legend không làm nhạc hạ. Agent tự để việc này sang đợt trộn âm, user không chốt. _(Nguồn: Docs/walkthrough.md Phụ lục 61, dòng 4109; Docs/HANDOFF_Coinpybara_FMOD.md §6 Đợt 3 (dòng 164); Assets/Scripts/Audio/AudioService.cs:374)_
14. **[việc chưa làm] FMOD Đợt 3: cao độ tăng dần theo số viên mới làm cho Ngọc, xu thì chưa** — Ngọc đã tăng nửa cung mỗi viên (GemFlyView.cs:181, làm bằng code Unity), còn coin_gain vẫn phát cùng một cao độ cho mọi đồng xu. _(Nguồn: Docs/HANDOFF_Coinpybara_FMOD.md §6 Đợt 3 (dòng 166); Assets/Scripts/Audio/MatchAudio.cs:68)_
15. **[việc chưa làm] Xem lại độ dài gacha_legend.wav và claw.wav (chưa rõ)** — Sau Cắt khoảng lặng, hai file đã nhỏ lại (615 KB và 281 KB), nhưng chưa ai nghe lại để xem độ dài có hợp với âm hiệu ứng không. _(Nguồn: Docs/AmThanh_LuaChon_30-11.md mục 5, dòng 62)_
16. **[việc chưa làm] Tải bản hồ sơ từ máy khác về giữa lúc chơi (409) thì màn đang mở không cập nhật số Quýt và Ngọc** — Take chỉ ghi vào PlayerPrefs, không phát sự kiện nào cho giao diện. Từ Phụ lục 66 trường hợp này hiếm hơn, nhưng nó lại xảy ra ở lỗi mới về 409 do chính máy mình ghi. _(Nguồn: Docs/walkthrough.md Phụ lục 65, mục 'Chưa làm'; Assets/Scripts/Account/CloudSave.cs:166-178)_
17. **[việc chưa làm] Khách xoá game là mất dữ liệu** — Hồ sơ trên máy chủ lưu theo uid của khách ẩn danh, mà khách không có cách đăng nhập lại vào uid đó. Giao diện đã báo đúng điều này (LinkCard.cs:35). _(Nguồn: Docs/walkthrough.md Phụ lục 65, mục 'Chưa làm')_
18. **[việc chưa làm] Tài khoản đã lỡ gắn email chưa xác minh theo cách cũ vẫn có thể bị chủ thật của email chiếm** — Khách đã gắn email ở app trước 02/12 mà chưa bấm link thì chủ thật của email vẫn dùng Quên mật khẩu để vào được. Cố ý không tự gỡ vì sợ Firebase thu hồi phiên của khách; khách gắn lại email là hết lỗi. _(Nguồn: Server/README.md:321; Docs/walkthrough.md Phụ lục 67 'Chưa làm'; Assets/Scripts/Account/FirebaseAccountService.cs:40-45)_
19. **[việc chưa làm] Kiểm tên trùng luôn báo 'Dùng được tên này'** — CheckName luôn trả false nên người chơi đặt trùng tên nhau được. Chú thích 'đợt sau dùng Firestore' đã lỗi thời: giờ làm được trên PlayerDO. User cần chốt có bắt tên duy nhất hay không. _(Nguồn: Assets/Scripts/Account/FirebaseAccountService.cs:176-177; Docs/walkthrough.md Phụ lục 36, Phụ lục 68)_
20. **[việc chưa làm] Góp ý báo 'Đã gửi' nhưng chỉ ghi vào file trên máy người chơi** — Góp ý chỉ được ghi Debug.Log và nối vào feedback.txt trên máy, trong khi hộp vẫn báo 'Đã gửi. Cảm ơn bạn đã góp ý!', nên mọi góp ý đều mất. Có thể nhận qua máy chủ Cloudflare, hoặc tạm đổi câu báo cho đúng. _(Nguồn: Assets/Scripts/Account/LocalFeedbackService.cs:9-28; Assets/Scripts/Settings/FeedbackDialog.cs:98-100; Docs/walkthrough.md Phụ lục 68)_
21. **[việc chưa làm] Hộp thư và quà (liên kết 300 Ngọc, chào mừng) do máy người chơi tự tạo, máy chủ không giữ cờ** — LocalMailService tạo thư trên máy, cờ giftSent chỉ được lưu hộ cùng hồ sơ, nên app bị sửa là tự thêm được quà. Điều này khác thiết kế gốc 'máy chủ giữ cờ', nhưng hợp với mức Lưu hộ user chốt 01/12 nên là rủi ro đã chấp nhận một phần; Phụ lục 68 chưa liệt kê mục này. _(Nguồn: Assets/Scripts/Account/FirebaseAccountService.cs:29-30, 453; Assets/Scripts/Mail/LocalMailService.cs:9-11; Docs/HANDOFF_Coinpybara_DangNhap.md §3.5; Docs/walkthrough.md Phụ lục 36)_
22. **[việc chưa làm] Tài khoản bị khoá giữa lúc đang chơi không được báo ngay** — Sự kiện SessionLost đã bỏ. Hộp khoá giờ chỉ hiện khi một lệnh tài khoản trả Banned, hoặc ở lần mở game sau. Máy chủ không kiểm tài khoản bị vô hiệu, nên người đó vẫn gọi được máy chủ tới khi vé hết hạn (khoảng 1 giờ). _(Nguồn: Docs/walkthrough.md Phụ lục 68 'Đã bỏ'; Assets/Scripts/Account/SessionLostWatcher.cs; Docs/HANDOFF_Coinpybara_DangNhap.md §3.1; Server/worker/src/auth.ts:123-126)_
23. **[việc chưa làm] Chốt chặn chưa chặn hết (lỗi 6.1)** — /v1/health không cần vé, bộ đếm mở ván chỉ nằm trong bộ nhớ, tin queue được tới 5 tin/giây. Muốn chặn hẳn cần WAF hoặc gói trả phí. Lỗ gắn email không giới hạn là phần mở rộng của mục này. _(Nguồn: Server/README.md:322 (mục 'Đã biết, chưa xử lý'))_
24. **[việc chưa làm] Máy chủ còn giữ đường cho app cũ (?token=, POST /v1/rooms, không gửi mã phiên)** — Vé đăng nhập nằm trong địa chỉ có thể lọt vào nhật ký Cloudflare, và app cũ lách được luật một tài khoản một máy. Chỉ bỏ được khi chắc không còn app cũ, và phải sửa test e2e trước. _(Nguồn: Server/README.md:323; Server/worker/src/index.ts:6, 31, 56-57; Server/worker/src/game/session.ts:17)_
25. **[việc chưa làm] Chưa hiện số lá còn lại trong chồng bài** — DrawPileCount đã có nhưng không UI nào đọc. Việc nhỏ, nên hỏi lại user còn cần không. _(Nguồn: Docs/walkthrough.md Phụ lục 3, dòng 1060; Assets/Scripts/Core/GameManager.cs:104)_
26. **[việc chưa làm] Màn Loading còn hai bước giả (FakeTimedStep)** — Vẫn có bước khởi tạo giả 0,6 s và tải asset giả 1,2 s, chưa dùng Addressables. Không ảnh hưởng người chơi, ưu tiên thấp. _(Nguồn: Docs/walkthrough.md Phụ lục 17, dòng 1616; Assets/Scripts/Loading/LoadingScreenController.cs:110-111)_
27. **[việc chưa làm] Hồ sơ người khác chỉ có tên và nhân vật, mọi số liệu để '—'** — NetProfileService trả idText '—' và đánh dấu unknown. Từ Phụ lục 65 PlayerDO đã giữ hồ sơ, nên giờ có thể lấy số liệu của người khác từ máy chủ. _(Nguồn: Docs/walkthrough.md Phụ lục 45 (dòng 3394), Phụ lục 50 (dòng 3605); Assets/Scripts/Net/NetProfileService.cs)_
28. **[việc chưa làm] Ván online / Chơi với máy không có phần thưởng** — Thắng ván chỉ được tính vào Nhiệm vụ và Thành tựu, không có Quýt hay Ngọc. Cần user chốt có thưởng không, và bao nhiêu. _(Nguồn: Docs/walkthrough.md Phụ lục 45, dòng 3394)_
29. **[việc chưa làm] Nhịp ước lượng hoạt ảnh ở máy chủ (pacing.ts) chưa đo lại với Unity (chưa rõ)** — Số liệu lấy từ mặc định Unity ngày 28/11, nhiều sự kiện tính 0 ms (vd xu bay giữ PresentationGate khoảng 1 s). Nếu Unity diễn lâu hơn thì giờ nghĩ người chơi thấy trên màn hình bị hụt; nên đo khi chạy thử ván online. _(Nguồn: Docs/walkthrough.md Phụ lục 45, dòng 3391; Server/worker/src/game/pacing.ts:1-3)_
30. **[việc chưa làm] Bảng chọn đối thủ / chọn bảo vật trong ván online không hiện đồng hồ 15 s** — Nhánh ChooseOpponent/ChooseRelic không nhận deadlineAt và hai bảng không dùng PanelTimer. Hết giờ thì máy chủ chọn hộ và bảng tự đóng mà người chơi không biết vì sao. _(Nguồn: Docs/walkthrough.md Phụ lục 50, dòng 3625; Assets/Scripts/Core/GameManager.cs:680-716)_
31. **[việc chưa làm] Cơ chế Xung khắc / Cộng hưởng của bảo vật chưa làm** — Tài liệu là bản tạm, chưa được code khi user chưa xác nhận. 9 câu hỏi ở §5 chưa có trả lời; điều kiện cần làm trước (luật chỉ còn bản TS) đã xong. _(Nguồn: Docs/HANDOFF_Coinpybara_XungKhacCongHuong.md (dòng 1–7, §5 dòng 180); Docs/HANDOFF_Coinpybara_LuatChayMayChu.md §8)_
32. **[đã chốt để sau] Hộp thư chưa có xoá thư** — Thư có quà không hết hạn và không xoá được; chỉ khi xoá tài khoản mới xoá toàn bộ. Mỗi tài khoản hiện chỉ có vài thư nên chưa cần. _(Nguồn: Docs/walkthrough.md Phụ lục 35, dòng 2767; Docs/HANDOFF_Coinpybara_DangNhap.md dòng 634; Assets/Scripts/Mail/MailPopup.cs:17)_
33. **[đã chốt để sau] Lịch sử đấu cho ván kết thúc lúc vắng: user thiết kế sau** — Ván xong lúc vắng chỉ hiện hộp VÁN ĐÃ KẾT THÚC, không có bục thắng. User đã nghe phản biện và vẫn giữ lựa chọn. _(Nguồn: Docs/walkthrough.md Phụ lục 57, dòng 3918; Assets/Scripts/Core/GameManager.cs:417)_
34. **[đã chốt để sau] Khi làm Xếp hạng: người Rời ván thua thì vẫn bị trừ điểm, thắng thì không được cộng; người còn lại tính điểm như thường** (user chốt lại 02/12, thay quyết định cũ "không tính điểm ván có người Rời ván") — Máy chủ mới chỉ gắn cờ left vào dòng hạng. Cần nhớ áp dụng khi bắt đầu làm chế độ Xếp hạng. _(Nguồn: Docs/walkthrough.md Phụ lục 57, dòng 3923)_
35. **[đã chốt để sau] Lỗi 3.7: máy chủ hỏng giữa lúc báo kết quả ghép bàn** — Nếu tạo ván hoặc ghi vi phạm hỏng giữa chừng, người chơi được báo ghép xong nhưng vào ván thì gặp 'notFound'. User để sau trong giai đoạn thử nghiệm; mục 'Đã biết' của README chưa liệt kê. _(Nguồn: Docs/walkthrough.md Phụ lục 58, dòng 3970; Server/worker/src/game/matchmaker.ts:459-463)_
36. **[đã chốt để sau] Mỗi lần deploy đưa mọi người ra, xoá ván / phòng / vé; RULES_VERSION tạm vô tác dụng** — Mỗi lần sửa máy chủ (kể cả đặt secret), người đang chơi, ở phòng hay đang ghép đều mất ván mà không được ghi nhận gì. User giữ cách này cho bản demo. _(Nguồn: Docs/walkthrough.md Phụ lục 58, dòng 3970, 3973; Server/worker/src/game/deploy.ts:1-2; Server/worker/src/game/version.ts:6-7)_
37. **[đã chốt để sau] Lọc từ cấm chưa bắt kiểu viết tách; một số tên bị che nhầm (lỗi 6.3)** — Viết tách kiểu 'đ.m', 'v l' vẫn lọt ở chat Thế giới, Phòng chờ và tên. README còn ghi chuyện che nhầm tên ('VL Team', 'Dick') mà chưa thấy user quyết riêng; danh sách từ cấm phải giữ khớp với NameRules.cs. _(Nguồn: Server/worker/src/game/chatFilter.ts:6-7; Server/README.md:324; Docs/walkthrough.md Phụ lục 60)_
38. **[đã chốt để sau] Máy chủ chỉ kiểm hồ sơ ở mức 1** — profile.ts chỉ kiểm giới hạn và dạng dữ liệu, nên sửa Quýt hay Ngọc trong giới hạn (tối đa 10 triệu) vẫn lọt. User biết và chấp nhận. _(Nguồn: Docs/walkthrough.md Phụ lục 65 'User chốt'; Server/README.md:98)_
39. **[đã chốt để sau] Máy 'giấu kín' ở Ghép nhanh chỉ giấu trên giao diện (lỗi 6.7)** — Ai đọc gói tin vẫn nhận ra máy (id bot_…, human=false, turn.by='bot'). User chốt 30/11 để nguyên. _(Nguồn: Server/README.md:320; Docs/walkthrough.md Phụ lục 60)_
40. **[đã chốt để sau] Nạp Ngọc chưa có thanh toán thật: bấm gói là được Ngọc** — TopUpService.Purchase cộng Ngọc thẳng, và từ Phụ lục 65 số Ngọc này được lưu hộ theo tài khoản. Phải làm IAP thật trước khi phát hành; IAPWrapper.cs/IAPAndroidImpl.cs là file mẫu của Facebook SDK, không được gọi ở đâu. _(Nguồn: Assets/Scripts/Shop/GachaService.cs:258-280; Docs/walkthrough.md Phụ lục 24, 25)_
41. **[đã chốt để sau] Chưa có Xếp hạng và hệ thống bạn bè: một số món, thành tựu, khiên hạng không đạt được** — Capy Vịt và xúc xắc Hoàng Kim khoá theo hạng nên không ai lấy được, kéo theo mốc cao nhất của 4 thành tựu và cả khu Vinh Quang. Chữ khoá của j_friends ('Cần chơi trực tuyến') nay sai nghĩa vì thứ còn thiếu là hệ thống bạn bè. _(Nguồn: Docs/HANDOFF_Coinpybara_ChoiOnline_v2.md dòng 33; Docs/HANDOFF_Coinpybara_ThanhTuu.md; Docs/walkthrough.md Phụ lục 14, 30; Assets/Scripts/Menu/MainMenuController.cs:162)_
42. **[đã chốt để sau] Trang phục, tab Mặt thẻ, tiếng Anh, Thông báo vẫn để chỗ** — Có 3 ô Trang phục 'Sắp ra mắt' không có logic, tab Trang phục/Mặt thẻ báo sắp ra mắt, chưa có English, và công tắc Thông báo chỉ lưu PlayerPrefs mà không nơi nào đọc. Đúng quyết định của user. _(Nguồn: Docs/walkthrough.md Phụ lục 24, 26; Assets/Editor/CharacterBuilder.cs:496; Assets/Scripts/Shop/ShopController.cs:19, 141; Assets/Scripts/Settings/SettingsService.cs:127-137)_
43. **[đã chốt để sau] Đăng nhập / liên kết Apple chưa làm; bản iOS cũng chưa có Google, Facebook** — Apple trả NotSupported, còn ProviderLogin chỉ có Editor/Windows và Android. User chốt để sau, chỉ cần khi có bản iOS. _(Nguồn: Docs/walkthrough.md Phụ lục 41; Assets/Scripts/Account/FirebaseAccountService.cs:279, 465; Assets/Scripts/Account/ProviderLogin.cs:36-55)_

## 3. Việc cần bạn làm hoặc quyết

1. **Việc ngày 02/12 chưa commit, chưa chạy thử trong Unity; máy chủ thật đang chạy code chỉ có trên ổ D:** — git status có 22 file sửa, 12 file xoá và 8 file mới (emailLink.ts, status.ts, hai file test, ServerStatus.cs, LocalFeedbackService.cs…), trong khi Cloudflare đang chạy bản 959e83a9/3d4f4472 build từ chính cây này. Cần mở Unity kiểm biên dịch (menu Giả lập phải biến mất), thử Thêm email và hộp bị khoá, rồi bảo commit.
2. **Cần build và cài app mới: APK cũ (BlueStacks) thiếu các bản sửa từ Phụ lục 64 đến 68** — Với APK cũ, Chơi với máy phải chờ 60 s mới bốc thẻ; app không gửi mã phiên nên không bị đẩy ra và cũng không đẩy được máy khác; lỗi 4.10 còn nguyên; hộp khoá hiện '[EMAIL HỖ TRỢ]'. Không rõ APK đang cài trên BlueStacks được build lúc nào.
3. **Chạy thử Phụ lục 64: Chơi với máy còn đủ giờ chọn thẻ lúc vào ván** — Máy chủ đã deploy bản 481b2504, phía app chưa chạy thử. Cách thử: chơi vài ván với máy, bảng bốc thẻ hiện ra phải còn khoảng 5 giây để chọn.
4. **Chạy thử Phụ lục 65: Lưu hộ hồ sơ trên máy chủ** — Mới thử bằng lệnh gọi máy chủ chạy trên máy. Cần xem log 'Lần đầu đồng bộ… đưa dữ liệu trên máy lên', rồi cài lại hoặc đăng nhập máy khác xem còn đủ Quýt, Ngọc, đồ. Lưu ý lỗi mới: đường CHƠI NGAY trả lại khách cũ có thể xoá sạch tiến trình ngay ở lần thử này.
5. **Chạy thử Phụ lục 66: mỗi tài khoản chỉ chơi trên một máy** — Máy chủ đã deploy bản 8191e3be. Kịch bản BlueStacks + Editor cần APK mới. Có nhiều lỗi mới quanh việc bị đẩy ra (lúc Loading, Dựng lại bàn, Phòng chờ) nên phần này cần thử kỹ.
6. **Chạy thử Phụ lục 67: Thêm email hai bước với hộp thư thật** — Trên máy chủ thật mới thử khi không có vé hoặc dùng vé dev. Cần thử 5 kịch bản trong game với máy chủ thật (máy chủ trên máy không có secret nên trả 503), kể cả kiểm Firebase Console thấy người dùng mailcheck_… xuất hiện rồi mất.
7. **Chạy thử Phụ lục 68: bảo trì, bắt buộc cập nhật, bỏ bản giả** — Đặt MAINTENANCE_UNTIL = '15:00' hoặc MIN_APP_VERSION = '9.0' rồi chạy npm run dev. Nếu đặt trong wrangler.jsonc thì phải trả về trống trước lần deploy sau (hoặc dùng .dev.vars). Đừng ghi giờ dạng ISO có giây, vì app sẽ bỏ qua (lỗi mới).
8. **Chạy thử Đợt 4–7 (Phụ lục 60: đăng nhập, giờ máy chủ, chốt chặn, rời phòng / huỷ ghép bằng HTTP)** — Chưa có kết quả các bước: tắt Wi-Fi ở Loading; chỉnh ngày/múi giờ; rời phòng khi mất mạng; HUỶ GHÉP khi rút mạng; hai máy cùng thấy 'Máy chủ vừa cập nhật, phòng đã đóng.'; mở 11 ván Chơi với máy trong 10 phút.
9. **Thử lệnh xoá tài khoản (Khách ▸ Đăng xuất, Xoá tài khoản) với vé thật** — Trên máy chủ thật mới thử khi không có vé (401) và gọi bằng GET (405). Thử trong game xong phải kiểm Firebase Console không còn người dùng đó.
10. **Chạy thử Đợt 3 (Phụ lục 58: Phòng chờ, ghép bàn)** — Chưa có kết quả các bước: nhập mã 000000; khách tắt mạng vẫn giữ ghế; vương miện chuyển sau 60 s; HUỶ GHÉP khi rút mạng; chạy npm run dev hai lần. Cần hai máy.
11. **Chạy thử Đợt 1 (Phụ lục 57: kẹt và lệch khi chơi online)** — Chưa có kết quả các bước: pop-up Bốc thẻ khi mất mạng; ván xong lúc vắng hiện VÁN ĐÃ KẾT THÚC; rớt Wi-Fi ở màn ghép; mất mạng khi Loading ở 80%; bấm RỜI VÁN khi mạng bị chặn.
12. **Chạy thử Đợt 2 (Phụ lục 56: ván đấu + Hướng dẫn)** — Máy chủ đã deploy bản 1d3acc8c, phía app chưa thử: đồng hồ theo hạn chót khi chuyển app, bảng góc ván 2–3 người, viền thời gian không dính sang màn 2, lồng giam khi vào lại ván, giành lại lượt sau khi rớt Wi-Fi.
13. **Xem lại trong game bản chốt cuối các sửa giao diện Phụ lục 55 (chưa rõ)** — User đã xem vài bản trung gian nhưng chưa có ghi nhận đã xem bản chốt: hàng trên theo khung 1920, chỉ báo ping trong bảng góc, khiên viền, capy xoay ở Hồ sơ/Phòng chờ, bục thắng cưỡi mây.
14. **Duyệt 21 câu chữ mới (Docs/CauChu_ChoDuyet_30-11.md)** — Cột Duyệt và cột Sửa thành của cả 21 câu đều trống (bộ nhớ ghi '17 câu' là số cũ). Câu 10 phải sửa cả matchDO.ts rồi deploy, câu 19 nằm trong builder, còn câu 18 là câu sai đang hiện trong game.
15. **Sự kiện Rung Cây tự hết hạn lúc 0 giờ 06/12/2026** — ShopCatalog.asset đặt gachaStart 2026-11-24 và gachaDays 12 (đổi ở commit 560c762, walkthrough không ghi). Từ 06/12 tab Giới hạn báo sắp ra mắt, Bumblebara hiện ĐÃ HẾT SỰ KIỆN, và bước thử Rung Cây ở Phụ lục 61 không làm được nữa. User chọn kéo dài hay để sự kiện kết thúc.
16. **Link Điều khoản, Bảo mật, Hỗ trợ và cửa hàng còn trống; nút CẬP NHẬT của hộp CÓ BẢN MỚI không làm gì** — Cả 5 hằng trong LegalLinks.cs đều là chuỗi rỗng. Màn Đặt tên bắt tích đồng ý điều khoản mà không mở ra xem được, các nút ở Cài đặt và nút '?' đều im lặng. Bật MIN_APP_VERSION lúc này thì người chơi kẹt ở hộp CÓ BẢN MỚI; Facebook chuyển Live và việc lên Google Play cũng cần các URL này.
17. **Capy Gà vẫn hở mép; menu Bake lại texture chưa chạy được** — Phụ lục 63 đang chờ ảnh chụp gần. Menu Bake hiện luôn thất bại vì lỗi UV3 (xem mục lỗi mới), nên phải sửa lỗi đó và lỗi mipmap trước. Bake xong phải commit cả ảnh bake lẫn vật liệu.
18. **Thử FMOD trên Android: BlueStacks, máy thật, bank trong APK, độ trễ, dung lượng APK** — Chưa có số đo nào. ProjectSettings chỉ build ARMv7, trong khi HANDOFF lưu ý BlueStacks có thể cần x86_64. Đợt 1 đã chạy được trong Editor nên giờ tới lượt việc này.
19. **Các mục chỉ thử được trên máy Android thật (chưa rõ)** — Chưa có ghi nhận nào về rung, bàn phím ở ô Đổi tên/Góp ý, đăng nhập Google (Credential Manager) và Facebook trong APK. Các lần thử Android đã ghi đều chạy trên BlueStacks.
20. **Thử lại lỗi 7.1 (gọi lại đúng bài nhạc đang tắt dần) trên bản FMOD (chưa rõ)** — Code FMOD đặt cur.id = null khi tắt nhạc nên về lý thuyết đã xử lý, nhưng Phụ lục 62 chỉ ghi chung 'user nghe thử ổn', không nói đã thử đúng tình huống này.
21. **Nghe thử 24 âm mới và chỉnh volumeDb (chưa rõ)** — Đã nghe trong Editor phần menu, nút và một ván với máy. Chưa ghi đã nghe Cửa hàng (quà ngày, mua đồ, Rung Cây 1/10 lần), hộp quà Nhiệm vụ, Thành tựu và công tắc Cài đặt.
22. **Âm tut_clear (tiếng chiến thắng màn Hướng dẫn) chưa chọn file** — Không có trong SoundCatalog.asset (42 mục), coinpybara_catalog.json hay code.
23. **17 âm chưa có ứng viên hợp** — ui_slider, ui_error, equip, turn_other, round_start, dice_hit, bid_outbid, bid_pass, auction_won, card_flip, card_mystery, card_effect, deck_shuffle, jail_out, mini_tick, mini_win, tut_step. Cần tìm ứng viên mới rồi user nghe và chọn.
24. **Chưa chọn mini_start, game_lose và bản thay cho mus_minigame, card_draw** — mini_start và game_lose chưa có trong danh mục; mus_minigame và card_draw vẫn dùng file tạm cũ.
25. **ui_popup chưa gắn; ui_tab và ui_toggle tạm dùng chung tiếng ui_tap** — Danh mục chưa có ui_popup; nếu dùng chung file với ui_tap thì sẽ thành hai tiếng chồng nhau. ui_tab và ui_toggle đã có mã riêng, user chọn file khác thì chỉ cần đổi trong danh mục.
26. **Lớp nhạc căng mus_game_tense (tham số Tension) đang chờ quyết định** — Danh mục và dự án FMOD đều chưa có. Lớp này phải cùng tempo và giọng với nhạc ván, nên phải soạn riêng hoặc bỏ.
27. **Âm nền khu vườn amb_garden chưa chọn file** — Bus Ambience đã có trong dự án FMOD nhưng chưa có sự kiện nào.
28. **Git LFS cho bank FMOD (câu 3 mục 9 HANDOFF FMOD chưa có trả lời)** — .gitattributes không có *.bank, nên Music.bank 4,7 MB nằm thẳng trong git ở hai chỗ. Gói FMOD for Unity còn đưa khoảng 220 MB thư viện cho html5/iOS/tvOS/visionOS/mac, những nền tảng không dùng, vào git thường.
29. **Kiểm giấy phép các file âm lấy từ D:\PlayableAds** — coin_flip, auction_open, bid_place (Feel/NiceVibrations), gacha_legend và claw (Puzzle_Game) thuộc gói Asset Store mua cho dự án khác; game_win có vẻ lấy từ Pixabay; các file còn lại chưa rõ nguồn. Phải kiểm xong trước khi đưa người ngoài chơi.
30. **Quyền dùng tài nguyên lấy từ dự án khác: Icon_Coin (Block Crush), 3 prefab Cartoon FX, khung arrow_plus (chưa rõ)** — Icon_Coin.png nằm trong Resources nên luôn vào bản build, 3 prefab Cartoon FX đang được Gameplay.unity dùng, còn khung arrow_plus thì không ai dùng. Chưa có ghi nhận đã hỏi quyền. Cách gỡ nhanh: tải lại Cartoon FX FREE bằng tài khoản của user, bỏ Icon_Coin, xoá thư mục Frames.
31. **Ảnh thẻ in giá và mô tả khác luật máy chủ (OPP_09, OPP_10, OPP_12, MYS_08…)** — cardCatalog.ts để giá OPP_09 = 3, OPP_10 = 1, OPP_12 = 2, còn ảnh in 2, 2, 1; mô tả MYS_08 cũng khác. User chốt bên nào đúng rồi sửa ảnh, hoặc sửa luật (kèm npm run catalog, sinh lại ván mẫu, tăng RULES_VERSION, deploy).
32. **Còn thiếu ảnh: atlas 5 xúc xắc, 35 lá Capy Quýt, ảnh xoè bộ Mặt thẻ gốc** — Xúc xắc Bạc Hà, Kẹo Dâu, Đêm Sao và bộ Capy Quýt đang bán bằng Quýt nhưng vào ván vẫn hiện Capy Cam và bộ gốc. Ô bộ Mặt thẻ gốc trong Cửa hàng tạm dùng lá OPP_03.
33. **Số liệu và chữ tạm chưa được user chốt (thưởng thành tựu, tên hạng, mốc, mô tả món, quà 7 ngày)** — Thưởng thành tựu 10/20/40 Ngọc, tên 6 hạng, mốc 30 xu của j_rich, quà 7 ngày và mô tả nhân vật/xúc xắc/Tổ Ong/Capy Quýt đều là bản tạm mà người chơi đang thấy, chưa có ghi nhận user duyệt. Có thể sửa thẳng trong AchievementCatalog.asset và ShopCatalog.asset.
34. **Mô tả mức Chất lượng nói tới bóng đổ nhưng game đã tắt hết bóng** — SettingsPopup.cs:24-26 ghi 'ít bóng đổ' / 'bóng đổ mềm', trong khi ShadowToggle tắt bóng thật (Phụ lục 23 user chốt dùng bóng giả). User chọn sửa câu chữ hay bật bóng thật ở mức Cao.
35. **Bóng đổ mềm dưới quả trên cây Rung Cây** — Chưa làm, đang chờ user quyết. Nếu cần thì phải nướng thêm một ảnh bóng mờ, vì uGUI không có bóng theo hình.
36. **Hai điểm Đăng nhập cần user quyết: hộp nhắc liên kết trước lần nạp đầu, hạn phiên của tài khoản đã liên kết** — Hiện chạy theo mặc định: bấm ĐỂ SAU vẫn cho mua, và không có hết hạn phiên theo số ngày (đề xuất 60–90 ngày). Chưa gấp vì nạp Ngọc chưa tốn tiền thật, nhưng nên chốt trước khi làm IAP.
37. **Kịch bản Hướng dẫn giới thiệu các thành phần màn hình chính** — Phụ lục 38 ghi user sẽ gửi kịch bản sau; chưa có code cho phần này.
38. **Vương miện chủ phòng vẫn là hình vẽ tạm** — LobbyBuilder tự vẽ OnCrown.png. User gửi ảnh, hoặc chốt giữ hình hiện tại.

## 4. Chỗ tài liệu cần sửa

> Đã xử lý 03/12/2026 (Đợt E, `Docs/ChotLoi_02-12.md`), trừ số 12 (chú thích trong code, chờ sửa cùng đợt code).

1. **HANDOFF FMOD còn ghi trạng thái cũ** (Docs/HANDOFF_Coinpybara_FMOD.md dòng 6, 21, 122–123, 167, 204–206) — Dòng 6 ghi user chưa chốt chuyển FMOD (đã chốt 30/11). Dòng 122–123 ghi Đợt 1 đang chờ user chạy (đã chạy, Phụ lục 62). Dòng 21 ghi 24 âm chưa vào danh mục (đã xong ở aa4e4c2/7983072). Câu 2 và câu 4 mục 9 đã có đáp án mà chưa ghi.
2. **HANDOFF FMOD ghi sai đường dẫn dự án FMOD** (Docs/HANDOFF_Coinpybara_FMOD.md §4 (dòng 80), §6 Đợt 1 (dòng 140)) — Tài liệu ghi Fmod/Coinpybara.fspro, đường dẫn đúng là Fmod/Coinpybara/Coinpybara.fspro (theo sourceProjectPath trong FMODStudioSettings.asset).
3. **Phụ lục 62 tự mâu thuẫn về việc Đợt 1 FMOD đã chạy trong Unity hay chưa** (Docs/walkthrough.md Phụ lục 62, dòng 4126 và 4133) — Dòng 4126 ghi Đợt 1 chưa chạy thử trong Unity, dòng 4133 lại ghi đã chạy được trong Editor ngày 30/11 và user nghe ổn. Bank đã được build và commit, nên dòng 4126 sai.
4. **AmThanh_LuaChon_30-11.md còn ghi trạng thái từ trước khi chạy menu** (Docs/AmThanh_LuaChon_30-11.md dòng 6 và mục 5 (dòng 60)) — File vẫn dặn chạy Dựng danh mục + Cắt khoảng lặng và ghi 9 file .ogg/.mp3 cần đổi, trong khi commit 7983072 đã chạy và Assets/Audio/SFX nay chỉ còn 27 file .wav.
5. **Phụ lục 64 và 66 vừa ghi 'Đã deploy' vừa ghi 'Cần làm: deploy máy chủ'** (Docs/walkthrough.md dòng 4178 và 4187 (Phụ lục 64), dòng 4216 và 4229 (Phụ lục 66)) — Cần gạch bước deploy như đã làm ở Phụ lục 65 và 67, giữ lại ghi chú về app cũ và các bước thử.
6. **Công cụ bake lại texture (ModelRebake) không có phụ lục, chú thích trỏ nhầm sang Phụ lục 65** (Assets/Editor/ModelRebake.cs:9; Docs/walkthrough.md Phụ lục 63) — Phụ lục 65 là phần Lưu hộ hồ sơ. Quyết định 'user chốt 30/11' về bake và việc bật lại mipmap chỉ nằm trong chú thích code, còn Phụ lục 63 vẫn mô tả cách tắt mipmap. Cần thêm phụ lục mới (hoặc bổ sung Phụ lục 63) và sửa số phụ lục trong chú thích.
7. **HANDOFF_TiepTuc_25-11 (file chứa quy tắc làm việc) lỗi thời nhiều chỗ** (Docs/HANDOFF_Coinpybara_TiepTuc_25-11.md dòng 3, 5, 16, 34, 65, 85–91, 95–143, 151) — File vẫn ghi 'đang tới Phụ lục 36' và 'bản giả LocalAccountService + FakeAuthConfig vẫn giữ' (đã xoá ngày 02/12); danh sách 'Vẫn là bản giả' nay đã làm thật; script kiểm biên dịch gắn cứng C:\Unity\Coinpybara, đường dẫn không có trên máy này. Bộ nhớ trỏ agent tới §1 của file này, nên nên thêm một dòng 'đã lỗi thời, xem Phụ lục 65–68'.
8. **HANDOFF_Coinpybara_DangNhap vẫn mô tả bản giả, menu Giả lập và sự kiện SessionLost** (Docs/HANDOFF_Coinpybara_DangNhap.md mục 3.1, 3.3, 3.4, 3.5, 12, 13, 14) — IAccountService không còn SessionLost; LocalAccountService, FakeAuthConfig và AuthSimulationMenu đã xoá; email hỗ trợ nay do máy chủ trả. Nếu giữ file làm tư liệu thì ghi chú ở đầu những phần nào đã được thay.
9. **Các handoff thiết kế cũ khác vẫn nhắc bản giả đã bỏ** (Docs/HANDOFF_Coinpybara_CaiDat.md:274, 318; Docs/HANDOFF_Coinpybara_ChoiOnline.md:104; Docs/HANDOFF_Coinpybara_ChoiOnline_v2.md:116) — Các file nhắc LocalAccountService, LocalRoomService, LocalMatchmakingService và 'cờ debug kiểu FakeAuthConfig', không thứ nào còn trong Assets. Mức nhẹ, vì đều là tài liệu thiết kế cũ.
10. **Phụ lục 38 vẫn bảo dùng menu Giả lập ▸ Xoá phiên đăng nhập** (Docs/walkthrough.md dòng 2958 (Phụ lục 38), dòng 3719 (Phụ lục 52)) — Menu Giả lập đã xoá ngày 02/12. Nếu cần thử lại Phụ lục 38 thì dùng Cài đặt ▸ Đăng xuất.
11. **Server/README: phần Cấu trúc, bảng Durable Object và vài gạch đầu dòng chưa theo kịp code** (Server/README.md dòng 14–37, 29, 42–47, 104–106, 129) — Phần Cấu trúc thiếu status.ts, profile.ts, session.ts, solo.ts, tutorial.ts; firebaseAdmin.ts nay cả emailLink cũng dùng; bảng DO thiếu ChatDO; ba gạch Vé/Tên/Tin nhắn lọt vào mục Hồ sơ lưu hộ; dòng 129 không kể việc wipe xoá cả hồ sơ, phiên máy và lượt gắn email.
12. **Chú thích code còn nói bản giả, Firestore hoặc 'chưa có lưu đám mây'** (Assets/Scripts/Tutorial/PlayerProfile.cs:187; Assets/Scripts/Account/FirebaseAccountService.cs:176, 453; Assets/Scripts/Account/AuthTypes.cs:21; Assets/Scripts/Mail/LocalMailService.cs:10-11; Assets/Scripts/Account/ServiceRunner.cs:8-9; Assets/Scripts/Online/OnlineRunner.cs:8-9; Assets/Scripts/Online/OnlineTypes.cs:173; Server/worker/src/game/matchmaker.ts:2, room.ts:2, types.ts:1) — Các chú thích này nhắc LocalMatchmakingService/LocalRoomService (đã xoá 29/11), 'dịch vụ giả', 'Hộp thư giả', 'đợt sau dùng Firestore' hay 'chưa có lưu đám mây', trong khi code nay chạy thật. Chỉ cần sửa chú thích, không đổi code.
13. **Thay đổi chưa ghi trong tài liệu: chữ 'Gặp sự cố khi đăng nhập?' dời xuống giữa đáy; menu Bo góc ảnh thẻ** (Assets/Editor/LoginBuilder.cs:133-139 (commit 8e5a79e); Assets/Editor/CardRounding.cs:23) — Commit 8e5a79e dời dòng chữ vì logo FMOD đè lên, walkthrough không nhắc. Menu Công cụ lẻ ▸ Bo góc ảnh thẻ (user chốt 23/11) không có trong tài liệu nào.

## 5. Đã xong nhưng tài liệu vẫn ghi là chưa

> Đã gạch / ghi chú trong tài liệu 03/12/2026 (Đợt E); số 13 giữ nguyên vì phụ lục cũ là nhật ký theo ngày.

1. **Chạy lại menu dựng cho các sửa giao diện Phụ lục 55 (màn hình chính, Thành tựu, giao diện online, màn thắng)** — Đã dựng lại ở commit e36919d và 814d664, scene khớp bản builder cuối, nhưng Phụ lục 55 (dòng 3849–3857) vẫn ghi là cần chạy. MenuAvatarClip84.png (commit 8e5a79e) là file thừa, không scene nào dùng.
2. **Chạy lại Dựng Phòng chờ, Dựng giao diện online, Đặt lại dữ liệu Hướng dẫn (đổi 'bot' thành 'máy')** — Xong ở commit 814d664: Lobby.unity có '+ THÊM MÁY', Level_10.asset đã đổi thành '3 máy'. Phụ lục 56 dòng 3897–3898 vẫn ghi là việc cần làm.
3. **Lệnh npm test của máy chủ hỏng trên Node 24** — Đã sửa ở Phụ lục 60 (lỗi 6.8), script nay chạy node --test với 'lib/test/*.test.js'. Phụ lục 56 dòng 3892 vẫn ghi là lỗi.
4. **Deploy máy chủ Đợt 1 và Đợt 3** — Đã deploy ngày 30/11, bản 77f7e0d6, gộp Đợt 1, 3, 4, 6 (Phụ lục 60 dòng 4016). Phụ lục 57 (dòng 3913, 3937, 3946) và Phụ lục 58 (dòng 3957, 3988) vẫn ghi chưa deploy.
5. **Chạy lại Dựng giao diện online (hộp Rời ván, nút MỞ PHÒNG 'ĐANG MỞ…') và Dựng Phòng chờ (thông báo nhỏ)** — Xong ở commit 814d664: OnlineMatchHud.prefab có câu Rời ván mới, Lobby.unity có KhungThongBao. Phụ lục 57 (dòng 3935, 3945) và Phụ lục 58 (dòng 3986–3987) vẫn ghi là cần làm.
6. **Lỗi 4.10: email được gắn vào tài khoản trước khi xác minh** — Đã sửa ở Phụ lục 67 (máy chủ deploy bản 959e83a9, test 141/141), nhưng Phụ lục 60 dòng 4029 vẫn ghi là hẹn sửa. Phần Unity chưa commit và chưa chạy thử, app cũ vẫn còn lỗi, và còn kẽ hở 'chủ email bấm link' (xem mục lỗi mới).
7. **Sinh .meta cho ServerClock.cs, ServerClockStep.cs, DesktopOAuthBuildCopy.cs và Assets/Config.meta** — Đã commit ở 814d664 và f6c75dd. Phụ lục 60 dòng 4080 vẫn ghi cần mở Unity để sinh.
8. **Đặt secret FIREBASE_SERVICE_ACCOUNT và deploy** — Đã làm (bản 77f7e0d6, ghi ở Phụ lục 60 dòng 4016 và commit 814d664), nhưng dòng 4081 vẫn nằm trong mục Cần làm.
9. **Chạy lại Dựng màn Loading + Đăng nhập (logo FMOD) và Dựng pop-up Cài đặt (dòng ghi công FMOD)** — Xong ở commit e3d211e và 8e5a79e. Phụ lục 62 dòng 4142–4145 vẫn ghi là cần làm.
10. **FMOD Đợt 3: cao độ tiếng đặt giá theo mức giá** — Đã làm bằng code Unity ở MatchAudio.cs:147-148 (Phụ lục 61), nhưng HANDOFF FMOD §6 Đợt 3 dòng 167 vẫn liệt kê là chưa làm.
11. **Tạo tài khoản fmod.com và cài FMOD Studio 2.03** — User đã cài bản 2.03.15 và lưu dự án (Phụ lục 62), nhưng HANDOFF FMOD §8 mục 1 vẫn ghi là việc user cần làm.
12. **Hộp TÀI KHOẢN BỊ KHOÁ hiện chuỗi giữ chỗ '[EMAIL HỖ TRỢ]' / '[NGÀY]' / '[GIỜ XONG]'** — Đã sửa trong cây làm việc (Phụ lục 68, máy chủ trả SUPPORT_EMAIL), nhưng chưa commit và chưa chạy thử trong Unity. Bản HEAD vẫn còn FakeAuthConfig.asset chứa chuỗi giữ chỗ, và APK cũ vẫn hiện chuỗi này.
13. **57 mục cũ ở Phụ lục 1–54 và các HANDOFF đã xong hoặc không còn áp dụng** — Gồm các mục 'còn tồn đọng / để sau / cần làm' cũ như thiếu ảnh MINI_07, chồng bài ngược đầu, Google/Facebook giả, đẩy máy cũ, bảo trì giả, dữ liệu chỉ lưu trên máy, HANDOFF_TiepTuc §3.1–3.4… Các phụ lục cũ là nhật ký theo ngày nên vẫn giữ trạng thái cũ.

## 6. Phạm vi đã rà và chưa rà

Đã rà 10 vùng: Lưu hộ hồ sơ trên máy chủ; Mỗi tài khoản một máy; Thêm email chỉ gắn sau khi xác minh (lỗi 4.10); Bỏ bản giả tài khoản + bảo trì / cập nhật / email hỗ trợ qua /v1/health; Âm thanh FMOD; Bốc thẻ đầu ván Chơi với máy; Công cụ sửa / bake lại texture capy; Ván online (rời app, nối lại, dựng lại bàn, vào lại ván, Rời ván, đồng hồ theo hạn chót); Phòng chờ, Lập đội, Ghép bàn; Luồng Hướng dẫn chạy qua máy chủ.

Có 54 điểm được báo. Kiểm độc lập xác nhận 52 điểm là lỗi mới; sau khi gộp các mục cùng gốc còn 49 mục, trong đó có 4 mục kê khai trùng gốc được gộp vào. 2 điểm bị bác bỏ. Không điểm nào trùng quyết định user, trùng lỗi đã ghi trong tài liệu, hay còn chưa ngã ngũ. 148 mục kê khai từ tài liệu và chú thích code (trùng nhau khá nhiều) đã được gộp và chia vào các nhóm việc đã biết, việc cần user làm, sửa tài liệu và việc đã xong.

Chưa ai rà các vùng sau:
(1) Kinh tế ngày theo giờ máy chủ: ShopClock, ShopService, GachaService, GachaTree, QuestService, AchievementService, phần lấy lại giờ khi quay lại từ nền.
(2) Chat Thế giới và lọc từ cấm: chatDO.ts, worldChat.ts, chatFilter.ts, NetWorldChat.cs, MenuChatView.cs, hai danh sách từ cấm chép tay.
(3) Chốt chặn máy chủ Đợt 6: rateLimit.ts, saveGate.ts, cleanName.
(4) Phần đăng nhập còn lại: Đổi tên chờ kết quả, cờ profilePending, DesktopOAuth, Google / Facebook đã liên kết với tài khoản khác.
(5) Màn hình chính và các scene chồng, ProfilePopup, hộp thư LocalMailService (đổi hôm nay), Góp ý.
(6) Bàn chơi và UI trong ván đổi 29–30/11: TurnDrawPopup / TurnDrawCardView, CardZoomView, thanh kéo đặt giá, NameFit, chỉ báo ping.
(7) Nguy cơ prefab / scene lệch code khi chưa chạy lại các menu dựng.

Mọi kết luận đều từ đọc code: chưa chạy trong Unity, chưa build, chưa thử trên Android / APK. Vài điểm phụ thuộc hành vi của Firebase SDK, Unity hoặc Cloudflare mà đọc code không kiểm được.
