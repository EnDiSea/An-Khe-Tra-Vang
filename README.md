# Ăn Khế Trả Vàng

Game 2D lấy cảm hứng từ truyện dân gian Việt Nam. Bay giữa tán khế và vách đá. Quả khế cộng 1 điểm và giảm 15 đơn vị trọng lượng túi. Vàng cộng 3 điểm và tăng 22 đơn vị. Túi càng nặng, chim càng rơi nhanh.

## Chơi trên Windows

- Mở `RunGame.bat` để hiện menu và khởi động tracker webcam. Lần đầu, launcher có thể cần internet để cài thư viện trong `.venv`. Chế độ webcam hỗ trợ Python 3.10–3.12 x64.
- Chọn **Chơi bằng bàn phím** rồi nhấn **Space** hoặc click để vỗ cánh. Có thể mở `Build\AnKheTraVang.exe` trực tiếp nếu chỉ chơi bằng bàn phím.
- Chọn **Chơi bằng tay** rồi hướng lòng bàn tay về webcam. Hất đầu ngón trỏ và ngón giữa lên để điều khiển chim. Chim chờ lần vỗ cánh đầu tiên trước khi chướng ngại di chuyển.
- Nhấn **Esc** để tạm dừng hoặc tiếp tục. Khi hết lượt, nhấn **Space** để chơi lại hoặc chọn **Đổi chế độ**.
- Chạy `RunGame.bat -TestSim` rồi chọn chế độ webcam để thử rối dây bằng dữ liệu mô phỏng. Dùng `RunGame.bat -Preview` để hiện cửa sổ xem webcam hoặc `RunGame.bat -KeyboardOnly` để bỏ qua tracker.

Launcher dừng tracker khi đóng game. Tracker chỉ gửi tọa độ bàn tay và tín hiệu vỗ cánh đến cổng UDP cục bộ `127.0.0.1:5055`.

## Mở và build trong Unity

Mở thư mục `UnityProject` bằng Unity `6000.6.7f1`, tải scene `Assets/Scenes/MainGame.unity` rồi nhấn Play. Menu **Ăn Khế → Build Windows Player** xuất bản vào thư mục `Build`. **Ăn Khế → Build Game Scene** tạo lại scene và prefab từ các sprite gốc đã xử lý.

Để chạy tracker khi đang dùng Unity Editor, mở PowerShell ở thư mục đồ án. Tạo môi trường bằng `py -3.12 -m venv .venv` nếu chưa có, rồi chạy các lệnh sau.

```powershell
.\.venv\Scripts\python.exe -m pip install -r HandTracker\requirements.txt
.\.venv\Scripts\python.exe HandTracker\hand_tracker.py --preview
# Dùng --test-sim thay cho --preview để phát dữ liệu giả lập.
```

Cài từ `HandTracker\requirements-art.txt` rồi chạy `RawAssets\prepare_sprites.py` nếu cần tái tạo các sprite. Mục `AnKhe.Editor.VerifyAnKheGame.Run` hỗ trợ kiểm tra gameplay và UDP trong Unity batch mode. Chạy với `-batchmode -nographics -projectPath <đường-dẫn-UnityProject> -executeMethod AnKhe.Editor.VerifyAnKheGame.Run`. Bài kiểm tra tự thoát sau khi xong.
