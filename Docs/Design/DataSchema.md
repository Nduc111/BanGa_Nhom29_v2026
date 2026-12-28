# Cấu trúc dữ liệu và vòng đời bản lưu

Đối chiếu [GameFiles.cs](../../Assets/Scripts/Infrastructure/GameFiles.cs), [GameData.cs](../../Assets/Scripts/Core/GameData.cs) và [thư mục cấu hình](../../Assets/StreamingAssets/Configs).

## Dữ liệu đầu vào

- GameConfig đọc balance.json cho vũ khí, quái và vật phẩm. Sáu tệp level_01.json đến level_06.json mô tả các đợt và nhóm địch. Lỗi định nghĩa màn được phân biệt với lỗi bản lưu.
- endless.json quy định ngân sách đầu 3, tăng 2 mỗi đợt, tối đa 24 địch và chu kỳ boss 10. Đợt 9 có ngân sách 19. Đợt 10 chuyển sang nhánh boss trước khi sinh đội hình thường.

## Một trận đi qua ba lớp

1. GameSession.Capture khi tạm dừng tạo GameSnapshot độc lập. CopyForSave sao chép cả dữ liệu lồng nhau. RG-07 kiểm việc thay đổi trận sau đó không làm biến dạng bản đã chụp.
2. FileSaveStorage ghi save_slot_1.json đến save_slot_3.json. Lớp bao ngoài có schema bằng 1, snapshot là chuỗi JSON và checksum dùng để phát hiện sai lệch. Ghi qua tệp tạm rồi thay thế tệp đích nếu đã có.
3. Khi đọc, xác nhận lớp bao, checksum và nội dung. Một tệp đúng checksum vẫn có thể chứa pha boss không hợp lệ. UF-08 và RG-03 kiểm trường hợp này. Giao diện phân biệt ô trống và ô hỏng. Khi trận kết thúc, ArchiveCompletedMatch dọn ô theo mã trận.

| Nhóm trường GameSnapshot | Mục đích khi tải |
|---|---|
| matchId, savedAt, version | Nhận dạng trận, mốc lưu và định dạng |
| mode, levelId, wave, wavesCompleted, waveDelay | Đặt lại chế độ, đợt và khoảng chờ |
| ship, enemies, projectiles, loot, nextEnemyId | Khôi phục thực thể, liên kết đạn và nguồn phát |
| score, combo, sinceKill, kills, pity | Giữ điểm, cửa sổ combo và tiến trình rơi đồ hiếm |
| elapsed, accumulator, random | Tiếp tục đồng hồ, phần thời gian còn dư và chuỗi số giả ngẫu nhiên |

## Dữ liệu ngoài trận

settings.json giữ music, effects trong khoảng 0–1, muteMusic, muteEffects và mảng keys được kiểm tính hợp lệ. Mảng phím trong tệp không đồng nghĩa có màn hình đổi phím. Thử tệp lỗi trên hồ sơ riêng để tránh ghi đè dữ liệu người chơi.

leaderboard.json chứa danh sách items. Mỗi chế độ lấy tối đa 10 kết quả. Chiến dịch ưu tiên điểm rồi màn cao hơn. Endless ưu tiên thời gian dài rồi điểm cao. Boss Rush chỉ ghi lượt thắng, ưu tiên thời gian ngắn rồi điểm cao.
