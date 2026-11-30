using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using LaundryServiceAPI.Authentication;
using LaundryServiceAPI.Controllers;
using LaundryServiceAPI.Data;
using LaundryServiceAPI.DTOs;
using LaundryServiceAPI.DTOs.Common;
using LaundryServiceAPI.Models;
using LaundryServiceAPI.Repositories;
using LaundryServiceAPI.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;

int checks = 0;
void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
    checks++;
}
bool Valid(UserQueryParameters parameters) => Validator.TryValidateObject(
    parameters, new ValidationContext(parameters), new List<ValidationResult>(), true);

Check(Valid(new()), "Defaults must be valid");
Check(!Valid(new() { PageNumber = 0 }), "Reject page zero");
Check(!Valid(new() { PageNumber = -1 }), "Reject negative page");
Check(!Valid(new() { PageSize = 0 }), "Reject zero page size");
Check(!Valid(new() { PageSize = 101 }), "Reject page size above limit");
Check(!Valid(new() { SortBy = "PasswordHash" }), "Reject unsupported sort field");
Check(!Valid(new() { Phone = "abc" }), "Reject invalid phone filter");
Check(!Valid(new() { SearchTerm = new string('a', 255) }), "Reject oversized search term");
Check(Valid(new() { PageNumber = int.MaxValue, PageSize = 100 }), "Large page must be valid");
foreach (var field in new[] { "Id", "fullname", "EMAIL", "Phone", "Username", "CreatedAt" })
    Check(Valid(new() { SortBy = field }), "Allow supported sort fields regardless of case");
Check(Valid(new() { Role = "admin" }), "Role filter accepts case-insensitive supported roles");
Check(!Valid(new() { Role = "Unknown" }), "Role filter rejects unsupported role");

var user = new User { Id = 1, Username = "nguyen.an", FullName = "Nguyen Van An", Email = "an@example.com",
    Phone = "0912345678", PasswordHash = Encoding.UTF8.GetBytes("must-never-be-returned") };
var result = new PagedResult<User>(new[] { user }, 21, 2, 10);
Check(result.TotalPages == 3 && result.HasNextPage && result.HasPreviousPage,
    "Calculate pagination metadata");
var empty = new PagedResult<User>(Array.Empty<User>(), 0, 1, 10);
Check(empty.TotalPages == 0 && !empty.HasNextPage && !empty.HasPreviousPage,
    "Empty result pagination metadata");
var last = new PagedResult<User>(new[] { user }, 21, 3, 10);
Check(!last.HasNextPage && last.HasPreviousPage, "Last page metadata");

var repository = new StubRepository(result);
var hasher = new PasswordHasher<User>();
var service = new UserService(repository, hasher);
var jwt = new JwtOptions { Key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)) };
var authService = new AuthService(repository, hasher, Options.Create(jwt), TimeProvider.System);
var controller = new UsersController(service, authService)
{
    ControllerContext = new ControllerContext
    {
        HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim("sub", "1"), new Claim("role", UserRoles.Admin)
            }, "test", "name", "role"))
        }
    }
};
var parameters = new UserQueryParameters { SearchTerm = "an", PageNumber = 2, PageSize = 10,
    SortBy = "Email", IsDescending = true };
var response = (await controller.GetAll(parameters)).Result as OkObjectResult;
Check(response is not null && ReferenceEquals(repository.Received, parameters),
    "Controller forwards all query parameters to repository");
var json = JsonSerializer.Serialize(response!.Value,
    new JsonSerializerOptions(JsonSerializerDefaults.Web));
using var document = JsonDocument.Parse(json);
Check(document.RootElement.GetProperty("totalCount").GetInt32() == 21,
    "Response includes total count");
Check(document.RootElement.GetProperty("items")[0].GetProperty("fullName").GetString()
    == user.FullName, "Response includes public user fields");
Check(!json.Contains("password", StringComparison.OrdinalIgnoreCase)
    && !json.Contains(Convert.ToBase64String(user.PasswordHash)), "Response never serializes password hash");
Check(response.Value is PagedResult<UserResponseDto>, "Service returns DTOs instead of entities");
var dtoPage = (PagedResult<UserResponseDto>)response.Value!;
Check(dtoPage.PageNumber == 2 && dtoPage.PageSize == 10 && dtoPage.TotalPages == 3,
    "Service preserves pagination metadata");
Check((await controller.GetById(1)).Result is OkObjectResult { Value: UserResponseDto { Id: 1 } },
    "Get existing user returns DTO");
Check((await controller.GetById(999)).Result is NotFoundObjectResult, "Get missing user returns 404");

var request = new UserRegisterDto { Username = "Binh.User", FullName = "Tran Van Binh", Email = "binh@example.com",
    Phone = "0987654321", Password = "StrongPass123!" };
var registered = await service.RegisterAsync(request);
Check(registered.IsSuccess && registered.Data?.Id == 2, "Register returns saved user ID");
Check(registered.Data?.Role == UserRoles.Customer, "Registration always grants Customer role");
var savedUser = repository.Users.Single(item => item.Id == 2);
Check(Validator.TryValidateObject(savedUser, new ValidationContext(savedUser), new List<ValidationResult>(), true),
    "User validation accepts a binary password hash");
Check(!JsonSerializer.Serialize(savedUser).Contains("PasswordHash", StringComparison.OrdinalIgnoreCase),
    "Entity serialization also hides the binary password hash");
using (var modelContext = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
    .UseSqlServer("Server=localhost;Database=ModelChecks;Trusted_Connection=True;TrustServerCertificate=True").Options))
{
    var hashProperty = modelContext.Model.FindEntityType(typeof(User))!.FindProperty(nameof(User.PasswordHash))!;
    Check(hashProperty.ClrType == typeof(byte[]) && hashProperty.GetColumnType() == "varbinary(512)"
        && !hashProperty.IsNullable, "EF maps the password hash to required varbinary(512)");
}
Check(savedUser.Username == "binh.user" && registered.Data!.Username == "binh.user",
    "Registration normalizes username and includes it in response");
Check(savedUser.CreatedAt.Kind == DateTimeKind.Utc && savedUser.CreatedAt > DateTime.UtcNow.AddMinutes(-1),
    "Registration records UTC creation date");
Check(!savedUser.PasswordHash.SequenceEqual(Encoding.UTF8.GetBytes(request.Password))
    && hasher.VerifyHashedPassword(savedUser, Convert.ToBase64String(savedUser.PasswordHash), request.Password)
        != PasswordVerificationResult.Failed, "Register uses compatible password hashing");
Check(repository.SaveCalls == 1, "Register saves exactly once");
Check((await controller.Register(request)).Result is BadRequestObjectResult,
    "Duplicate email and phone returns 400");
var emailConflict = await service.RegisterAsync(new UserRegisterDto { Username = "email.conflict", FullName = request.FullName,
    Email = request.Email, Phone = "0900000000", Password = request.Password });
Check(!emailConflict.IsSuccess && emailConflict.Data is null, "Reject duplicate email alone");
var phoneConflict = await service.RegisterAsync(new UserRegisterDto { Username = "phone.conflict", FullName = request.FullName,
    Email = "different@example.com", Phone = request.Phone, Password = request.Password });
Check(!phoneConflict.IsSuccess && phoneConflict.Data is null, "Reject duplicate phone alone");
var usernameConflict = await service.RegisterAsync(new UserRegisterDto { Username = "BINH.USER",
    FullName = request.FullName, Email = "unique@example.com", Phone = "0900000001", Password = request.Password });
Check(!usernameConflict.IsSuccess && usernameConflict.Data is null,
    "Reject duplicate username regardless of case");
Check(repository.Users.Count == 2 && repository.SaveCalls == 1,
    "Duplicate registration does not add or save users");

var update = new UserUpdateDto { FullName = "Tran Van Cuong", Email = "cuong@example.com",
    Phone = "0977777777", Password = "NewStrongPass123!" };
Check(await controller.Update(2, update) is OkObjectResult, "Update existing user succeeds");
Check(savedUser.FullName == update.FullName && savedUser.Email == update.Email
    && savedUser.Phone == update.Phone, "Update all public fields");
Check(hasher.VerifyHashedPassword(savedUser, Convert.ToBase64String(savedUser.PasswordHash), update.Password)
    != PasswordVerificationResult.Failed
    && hasher.VerifyHashedPassword(savedUser, Convert.ToBase64String(savedUser.PasswordHash), request.Password)
        == PasswordVerificationResult.Failed, "Update replaces password hash");
Check(repository.UpdateCalls == 1 && repository.SaveCalls == 2, "Update persists once");
Check(await controller.Update(999, update) is NotFoundObjectResult,
    "Update missing user returns 404");
Check(repository.UpdateCalls == 1 && repository.SaveCalls == 2,
    "Missing update does not mutate repository");
Check(await controller.Delete(2) is OkObjectResult, "Delete existing user succeeds");
Check(repository.Users.All(item => item.Id != 2) && repository.SaveCalls == 3,
    "Delete removes user and persists once");
Check(await controller.Delete(2) is NotFoundObjectResult, "Delete missing user returns 404");
Check(repository.SaveCalls == 3, "Missing delete does not persist");

var rehashUser = new User { Id = 3, Username = "rehash.user", FullName = "Rehash User",
    Email = "rehash@example.com", Phone = "0900000003" };
var oldHasher = new PasswordHasher<User>(Options.Create(new PasswordHasherOptions { IterationCount = 10000 }));
var oldHash = oldHasher.HashPassword(rehashUser, "RehashPassword123!");
rehashUser.PasswordHash = Convert.FromBase64String(oldHash);
var rehashRepository = new StubRepository(new PagedResult<User>(new[] { rehashUser }, 1, 1, 10));
var rehashAuth = new AuthService(rehashRepository, hasher, Options.Create(jwt), TimeProvider.System);
Check(await rehashAuth.LoginAsync(new UserLoginDto { Username = rehashUser.Username, Password = "wrong" }) is null
    && rehashRepository.SaveCalls == 0, "Wrong password leaves the binary hash unchanged");
Check(await rehashAuth.LoginAsync(new UserLoginDto { Username = rehashUser.Username, Password = "RehashPassword123!" }) is not null
    && rehashRepository.SaveCalls == 1 && rehashRepository.UpdateCalls == 1,
    "Login upgrades an older binary password hash and saves it once");
Check(Convert.ToBase64String(rehashUser.PasswordHash) != oldHash
    && hasher.VerifyHashedPassword(rehashUser, Convert.ToBase64String(rehashUser.PasswordHash), "RehashPassword123!")
        == PasswordVerificationResult.Success, "Rehashed bytes remain compatible with Identity verification");

var httpAdmin = new User { Id = 10, Username = "admin.account", FullName = "Admin", Email = "admin@example.com",
    Phone = "0900000010", Role = UserRoles.Admin };
var httpCustomer = new User { Id = 11, Username = "customer.account", FullName = "Customer", Email = "customer@example.com",
    Phone = "0900000011" };
foreach (var account in new[] { httpAdmin, httpCustomer })
    account.PasswordHash = Convert.FromBase64String(hasher.HashPassword(account, "TestPassword123!"));
var httpRepository = new StubRepository(new PagedResult<User>(new[] { httpAdmin, httpCustomer }, 2, 1, 10));
var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
{
    ["Jwt:Issuer"] = jwt.Issuer, ["Jwt:Audience"] = jwt.Audience,
    ["Jwt:Key"] = jwt.Key, ["Jwt:ExpirationMinutes"] = "60"
}).Build();
using var host = await new HostBuilder().ConfigureWebHost(webHost => webHost.UseTestServer()
    .ConfigureServices(services =>
    {
        services.AddSingleton<IUserRepository>(httpRepository);
        services.AddSingleton<IAuthRepository>(httpRepository);
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddJwtAuthentication(configuration, isDevelopment: false);
        services.AddControllers().AddApplicationPart(typeof(UsersController).Assembly);
    })
    .Configure(app =>
    {
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseEndpoints(endpoints => endpoints.MapControllers());
    })).StartAsync();
using var client = host.GetTestClient();
Check((await client.GetAsync("/api/Users")).StatusCode == HttpStatusCode.Unauthorized,
    "Anonymous list request requires authentication");
Check((await client.GetAsync("/api/Users/11")).StatusCode == HttpStatusCode.Unauthorized,
    "Anonymous detail request requires authentication");
Check((await client.PostAsJsonAsync("/api/Users/login", new { username = httpAdmin.Username }))
    .StatusCode == HttpStatusCode.BadRequest, "Login validates required password");
var wrongPassword = await client.PostAsJsonAsync("/api/Users/login",
    new { username = httpAdmin.Username, password = "wrong" });
var unknownAccount = await client.PostAsJsonAsync("/api/Users/login",
    new { username = "unknown.account", password = "wrong" });
Check(wrongPassword.StatusCode == HttpStatusCode.Unauthorized
    && unknownAccount.StatusCode == HttpStatusCode.Unauthorized
    && await wrongPassword.Content.ReadAsStringAsync() == await unknownAccount.Content.ReadAsStringAsync(),
    "Wrong password and unknown account share the same 401 response");

async Task<string> Login(string username)
{
    var login = await client.PostAsJsonAsync("/api/Users/login",
        new { username, password = "TestPassword123!" });
    Check(login.StatusCode == HttpStatusCode.OK, "Login succeeds with username");
    var payload = await login.Content.ReadFromJsonAsync<LoginResponseDto>();
    Check(payload is not null && payload.ExpiresAtUtc > DateTime.UtcNow
        && payload.TokenType == "Bearer", "Login includes token type and expiry");
    return payload!.Token;
}
var adminToken = await Login(httpAdmin.Username);
var customerToken = await Login(httpCustomer.Username);
var usernameLogin = await client.PostAsJsonAsync("/api/Users/login",
    new { username = httpCustomer.Username.ToUpperInvariant(), password = "TestPassword123!" });
Check(usernameLogin.StatusCode == HttpStatusCode.OK, "Login accepts case-insensitive Username field");
foreach (var invalidUsername in new[] { "", "   ", new string('a', 51) })
    Check((await client.PostAsJsonAsync("/api/Users/login", new { username = invalidUsername,
        password = "TestPassword123!" })).StatusCode == HttpStatusCode.BadRequest,
        "Login rejects empty, whitespace, or oversized username");
Check((await client.PostAsJsonAsync("/api/Users/login", new { password = "TestPassword123!" }))
    .StatusCode == HttpStatusCode.BadRequest, "Login requires username");
Check((await client.PostAsJsonAsync("/api/Users/login", new {
    emailOrPhone = httpCustomer.Email, password = "TestPassword123!" })).StatusCode == HttpStatusCode.BadRequest,
    "Legacy emailOrPhone field cannot replace required username");
foreach (var identifier in new[] { httpCustomer.Email, httpCustomer.Phone })
    Check((await client.PostAsJsonAsync("/api/Users/login", new { username = identifier,
        password = "TestPassword123!" })).StatusCode == HttpStatusCode.Unauthorized,
        "Login does not look up email or phone passed as username");
Check((await client.PostAsJsonAsync("/api/Users/login", new { username = "  " + httpCustomer.Username + "  ",
    password = "TestPassword123!" })).StatusCode == HttpStatusCode.OK,
    "Login trims surrounding username whitespace");
var decoded = new JwtSecurityTokenHandler().ReadJwtToken(customerToken);
Check(decoded.Subject == "11" && decoded.Claims.Any(claim => claim.Type == "role"
    && claim.Value == UserRoles.Customer), "JWT includes user ID and stored role");
Check(!decoded.Payload.ContainsKey("password") && !decoded.Payload.ContainsKey("passwordHash"),
    "JWT does not contain password data");

client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
Check((await client.GetAsync("/api/Users")).StatusCode == HttpStatusCode.Forbidden,
    "Customer cannot list all users");
Check((await client.GetAsync("/api/Users/11")).StatusCode == HttpStatusCode.OK,
    "Customer can view own account");
Check((await client.GetAsync("/api/Users/10")).StatusCode == HttpStatusCode.Forbidden,
    "Customer cannot view another account");
Check((await client.PutAsJsonAsync("/api/Users/10", update)).StatusCode == HttpStatusCode.Forbidden,
    "Customer cannot update another account");
Check((await client.DeleteAsync("/api/Users/11")).StatusCode == HttpStatusCode.Forbidden,
    "Customer cannot delete accounts");
var ownUpdate = new UserUpdateDto { FullName = "Updated Customer", Email = httpCustomer.Email,
    Phone = httpCustomer.Phone, Password = "UpdatedPassword123!" };
Check((await client.PutAsJsonAsync("/api/Users/11", ownUpdate)).StatusCode == HttpStatusCode.OK,
    "Customer can update own account");
Check(hasher.VerifyHashedPassword(httpCustomer, Convert.ToBase64String(httpCustomer.PasswordHash), ownUpdate.Password)
    != PasswordVerificationResult.Failed, "Own update stores a compatible password hash");
var originalHash = httpCustomer.PasswordHash;
var originalCreatedAt = httpCustomer.CreatedAt;
Check((await client.PutAsJsonAsync("/api/Users/11", new { fullName = "Partial Name" })).StatusCode == HttpStatusCode.OK,
    "Partial update accepts only supplied field");
Check(httpCustomer.PasswordHash == originalHash && httpCustomer.Email == ownUpdate.Email
    && httpCustomer.Username == "customer.account" && httpCustomer.CreatedAt == originalCreatedAt,
    "Partial update preserves password, omitted fields, and creation timestamp");
Check((await client.PutAsJsonAsync("/api/Users/11", new { password = "" })).StatusCode == HttpStatusCode.OK
    && httpCustomer.PasswordHash == originalHash, "Empty password keeps current password");
Check((await client.PutAsJsonAsync("/api/Users/11", new { password = "abc" })).StatusCode == HttpStatusCode.BadRequest,
    "Nonempty new password still obeys minimum length");
Check((await client.PutAsJsonAsync("/api/Users/11", new { role = "Admin" })).StatusCode == HttpStatusCode.Forbidden
    && httpCustomer.Role == UserRoles.Customer, "Customer cannot change role through partial update");
Check((await client.PutAsJsonAsync("/api/Users/11", new { username = "ADMIN.ACCOUNT" })).StatusCode == HttpStatusCode.BadRequest
    && httpCustomer.Username == "customer.account", "Partial update rejects duplicate username");
Check((await client.PutAsJsonAsync("/api/Users/11", new { email = httpAdmin.Email })).StatusCode == HttpStatusCode.BadRequest
    && httpCustomer.Email == ownUpdate.Email, "Partial update rejects duplicate email");
Check((await client.PutAsJsonAsync("/api/Users/11", new { phone = httpAdmin.Phone })).StatusCode == HttpStatusCode.BadRequest
    && httpCustomer.Phone == ownUpdate.Phone, "Partial update rejects duplicate phone");

client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
Check((await client.GetAsync("/api/Users")).StatusCode == HttpStatusCode.OK,
    "Admin can list users");
Check((await client.GetAsync("/api/Users/11")).StatusCode == HttpStatusCode.OK,
    "Admin can view another user");
Check((await client.GetAsync("/api/Users/999")).StatusCode == HttpStatusCode.NotFound,
    "Authorized missing account returns 404");
Check((await client.GetAsync("/api/Users?PageSize=101")).StatusCode == HttpStatusCode.BadRequest,
    "HTTP query binding rejects invalid page size");
Check((await client.GetAsync("/api/Users?Role=Unknown")).StatusCode == HttpStatusCode.BadRequest,
    "HTTP query rejects invalid role filter");
Check((await client.PutAsJsonAsync("/api/Users/11", new { role = "Admin" })).StatusCode == HttpStatusCode.OK
    && httpCustomer.Role == UserRoles.Admin, "Admin can assign a supported role");
Check((await client.PutAsJsonAsync("/api/Users/11", new { role = "Customer" })).StatusCode == HttpStatusCode.OK
    && httpCustomer.Role == UserRoles.Customer, "Admin can restore Customer role");
Check((await client.PutAsJsonAsync("/api/Users/not-an-id", update)).StatusCode == HttpStatusCode.NotFound,
    "Update route only matches integer IDs");
Check((await client.DeleteAsync("/api/Users/not-an-id")).StatusCode == HttpStatusCode.NotFound,
    "Delete route only matches integer IDs");

string MakeToken(string? issuer = null, string? audience = null, DateTime? expires = null,
    string? key = null, string algorithm = SecurityAlgorithms.HmacSha256)
{
    var expiry = expires ?? DateTime.UtcNow.AddMinutes(5);
    return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
        issuer ?? jwt.Issuer, audience ?? jwt.Audience,
        new[] { new Claim("sub", "10"), new Claim("role", UserRoles.Admin) },
        expiry.AddMinutes(-10), expiry,
        new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key ?? jwt.Key)), algorithm)));
}
foreach (var invalidToken in new[]
{
    "not-a-jwt", MakeToken(issuer: "wrong-issuer"), MakeToken(audience: "wrong-audience"),
    MakeToken(expires: DateTime.UtcNow.AddMinutes(-1)),
    MakeToken(key: Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))),
    MakeToken(algorithm: SecurityAlgorithms.HmacSha384)
})
{
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", invalidToken);
    Check((await client.GetAsync("/api/Users")).StatusCode == HttpStatusCode.Unauthorized,
        "Reject malformed, expired, wrongly signed, wrong-issuer/audience/algorithm tokens");
}

client.DefaultRequestHeaders.Authorization = null;
Check((await client.PostAsJsonAsync("/api/Users/register", new { fullName = "Missing Username",
    email = "missing@example.com", phone = "0900000013", password = "TestPassword123!" }))
    .StatusCode == HttpStatusCode.BadRequest, "Registration requires Username");
Check((await client.PostAsJsonAsync("/api/Users/register", new { username = "12invalid",
    fullName = "Invalid Username", email = "invalid@example.com", phone = "0900000013", password = "TestPassword123!" }))
    .StatusCode == HttpStatusCode.BadRequest, "Registration validates Username format");
var registration = await client.PostAsJsonAsync("/api/Users/register", new
{
    username = "new.customer", fullName = "New Customer", email = "new@example.com", phone = "0900000012",
    password = "TestPassword123!", role = "Admin"
});
Check(registration.StatusCode == HttpStatusCode.Created && registration.Headers.Location is not null,
    "Anonymous registration returns 201 and Location");
var registeredDto = await registration.Content.ReadFromJsonAsync<UserResponseDto>();
Check(registration.Headers.Location!.OriginalString.EndsWith($"/api/Users/{registeredDto!.Id}"),
    "CreatedAtAction points to the renamed GetById action");
Check((await client.PostAsJsonAsync("/api/Users/register", new
{
    username = "new.customer", fullName = "New Customer", email = "new@example.com", phone = "0900000012",
    password = "TestPassword123!"
})).StatusCode == HttpStatusCode.BadRequest, "Duplicate registration returns HTTP 400");
Check(registeredDto?.Role == UserRoles.Customer, "Public registration cannot grant Admin via extra JSON fields");
Check(!(await registration.Content.ReadAsStringAsync()).Contains("password", StringComparison.OrdinalIgnoreCase),
    "Registration does not expose password data");
client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
Check((await client.DeleteAsync($"/api/Users/{registeredDto!.Id}")).StatusCode == HttpStatusCode.OK,
    "Admin can delete a user");

try
{
    new ServiceCollection().AddJwtAuthentication(new ConfigurationBuilder().Build(), false);
    throw new Exception("Production startup must require a signing key");
}
catch (ValidationException) { checks++; }
var developmentServices = new ServiceCollection();
developmentServices.AddJwtAuthentication(new ConfigurationBuilder().Build(), true);
using var developmentProvider = developmentServices.BuildServiceProvider();
Check(Encoding.UTF8.GetByteCount(developmentProvider.GetRequiredService<IOptions<JwtOptions>>().Value.Key) >= 32,
    "Development generates a sufficiently long signing key");

if (args.Contains("--database"))
{
    var databaseConfiguration = new ConfigurationBuilder()
        .AddJsonFile(Path.GetFullPath("appsettings.json")).AddEnvironmentVariables().Build();
    var databaseOptions = new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlServer(databaseConfiguration.GetConnectionString("DefaultConnection")).Options;
    await using var database = new AppDbContext(databaseOptions);
    await using var transaction = await database.Database.BeginTransactionAsync();
    try
    {
        var databaseRepository = new UserRepository(database);
        var databaseService = new UserService(databaseRepository, hasher);
        var databaseAuthRepository = new AuthRepository(database);
        var databaseAuth = new AuthService(databaseAuthRepository, hasher, Options.Create(jwt), TimeProvider.System);
        var marker = Guid.NewGuid().ToString("N");
        var databaseRequest = new UserRegisterDto { Username = "codex_" + marker, FullName = "Codex Auth " + marker,
            Email = "codex-auth-" + marker + "@example.test",
            Phone = "09" + RandomNumberGenerator.GetInt32(10000000, 100000000),
            Password = "DatabaseTest123!" };
        var databaseRegistration = await databaseService.RegisterAsync(databaseRequest);
        Check(databaseRegistration.IsSuccess && databaseRegistration.Data?.Role == UserRoles.Customer,
            "SQL Server persists registration with Customer role");
        var databaseLogin = await databaseAuth.LoginAsync(new UserLoginDto
        {
            Username = databaseRequest.Username, Password = databaseRequest.Password
        });
        Check(databaseLogin is not null, "SQL Server account can log in");
        Check(await databaseAuth.LoginAsync(new UserLoginDto
        {
            Username = databaseRequest.Username.ToUpperInvariant(), Password = databaseRequest.Password
        }) is not null, "SQL Server login accepts case-insensitive username");
        Check(await databaseAuth.LoginAsync(new UserLoginDto
        {
            Username = databaseRequest.Username, Password = "wrong"
        }) is null, "SQL Server login rejects wrong password");
        foreach (var term in new[] { marker.ToUpperInvariant(), databaseRequest.Username.ToUpperInvariant(),
            databaseRequest.Email, databaseRequest.Phone })
        {
            var page = await databaseRepository.GetAllAsync(new UserQueryParameters
            {
                SearchTerm = term, SortBy = "Email", IsDescending = true, PageSize = 1
            });
            Check(page.TotalCount == 1 && page.Items.Single().Id == databaseRegistration.Data!.Id,
                "SQL Server translates case-insensitive name/email/phone search and sorted pagination");
        }
        var exactPage = await databaseRepository.GetAllAsync(new UserQueryParameters
        {
            Email = databaseRequest.Email, Phone = databaseRequest.Phone
        });
        Check(exactPage.TotalCount == 1, "SQL Server exact filters combine correctly");
        foreach (var pageNumber in new[] { 2, int.MaxValue })
        {
            var page = await databaseRepository.GetAllAsync(new UserQueryParameters
            {
                Email = databaseRequest.Email, PageNumber = pageNumber, PageSize = 100
            });
            Check(page.TotalCount == 1 && page.Items.Count == 0,
                "SQL Server returns empty out-of-range page without integer overflow");
        }

        var secondAccount = new User
        {
            Username = "z_" + marker, FullName = "Second Test " + marker,
            Email = "second-" + marker + "@example.test",
            Phone = "08" + RandomNumberGenerator.GetInt32(10000000, 100000000),
            Role = UserRoles.Admin, CreatedAt = DateTime.UtcNow.AddDays(-2)
        };
        secondAccount.PasswordHash = Convert.FromBase64String(hasher.HashPassword(secondAccount, databaseRequest.Password));
        await databaseRepository.AddAsync(secondAccount);
        await databaseRepository.SaveChangesAsync();
        foreach (var descending in new[] { false, true })
        {
            var byDate = await databaseRepository.GetAllAsync(new UserQueryParameters
            {
                SearchTerm = marker, SortBy = "CreatedAt", IsDescending = descending, PageSize = 1
            });
            Check(byDate.TotalCount == 2 && byDate.Items.Single().Id
                == (descending ? databaseRegistration.Data!.Id : secondAccount.Id),
                "SQL Server orders creation dates in both directions before pagination");
            var byUsername = await databaseRepository.GetAllAsync(new UserQueryParameters
            {
                SearchTerm = marker, SortBy = "Username", IsDescending = descending, PageSize = 1
            });
            Check(byUsername.Items.Single().Id == (descending ? secondAccount.Id : databaseRegistration.Data!.Id),
                "SQL Server orders usernames in both directions");
        }
        foreach (var roleFilter in new[] { "admin", "Customer" })
        {
            var rolePage = await databaseRepository.GetAllAsync(new UserQueryParameters
            {
                SearchTerm = marker, Role = roleFilter
            });
            Check(rolePage.TotalCount == 1 && rolePage.Items.Single().Role.Equals(roleFilter, StringComparison.OrdinalIgnoreCase),
                "SQL Server combines exact role filter with search");
        }
        Check(await databaseRepository.ExistsAsync(databaseRequest.Username.ToUpperInvariant(), null, null)
            && !await databaseRepository.ExistsAsync(databaseRequest.Username, null, null, databaseRegistration.Data!.Id),
            "SQL Server checks username conflicts with optional self exclusion");
        var conflictUpdate = await databaseService.UpdateAsync(databaseRegistration.Data!.Id,
            new UserUpdateDto { Email = secondAccount.Email });
        Check(!conflictUpdate.IsSuccess && !conflictUpdate.NotFound,
            "SQL Server service reports conflict separately from missing user");
        database.ChangeTracker.Clear();
        var storedAccount = (await databaseRepository.GetByIdAsync(databaseRegistration.Data!.Id))!;
        Check(storedAccount.CreatedAt.Kind == DateTimeKind.Utc, "SQL Server creation timestamp materializes as UTC");
        var previousCreatedAt = storedAccount.CreatedAt;
        var previousHash = storedAccount.PasswordHash;
        var rename = await databaseService.UpdateAsync(storedAccount.Id,
            new UserUpdateDto { Username = "Renamed_" + marker });
        Check(rename.IsSuccess && storedAccount.CreatedAt == previousCreatedAt && storedAccount.PasswordHash == previousHash,
            "SQL Server partial update preserves password and creation date");
        Check(await databaseAuth.LoginAsync(new UserLoginDto
        {
            Username = "RENAMED_" + marker, Password = databaseRequest.Password
        }) is not null, "SQL Server renamed user can still log in with original password");
        Check((await databaseService.DeleteAsync(databaseRegistration.Data!.Id)).IsSuccess,
            "SQL Server deletes temporary test account");
    }
    finally
    {
        await transaction.RollbackAsync();
    }
    Console.WriteLine("SQL Server integration checks completed; transaction rolled back.");
}

Console.WriteLine($"PASS: {checks} checks including real JWT middleware, HTTP 401/403, ownership, role escalation, token expiry/signature/issuer/audience, and user services.");

sealed class StubRepository(PagedResult<User> result) : IUserRepository, IAuthRepository
{
    public UserQueryParameters? Received { get; private set; }
    public List<User> Users { get; } = result.Items.ToList();
    public int SaveCalls { get; private set; }
    public int UpdateCalls { get; private set; }
    public Task<PagedResult<User>> GetAllAsync(UserQueryParameters queryParams)
    {
        Received = queryParams;
        return Task.FromResult(result);
    }
    public Task<User?> GetByIdAsync(int id) => Task.FromResult(Users.FirstOrDefault(user => user.Id == id));
    public Task<User?> GetByUsernameAsync(string username) =>
        Task.FromResult(Users.FirstOrDefault(user => user.Username.Equals(username, StringComparison.OrdinalIgnoreCase)));
    public Task<bool> ExistsAsync(string? username, string? email, string? phone, int? excludedUserId = null) =>
        Task.FromResult(Users.Any(user => user.Id != excludedUserId
            && ((username != null && user.Username.Equals(username, StringComparison.OrdinalIgnoreCase))
                || (email != null && user.Email.Equals(email, StringComparison.OrdinalIgnoreCase))
                || (phone != null && user.Phone == phone))));
    public Task AddAsync(User user)
    {
        user.Id = Users.Count == 0 ? 1 : Users.Max(item => item.Id) + 1;
        Users.Add(user);
        return Task.CompletedTask;
    }
    public void Update(User user) => UpdateCalls++;
    public void Delete(User user) => Users.Remove(user);
    public Task<bool> SaveChangesAsync()
    {
        SaveCalls++;
        return Task.FromResult(true);
    }
}
