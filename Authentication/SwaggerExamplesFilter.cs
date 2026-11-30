using System.Text.Json;
using LaundryServiceAPI.DTOs;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace LaundryServiceAPI.Authentication
{
    public sealed class SwaggerExamplesFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            var requestType = context.MethodInfo.GetParameters()
                .FirstOrDefault(parameter => parameter.GetCustomAttributes(
                    typeof(Microsoft.AspNetCore.Mvc.FromBodyAttribute), true).Length > 0)?.ParameterType;
            object? example = requestType switch
            {
                var type when type == typeof(UserRegisterDto) => new
                {
                    username = "testuser",
                    phone = "0912345678",
                    email = "testuser@example.com",
                    password = "TestUser123!"
                },
                var type when type == typeof(UserLoginDto) => new
                {
                    username = "testuser",
                    password = "TestUser123!"
                },
                var type when type == typeof(UserUpdateDto) => new
                {
                    username = "testuser",
                    fullName = "Nguyễn Văn An",
                    phone = "0912345678",
                    email = "testuser@example.com"
                },
                var type when type == typeof(OrderDto) => new
                {
                    userId = 1,
                    pickupAddress = "123 Nguyễn Trãi, Quận 1, TP. Hồ Chí Minh",
                    totalAmount = 50000
                },
                var type when type == typeof(ServiceItemDto) => new
                {
                    name = "Giặt sấy",
                    price = 15000,
                    unit = "kg"
                },
                _ => null
            };

            if (example != null && operation.RequestBody?.Content != null)
                foreach (var mediaType in operation.RequestBody.Content.Values)
                    mediaType.Example = JsonSerializer.SerializeToNode(example);
        }
    }
}
