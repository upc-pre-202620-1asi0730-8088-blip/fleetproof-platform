using Microsoft.OpenApi;
using System.Text.Json.Nodes;

namespace FleetProof.Shared;

internal static class OpenApiDocumentation
{
    internal static Task Enrich(OpenApiDocument document, CancellationToken ct)
    {
        // Resolve against the documentation origin, preserving HTTPS behind Render.
        document.Servers = [new OpenApiServer { Url = "/" }];
        document.Info.Version = "2.0.0";
        document.Info.Title = "FleetProof REST API";
        document.Info.Description = "Account-scoped vehicle and fleet services. Payments and vehicle report sources are simulated. Authentication returns an opaque Bearer token, not a JWT. All timestamps are UTC.";
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http, Scheme = "bearer",
            Description = "Paste only the token returned by POST /api/v1/authentication/sign-in."
        };
        foreach (var (path, item) in document.Paths)
        foreach (var (method, operation) in item.Operations ?? [])
        {
            var verb = method.ToString().ToUpperInvariant();
            var resource = path.Split('/').Skip(3).FirstOrDefault() ?? "service";
            operation.OperationId ??= verb.ToLowerInvariant() + "_" + path.Replace("/api/v1/", "").Replace('/', '_').Replace("{", "").Replace("}", "");
            operation.Summary ??= Summary(verb, path, resource);
            operation.Description ??= Description(verb, path);
            var isPublic = path.EndsWith("/health") || path.Contains("/authentication/");
            if (!isPublic)
            {
                operation.Security = [new OpenApiSecurityRequirement
                { [new OpenApiSecuritySchemeReference("Bearer", document)] = [] }];
                operation.Responses ??= new OpenApiResponses();
                operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Missing, expired or revoked account session." });
            }
            if (path.Contains("{id}"))
                operation.Responses?.TryAdd("404", new OpenApiResponse { Description = "The resource does not exist or belongs to another account." });
            if (path.EndsWith("/checks"))
                operation.Description = "Returns at most the 50 most recent checks of a monitoring owned by the current account, ordered by checkedAt descending, then id descending. An existing monitoring with no checks returns an empty array. Reading history does not require an active plan.";
            ApplyExamples(document, operation, verb, path);
            if (path.Contains("/authentication/"))
                operation.Responses?.TryAdd("429", new OpenApiResponse { Description = "Authentication rate limit exceeded; retry after the fixed window." });
        }
        return Task.CompletedTask;
    }

    private static void ApplyExamples(OpenApiDocument document, OpenApiOperation operation, string verb, string path)
    {
        var assembly = typeof(OpenApiDocumentation).Assembly;
        var resource = assembly.GetManifestResourceNames().SingleOrDefault(name => name.EndsWith(".docs.api-contract-examples.json", StringComparison.Ordinal));
        if (resource is null) return;
        using var stream = assembly.GetManifestResourceStream(resource)!;
        var examples = JsonNode.Parse(stream)?["examples"]?.AsArray();
        foreach (var example in examples ?? [])
        {
            if (example?["route"]?.GetValue<string>() != path || example["method"]?.GetValue<string>() != verb) continue;
            var status = example["status"]!.GetValue<int>().ToString(System.Globalization.CultureInfo.InvariantCulture);
            operation.Responses ??= new OpenApiResponses();
            if (!operation.Responses.TryGetValue(status, out var response))
            {
                response = new OpenApiResponse { Description = "Recorded local test response: HTTP " + status };
                operation.Responses[status] = response;
            }
            if (response is OpenApiResponse mutable && example["response"] is JsonNode body)
            {
                mutable.Content ??= new Dictionary<string, OpenApiMediaType>();
                if (!mutable.Content.TryGetValue("application/json", out var media))
                    mutable.Content["application/json"] = media = new OpenApiMediaType();
                media.Example = body.DeepClone();
            }
            if (example["status"]!.GetValue<int>() < 300 && example["request"] is JsonNode request)
                foreach (var media in operation.RequestBody?.Content?.Values ?? []) media.Example = request.DeepClone();
        }
    }

    private static string Summary(string verb, string path, string resource) => path switch
    {
        "/api/v1/health" => "Check API and database availability",
        "/api/v1/authentication/sign-up" => "Register an account",
        "/api/v1/authentication/sign-in" => "Sign in and obtain a Bearer token",
        "/api/v1/account" when verb == "GET" => "Read the current account",
        "/api/v1/account" when verb == "PATCH" => "Update username or password",
        "/api/v1/account" => "Delete the current account and its data",
        _ when path.EndsWith("/checks") => "Read monitoring check history",
        _ => (verb switch { "GET" => "Read", "POST" => "Create", "PUT" => "Update", _ => verb }) + " " + resource
    };

    private static string Description(string verb, string path)
    {
        if (path.EndsWith("/health")) return "Returns 200 when PostgreSQL is reachable; 503 otherwise. Does not disclose connection details.";
        if (path.EndsWith("/sign-up")) return "Creates an account from username and password. It does not sign the user in. Duplicate usernames return 409 and invalid credentials return 400.";
        if (path.EndsWith("/sign-in")) return "Valid credentials return account id, username, role and token. Invalid credentials return 401. The Bearer token expires after one hour.";
        if (path.EndsWith("/account") && verb == "DELETE") return "Deletes the authenticated account and its related data. Its existing sessions are no longer valid. This operation is destructive.";
        if (path.EndsWith("/account") && verb == "PATCH") return "Updates the authenticated account. A password change requires currentPassword and revokes previous sessions. Use the returned signInRequired flag.";
        if (path.Contains("/monitorings") && verb != "GET") return "Manages a monitoring for an owned vehicle. New checkedAt instants append history; repeated instants are idempotent and older instants return 409. Checks compare stored local vehicle snapshots, not live third-party sources.";
        if (path.EndsWith("/alerts") && verb == "POST") return "Records an alert when the current owned vehicle differs from its monitoring snapshot; no differences return 409. The server computes the changes.";
        if (path.Contains("/reports")) return "Reads or writes reports for the authenticated account. Sources, findings and payment confirmation are simulated; this is not an official vehicle certificate.";
        if (path.Contains("/subscriptions")) return "Account-scoped subscriptions with weekly, monthly or annual plans. Payment states represent a simulation, not a payment-gateway charge.";
        if ((path.EndsWith("/fleets") || path.EndsWith("/assignments")) && verb == "POST") return "Creates a resource for the authenticated account. An active fleet plan is required; otherwise 403. Referenced vehicles and fleets must belong to the same account.";
        return "Operates only on resources owned by the authenticated account. Client-supplied account identifiers do not override server-side ownership.";
    }
}
