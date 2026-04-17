// =============================================================================
// AZ-204 Study Material: Azure App Service Easy Auth - C# Examples
// =============================================================================

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Security.Claims;
using System.Text.Json;

// =============================================================================
// 1. Accessing User Claims from Easy Auth Headers
// =============================================================================

// When Easy Auth is enabled, App Service injects user identity information
// into HTTP headers. These headers are available even without any SDK.

[ApiController]
[Route("api/[controller]")]
public class UserInfoController : ControllerBase
{
    private readonly ILogger<UserInfoController> _logger;

    public UserInfoController(ILogger<UserInfoController> logger)
    {
        _logger = logger;
    }

    [HttpGet("identity")]
    public IActionResult GetUserIdentity()
    {
        // Easy Auth injects these headers for authenticated users:
        var principalName = Request.Headers["X-MS-CLIENT-PRINCIPAL-NAME"].FirstOrDefault();
        var principalId = Request.Headers["X-MS-CLIENT-PRINCIPAL-ID"].FirstOrDefault();
        var identityProvider = Request.Headers["X-MS-CLIENT-PRINCIPAL-IDP"].FirstOrDefault();

        if (string.IsNullOrEmpty(principalName))
        {
            return Unauthorized(new { Message = "User is not authenticated" });
        }

        return Ok(new
        {
            Name = principalName,
            Id = principalId,
            IdentityProvider = identityProvider
        });
    }

    [HttpGet("tokens")]
    public IActionResult GetTokens()
    {
        // Easy Auth also provides access to the identity provider tokens:
        // These are available when the token store is enabled (default).

        var aadAccessToken = Request.Headers["X-MS-TOKEN-AAD-ACCESS-TOKEN"].FirstOrDefault();
        var aadIdToken = Request.Headers["X-MS-TOKEN-AAD-ID-TOKEN"].FirstOrDefault();
        var aadRefreshToken = Request.Headers["X-MS-TOKEN-AAD-REFRESH-TOKEN"].FirstOrDefault();
        var aadExpiresOn = Request.Headers["X-MS-TOKEN-AAD-EXPIRES-ON"].FirstOrDefault();

        // IMPORTANT: Never expose tokens to the client in production!
        // This is for demonstration purposes only.
        return Ok(new
        {
            HasAccessToken = !string.IsNullOrEmpty(aadAccessToken),
            HasIdToken = !string.IsNullOrEmpty(aadIdToken),
            HasRefreshToken = !string.IsNullOrEmpty(aadRefreshToken),
            ExpiresOn = aadExpiresOn
        });
    }

    [HttpGet("claims")]
    public IActionResult GetClaims()
    {
        // The X-MS-CLIENT-PRINCIPAL header contains the full claims principal
        // as a Base64-encoded JSON payload.
        var clientPrincipalHeader = Request.Headers["X-MS-CLIENT-PRINCIPAL"].FirstOrDefault();

        if (string.IsNullOrEmpty(clientPrincipalHeader))
        {
            return Unauthorized("No client principal found");
        }

        // Decode the Base64 payload
        var decodedBytes = Convert.FromBase64String(clientPrincipalHeader);
        var decodedJson = System.Text.Encoding.UTF8.GetString(decodedBytes);

        // Parse the JSON to extract claims
        var clientPrincipal = JsonSerializer.Deserialize<ClientPrincipal>(decodedJson,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        return Ok(new
        {
            IdentityProvider = clientPrincipal?.IdentityProvider,
            UserId = clientPrincipal?.UserId,
            UserDetails = clientPrincipal?.UserDetails,
            UserRoles = clientPrincipal?.UserRoles,
            Claims = clientPrincipal?.Claims?.Select(c => new
            {
                c.Type,
                c.Value
            })
        });
    }
}

// Model for deserializing the X-MS-CLIENT-PRINCIPAL header
public class ClientPrincipal
{
    public string IdentityProvider { get; set; }
    public string UserId { get; set; }
    public string UserDetails { get; set; }
    public IEnumerable<string> UserRoles { get; set; }
    public IEnumerable<ClientPrincipalClaim> Claims { get; set; }
}

public class ClientPrincipalClaim
{
    public string Type { get; set; }
    public string Value { get; set; }
}


// =============================================================================
// 2. Using the /.auth/me Endpoint
// =============================================================================

// The /.auth/me endpoint returns the authenticated user's claims as JSON.
// This is useful for client-side code (JavaScript SPAs, mobile apps).

[ApiController]
[Route("api/[controller]")]
public class AuthEndpointController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;

    public AuthEndpointController(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetAuthMe()
    {
        // You can call /.auth/me from server-side code as well,
        // but it is more commonly used from client-side JavaScript:
        //
        // Client-side usage:
        //   fetch('/.auth/me')
        //     .then(response => response.json())
        //     .then(data => console.log(data));
        //
        // The response includes all claims from the identity provider.
        //
        // Other useful Easy Auth endpoints:
        //   /.auth/login/<provider>    - Initiate login flow
        //   /.auth/logout              - Log out
        //   /.auth/refresh             - Refresh the authentication token

        // Server-side call to /.auth/me
        var client = _httpClientFactory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Get,
            $"https://{Request.Host}/.auth/me");

        // Forward the authentication cookie
        if (Request.Cookies.TryGetValue("AppServiceAuthSession", out var authCookie))
        {
            request.Headers.Add("Cookie", $"AppServiceAuthSession={authCookie}");
        }

        var response = await client.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();

        return Content(content, "application/json");
    }
}


// =============================================================================
// 3. ClaimsTransformation Middleware for Easy Auth
// =============================================================================

// This middleware transforms the Easy Auth headers into a proper
// ClaimsPrincipal so you can use standard ASP.NET Core authorization.

public class EasyAuthMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<EasyAuthMiddleware> _logger;

    public EasyAuthMiddleware(RequestDelegate next, ILogger<EasyAuthMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Check for the Easy Auth client principal header
        var principalHeader = context.Request.Headers["X-MS-CLIENT-PRINCIPAL"].FirstOrDefault();

        if (!string.IsNullOrEmpty(principalHeader))
        {
            try
            {
                var decodedBytes = Convert.FromBase64String(principalHeader);
                var json = System.Text.Encoding.UTF8.GetString(decodedBytes);
                var principal = JsonSerializer.Deserialize<ClientPrincipal>(json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (principal != null)
                {
                    // Build claims from the Easy Auth principal
                    var claims = new List<Claim>();

                    // Add user identity claims
                    if (!string.IsNullOrEmpty(principal.UserId))
                        claims.Add(new Claim(ClaimTypes.NameIdentifier, principal.UserId));

                    if (!string.IsNullOrEmpty(principal.UserDetails))
                        claims.Add(new Claim(ClaimTypes.Name, principal.UserDetails));

                    // Add all claims from the provider
                    if (principal.Claims != null)
                    {
                        foreach (var claim in principal.Claims)
                        {
                            claims.Add(new Claim(claim.Type, claim.Value));
                        }
                    }

                    // Add role claims
                    if (principal.UserRoles != null)
                    {
                        foreach (var role in principal.UserRoles)
                        {
                            if (!string.IsNullOrEmpty(role) && role != "anonymous")
                            {
                                claims.Add(new Claim(ClaimTypes.Role, role));
                            }
                        }
                    }

                    // Create the identity and set on HttpContext
                    var identity = new ClaimsIdentity(
                        claims,
                        principal.IdentityProvider,  // authentication type
                        ClaimTypes.Name,             // name claim type
                        ClaimTypes.Role);            // role claim type

                    context.User = new ClaimsPrincipal(identity);

                    _logger.LogInformation(
                        "Easy Auth: User {User} authenticated via {Provider}",
                        principal.UserDetails, principal.IdentityProvider);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process Easy Auth principal");
            }
        }

        await _next(context);
    }
}


// =============================================================================
// 4. Registering the Middleware and Using Authorization
// =============================================================================

// --- Program.cs ---

/*
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddHttpClient();

// Add authorization services
builder.Services.AddAuthorization(options =>
{
    // Define policies based on Easy Auth claims
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole("admin"));

    options.AddPolicy("AuthenticatedUsers", policy =>
        policy.RequireAuthenticatedUser());

    options.AddPolicy("SpecificProvider", policy =>
        policy.RequireClaim("http://schemas.microsoft.com/identity/claims/identityprovider", "aad"));
});

var app = builder.Build();

// Add Easy Auth middleware BEFORE authorization
app.UseMiddleware<EasyAuthMiddleware>();

app.UseAuthorization();
app.MapControllers();
app.Run();
*/


// =============================================================================
// 5. Using Authorization Attributes with Easy Auth
// =============================================================================

[ApiController]
[Route("api/[controller]")]
public class ProtectedController : ControllerBase
{
    // Only authenticated users can access this endpoint
    [HttpGet("secure")]
    // [Authorize(Policy = "AuthenticatedUsers")]  // Uncomment in real code
    public IActionResult GetSecureData()
    {
        var userName = User.Identity?.Name ?? "Unknown";
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value);

        return Ok(new
        {
            Message = $"Hello, {userName}!",
            UserId = userId,
            Roles = roles,
            IsAuthenticated = User.Identity?.IsAuthenticated ?? false,
            AuthenticationType = User.Identity?.AuthenticationType
        });
    }

    // Only users with the "admin" role can access this
    [HttpGet("admin")]
    // [Authorize(Roles = "admin")]  // Uncomment in real code
    public IActionResult GetAdminData()
    {
        return Ok(new { Message = "Welcome, admin!" });
    }

    // Check claims programmatically
    [HttpGet("profile")]
    public IActionResult GetProfile()
    {
        if (!User.Identity?.IsAuthenticated ?? true)
        {
            return Unauthorized(new
            {
                Message = "Please sign in",
                LoginUrl = "/.auth/login/aad"  // Redirect URL for server-directed flow
            });
        }

        // Extract specific claims
        var email = User.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress")?.Value
                 ?? User.FindFirst(ClaimTypes.Email)?.Value;

        var name = User.FindFirst(ClaimTypes.Name)?.Value;

        // Check for specific roles
        bool isAdmin = User.IsInRole("admin");
        bool isReader = User.IsInRole("reader");

        return Ok(new
        {
            Name = name,
            Email = email,
            IsAdmin = isAdmin,
            IsReader = isReader,
            AllClaims = User.Claims.Select(c => new { c.Type, c.Value })
        });
    }
}


// =============================================================================
// 6. Server-Directed vs Client-Directed Authentication Flow
// =============================================================================

// --- Server-Directed Flow (Browser-based apps) ---
// 1. Browser navigates to /.auth/login/<provider>
// 2. App Service redirects to the identity provider's login page
// 3. User signs in with the provider
// 4. Provider redirects back to /.auth/login/<provider>/callback
// 5. App Service validates the token and creates a session cookie
// 6. Browser receives the "AppServiceAuthSession" cookie
// 7. Subsequent requests include the cookie automatically

// --- Client-Directed Flow (REST APIs, Mobile apps) ---
// 1. Client obtains a token from the identity provider directly (using MSAL, etc.)
// 2. Client posts the token to /.auth/login/<provider>
// 3. App Service validates the token and returns an App Service token
// 4. Client includes the App Service token in the X-ZUMO-AUTH header

[ApiController]
[Route("api/[controller]")]
public class ClientAuthController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;

    public ClientAuthController(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    /// <summary>
    /// Example: Client-directed flow - posting a provider token to Easy Auth
    /// This would be called from a mobile app or SPA after obtaining an AAD token.
    /// </summary>
    [HttpPost("login-with-token")]
    public async Task<IActionResult> LoginWithProviderToken([FromBody] ProviderTokenRequest request)
    {
        // In client-directed flow, the client already has a token from the provider
        // (obtained via MSAL, Google Sign-In SDK, etc.)
        // Post it to Easy Auth to get an App Service authentication token.

        var client = _httpClientFactory.CreateClient();

        // Post the provider token to Easy Auth
        var easyAuthPayload = new
        {
            access_token = request.AccessToken
            // For some providers, you might also include:
            // id_token = request.IdToken
        };

        var response = await client.PostAsJsonAsync(
            $"https://{Request.Host}/.auth/login/{request.Provider}",
            easyAuthPayload);

        if (response.IsSuccessStatusCode)
        {
            // Easy Auth returns an authenticationToken
            var result = await response.Content.ReadAsStringAsync();
            // The response contains: { "authenticationToken": "...", "user": { "userId": "..." } }
            // The client should include this token in the X-ZUMO-AUTH header
            // for subsequent requests.
            return Ok(result);
        }

        return Unauthorized("Token validation failed");
    }
}

public class ProviderTokenRequest
{
    public string Provider { get; set; }    // "aad", "google", "facebook", etc.
    public string AccessToken { get; set; }
    public string IdToken { get; set; }
}


// =============================================================================
// 7. Configuring Easy Auth via ARM/CLI (Reference)
// =============================================================================

// Easy Auth can be configured via Azure CLI:
//
// Enable authentication with Azure AD:
//   az webapp auth update \
//     --name <app-name> \
//     --resource-group <rg> \
//     --enabled true \
//     --action LoginWithAzureActiveDirectory \
//     --aad-allowed-token-audiences "https://<app-name>.azurewebsites.net"
//
// Configure the behavior for unauthenticated requests:
//   --action AllowAnonymous          -> Allow unauthenticated (defer to code)
//   --action LoginWithAzureActiveDirectory -> Redirect to AAD
//   --action Return401               -> Return 401 Unauthorized
//   --action Return403               -> Return 403 Forbidden
//
// Using the v2 auth configuration (authsettingsV2):
//   az webapp auth config-version upgrade \
//     --name <app-name> \
//     --resource-group <rg>
//
// Show current auth settings:
//   az webapp auth show \
//     --name <app-name> \
//     --resource-group <rg>
