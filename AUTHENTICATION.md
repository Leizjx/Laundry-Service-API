# Đăng nhập và phân quyền người dùng

Luồng xử lý: Controller → Service → Repository → SQL Server.

Đăng nhập dùng `AuthService` → `IAuthRepository`/`AuthRepository` để tìm tài khoản
theo Username và lưu hash khi cần nâng cấp mật khẩu.
Đăng ký và quản lý người dùng tiếp tục dùng `UserService` → `IUserRepository`/`UserRepository`.

## Vai trò và quyền

| API | Quyền truy cập |
| --- | --- |
| `POST /api/Users/register` | Công khai; luôn tạo `Customer`, trả HTTP 201 |
| `POST /api/Users/login` | Công khai; đăng nhập bằng Username và mật khẩu |
| `GET /api/Users` | `Admin`; hỗ trợ tìm kiếm, lọc, sắp xếp, phân trang |
| `GET /api/Users/{id}` | Chính chủ hoặc `Admin` |
| `PUT /api/Users/{id}` | Chính chủ hoặc `Admin` |
| `DELETE /api/Users/{id}` | `Admin` |

Thiếu/sai token trả HTTP 401; đúng token nhưng không có quyền trả HTTP 403.
Đăng ký/cập nhật trùng Username, email hoặc số điện thoại trả HTTP 400.
Đăng ký dùng `UserRegisterDto`: bắt buộc Username, Email, Phone, Password.
Không nhận FullName khi đăng ký; tên mặc định là Username và có thể cập nhật sau.
Username dài 3–50 ký tự, bắt đầu bằng chữ cái, chỉ chứa chữ, số, _, . hoặc -;
được chuẩn hóa chữ thường và có chỉ mục UNIQUE trong database.
PUT dùng `UserUpdateDto`: chỉ thay các trường khác null/rỗng được gửi lên.
Không gửi Password, hoặc gửi Password rỗng, sẽ giữ mật khẩu hiện tại.
CreatedAt được lưu theo UTC khi đăng ký và không thay đổi khi cập nhật.
Đăng ký công khai luôn tạo Customer. Chỉ Admin được gửi Role trong PUT;
khách hàng gửi Role sẽ nhận HTTP 403. Role hỗ trợ Customer và Admin.
Phạm vi thay đổi phân quyền trong lần này là các API Users.

## Thử bằng Swagger

1. Chạy `dotnet run --launch-profile https`, mở `https://localhost:7063/swagger`.
2. Đăng ký bằng `POST /api/Users/register`.
3. Gọi `POST /api/Users/login`:

   ```json
   { "username": "customer.name", "password": "your-password" }
   ```

4. Sao chép giá trị `token`, chọn **Authorize** trong Swagger, dán riêng token.
5. Gọi API với ID của chính mình. Với HTTP client khác, gửi `Authorization: Bearer <token>`.

Đăng nhập yêu cầu `username` và `password`; Username không phân biệt chữ hoa/thường.
Danh sách hỗ trợ `Role=Customer`/`Admin`, tìm theo Username/FullName/Email/Phone,
và `SortBy=Username`/`CreatedAt` cùng các trường sắp xếp cũ. Mặc định sort Username tăng dần.

Token dùng HS256, mặc định hết hạn sau 60 phút. Server kiểm tra chữ ký, issuer,
audience, thuật toán và thời hạn. Mật khẩu tiếp tục dùng ASP.NET Core PasswordHasher.
`User.PasswordHash` dùng `byte[]`, lưu trong SQL Server dưới dạng `varbinary(512)`.
Service giải mã Base64 do PasswordHasher trả về trước khi lưu, và mã hóa Base64
khi xác minh. Password trong DTO đăng ký/đăng nhập/cập nhật vẫn dùng `string`.
Thay đổi mật khẩu hoặc role không thu hồi token đã cấp; token cũ còn hiệu lực tới
khi hết hạn. Sau khi nâng quyền, đăng nhập lại để lấy token mang quyền mới.

## Khóa JWT

`Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpirationMinutes` nằm trong `appsettings.json`.
Không lưu khóa thật trong source code.

Trong Development, nếu chưa có `Jwt__Key`, ứng dụng tạo khóa ngẫu nhiên mỗi lần
khởi động; token của lần chạy trước không còn hợp lệ sau khi khởi động lại.
Để giữ khóa ổn định, hoặc khi chạy môi trường khác, cung cấp `Jwt__Key` từ biến
môi trường hoặc hệ thống quản lý bí mật. Khóa phải có ít nhất 32 byte, nên dùng
64 byte ngẫu nhiên. Ví dụ PowerShell cho phiên chạy hiện tại:

```powershell
$env:Jwt__Key = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(64))
dotnet run --launch-profile https
```

## Database và Admin

Migration `AddUserRole` thêm `Users.Role`, mặc định `Customer` cho tài khoản cũ.
Migration `AddUsernameAndCreatedAt` bổ sung Username, CreatedAt và chỉ mục Username duy nhất.
Migration `ConvertPasswordHashToBytes` giải mã hash Base64 hiện có sang byte,
giữ nguyên mật khẩu đăng nhập; rollback mã hóa lại thành chuỗi Base64.
Tài khoản cũ được gán Username dạng `user_<Id>` (hiện tại `user_1`, `user_2`).
CreatedAt của tài khoản cũ là thời điểm chạy migration, vì trước đây không lưu
ngày tạo thực tế; đây không phải ngày đăng ký lịch sử. Các tài khoản mới lưu đúng
thời điểm đăng ký và có thể tự đổi Username thông qua PUT.
Với database mới hoặc đã áp dụng đủ migration cũ, chạy:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet ef database update
```

Database `LaundryDB` trên máy hiện tại còn pending migration
`20261113042405_AddModelDataAnnotations`: tài khoản ID 1 có `Phone` dài 178 ký tự,
không thể thu hẹp xuống `nvarchar(10)` mà giữ nguyên dữ liệu. Vì vậy, lần này chỉ
áp dụng riêng migration thêm Role bằng `Scripts/AddUserRole.sql` và thêm
Username/CreatedAt bằng `Scripts/AddUsernameAndCreatedAt.sql`; migration cũ
vẫn pending, không được đánh dấu là đã chạy. Cần sửa số điện thoại bằng dữ liệu
đúng do chủ tài khoản cung cấp trước khi chạy migration cũ. Không tự cắt chuỗi.
Nếu cần áp dụng riêng thay đổi kiểu hash trong lúc migration cũ còn pending,
dùng `Scripts/ConvertPasswordHashToBytes.sql`; script không thay các trường khác.
Script xử lý cả hash Base64 cũ và byte Identity đã bị ghi vào cột `nvarchar`,
giữ nguyên giá trị chuỗi trong cột dự phòng `PasswordHashLegacy` (nullable).
Hash không nhận diện được sẽ khiến toàn bộ transaction rollback; không đặt lại mật khẩu.
Đã áp dụng script trên database local ngày 30/11/2026: `PasswordHash` hiện là
`varbinary(512)` và dữ liệu gốc còn trong `PasswordHashLegacy`. Đã kiểm tra
đăng ký, đăng nhập và dùng JWT qua HTTPS thành công; mật khẩu sai trả 401.
Lưu ý: migration cũ `AddModelDataAnnotations` cũng thay kiểu PasswordHash thành
`nvarchar(512)`. Cần xử lý migration cũ trước khi chuyển hash sang byte; nếu đã
chạy script riêng, phải điều chỉnh bước đổi PasswordHash của migration cũ trước
khi áp dụng nó để tránh đổi cột trở lại kiểu chuỗi.

Để cấp Admin đầu tiên, đăng ký một tài khoản, thay email trong
`Scripts/PromoteAdmin.sql` rồi chạy script bằng quyền quản lý database. Script chỉ
nâng quyền nếu email khớp đúng một tài khoản. Không có tài khoản Admin/mật khẩu
mặc định và không có API công khai để tự nâng quyền.
Admin đã đăng nhập có thể đổi Role bằng `PUT /api/Users/{id}` với body
`{"role":"Admin"}` hoặc `{"role":"Customer"}`.

## Kiểm tra

```powershell
dotnet run --project Tests/LaundryServiceAPI.Checks.csproj -p:EnableDefaultContentItems=false
```

Bộ kiểm tra chạy middleware JWT và HTTP trong bộ nhớ, dùng repository giả,
không thay đổi database. Tham số tùy chọn `-- --database` kiểm tra thêm repository
SQL Server của dự án; dữ liệu kiểm tra nằm trong transaction và được rollback.

Nếu database vẫn lưu `PasswordHash` dạng `nvarchar`, `--database` có thể báo
`InvalidCastException: System.String -> System.Byte[]`. Để kiểm tra phương án
chuyển kiểu hash trước khi áp dụng thật, chạy từ thư mục gốc dự án:

```powershell
dotnet run --project Tests/LaundryServiceAPI.Checks.csproj -- --database-preview
```

Chế độ này chạy `Scripts/ConvertPasswordHashToBytes.sql` bên trong transaction
ngoài, kiểm tra đăng nhập SQL Server qua HTTP, token và CRUD Orders/Services,
rồi rollback cả thay đổi schema và dữ liệu thử. Đây là kiểm tra phương án sửa,
không sửa database hiện tại. Không chạy đồng thời với thao tác ghi dữ liệu khác;
transaction có thể giữ khóa trong thời gian kiểm tra. ID tự tăng đã dùng trong
kiểm tra có thể bị bỏ qua dù dữ liệu được rollback.

Phân quyền hiện tại:

- Users: giữ JWT/role/kiểm tra chính chủ như trên.
- Services: GET công khai; POST/PUT/DELETE chỉ dành cho Admin.
- Orders: mọi API yêu cầu JWT với role Customer hoặc Admin. Customer chỉ thấy
  đơn của mình, chỉ tạo đơn với UserId của mình, chỉ sửa/xóa đơn của mình và
  không được đổi trạng thái. Admin xem và quản lý đơn của mọi khách hàng.
- PUT Orders: UserId trong body không chuyển chủ sở hữu đơn. Customer phải
  gửi đúng UserId của mình; chỉ Admin được truyền newStatus khác rỗng.

Khi test JWT với profile `https`, gọi trực tiếp `https://localhost:7063`.
Gọi qua HTTP rồi chuyển hướng sang HTTPS có thể khiến HTTP client bỏ header
`Authorization`, dẫn đến 401 dù token hợp lệ.

## Logging và lỗi hệ thống

Serilog ghi console và file `logs/laundry-api-YYYYMMDD.log`, xoay theo ngày,
giữ tối đa 7 file. Cấu hình nằm trong `Serilog` của `appsettings.json`.
Request log gồm method, đường dẫn, HTTP status và thời gian xử lý; không ghi
body, header Authorization hoặc query string. Thư mục logs được Git bỏ qua.

`UseExceptionHandling()` trả HTTP 500 với `message` tiếng Việt và `traceId`
khi có exception chưa xử lý, đồng thời ghi exception và traceId vào log.
Response không chứa stack trace hoặc chi tiết exception. Các phản hồi 400,
401, 403, 404 chủ động từ controller/JWT được giữ nguyên. `UseRequestLogging()`
đứng trước middleware xử lý lỗi để ghi đúng mã 500 sau khi lỗi được chuyển đổi.
Logger bootstrap ghi lỗi khởi động; catch đặt exit code 1 khi ứng dụng dừng
bất thường và finally flush log. Swagger vẫn bật như trước.
