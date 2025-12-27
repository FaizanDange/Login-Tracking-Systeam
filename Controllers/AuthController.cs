using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;


namespace WebApplication1.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : Controller
    {
        private readonly ILogger<AuthController> _logger;


        private static int failedCount = 0;
        private static DateTime? firstFailedTime = null;
        private static DateTime? lockedAt = null;



        public AuthController(ILogger<AuthController> logger)
        {
            _logger = logger;
        }

        [HttpPost("login")]
        public IActionResult Login([FromBody] Models.LoginRequest request)
        {
            string traceId = HttpContext.TraceIdentifier;

            // Server-controlled UTC time
            DateTime loginTimeUtc = DateTime.UtcNow;
            string formattedLoginTime = loginTimeUtc.ToString("yyyy-MM-dd HH:mm:ss");

            // STEP 1: Check if account already locked
            if (lockedAt.HasValue)
            {
                _logger.LogWarning(
                    "ACCOUNT LOCKED | User={User} | LockedAt={LockedAt} | TraceId={TraceId}",
                    request.Username,
                    lockedAt.Value.ToString("yyyy-MM-dd HH:mm:ss"),
                    traceId
                );

                return BadRequest($"Account locked at {lockedAt.Value:yyyy-MM-dd HH:mm:ss}");
            }
                
            // STEP 2: Validate credentials
            bool isSuccess = request.Username == "admin" && request.Password == "123";

            if (isSuccess)
            {
                // RESET STATE ON SUCCESS
                failedCount = 0;
                firstFailedTime = null;
                lockedAt = null;

                _logger.LogInformation(
                    "LOGIN SUCCESS | User={User} | TimeUTC={Time} | TraceId={TraceId}",
                    request.Username,
                    formattedLoginTime,
                    traceId
                );

                return Ok(new
                {
                    Username = request.Username,
                    LoginTime = formattedLoginTime,
                    TraceId = traceId
                });
            }

            // STEP 3: Handle FAILED login
            failedCount++;

            if (failedCount == 1)
            {
                // First failure → mark start of window
                firstFailedTime = loginTimeUtc;
            }
            else
            {
                // Check 5-minute window
                TimeSpan diff = loginTimeUtc - firstFailedTime.Value;

                if (diff.TotalMinutes > 5)
                {
                    // Window expired → reset counter
                    failedCount = 1;
                    firstFailedTime = loginTimeUtc;
                }
            }

            // STEP 4: Lock at 3rd failure within 5 minutes
            if (failedCount > 3)
            {
                lockedAt = loginTimeUtc;

                _logger.LogWarning(
                    "ACCOUNT LOCKED | User={User} | LockedAt={Time} | TraceId={TraceId}",
                    request.Username,
                    formattedLoginTime,
                    traceId
                );

                return BadRequest($"Account locked at {formattedLoginTime}");
            }

            // STEP 5: Normal failed response
            _logger.LogWarning(
                "LOGIN FAILED | User={User} | FailCount={Count} | TimeUTC={Time} | TraceId={TraceId}",
                request.Username,
                failedCount,
                formattedLoginTime,
                traceId
            );

            return Unauthorized("Invalid credentials");
        }


    }
}
    