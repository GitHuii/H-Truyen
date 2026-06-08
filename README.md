# H-Truyen — Ứng Dụng Đọc Truyện Tranh Full-Stack Hiện Đại

H-Truyen là một ứng dụng đọc truyện tranh trực tuyến hiện đại, mượt mà và tương thích tốt trên mọi thiết bị di động cũng như máy tính. Dự án được phát triển với kiến trúc tách biệt hoàn toàn giữa Backend (ASP.NET Core Web API) và Frontend (Vue 3 + Vite).

---

## 🧭 Mục Đích Dự Án
Dự án H-Truyen được xây dựng với các mục tiêu chính sau:
1. **Học tập và Thực hành sử dụng AI Agent**: Dự án là một sản phẩm thực tế của việc kết hợp lập trình cặp (Pair-Programming) cùng AI Agent thông minh. Qua đó nghiên cứu phương pháp dẫn dắt, lập kế hoạch và tối ưu hóa quy trình coding thông qua các công cụ tự động hóa của AI.
2. **Xây dựng ứng dụng Full-Stack chuẩn chỉ**: Áp dụng mô hình kiến trúc sạch (Clean Architecture) cho Backend, kết hợp với các kỹ thuật quản lý State hiện đại (Pinia) và thiết kế giao diện Mobile-First linh hoạt ở Frontend.
3. **Tối ưu hóa hiệu năng & Caching**: Thực hiện các giải pháp nâng cao hiệu suất như Caching phân tán (Redis), hệ thống Background Jobs (Hangfire) để làm ấm cache (Cache Warming) và kỹ thuật Lazy Loading/Prefetching hình ảnh.

---

## 🛜 Nguồn Dữ Liệu API (Data Source Credit)
H-Truyen sử dụng tài nguyên dữ liệu và hình ảnh CDN công khai được cung cấp hoàn toàn miễn phí bởi:
* **Nguồn API**: [otruyenapi.com](https://otruyenapi.com/) (hoặc [otruyen.cc](https://otruyen.cc/))
* Chúng tôi xin gửi lời cảm ơn chân thành đến đội ngũ phát triển **otruyen** vì đã cung cấp một nguồn API truyện tranh chất lượng cao và CDN ổn định cho cộng đồng nhà phát triển học tập và thử nghiệm.

---

## 🛠️ Công Nghệ Sử Dụng (Technology Stack)

### Backend (ASP.NET Core API)
* **Framework**: .NET 9.0 (ASP.NET Core Web API).
* **Kiến trúc**: **Clean Architecture** (Tách biệt các tầng Domain, Application, Infrastructure, Api).
* **Database & ORM**: Entity Framework Core 9 kết hợp SQL Server (LocalDB).
* **Caching**: Redis Cache (`StackExchange.Redis`) với cơ chế Fallback tự động sang `IMemoryCache` (Memory Cache cục bộ) nếu Redis Server ngoại tuyến.
* **CQRS Pattern**: Triển khai Command & Query Responsibility Segregation thông qua thư viện `MediatR`.
* **Background Jobs**: Sử dụng `Hangfire` để tự động hóa các tác vụ chạy ngầm như: quét cập nhật chương truyện mới định kỳ, dọn dẹp token hết hạn và tính toán số liệu thống kê hệ thống.
* **Real-time Communication**: Kết nối `SignalR` để đẩy thông báo realtime tới người dùng khi truyện theo dõi có chương mới hoặc bình luận được duyệt.
* **Security & Auth**: Xác thực bằng JWT Token (hỗ trợ Access Token và Refresh Token bảo mật).

### Frontend (Vue 3 Client)
* **Framework**: Vue 3 (Composition API) kết hợp Vite.
* **State Management**: Pinia (quản lý trạng thái Đăng nhập, Cache truyện, Lịch sử đọc và Thông báo).
* **Routing**: Vue Router.
* **Styling**: CSS Vanilla thuần kết hợp với Outfit typography, hỗ trợ Dark Mode / Light Mode mượt mà và thiết kế Mobile-First.
* **Icons**: Google Material Icons Round.
* **Real-time**: `@microsoft/signalr` client kết nối trực tiếp nhận thông báo realtime.

---

## ✨ Tính Năng Nổi Bật

### 🏠 Trang Chủ & Tìm Kiếm nâng cao
* **Genre List**: Danh sách thể loại tự động co giãn, bọc dòng tiện lợi trên PC và vuốt ngang mượt mà trên Mobile.
* **Sub-categories Tabs**: Hỗ trợ chuyển đổi nhanh các danh mục phụ (Truyện hoàn thành, Sắp ra mắt, Đang phát hành) ngay trên trang chủ kèm tính năng "Xem thêm" phân trang đầy đủ.
* **Multi-genre Search**: Lọc truyện theo từ khóa, danh mục truyện và cho phép tích chọn lọc đồng thời **nhiều thể loại cùng lúc** (Client-side filtering).

### 📖 Trình Đọc Truyện (Reader) Cao Cấp
* **Webtoon Layout**: Chế độ cuộn dọc tối ưu cho việc đọc truyện tranh trên điện thoại.
* **Zen Mode (Chạm ẩn thanh công cụ)**: Nhấp vào bất kỳ vùng nào ngoài nút bấm để ẩn toàn bộ Header/Footer điều hướng.
* **Dynamic Progress Bar**: Thanh tiến trình đọc tự động trượt lên trên cùng màn hình (`top: 0`) khi ẩn thanh công cụ, tránh tạo sọc xanh cắt ngang viewport.
* **Khôi Phục Tiến Trình (F5-friendly)**: URL dạng `/reader?slug=manga-slug&chapter=chapter-name` giúp ẩn link CDN gốc. Hệ thống tự động khôi phục danh sách chương và tiến trình cuộn trang kể cả khi người dùng nhấn F5 refresh.
* **Prefetching & Proxy**: Tải trước hình ảnh chương sau vào cache trình duyệt trong khi người dùng đang đọc chương trước. Đi qua API Image Proxy của backend để bypass chặn hotlinking từ CDN.

### 👤 Hồ Sơ Cá Nhân & Thành Tích (Gamification)
* **User Profiles**: Thay đổi tên hiển thị, giới thiệu cá nhân và chọn ảnh đại diện từ các kho mẫu có sẵn (Avatar Presets).
* **Reader Preferences**: Cấu hình hướng cuộn chương mặc định, trạng thái Zen Mode tự động và bật/tắt nhận thông báo đẩy.
* **XP & Level**: Hệ thống tích lũy kinh nghiệm tự động (+10 XP khi đọc xong 1 chương, +5 XP cho mỗi bình luận).
* **Huy Hiệu (Badges)**: Hệ thống tự động mở khóa các danh hiệu độc giả như *Độc Giả Mới*, *Mọt Sách*, *Người Thảo Luận* khi đạt các cột mốc.
* **Security Tab**: Đăng xuất tài khoản khỏi tất cả các thiết bị/trình duyệt khác bằng cách hủy Refresh Tokens.

---

## 🚀 Hướng Dẫn Cài Đặt và Khởi Chạy

### 1. Khởi Chạy Backend (Web API)
* Đảm bảo máy tính đã cài đặt **.NET 9.0 SDK** và **SQL Server LocalDB** (đi kèm Visual Studio).
* Di chuyển vào thư mục `backend/` và cấu hình chuỗi kết nối Database tại file `appsettings.json` (nếu cần thiết):
  ```json
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=HTruyenDb;Trusted_Connection=True;MultipleActiveResultSets=true"
  }
  ```
* Thực hiện chạy dự án Backend:
  ```bash
  cd backend
  dotnet run --project HTruyen.Api
  ```
  *(Hệ thống sẽ tự động chạy EF Migrations tạo database và seed dữ liệu quyền, tài khoản Admin mẫu lúc khởi động)*
* Truy cập tài liệu API Swagger tại: `http://localhost:5000/swagger` (hoặc cổng HTTP do dotnet cấp).
* Truy cập trang quản trị tác vụ ngầm Hangfire tại: `http://localhost:5000/hangfire`.

### 2. Khởi Chạy Frontend (Vue 3 Client)
* Đảm bảo máy tính đã cài đặt **Node.js** (Phiên bản v18 trở lên).
* Di chuyển vào thư mục `frontend/` và cài đặt các dependencies:
  ```bash
  cd frontend
  npm install
  ```
* Khởi chạy server phát triển (Development Server):
  ```bash
  npm run dev
  ```
* Mở trình duyệt và truy cập: `http://localhost:5173`.

---

## 👥 Tài Khoản Kiểm Thử Mặc Định
Hệ thống sẽ tự động tạo sẵn các tài khoản sau sau khi chạy seed database:
* **Tài khoản Admin**:
  * Username: `admin`
  * Password: `Password123!`
* **Tài khoản Độc Giả mẫu**:
  * Username: `reader`
  * Password: `Password123!`
