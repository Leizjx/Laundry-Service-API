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

            operation.Parameters = operation.Parameters?
                .Where(parameter => parameter.In != ParameterLocation.Query).ToList();
            operation.Summary = "Lấy danh sách người dùng";
            operation.Description = "Chỉ Admin. Nhấn Try it out rồi Execute để lấy trang đầu, tối đa 10 người dùng.";
        }
    }
}
