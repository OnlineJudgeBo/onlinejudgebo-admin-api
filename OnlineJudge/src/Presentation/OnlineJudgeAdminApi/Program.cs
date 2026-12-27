using System.Security.Claims;
using OnlineJudgeAdmin.Core.Domain.Abstractions.Repositories;
using OnlineJudgeAdmin.Core.Application.Services.Implementations;
using OnlineJudgeAdmin.Infrastructure.Boca.DependencyInjection;
using OnlineJudgeAdmin.Infrastructure.Http.DependencyInjection;
using OnlineJudgeAdmin.Infrastructure.Database.DependencyInjection;
using OnlineJudgeAdmin.Infrastructure.AwsS3.DependencyInjection;
using OnlineJudgeAdmin.Infrastructure.FileSystemLocalManager.DependencyInjection;
using OnlineJudgeAdmin.Infrastructure.IdeIntegration.DependencyInjection;
using OnlineJudgeAdmin.Infrastructure.Database;
using OnlineJudgeAdmin.Core.Application.Validators.DependencyInjection;
using OnlineJudgeAdmin.Core.Application.Services.DependencyInjection;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using OnlineJudgeAdminApi.ExceptionHandler;
using OnlineJudgeAdminApi.Helpers;
using OnlineJudgeAdminApi.Middleware;
using OnlineJudgeAdmin.Infrastructure.Database.Models;
using OnlineJudgeAdmin.Core.Domain.Abstractions.Infrastructure;


const string IdeAnonymousRoutePrefix = "/api/patito-ide";
const string IdeLaunchTokenRoute = $"{IdeAnonymousRoutePrefix}/launch-token";

var builder = WebApplication.CreateBuilder(args);

// BOCA PDF transcription uses OpenRouter; keep its key configurable through appsettings too.
if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("OPENROUTER_API_KEY"))
    && builder.Configuration["OpenRouter:ApiKey"] is { Length: > 0 } openRouterApiKey)
{
    Environment.SetEnvironmentVariable("OPENROUTER_API_KEY", openRouterApiKey);
}

if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("OPENROUTER_BOCA_PDF_ENGINE"))
    && builder.Configuration["OpenRouter:BocaPdfEngine"] is { Length: > 0 } openRouterBocaPdfEngine)
{
    Environment.SetEnvironmentVariable("OPENROUTER_BOCA_PDF_ENGINE", openRouterBocaPdfEngine);
}

if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("OPENROUTER_BOCA_MODEL"))
    && builder.Configuration["OpenRouter:BocaImportModel"] is { Length: > 0 } openRouterBocaModel)
{
    Environment.SetEnvironmentVariable("OPENROUTER_BOCA_MODEL", openRouterBocaModel);
}

if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("OPENROUTER_CLASSIFIER_MODEL"))
    && builder.Configuration["OpenRouter:ClassifierModel"] is { Length: > 0 } openRouterClassifierModel)
{
    Environment.SetEnvironmentVariable("OPENROUTER_CLASSIFIER_MODEL", openRouterClassifierModel);
}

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
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]))
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var path = context.HttpContext.Request.Path;

                if (path.StartsWithSegments(IdeAnonymousRoutePrefix) && !path.StartsWithSegments(IdeLaunchTokenRoute))
                {
                    context.NoResult();
                }

                return Task.CompletedTask;
            },
            // Staff logged this user out from the exam monitor (session_kick) after the token was issued.
            OnTokenValidated = async context =>
            {
                var principal = context.Principal;
                var userId = principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId) || !int.TryParse(principal!.FindFirst("site_id")?.Value, out var siteId))
                {
                    return;
                }
                // Tokens without iat (older ones) count from their expiry minus the configured lifetime.
                var issuedAt = long.TryParse(principal.FindFirst("iat")?.Value, out var iat)
                    ? iat
                    : new DateTimeOffset(context.SecurityToken.ValidTo).AddHours(-Math.Max(builder.Configuration.GetValue<int?>("Jwt:ExpiresHours") ?? 8, 1)).ToUnixTimeSeconds();
                var device = context.HttpContext.Request.Headers[ExamGuardAttribute.DeviceHeader].FirstOrDefault();
                try
                {
                    var contests = context.HttpContext.RequestServices.GetRequiredService<IContestsRepository>();
                    if (await contests.IsSessionKickedAsync(siteId, userId, ExamAccessService.IsDevice(device) ? device! : string.Empty, issuedAt))
                    {
                        context.Fail("Tu sesión fue cerrada por el docente del examen.");
                    }
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    // session_kick missing or database down: the request goes on as before
                }
            },
            OnAuthenticationFailed = context =>
            {
                var logger = context.HttpContext.RequestServices
                    .GetRequiredService<ILoggerFactory>()
                    .CreateLogger("JwtAuthentication");
                logger.LogWarning(context.Exception, "JWT authentication failed");
                return Task.CompletedTask;
            },
            OnChallenge = context =>
            {
                context.HandleResponse();

                context.Response.StatusCode = 401;
                context.Response.ContentType = "application/json";
                // A logout from the exam monitor says so; any other failure keeps the generic message.
                var kicked = context.AuthenticateFailure?.Message is { } reason && reason.StartsWith("Tu sesión fue cerrada", StringComparison.Ordinal);
                var result = JsonSerializer.Serialize(new { error = kicked ? context.AuthenticateFailure!.Message : "Token inválido o expirado" });
                return context.Response.WriteAsync(result);
            },
        };
    });

builder.Services.AddControllers()
.AddJsonOptions(options =>
{
    options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.JsonSerializerOptions.Converters.Add(new DateTimeConverterUsingDateTimeParse());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddMemoryCache();

//builder.Services.AddHttpContextAccessor();
builder.Services.AddAutoMapper(_ => { }, Assembly.GetExecutingAssembly());
builder.Services.AddDatabaseRepositories(builder.Configuration);
builder.Services.AddApplicationValidators();
builder.Services.AddHttpContextAccessor();
builder.Services.AddApplicationServices(builder.Configuration);
builder.Services.AddFileSystemLocalManagerInfrastructureManager(builder.Configuration);
builder.Services.AddAwsS3FileManager(builder.Configuration);
builder.Services.AddIdeIntegrationInfrastructure(builder.Configuration);
builder.Services.AddHttpInfrastructure();
builder.Services.AddBocaInfrastructure();
builder.Services.AddScoped<IEmailSender, OnlineJudgeAdmin.Infrastructure.Email.SmtpEmailSender>();
builder.Services.AddScoped<UserClaimsHelper>();
builder.Services.AddControlServer(builder.Configuration);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    dbContext.Database.ExecuteSqlRaw("""
        ALTER TABLE problems_site
          ADD COLUMN IF NOT EXISTS is_active TINYINT(1) NOT NULL DEFAULT 1;
        """);
    dbContext.Database.ExecuteSqlRaw("""
        ALTER TABLE problem
          ADD COLUMN IF NOT EXISTS statement_pdf VARCHAR(500) NULL;
        """);
    dbContext.Database.ExecuteSqlRaw("""
        CREATE TABLE IF NOT EXISTS custom_input (
          solution_id INT NOT NULL,
          problem_id INT NOT NULL,
          user_id VARCHAR(48) NOT NULL,
          site_id INT NOT NULL,
          created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
          PRIMARY KEY (solution_id),
          KEY custom_input_problem_id (problem_id),
          KEY custom_input_user_id (user_id),
          KEY custom_input_site_id (site_id)
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
        """);
    dbContext.Database.ExecuteSqlRaw("""
        CREATE TABLE IF NOT EXISTS custom_input_case (
          solution_id INT NOT NULL,
          case_number INT NOT NULL,
          input_text MEDIUMTEXT NOT NULL,
          expected_output MEDIUMTEXT NULL,
          PRIMARY KEY (solution_id, case_number)
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
        """);
    dbContext.Database.ExecuteSqlRaw("""
        CREATE TABLE IF NOT EXISTS block_rule (
          id INT NOT NULL AUTO_INCREMENT,
          type VARCHAR(8) NOT NULL,
          value VARCHAR(255) NOT NULL,
          note VARCHAR(255) NULL,
          created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
          PRIMARY KEY (id)
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
        """);
    // Real exams: the browser each student took the exam in, and the attempts the PHP client refused
    // (ExamLabMiddleware). Staff release a student by deleting the exam_session row.
    dbContext.Database.ExecuteSqlRaw("""
        CREATE TABLE IF NOT EXISTS exam_session (
          contest_id INT NOT NULL,
          site_id INT NOT NULL,
          user_id VARCHAR(48) NOT NULL,
          device CHAR(32) NOT NULL,
          ip VARCHAR(46) NOT NULL,
          started_at DATETIME NOT NULL,
          last_seen DATETIME NOT NULL,
          PRIMARY KEY (contest_id, site_id, user_id)
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
        """);
    dbContext.Database.ExecuteSqlRaw("""
        CREATE TABLE IF NOT EXISTS exam_event (
          contest_id INT NOT NULL,
          site_id INT NOT NULL,
          user_id VARCHAR(48) NOT NULL,
          ip VARCHAR(46) NOT NULL,
          reason VARCHAR(16) NOT NULL,
          attempts INT NOT NULL,
          first_at DATETIME NOT NULL,
          last_at DATETIME NOT NULL,
          PRIMARY KEY (contest_id, site_id, user_id, ip, reason)
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
        """);
    // What staff did in an exam monitor (release a student, log them out), shown in the monitor and the report.
    dbContext.Database.ExecuteSqlRaw("""
        CREATE TABLE IF NOT EXISTS exam_action (
          id INT NOT NULL AUTO_INCREMENT,
          contest_id INT NOT NULL,
          site_id INT NOT NULL,
          user_id VARCHAR(48) NOT NULL,
          action VARCHAR(16) NOT NULL,
          done_by VARCHAR(48) NOT NULL,
          done_at DATETIME NOT NULL,
          PRIMARY KEY (id),
          KEY idx_exam_action_contest (contest_id, site_id)
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
        """);
    // The browser (exam_device cookie) of the last refused attempt, so staff can log that one out.
    dbContext.Database.ExecuteSqlRaw("ALTER TABLE exam_event ADD COLUMN IF NOT EXISTS device CHAR(32) NOT NULL DEFAULT ''");
    // Staff log a user out of the PHP client: sessions of that user (one browser, or all when device is
    // empty) started before kicked_at are closed on their next page (SessionKickMiddleware).
    dbContext.Database.ExecuteSqlRaw("""
        CREATE TABLE IF NOT EXISTS session_kick (
          site_id INT NOT NULL,
          user_id VARCHAR(48) NOT NULL,
          device CHAR(32) NOT NULL DEFAULT '',
          kicked_at DATETIME NOT NULL,
          PRIMARY KEY (site_id, user_id, device)
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
        """);
    // Usernames hidden by an administrator: the account is renamed to user_id (a placeholder) until its
    // owner, who still logs in with old_user_id, picks new_user_id. Old names stay reserved.
    dbContext.Database.ExecuteSqlRaw("""
        CREATE TABLE IF NOT EXISTS user_rename (
          id INT NOT NULL AUTO_INCREMENT,
          site_id INT NOT NULL,
          old_user_id VARCHAR(48) NOT NULL,
          user_id VARCHAR(48) NOT NULL,
          old_nick VARCHAR(100) NOT NULL DEFAULT '',
          reason VARCHAR(255) NULL,
          hidden_by VARCHAR(48) NOT NULL,
          hidden_at DATETIME NOT NULL,
          new_user_id VARCHAR(48) NULL,
          renamed_at DATETIME NULL,
          PRIMARY KEY (id),
          KEY idx_user_rename_user (user_id),
          KEY idx_user_rename_old (old_user_id)
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
        """);

    var academicContext = scope.ServiceProvider.GetRequiredService<AcademicCatalogDbContext>();
    academicContext.Database.ExecuteSqlRaw("""
        CREATE TABLE IF NOT EXISTS course_content_item (
          item_id BIGINT NOT NULL AUTO_INCREMENT,
          course_id BIGINT NOT NULL,
          item_type VARCHAR(16) NOT NULL,
          title VARCHAR(255) NOT NULL,
          description TEXT NULL,
          content_url VARCHAR(2048) NULL,
          content_body MEDIUMTEXT NULL,
          assignment_id BIGINT UNSIGNED NULL,
          position INT NOT NULL DEFAULT 10,
          is_published TINYINT(1) NOT NULL DEFAULT 1,
          created_by_user_id VARCHAR(48) NOT NULL,
          created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
          PRIMARY KEY (item_id),
          UNIQUE KEY uk_course_content_assignment (assignment_id),
          KEY idx_course_content_order (course_id, position),
          CONSTRAINT fk_course_content_course FOREIGN KEY (course_id) REFERENCES course(course_id) ON DELETE CASCADE,
          CONSTRAINT fk_course_content_assignment FOREIGN KEY (assignment_id) REFERENCES course_assignment(assignment_id) ON DELETE CASCADE
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
        """);
    academicContext.Database.ExecuteSqlRaw("""
        ALTER TABLE learning_path
          ADD COLUMN IF NOT EXISTS site_id INT NOT NULL DEFAULT 1;
        """);
    academicContext.Database.ExecuteSqlRaw("""
        ALTER TABLE learning_path DROP INDEX IF EXISTS learning_path_key;
        """);
    academicContext.Database.ExecuteSqlRaw("""
        CREATE UNIQUE INDEX IF NOT EXISTS site_learning_path_key ON learning_path (site_id, learning_path_key);
        """);
    academicContext.Database.ExecuteSqlRaw("""
        CREATE TABLE IF NOT EXISTS learning_path_site (
          learning_path_id BIGINT NOT NULL,
          site_id INT NOT NULL,
          is_active TINYINT(1) NOT NULL DEFAULT 1,
          PRIMARY KEY (learning_path_id, site_id)
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
        """);
    // Paths created before learning_path_site stay visible on their own site; IGNORE keeps rows already set.
    academicContext.Database.ExecuteSqlRaw("""
        INSERT IGNORE INTO learning_path_site (learning_path_id, site_id, is_active)
        SELECT learning_path_id, site_id, 1 FROM learning_path;
        """);
    academicContext.Database.ExecuteSqlRaw("""
        ALTER TABLE course DROP FOREIGN KEY IF EXISTS fk_course_path;
        """);
    academicContext.Database.ExecuteSqlRaw("""
        ALTER TABLE course DROP COLUMN IF EXISTS learning_path_id;
        """);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseMiddleware<BlockRuleMiddleware>();

app.UseRouting();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();

app.UseCors(corsBuilder =>
{
    if (allowedOrigins.Length > 0)
    {
        corsBuilder.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
        return;
    }

    corsBuilder.SetIsOriginAllowed(_ => true)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials();
});

app.UseMiddleware<ExceptionHandler>();

//app.UseCors("AllowAnyOrigin");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
