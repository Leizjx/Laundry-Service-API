using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace LaundryServiceAPI.Authentication
{
    public class SwaggerAuthorizationFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            var controller = context.MethodInfo.DeclaringType;
            var anonymous = context.MethodInfo.IsDefined(typeof(AllowAnonymousAttribute), inherit: true)
                || controller?.IsDefined(typeof(AllowAnonymousAttribute), inherit: true) == true;
            var authorized = context.MethodInfo.GetCustomAttributes<AuthorizeAttribute>(inherit: true).Any()
                || controller?.GetCustomAttributes<AuthorizeAttribute>(inherit: true).Any() == true;

            if (anonymous || !authorized)
            {
                operation.Security = [];
            }
            else
            {
                operation.Responses ??= new OpenApiResponses();
                foreach (var (status, description) in new[]
                {
                    ("401", "Chưa đăng nhập, token không hợp lệ hoặc đã hết hạn."),
                    ("403", "Bạn không có quyền thực hiện thao tác này.")
                })
                    operation.Responses.TryAdd(status, new OpenApiResponse
                    {
                        Description = description,
                        Content = new Dictionary<string, OpenApiMediaType>
                        {
                            ["application/json"] = new()
                            {
                                Schema = new OpenApiSchema
                                {
                                    Type = JsonSchemaType.Object,
                                    Properties = new Dictionary<string, IOpenApiSchema>
                                    {
                                        ["message"] = new OpenApiSchema { Type = JsonSchemaType.String }
                                    }
                                },
                                Example = System.Text.Json.JsonSerializer.SerializeToNode(new { message = description })
                            }
                        }
                    });
            }
        }
    }
}
