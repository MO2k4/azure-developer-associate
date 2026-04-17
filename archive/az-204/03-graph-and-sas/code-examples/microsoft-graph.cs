// =============================================================================
// Microsoft Graph API Code Examples for AZ-204
// NuGet Packages Required:
//   - Microsoft.Graph (v5.x)
//   - Azure.Identity
// =============================================================================

using Azure.Identity;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using Microsoft.Graph.Me.SendMail;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

// =============================================================================
// 1. Creating GraphServiceClient
// =============================================================================

public class GraphClientExamples
{
    private static readonly string TenantId = "YOUR_TENANT_ID";
    private static readonly string ClientId = "YOUR_CLIENT_ID";
    private static readonly string ClientSecret = "YOUR_CLIENT_SECRET";

    // --- Client credentials (daemon/service app -- no user) ---
    public static GraphServiceClient CreateWithClientSecret()
    {
        var credential = new ClientSecretCredential(TenantId, ClientId, ClientSecret);
        var graphClient = new GraphServiceClient(credential);
        return graphClient;
    }

    // --- Client certificate (more secure for production) ---
    public static GraphServiceClient CreateWithCertificate()
    {
        var certificate = new System.Security.Cryptography.X509Certificates.X509Certificate2(
            "path/to/cert.pfx", "password");
        var credential = new ClientCertificateCredential(TenantId, ClientId, certificate);
        var graphClient = new GraphServiceClient(credential);
        return graphClient;
    }

    // --- Interactive browser (delegated, user signs in) ---
    public static GraphServiceClient CreateWithInteractiveBrowser()
    {
        var credential = new InteractiveBrowserCredential(
            new InteractiveBrowserCredentialOptions
            {
                TenantId = TenantId,
                ClientId = ClientId,
                RedirectUri = new Uri("http://localhost")
            });

        var graphClient = new GraphServiceClient(credential,
            new[] { "User.Read", "Mail.Read", "Mail.Send" });
        return graphClient;
    }

    // --- DefaultAzureCredential (recommended for flexible environments) ---
    public static GraphServiceClient CreateWithDefaultCredential()
    {
        // Tries managed identity, then VS credentials, then CLI, etc.
        var credential = new DefaultAzureCredential();
        var graphClient = new GraphServiceClient(credential);
        return graphClient;
    }

    // --- With specific scopes ---
    public static GraphServiceClient CreateWithScopes()
    {
        var scopes = new[] { "https://graph.microsoft.com/.default" };
        var credential = new ClientSecretCredential(TenantId, ClientId, ClientSecret);
        var graphClient = new GraphServiceClient(credential, scopes);
        return graphClient;
    }
}

// =============================================================================
// 2. Getting User Profile
// =============================================================================

public class UserProfileExamples
{
    private readonly GraphServiceClient _graphClient;

    public UserProfileExamples(GraphServiceClient graphClient)
    {
        _graphClient = graphClient;
    }

    // Get the signed-in user's profile (delegated permissions)
    public async Task<User?> GetMyProfileAsync()
    {
        var me = await _graphClient.Me.GetAsync();

        Console.WriteLine($"Display Name: {me?.DisplayName}");
        Console.WriteLine($"Email: {me?.Mail}");
        Console.WriteLine($"Job Title: {me?.JobTitle}");
        Console.WriteLine($"ID: {me?.Id}");

        return me;
    }

    // Get user profile with $select (return only specific properties)
    public async Task<User?> GetMyProfileWithSelectAsync()
    {
        var me = await _graphClient.Me.GetAsync(config =>
        {
            config.QueryParameters.Select = new[]
            {
                "displayName", "mail", "jobTitle", "department", "officeLocation"
            };
        });

        return me;
    }

    // Get a specific user by ID (application permissions)
    public async Task<User?> GetUserByIdAsync(string userId)
    {
        var user = await _graphClient.Users[userId].GetAsync(config =>
        {
            config.QueryParameters.Select = new[]
            {
                "displayName", "mail", "userPrincipalName"
            };
        });

        return user;
    }

    // Get user's manager
    public async Task<DirectoryObject?> GetMyManagerAsync()
    {
        var manager = await _graphClient.Me.Manager.GetAsync();
        return manager;
    }
}

// =============================================================================
// 3. Listing Users and Groups
// =============================================================================

public class ListingExamples
{
    private readonly GraphServiceClient _graphClient;

    public ListingExamples(GraphServiceClient graphClient)
    {
        _graphClient = graphClient;
    }

    // List users with query parameters
    public async Task ListUsersAsync()
    {
        var users = await _graphClient.Users.GetAsync(config =>
        {
            // $select -- only return these fields
            config.QueryParameters.Select = new[]
            {
                "displayName", "mail", "department"
            };

            // $filter -- filter results
            config.QueryParameters.Filter = "department eq 'Engineering'";

            // $orderby -- sort results
            config.QueryParameters.Orderby = new[] { "displayName" };

            // $top -- limit results
            config.QueryParameters.Top = 10;

            // ConsistencyLevel header required for advanced queries
            config.Headers.Add("ConsistencyLevel", "eventual");

            // $count -- include total count
            config.QueryParameters.Count = true;
        });

        if (users?.Value != null)
        {
            foreach (var user in users.Value)
            {
                Console.WriteLine($"{user.DisplayName} - {user.Mail} - {user.Department}");
            }
        }
    }

    // List users with pagination
    public async Task ListAllUsersWithPaginationAsync()
    {
        var users = await _graphClient.Users.GetAsync(config =>
        {
            config.QueryParameters.Select = new[] { "displayName", "mail" };
            config.QueryParameters.Top = 25;
        });

        // Process first page
        int pageCount = 1;
        while (users?.Value != null)
        {
            Console.WriteLine($"--- Page {pageCount} ---");
            foreach (var user in users.Value)
            {
                Console.WriteLine($"  {user.DisplayName}");
            }

            // Check for more pages
            if (users.OdataNextLink != null)
            {
                // Use PageIterator for cleaner pagination (recommended)
                // Or manually follow the next link
                break; // Simplified for this example
            }
            else
            {
                break;
            }

            pageCount++;
        }
    }

    // List groups
    public async Task ListGroupsAsync()
    {
        var groups = await _graphClient.Groups.GetAsync(config =>
        {
            config.QueryParameters.Select = new[]
            {
                "displayName", "description", "mail"
            };
            config.QueryParameters.Top = 10;
            config.QueryParameters.Filter = "groupTypes/any(g:g eq 'Unified')"; // M365 groups only
        });

        if (groups?.Value != null)
        {
            foreach (var group in groups.Value)
            {
                Console.WriteLine($"Group: {group.DisplayName} - {group.Description}");
            }
        }
    }

    // List group members with $expand
    public async Task ListGroupMembersAsync(string groupId)
    {
        var members = await _graphClient.Groups[groupId].Members.GetAsync(config =>
        {
            config.QueryParameters.Top = 50;
        });

        if (members?.Value != null)
        {
            foreach (var member in members.Value)
            {
                if (member is User user)
                {
                    Console.WriteLine($"Member: {user.DisplayName}");
                }
            }
        }
    }

    // Search users with $filter using startsWith
    public async Task SearchUsersAsync(string namePrefix)
    {
        var users = await _graphClient.Users.GetAsync(config =>
        {
            config.QueryParameters.Filter = $"startsWith(displayName,'{namePrefix}')";
            config.QueryParameters.Select = new[] { "displayName", "mail" };
            config.QueryParameters.Top = 10;
            config.QueryParameters.Orderby = new[] { "displayName" };
            config.Headers.Add("ConsistencyLevel", "eventual");
            config.QueryParameters.Count = true;
        });

        if (users?.Value != null)
        {
            Console.WriteLine($"Found {users.Value.Count} users starting with '{namePrefix}':");
            foreach (var user in users.Value)
            {
                Console.WriteLine($"  {user.DisplayName} ({user.Mail})");
            }
        }
    }
}

// =============================================================================
// 4. Sending Email
// =============================================================================

public class EmailExamples
{
    private readonly GraphServiceClient _graphClient;

    public EmailExamples(GraphServiceClient graphClient)
    {
        _graphClient = graphClient;
    }

    // Send email as the signed-in user (requires Mail.Send delegated permission)
    public async Task SendEmailAsync()
    {
        var requestBody = new SendMailPostRequestBody
        {
            Message = new Message
            {
                Subject = "Test Email from Microsoft Graph",
                Body = new ItemBody
                {
                    ContentType = BodyType.Html,
                    Content = "<h1>Hello</h1><p>This email was sent via Microsoft Graph API.</p>"
                },
                ToRecipients = new List<Recipient>
                {
                    new Recipient
                    {
                        EmailAddress = new EmailAddress
                        {
                            Address = "recipient@example.com",
                            Name = "Recipient Name"
                        }
                    }
                },
                CcRecipients = new List<Recipient>
                {
                    new Recipient
                    {
                        EmailAddress = new EmailAddress
                        {
                            Address = "cc@example.com"
                        }
                    }
                }
            },
            SaveToSentItems = true
        };

        await _graphClient.Me.SendMail.PostAsync(requestBody);
        Console.WriteLine("Email sent successfully.");
    }

    // Read user's messages with query parameters
    public async Task ReadMessagesAsync()
    {
        var messages = await _graphClient.Me.Messages.GetAsync(config =>
        {
            config.QueryParameters.Select = new[]
            {
                "subject", "from", "receivedDateTime", "isRead"
            };
            config.QueryParameters.Top = 10;
            config.QueryParameters.Orderby = new[] { "receivedDateTime desc" };
            config.QueryParameters.Filter = "isRead eq false";
        });

        if (messages?.Value != null)
        {
            foreach (var msg in messages.Value)
            {
                Console.WriteLine($"[{msg.ReceivedDateTime}] " +
                    $"From: {msg.From?.EmailAddress?.Address} " +
                    $"Subject: {msg.Subject}");
            }
        }
    }
}

// =============================================================================
// 5. Using Query Parameters -- Complete Examples
// =============================================================================

public class QueryParameterExamples
{
    private readonly GraphServiceClient _graphClient;

    public QueryParameterExamples(GraphServiceClient graphClient)
    {
        _graphClient = graphClient;
    }

    // $select -- Return only specific properties (reduces payload)
    public async Task SelectExample()
    {
        var users = await _graphClient.Users.GetAsync(config =>
        {
            config.QueryParameters.Select = new[] { "displayName", "mail" };
        });
    }

    // $filter -- Filter server-side
    public async Task FilterExamples()
    {
        // Equality
        var itUsers = await _graphClient.Users.GetAsync(config =>
        {
            config.QueryParameters.Filter = "department eq 'IT'";
        });

        // startsWith
        var jUsers = await _graphClient.Users.GetAsync(config =>
        {
            config.QueryParameters.Filter = "startsWith(displayName, 'J')";
            config.Headers.Add("ConsistencyLevel", "eventual");
            config.QueryParameters.Count = true;
        });

        // Boolean filter
        var unreadMessages = await _graphClient.Me.Messages.GetAsync(config =>
        {
            config.QueryParameters.Filter = "isRead eq false";
        });
    }

    // $orderby -- Sort results
    public async Task OrderByExample()
    {
        var users = await _graphClient.Users.GetAsync(config =>
        {
            config.QueryParameters.Select = new[] { "displayName", "mail" };
            config.QueryParameters.Orderby = new[] { "displayName desc" };
        });
    }

    // $top and $skip -- Pagination
    public async Task PaginationExample()
    {
        // First page
        var page1 = await _graphClient.Users.GetAsync(config =>
        {
            config.QueryParameters.Top = 10;
        });

        // Second page (skip first 10)
        var page2 = await _graphClient.Users.GetAsync(config =>
        {
            config.QueryParameters.Top = 10;
            config.QueryParameters.Skip = 10;
        });
    }

    // $expand -- Include related resources
    public async Task ExpandExample()
    {
        // Get group with its members
        var group = await _graphClient.Groups["group-id"].GetAsync(config =>
        {
            config.QueryParameters.Expand = new[] { "members" };
        });
    }

    // Combined query parameters
    public async Task CombinedExample()
    {
        var users = await _graphClient.Users.GetAsync(config =>
        {
            config.QueryParameters.Select = new[] { "displayName", "mail", "department" };
            config.QueryParameters.Filter = "department eq 'Engineering'";
            config.QueryParameters.Orderby = new[] { "displayName" };
            config.QueryParameters.Top = 5;
            config.Headers.Add("ConsistencyLevel", "eventual");
            config.QueryParameters.Count = true;
        });
    }
}

// =============================================================================
// 6. Calendar Operations
// =============================================================================

public class CalendarExamples
{
    private readonly GraphServiceClient _graphClient;

    public CalendarExamples(GraphServiceClient graphClient)
    {
        _graphClient = graphClient;
    }

    public async Task ListEventsAsync()
    {
        var events = await _graphClient.Me.Events.GetAsync(config =>
        {
            config.QueryParameters.Select = new[]
            {
                "subject", "start", "end", "location", "organizer"
            };
            config.QueryParameters.Top = 10;
            config.QueryParameters.Orderby = new[] { "start/dateTime" };
        });

        if (events?.Value != null)
        {
            foreach (var evt in events.Value)
            {
                Console.WriteLine($"{evt.Subject} | " +
                    $"{evt.Start?.DateTime} - {evt.End?.DateTime} | " +
                    $"{evt.Location?.DisplayName}");
            }
        }
    }

    public async Task CreateEventAsync()
    {
        var newEvent = new Event
        {
            Subject = "Team Meeting",
            Start = new DateTimeTimeZone
            {
                DateTime = "2024-12-15T14:00:00",
                TimeZone = "Pacific Standard Time"
            },
            End = new DateTimeTimeZone
            {
                DateTime = "2024-12-15T15:00:00",
                TimeZone = "Pacific Standard Time"
            },
            Location = new Location
            {
                DisplayName = "Conference Room A"
            },
            Attendees = new List<Attendee>
            {
                new Attendee
                {
                    EmailAddress = new EmailAddress
                    {
                        Address = "attendee@example.com",
                        Name = "Attendee Name"
                    },
                    Type = AttendeeType.Required
                }
            }
        };

        var createdEvent = await _graphClient.Me.Events.PostAsync(newEvent);
        Console.WriteLine($"Event created: {createdEvent?.Id}");
    }
}

// =============================================================================
// 7. OneDrive / Files Operations
// =============================================================================

public class FilesExamples
{
    private readonly GraphServiceClient _graphClient;

    public FilesExamples(GraphServiceClient graphClient)
    {
        _graphClient = graphClient;
    }

    // List files in root folder
    public async Task ListRootFilesAsync()
    {
        var children = await _graphClient.Me.Drive.Root.Children.GetAsync();

        if (children?.Value != null)
        {
            foreach (var item in children.Value)
            {
                string type = item.Folder != null ? "Folder" : "File";
                Console.WriteLine($"[{type}] {item.Name} ({item.Size} bytes)");
            }
        }
    }
}
