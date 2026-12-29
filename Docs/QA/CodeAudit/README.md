# Đối chiếu mã nguồn với gói nộp

Bản đo dùng mã trong BanGa_Nhom29_Code_Data.zip. Các tệp C# và cấu hình trùng với mốc 72c0c3f sau khi chuẩn hóa xuống dòng. Xem [báo cáo trang 37](../../Report/Bao_Cao_Ban_Ga_Nhom29.pdf).

Roslyn nhận diện 277 phương thức có thân trong 18 tệp C#. Có 119 phương thức Core được gắn bộ đếm trên bản sao. Ghép [danh sách phương thức](methods.tsv) và [số lượt gọi](counts.tsv) theo cột probe. Có 116 mã xuất hiện trong nhật ký. Ba phương thức chưa được gọi trong lần chạy này là TogglePauseCommand.Execute, GameSession.MarkSaved và Boss.DyingState.Tick. Phép đo chỉ ghi nhận số lần vào hàm.

Đối chiếu [bản có bộ đếm](trace.csv) với [bản Release](../AutomatedTests/submission.csv) theo id, verdict và actual. Cả 78 ca đều khớp. [Chẩn đoán](diagnostics.txt) ghi một chỉ thị using dư. [Tham chiếu tài nguyên](resources.tsv) được tra theo tên.
