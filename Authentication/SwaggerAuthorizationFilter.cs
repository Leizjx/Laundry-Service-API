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
        }
    }
}
