using LaundryServiceAPI.Controllers;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace LaundryServiceAPI.Authentication
{
    public sealed class SwaggerUserListFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            if (context.MethodInfo.DeclaringType != typeof(UsersController)
                || context.MethodInfo.Name != nameof(UsersController.GetAll)) return;

            operation.Summary = "Lấy danh sách người dùng";
            operation.Description = "Chỉ Admin. Hỗ trợ phân trang (PageNumber, PageSize; tối đa 50), tìm kiếm (SearchTerm), lọc (Email, Phone, Role) và sắp xếp (SortBy, IsDescending).";
        }
    }
}
