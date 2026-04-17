// =============================================================================
// MSAL Authentication Code Examples for AZ-204
// NuGet Packages Required:
//   - Microsoft.Identity.Client
//   - Microsoft.Identity.Web (for token cache helpers)
// =============================================================================

using Microsoft.Identity.Client;
using System;
using System.Linq;
using System.Threading.Tasks;

// =============================================================================
// 1. Configure PublicClientApplication (Desktop/Mobile/CLI)
// =============================================================================

public class PublicClientExample
{
    private static readonly string ClientId = "YOUR_CLIENT_ID";
    private static readonly string TenantId = "YOUR_TENANT_ID";
    private static readonly string[] Scopes = { "User.Read", "Mail.Read" };

    public static IPublicClientApplication CreatePublicClient()
    {
        var app = PublicClientApplicationBuilder
            .Create(ClientId)
            .WithAuthority(AzureCloudInstance.AzurePublic, TenantId)
            .WithRedirectUri("http://localhost")  // For desktop apps
            .Build();

        return app;
    }

    // Multi-tenant public client
    public static IPublicClientApplication CreateMultiTenantPublicClient()
    {
        var app = PublicClientApplicationBuilder
            .Create(ClientId)
            .WithAuthority(AadAuthorityAudience.AzureAdMultipleOrgs)
            .WithRedirectUri("http://localhost")
            .Build();

        return app;
    }

    // -------------------------------------------------------------------------
    // 2. Acquire Token Interactively (User Login via Browser)
    // -------------------------------------------------------------------------
    public static async Task<AuthenticationResult> AcquireTokenInteractiveAsync()
    {
        var app = CreatePublicClient();

        var result = await app
            .AcquireTokenInteractive(Scopes)
            .WithPrompt(Prompt.SelectAccount)  // Force account selection
            .ExecuteAsync();

        Console.WriteLine($"Token acquired for: {result.Account.Username}");
        Console.WriteLine($"Access Token: {result.AccessToken[..20]}...");
        Console.WriteLine($"Expires On: {result.ExpiresOn}");
        Console.WriteLine($"Scopes: {string.Join(", ", result.Scopes)}");

        return result;
    }

    // -------------------------------------------------------------------------
    // 3. Acquire Token Silently (From Cache) -- EXAM CRITICAL PATTERN
    // -------------------------------------------------------------------------
    // Best practice: Always try silent first, fall back to interactive
    public static async Task<AuthenticationResult> AcquireTokenSilentWithFallbackAsync()
    {
        var app = CreatePublicClient();

        AuthenticationResult result;
        try
        {
            // Try to get token from cache
            var accounts = await app.GetAccountsAsync();
            result = await app
                .AcquireTokenSilent(Scopes, accounts.FirstOrDefault())
                .ExecuteAsync();

            Console.WriteLine("Token acquired silently from cache.");
        }
        catch (MsalUiRequiredException)
        {
            // Cache miss or token expired and can't be refreshed
            // Fall back to interactive authentication
            Console.WriteLine("Silent token acquisition failed. Prompting user...");
            result = await app
                .AcquireTokenInteractive(Scopes)
                .ExecuteAsync();
        }

        return result;
    }

    // -------------------------------------------------------------------------
    // 4. Device Code Flow (For CLI tools, IoT devices)
    // -------------------------------------------------------------------------
    public static async Task<AuthenticationResult> AcquireTokenByDeviceCodeAsync()
    {
        var app = CreatePublicClient();

        var result = await app
            .AcquireTokenByDeviceCode(Scopes, deviceCodeResult =>
            {
                // Display the device code message to the user
                Console.WriteLine(deviceCodeResult.Message);
                // Example output:
                // "To sign in, use a web browser to open the page
                //  https://microsoft.com/devicelogin and enter the code ABC123"
                return Task.CompletedTask;
            })
            .ExecuteAsync();

        Console.WriteLine($"Token acquired via device code for: {result.Account.Username}");
        return result;
    }
}

// =============================================================================
// 5. Configure ConfidentialClientApplication (Web Apps/APIs/Daemons)
// =============================================================================

public class ConfidentialClientExample
{
    private static readonly string ClientId = "YOUR_CLIENT_ID";
    private static readonly string TenantId = "YOUR_TENANT_ID";
    private static readonly string ClientSecret = "YOUR_CLIENT_SECRET";
    private static readonly string Authority =
        $"https://login.microsoftonline.com/{TenantId}";

    // Using client secret
    public static IConfidentialClientApplication CreateWithSecret()
    {
        var app = ConfidentialClientApplicationBuilder
            .Create(ClientId)
            .WithClientSecret(ClientSecret)
            .WithAuthority(new Uri(Authority))
            .Build();

        return app;
    }

    // Using certificate (more secure than secret -- recommended for production)
    public static IConfidentialClientApplication CreateWithCertificate()
    {
        // Load certificate from store or file
        var certificate = new System.Security.Cryptography.X509Certificates.X509Certificate2(
            "path/to/certificate.pfx", "certificate-password");

        var app = ConfidentialClientApplicationBuilder
            .Create(ClientId)
            .WithCertificate(certificate)
            .WithAuthority(new Uri(Authority))
            .Build();

        return app;
    }

    // -------------------------------------------------------------------------
    // 6. Client Credentials Flow (Daemon/Service -- No User Interaction)
    // -------------------------------------------------------------------------
    public static async Task<AuthenticationResult> AcquireTokenForClientAsync()
    {
        var app = CreateWithSecret();

        // Note: For client credentials, use the .default scope
        // This requests all application permissions configured in the app registration
        string[] scopes = { "https://graph.microsoft.com/.default" };

        var result = await app
            .AcquireTokenForClient(scopes)
            .ExecuteAsync();

        Console.WriteLine($"App-only token acquired. Expires: {result.ExpiresOn}");
        Console.WriteLine($"Token: {result.AccessToken[..20]}...");

        return result;
    }

    // -------------------------------------------------------------------------
    // 7. On-Behalf-Of Flow (Middle-tier API calling downstream API)
    // -------------------------------------------------------------------------
    public static async Task<AuthenticationResult> AcquireTokenOnBehalfOfAsync(
        string userAccessToken)
    {
        var app = CreateWithSecret();

        string[] scopes = { "https://graph.microsoft.com/User.Read" };

        // The userAccessToken is the token received from the frontend
        var userAssertion = new UserAssertion(userAccessToken);

        var result = await app
            .AcquireTokenOnBehalfOf(scopes, userAssertion)
            .ExecuteAsync();

        Console.WriteLine($"OBO token acquired for downstream API.");
        return result;
    }

    // -------------------------------------------------------------------------
    // 8. Authorization Code Redemption (Web App after user login)
    // -------------------------------------------------------------------------
    public static async Task<AuthenticationResult> AcquireTokenByAuthorizationCodeAsync(
        string authorizationCode)
    {
        var app = ConfidentialClientApplicationBuilder
            .Create(ClientId)
            .WithClientSecret(ClientSecret)
            .WithAuthority(new Uri(Authority))
            .WithRedirectUri("https://localhost:5001/signin-oidc")
            .Build();

        string[] scopes = { "User.Read", "Mail.Read" };

        var result = await app
            .AcquireTokenByAuthorizationCode(scopes, authorizationCode)
            .ExecuteAsync();

        Console.WriteLine($"Token acquired from auth code for: {result.Account.Username}");
        return result;
    }
}

// =============================================================================
// 9. Token Cache Serialization
// =============================================================================

// For web apps using Microsoft.Identity.Web (recommended approach)
// In Startup.cs / Program.cs:

/*
using Microsoft.Identity.Web;

// In-memory token cache (simple, not for production multi-instance)
builder.Services.AddMicrosoftIdentityWebAppAuthentication(builder.Configuration)
    .EnableTokenAcquisitionToCallDownstreamApi(new[] { "User.Read" })
    .AddInMemoryTokenCaches();

// Distributed token cache with Redis (production-ready)
builder.Services.AddMicrosoftIdentityWebAppAuthentication(builder.Configuration)
    .EnableTokenAcquisitionToCallDownstreamApi(new[] { "User.Read" })
    .AddDistributedTokenCaches();

builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration["Redis:ConnectionString"];
});

// SQL Server distributed cache
builder.Services.AddMicrosoftIdentityWebAppAuthentication(builder.Configuration)
    .EnableTokenAcquisitionToCallDownstreamApi(new[] { "User.Read" })
    .AddDistributedTokenCaches();

builder.Services.AddDistributedSqlServerCache(options =>
{
    options.ConnectionString = builder.Configuration["SqlCache:ConnectionString"];
    options.SchemaName = "dbo";
    options.TableName = "TokenCache";
});
*/

// Manual token cache serialization for desktop apps
public class DesktopTokenCacheExample
{
    private static readonly string CacheFilePath = "token_cache.bin";

    public static void EnableSerialization(IPublicClientApplication app)
    {
        app.UserTokenCache.SetBeforeAccess(BeforeAccessNotification);
        app.UserTokenCache.SetAfterAccess(AfterAccessNotification);
    }

    private static void BeforeAccessNotification(TokenCacheNotificationArgs args)
    {
        // Load cache from file before MSAL accesses it
        if (System.IO.File.Exists(CacheFilePath))
        {
            args.TokenCache.DeserializeMsalV3(
                System.IO.File.ReadAllBytes(CacheFilePath));
        }
    }

    private static void AfterAccessNotification(TokenCacheNotificationArgs args)
    {
        // Save cache to file after MSAL modifies it
        if (args.HasStateChanged)
        {
            System.IO.File.WriteAllBytes(CacheFilePath,
                args.TokenCache.SerializeMsalV3());
        }
    }
}

// =============================================================================
// 10. Handling Conditional Access Claims Challenges
// =============================================================================

public class ConditionalAccessExample
{
    public static async Task<AuthenticationResult> HandleClaimsChallengeAsync(
        IPublicClientApplication app, string[] scopes)
    {
        AuthenticationResult result;
        try
        {
            var accounts = await app.GetAccountsAsync();
            result = await app.AcquireTokenSilent(scopes, accounts.FirstOrDefault())
                .ExecuteAsync();
        }
        catch (MsalUiRequiredException ex)
        {
            try
            {
                result = await app.AcquireTokenInteractive(scopes)
                    .WithClaims(ex.Claims)  // Pass claims challenge
                    .ExecuteAsync();
            }
            catch (MsalServiceException serviceEx)
            {
                // Handle service errors (e.g., user cancelled, policy blocked)
                Console.WriteLine($"Authentication failed: {serviceEx.Message}");
                throw;
            }
        }

        return result;
    }
}
