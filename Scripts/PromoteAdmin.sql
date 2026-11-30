-- Đăng ký tài khoản trước, sau đó thay email bên dưới bằng tài khoản quản trị.
-- Chạy bằng tài khoản có quyền quản lý database, rồi đăng nhập lại để lấy token mới.
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Email nvarchar(254) = N'REPLACE_WITH_ADMIN_EMAIL';

IF (SELECT COUNT(*) FROM dbo.Users WHERE Email = @Email) <> 1
BEGIN
    ROLLBACK;
    THROW 50001, N'Email phải khớp đúng một tài khoản đã đăng ký.', 1;
END;

UPDATE dbo.Users SET Role = N'Admin' WHERE Email = @Email;
COMMIT;
