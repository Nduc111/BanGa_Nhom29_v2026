# Kiểm thử Core

[Kết quả Release tại 72c0c3f](submission.csv) đạt 78/78. [31 ca UT chạy riêng](unit-isolated.csv) đều đạt và đã nằm trong tổng 78. Xem thêm [7 ca hợp đồng](../ContractTests/README.md) và [đo lượt gọi phương thức](../CodeAudit/README.md).

[CSV đợt trước](core-results.csv) · b87632e · Release · .NET 10. Đối chiếu id, requirement, target, description, verdict và actual. Thời gian elapsed_ms là thời gian đo cho ca, không phải thời lượng ván mô phỏng.

| Nhóm | Mã | Đạt | Điều được kiểm tra |
|---|---|---:|---|
| Đơn vị | UT-01 … UT-31 | 31/31 | Biên máu, đạn, vật phẩm, va chạm, AI |
| Tích hợp Core | IT-01 … IT-15 | 15/15 | Nhiều đối tượng trong cùng trận |
| Hồi quy Core | RG-01 … RG-08 | 8/8 | Điều kiện lỗi đã sửa và hợp đồng thay thế |
| Mô phỏng | SIM-01 … SIM-24 | 24/24 | Sáu màn và hai chế độ phụ, mỗi trường hợp ba seed |

Tổng 78/78. SIM-01 đến SIM-18 thuộc Chiến dịch, SIM-19 đến SIM-21 thuộc Endless và SIM-22 đến SIM-24 thuộc Boss Rush. Endless đạt điều kiện quan sát khi trận vẫn có thể đang chạy. Không diễn giải PASS là thắng mọi chế độ.

## Kiểm tra lại

Theo [mục 5 của README](../../../README.md#5-chạy-kiểm-thử-tự-động), build Release rồi chạy Tests/Run-CoreRetest.ps1 từ thư mục gốc. Dùng thư mục kết quả riêng khi so hai phiên. Với ca đạn nhanh, thêm `-CaseId UT-17`, kiểm tra id và verdict. Sau đó bỏ bộ lọc để chạy toàn bộ. So mã ca và kết quả thay vì so tuyệt đối thời gian.

Bộ Core không mở cửa sổ hay phát âm thanh. 54 ca chức năng Core cũng hiện diện trong một số tổng hợp nghiệm thu Windows trước đây, cần loại trùng trước khi tính tổng.
