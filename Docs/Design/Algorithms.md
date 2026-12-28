# Sáu thuật toán trong một trận

## 1. Lọc va chạm theo ô

[SpatialHashGrid.Rebuild và Query](../../Assets/Scripts/Core/Collisions.cs) đưa mỗi mục tiêu vào các ô mà vùng quét của nó phủ. Với một viên đạn, lấy hình chữ nhật bao đoạn đầu–cuối, mở rộng theo bán kính, duyệt các ô giao và loại mục tiêu lặp. Kết quả là các ứng viên cần kiểm chính xác. UT-31 kiểm một mục tiêu xuất hiện ở nhiều ô.

Chi phí xây lại phụ thuộc tổng số lượt ghi mục tiêu vào ô. Mỗi truy vấn phụ thuộc số ô được quét và số phần tử đọc, kể cả trùng. Nếu mọi địch tập trung cùng ô thì lợi ích lọc giảm.

## 2. Va chạm liên tục

ContinuousCollision.Sweep lấy khoảng cách tương đối ban đầu p, độ dịch chuyển tương đối v và tổng bán kính R. Tìm thời điểm đầu tiên thỏa |p + tv|² = R² với 0 ≤ t ≤ 1. Đã chồng lấn thì trả về 0. Đứng yên và tách rời thì bỏ qua. Nếu có chuyển động, xét nghiệm hợp lệ sớm nhất. Chi phí O(1) mỗi cặp.

Ví dụ đạn đi từ x = −2 đến 2 ngang qua mục tiêu đứng ở 0, tổng bán kính 0,5. Cả hai đầu đều ngoài vùng chạm nhưng lần chạm đầu xảy ra ở t = 0,375. Xem UT-17 đến UT-19.

## 3. Vật phẩm có trọng số

[LootTable](../../Assets/Scripts/Core/Combat.cs) lập hai bảng cộng dồn cho toàn bộ vật phẩm và nhóm hiếm. Chọn bảng theo bộ đếm pity, lấy số ngẫu nhiên trong tổng trọng số, tìm khoảng chứa số đó rồi cập nhật bộ đếm. Khởi tạo O(n), tra cứu O(log n). RG-06 kiểm đếm theo lượt rơi thực tế, UT-21 kiểm đặt lại sau vật phẩm hiếm.

## 4. Gà bổ nhào

[BezierPath](../../Assets/Scripts/Core/Enemies.cs) lấy N mẫu trên đường cong, cộng dồn độ dài các đoạn. Từ quãng đường cần đi, tìm hai mẫu kề rồi nội suy. Bước thời gian đều vì vậy gần tương ứng với quãng đường đều, kể cả khi đường cong đổi độ dốc. Dựng bảng O(N), tra cứu O(log N). UT-26 kiểm giới hạn hai đầu. Mẫu thưa làm sai số độ dài tăng.

## 5. Đạn ngắm đón đầu

InterceptSolver lấy p từ xạ thủ đến tàu, vận tốc tàu v và tốc độ đạn s. Giải |p + tv|² = s²t², dùng thời gian dương sớm nhất để chọn vị trí đón. Nếu không thể đón, ngắm vị trí hiện tại. Chi phí O(1). UT-24 kiểm trường hợp có nghiệm, UT-25 kiểm tàu thoát nhanh hơn đạn.

## 6. Đợt Endless

EndlessWaveGenerator kiểm chu kỳ boss trước. Đợt 10 sinh Gà Mẹ, 20 sinh Robot. Với đợt thường, tính ngân sách bằng số nguyên rộng, chọn loại đủ tiền, trừ chi phí rồi lặp đến khi hết lựa chọn hoặc chạm trần. Tối đa O(T × k) với T là trần số địch và k là số loại thường. UT-27 kiểm chu kỳ, UT-28 và RG-05 kiểm ngân sách lớn.
