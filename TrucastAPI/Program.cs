using Microsoft.EntityFrameworkCore;
using TrueCastMobileAPI.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using TrueCastMobileAPI.Services;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.OpenApi.Models;
using System.Text.Json;
using Microsoft.AspNetCore.Connections;
using Swashbuckle.AspNetCore.SwaggerGen;
using TrueCastMobileAPI.Model;
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;
using TrueCastMobileAPI.Data.Seeds;

var MyAllowSpecificOrigins = "_TruCastAllowSpecificOrigins";
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.PropertyNamingPolicy = null;
}).AddControllersAsServices();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// for token expiration
builder.Services.AddSingleton<TokenBlacklistService>();

builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<ErrorResponseService>(); //Added by Tufail
builder.Services.AddTransient<FirebaseMessagingService>(); //Added by Tufail
builder.Services.AddScoped<MetadataFetcher>(); //Added by Tufail
builder.Services.AddScoped<GeneralService>();
builder.Services.AddScoped<FacebookService>();
builder.Services.AddHttpClient();

// Register ApplicationDbContext
builder.Services.AddDbContext<TruCastContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"),
    sqlOptions =>
    {
        sqlOptions.EnableRetryOnFailure(
            maxRetryCount: 10,
            maxRetryDelay: TimeSpan.FromSeconds(10),
            errorNumbersToAdd: null
        );
    }));
builder.Services.Configure<FormOptions>(options =>
{
	options.MultipartBodyLengthLimit = 500 * 1024 * 1024; // 300 MB
});
builder.WebHost.ConfigureKestrel(serverOptions =>
{
    serverOptions.Limits.KeepAliveTimeout = TimeSpan.FromMinutes(80);
    serverOptions.Limits.RequestHeadersTimeout = TimeSpan.FromMinutes(80);
	serverOptions.Limits.MaxRequestBodySize = 500 * 1024 * 1024;
});

//FirebaseApp.Create(new AppOptions() //Added by Tufail
//{
//    Credential = GoogleCredential.FromFile("Key/trucast-f13b5-firebase-adminsdk-erqcr-6b6bd5593e.json")
//});

var contentRoot = builder.Environment.ContentRootPath; // Application's root directory
//var firebaseKeyPath = Path.Combine(contentRoot, "Key", "trucast-f13b5-firebase-adminsdk-erqcr-6b6bd5593e.json");

//FirebaseApp.Create(new AppOptions
//{
//	Credential = GoogleCredential.FromFile(firebaseKeyPath)
//});
var firebaseKeyPath1 = Path.Combine(contentRoot, "Key", "trucast-f13b5-firebase-adminsdk-erqcr-6b6bd5593e.json");
FirebaseApp.Create(new AppOptions
{
	Credential = GoogleCredential.FromFile(firebaseKeyPath1)
}, "StreamKast");

// Second project
var firebaseKeyPath2 = Path.Combine(contentRoot, "Key", "radio-station-10cb7-firebase-adminsdk-fbsvc-3cbe3fd61b.json");
FirebaseApp.Create(new AppOptions
{
	Credential = GoogleCredential.FromFile(firebaseKeyPath2)
}, "RadioStation");
#region Jwt Token
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"])
            ),

            // Added for JWE
            TokenDecryptionKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:EncryptKey"])
            )
        };
    });
//builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
//    .AddJwtBearer(options =>
//    {
//        options.TokenValidationParameters = new TokenValidationParameters
//        {
//            ValidateIssuer = true,
//            ValidateAudience = true,
//            ValidateLifetime = true,
//            ValidIssuer = builder.Configuration["Jwt:Issuer"],
//            ValidAudience = builder.Configuration["Jwt:Issuer"],
//            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]))
//        };
//    });





builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = "Please Insert Token",
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        BearerFormat = "JWT",
        Scheme = "bearer"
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
            new string[] { }
        }
    });
   // options.EnableAnnotations();
});


builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        policy => policy.AllowAnyOrigin()
                        .AllowAnyMethod()
                        .AllowAnyHeader());
});

#endregion Jwt Token

var app = builder.Build();
app.UseMiddleware<ExceptionHandlingMiddleware>();
await SeedUsersAndRoles.SeedAsync(app.Services);

// Configure the HTTP request pipeline.
app.UseSwagger();

app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "TruCast V1.0");
});

app.UseCors("AllowAll");
app.UseHttpsRedirection();
app.UseStaticFiles();
#region Add middleware to validate JWT token
app.Use(async (context, next) =>
{
    var token = context.Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
    // Check if the token is revoked
    bool isValid = app.Services.GetRequiredService<TokenBlacklistService>().IsTokenRevoked(token);
    if (isValid)
    {
        await HandleUnauthorized(context, "Token is expired.");
        return;
    }

    await next();
});

async Task HandleUnauthorized(HttpContext context, string message)
{
    context.Response.StatusCode = 401;
    context.Response.ContentType = "application/json";

    var responseData = new
    {
        StatusCode = 401,
        Message = message
    };

    await context.Response.WriteAsync(JsonSerializer.Serialize(responseData));
}
#endregion Add middleware to validate JWT token
app.Use(async (context, next) =>
{
	var maxRequestBodySizeFeature = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
	if (maxRequestBodySizeFeature != null)
	{
		maxRequestBodySizeFeature.MaxRequestBodySize = null; // Allow unlimited size
	}

	await next.Invoke();
});
app.UseRouting();


app.UseAuthentication();

app.UseAuthorization();

app.UseStaticFiles();

app.MapControllers();


app.UseEndpoints(endpoints =>
{
    endpoints.MapControllers();
});

app.Run();
