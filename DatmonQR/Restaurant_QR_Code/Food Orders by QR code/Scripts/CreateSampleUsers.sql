-- Script tạo tài khoản mẫu cho hệ thống đăng nhập
-- Chạy script này trong SQL Server Management Studio hoặc Azure Data Studio

-- Xóa dữ liệu cũ (nếu có)
DELETE FROM Users WHERE Username IN ('staff1', 'chef1', 'admin1');

-- Thêm tài khoản mẫu
INSERT INTO Users (Username, Password, FullName, Role) VALUES
('staff1', '123456', N'Nhân viên A', N'Nhân viên'),
('chef1', '123456', N'Bếp trưởng B', N'Nhà bếp'),
('admin1', '123456', N'Quản lý C', N'Quản lý');

-- Kiểm tra kết quả
SELECT UserID, Username, FullName, Role FROM Users ORDER BY UserID;

-- Thông tin đăng nhập:
-- Nhân viên: staff1 / 123456
-- Nhà bếp: chef1 / 123456  
-- Quản lý: admin1 / 123456 