using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using TechStoreWebApi.Data;
using TechStoreWebApi.Helpers;
using TechStoreWebApi.Hubs;
using TechStoreWebApi.Middleware;
using TechStoreWebApi.Models.Entities.Identity;
using TechStoreWebApi.Repositories.Implementations;
using TechStoreWebApi.Repositories.Interfaces;
using TechStoreWebApi.Services.Implementations;
using TechStoreWebApi.Services.Implementations.Providers;
using TechStoreWebApi.Services.Interfaces;
using TechStoreWebApi.Services.Models;

var builder = WebApplication.CreateBuilder(args);

var cloudinaryConfig = builder.Configuration.GetSection("Cloudinary");

Console.WriteLine($"ContentRootPath: {builder.Environment.ContentRootPath}");
Console.WriteLine(
    $"Cloudinary loaded: " +
    $"CloudName={!string.IsNullOrWhiteSpace(cloudinaryConfig["CloudName"])}, " +
    $"ApiKey={!string.IsNullOrWhiteSpace(cloudinaryConfig["ApiKey"])}, " +
    $"ApiSecret={!string.IsNullOrWhiteSpace(cloudinaryConfig["ApiSecret"])}");

// Thêm các dịch vụ vào container.

builder.Services.AddControllers();
builder.Services.AddSignalR(options =>
{
    options.MaximumReceiveMessageSize = 64 * 1024;
    options.AddFilter<ChatHubFilter>();
});
builder.Services.AddSingleton<IUserIdProvider, ChatUserIdProvider>();
builder.Services.AddExceptionHandler<ChatExceptionHandler>();
builder.Services.AddExceptionHandler<UserExceptionHandler>();
builder.Services.AddExceptionHandler<SupplierExceptionHandler>();
builder.Services.AddExceptionHandler<CatalogExceptionHandler>();
builder.Services.AddExceptionHandler<PaymentExceptionHandler>();
builder.Services.AddExceptionHandler<DashboardExceptionHandler>();
builder.Services.AddExceptionHandler<ReturnExceptionHandler>();
builder.Services.AddExceptionHandler<OrderExceptionHandler>();
builder.Services.AddExceptionHandler<CartExceptionHandler>();
builder.Services.AddExceptionHandler<InventoryExceptionHandler>();
builder.Services.AddExceptionHandler<ShippingExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Chưa cấu hình DefaultConnection.")
        ));

builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection(JwtSettings.SectionName));
builder.Services.Configure<GeminiSettings>(
    builder.Configuration.GetSection(GeminiSettings.SectionName));
builder.Services.Configure<ShippingFeeSettings>(
    builder.Configuration.GetSection(ShippingFeeSettings.SectionName));
builder.Services.Configure<VnPaySettings>(
    builder.Configuration.GetSection(VnPaySettings.SectionName));
builder.Services.Configure<GhnSettings>(
    builder.Configuration.GetSection(GhnSettings.SectionName));
builder.Services.Configure<CloudinarySettings>(
    builder.Configuration.GetSection(CloudinarySettings.SectionName));

var jwtSettings = builder.Configuration
    .GetSection(JwtSettings.SectionName)
    .Get<JwtSettings>()
    ?? throw new InvalidOperationException("Chưa cấu hình Jwt.");

if (string.IsNullOrWhiteSpace(jwtSettings.Key) ||
    Encoding.UTF8.GetByteCount(jwtSettings.Key) < 32)
{
    throw new InvalidOperationException(
        "Chưa cấu hình Jwt:Key hợp lệ. Jwt:Key phải có ít nhất 32 byte.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = ChatJwtEvents.ReadAccessToken
        };
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSettings.Key)),
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<IChatRepository, ChatRepository>();
builder.Services.AddScoped<IChatService, ChatService>();
builder.Services.AddScoped<IChatNotifier, SignalRChatNotifier>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<INotificationWriter>(sp => sp.GetRequiredService<NotificationService>());
builder.Services.AddHostedService<NotificationWorker>();
builder.Services.AddScoped<ChatAiProcessor>();
builder.Services.AddHttpClient<IChatAiProvider, GeminiChatProvider>(client =>
{
    client.Timeout = Timeout.InfiniteTimeSpan;
    client.MaxResponseContentBufferSize = 128 * 1024;
}).RedactLoggedHeaders(["x-goog-api-key"]);
builder.Services.AddHostedService<ChatAiWorker>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IBrandRepository, BrandRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IProductVariantRepository, ProductVariantRepository>();
builder.Services.AddScoped<IProductImageRepository, ProductImageRepository>();
builder.Services.AddScoped<IVariantSpecificationRepository, VariantSpecificationRepository>();
builder.Services.AddScoped<ICartRepository, CartRepository>();
builder.Services.AddScoped<IAddressRepository, AddressRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IDashboardRepository, DashboardRepository>();
builder.Services.AddScoped<IReturnRepository, ReturnRepository>();
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<IInventoryRepository, InventoryRepository>();
builder.Services.AddScoped<ISupplierRepository, SupplierRepository>();
builder.Services.AddScoped<IGoodsReceiptRepository, GoodsReceiptRepository>();
builder.Services.AddScoped<IShipmentRepository, ShipmentRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IBrandService, BrandService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IProductVariantService, ProductVariantService>();
builder.Services.AddScoped<IProductImageService, ProductImageService>();
builder.Services.AddScoped<ICloudinaryService, CloudinaryService>();
builder.Services.AddScoped<IVariantSpecificationService, VariantSpecificationService>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IAddressService, AddressService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IReturnService, ReturnService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<ISupplierService, SupplierService>();
builder.Services.AddScoped<IGoodsReceiptService, GoodsReceiptService>();
builder.Services.AddScoped<IShipmentService, ShipmentService>();
builder.Services.AddScoped<IOrderInventoryService, OrderInventoryService>();
builder.Services.AddHttpClient<ILocationService, LocationService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(15);
});
builder.Services.AddScoped<IShippingFeeCalculatorService>(serviceProvider =>
    serviceProvider.GetRequiredService<GhnShippingProvider>());
builder.Services.AddScoped<VnPayPaymentProvider>();
builder.Services.AddScoped<IPaymentGatewayProvider, CodPaymentProvider>();
builder.Services.AddScoped<IPaymentGatewayProvider>(serviceProvider =>
    serviceProvider.GetRequiredService<VnPayPaymentProvider>());
builder.Services.AddScoped<IVnPayPaymentProvider>(serviceProvider =>
    serviceProvider.GetRequiredService<VnPayPaymentProvider>());
builder.Services.AddScoped<IShippingProvider, ManualShippingProvider>();
builder.Services.AddHttpClient<GhnShippingProvider>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddScoped<IShippingProvider>(serviceProvider =>
    serviceProvider.GetRequiredService<GhnShippingProvider>());
builder.Services.AddHostedService<OrderReservationExpirationWorker>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nhập token JWT theo định dạng: Bearer {token}."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});
var app = builder.Build();

// Cấu hình pipeline HTTP.
app.UseExceptionHandler();
app.UseStatusCodePages();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseRouting();
app.UseCors("Frontend");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<ChatHub>(ChatHub.Route, options => options.CloseOnAuthenticationExpiration = true);
app.MapHub<NotificationHub>(NotificationHub.Route, options => options.CloseOnAuthenticationExpiration = true);

app.Run();
