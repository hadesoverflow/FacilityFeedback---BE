# 🧠 Facility Feedback & Helpdesk Request System – Backend (BE)

Backend (BE) là **RESTful API** cho hệ thống quản lý phản ánh CSVC/Helpdesk theo mô hình **🎫 Ticket + ⏱️ SLA**. BE chịu trách nhiệm xử lý nghiệp vụ chính như **đăng nhập**, **quản lý ticket**, **phân công xử lý**, **tracking SLA**, **lưu lịch sử trạng thái**, **bình luận/trao đổi**, **thông báo**, **lịch/ca** và **báo cáo thống kê**. API được thiết kế để phục vụ Frontend (React) và có thể mở rộng để tích hợp các client khác.

---

## 🎯 Mục tiêu
- ✅ Chuẩn hoá quy trình tiếp nhận và xử lý yêu cầu theo ticket
- ⏱️ Theo dõi SLA (thời gian phản hồi & thời gian hoàn tất)
- 🧾 Ghi nhận lịch sử thay đổi trạng thái và audit trail rõ ràng
- 🔔 Tự động tạo thông báo khi ticket được assign / đổi trạng thái
- 📊 Cung cấp report thống kê theo phòng ban, khối lượng ticket, SLA

---

## 🧩 Chức năng chính

### 🔐 Authentication
- Đăng nhập người dùng (xác thực theo email/mật khẩu)
- Trả thông tin user + role để FE điều hướng theo quyền

> (Khuyến nghị nâng cấp: 🪪 JWT + Role-based Authorization)

### 🎫 Ticket Management (Core)
- 📝 Tạo ticket theo Category/Room/Department
- 🔎 Lọc & tìm kiếm ticket theo trạng thái, người tạo, người xử lý, phòng ban
- 👇 Assign ticket cho staff
- 🔄 Cập nhật trạng thái (Open → In Progress → Resolved/Closed)
- 🧾 Lưu **Ticket Status History** đầy đủ theo thời gian

### ⏱️ SLA Tracking
- Tính deadline phản hồi/hoàn tất theo SLA cấu hình trong Category
- Hỗ trợ báo cáo SLA (đúng hạn/quá hạn)

### 💬 Comments / Messages
- 💬 Comment theo ticket (trao đổi theo ngữ cảnh ticket)
- ✉️ Message theo user/ticket, hỗ trợ unread-count và mark-read

### 🔔 Notifications
- Tạo thông báo khi:
  - ticket được phân công
  - ticket thay đổi trạng thái
  - có message/comment mới (tuỳ cấu hình)
- API hỗ trợ danh sách thông báo, đếm unread, đánh dấu đã đọc

### 🗂️ Quản trị dữ liệu nền (Admin)
- 👤 Users (CRUD)
- 🏢 Departments (CRUD)
- 🏷️ Categories (CRUD + cấu hình SLA)
- 🏫 Rooms (CRUD)

### 🧩 Duplicate Ticket Detection
- Nhóm các ticket có dấu hiệu trùng (theo category/location và đang mở)
- Giúp admin/staff tránh xử lý lặp, ưu tiên đúng vấn đề

### 🗓️ Shifts / Schedule
- Quản lý lịch/ca cho staff theo phòng ban, theo ngày
- Hỗ trợ lọc theo staff/department/date

### 📊 Reports & Statistics
- Thống kê ticket theo phòng ban
- Báo cáo SLA (ticket đúng hạn / quá hạn)
- Số lượng ticket theo trạng thái, khối lượng theo thời gian

---

## 🏗️ Kiến trúc & công nghệ

- 🟣 **ASP.NET Core Web API (.NET)**
- 🧱 Tách lớp theo mô hình:
  - **Controllers**: định nghĩa API endpoints
  - **Services**: xử lý nghiệp vụ (ticket flow, SLA logic, notify…)
  - **Repositories**: truy cập DB
- 🗄️ **SQL Server** (truy vấn trực tiếp bằng ADO.NET / SqlConnection)
- 📘 Swagger hỗ trợ test API

---

## 🗃️ Data Model (tổng quan)
- 👤 Users / 🧑‍💼 Roles
- 🏢 Departments
- 🏷️ FeedbackCategories (kèm SLA config)
- 🏫 Rooms
- 🎫 Tickets
- 🧾 TicketStatusHistory
- 💬 TicketComments
- 🔔 Notifications
- ✉️ Messages
- 🗓️ Shifts

---

## ✅ Điểm mạnh
- 🎫 Ticket flow rõ ràng (create/assign/status/history)
- 🔔 Có cơ chế notifications + messages hỗ trợ giao tiếp
- ⏱️ SLA được gắn theo Category để quản lý theo loại vấn đề
- 📊 Có endpoints phục vụ thống kê & báo cáo

---

## 🚧 Gợi ý nâng cấp (nếu triển khai thật)
- 🪪 JWT Authentication + `[Authorize]` theo role
- 🔐 Hash mật khẩu (BCrypt) thay vì plain text
- ⏰ Background job cập nhật SLA breach tự động theo thời gian
- 📄 Chuẩn hoá DTO giữa FE/BE (tránh mismatch PascalCase/snake_case)
- 📚 Pagination + sorting cho tickets/messages khi dữ liệu lớn
```
