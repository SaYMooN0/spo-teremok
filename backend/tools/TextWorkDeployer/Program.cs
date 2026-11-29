using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Teremok.SharedCore.work;

if (args.Length == 1 && args[0] is "--help" or "-h") {
    Usage();
    return 0;
}
var options = Parse(args);
if (options is null) {
    Usage();
    return 2;
}

WorkImportDocument? document;
try {
    await using var file = File.OpenRead(options.File);
    document = await JsonSerializer.DeserializeAsync<WorkImportDocument>(file, WorkJson.Options);
}
catch (JsonException) {
    Console.Error.WriteLine("The file must contain a valid JSON work document.");
    return 2;
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) {
    Console.Error.WriteLine("Unable to read the work file.");
    return 2;
}

if (document is null) {
    Console.Error.WriteLine("The JSON work document is required.");
    return 2;
}
if (document.Validate().IsErr(out var validation)) {
    foreach (var error in validation.Flatten()) { Console.Error.WriteLine($"{error.Field}: {error.Code}"); }
    return 2;
}
if (options.ValidateOnly) {
    Console.WriteLine("Work document is valid.");
    return 0;
}

var password = Environment.GetEnvironmentVariable("TEXT_WORK_DEPLOYER_PASSWORD");
if (string.IsNullOrEmpty(password) && !Console.IsInputRedirected) { password = ReadPassword(); }
if (string.IsNullOrEmpty(password)) {
    Console.Error.WriteLine("Enter a password in a terminal or set TEXT_WORK_DEPLOYER_PASSWORD.");
    return 2;
}

using var client = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false }) {
    BaseAddress = options.BaseUrl,
    Timeout = TimeSpan.FromSeconds(30)
};
try {
    var loginUrl = new Uri(options.AuthUrl!, "/api/v1/auth/login");
    using var login = await client.PostAsJsonAsync(loginUrl, new { options.Email, Password = password });
    if (!login.IsSuccessStatusCode) { return await PrintErrors("Login", login); }
    var tokens = await login.Content.ReadFromJsonAsync<LoginResponse>();
    if (tokens is null || string.IsNullOrWhiteSpace(tokens.AccessToken)) {
        Console.Error.WriteLine("The login response did not include an access token.");
        return 1;
    }

    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
    using var imported = await client.PostAsJsonAsync("/api/v1/admin/works/import", document, WorkJson.Options);
    if (!imported.IsSuccessStatusCode) { return await PrintErrors("Import", imported); }
    var result = await imported.Content.ReadFromJsonAsync<ImportResponse>();
    if (result?.Work is null || result.Work.Id == Guid.Empty || result.Changed is null) {
        Console.Error.WriteLine("Invalid import response.");
        return 1;
    }

    Console.WriteLine(result.Changed.Value ? $"Draft saved: {result.Work.Id}" : $"Draft already current: {result.Work.Id}");
    return 0;
}
catch (Exception ex) when (ex is HttpRequestException or IOException or JsonException or TaskCanceledException or FormatException) {
    Console.Error.WriteLine("The API request failed or returned an invalid response.");
    return 1;
}

static void Usage() {
    Console.WriteLine("TextWorkDeployer --file work.json [--validate-only | --email EMAIL [--base-url URL] [--auth-url URL]]");
    Console.WriteLine("With no --base-url, use CATALOG_API_URL and AUTH_API_URL.");
    Console.WriteLine("Password from a hidden prompt or TEXT_WORK_DEPLOYER_PASSWORD. Publication is a separate admin action.");
}

static Options? Parse(string[] args) {
    var values = new Dictionary<string, string>(StringComparer.Ordinal);
    var validateOnly = false;
    for (var i = 0; i < args.Length; i++) {
        var key = args[i];
        if (key == "--validate-only") {
            if (validateOnly) { return null; }
            validateOnly = true;
            continue;
        }
        if (key is not ("--file" or "--base-url" or "--auth-url" or "--email") || ++i >= args.Length ||
            string.IsNullOrWhiteSpace(args[i]) || args[i].StartsWith("--", StringComparison.Ordinal) ||
            !values.TryAdd(key, args[i])) {
            return null;
        }
    }

    if (!values.TryGetValue("--file", out var file)) { return null; }
    if (validateOnly) { return new Options(file, ValidateOnly: true, null, null, null); }
    values.TryGetValue("--base-url", out var sharedAddress);
    values.TryGetValue("--auth-url", out var authOverride);
    var catalogAddress = sharedAddress ?? Environment.GetEnvironmentVariable("CATALOG_API_URL");
    var authAddress = authOverride ?? sharedAddress ?? Environment.GetEnvironmentVariable("AUTH_API_URL");
    if (ParseUrl(catalogAddress) is not { } catalogUrl || ParseUrl(authAddress) is not { } authUrl ||
        !values.TryGetValue("--email", out var email)) {
        return null;
    }
    return new Options(file, ValidateOnly: false, catalogUrl, authUrl, email);
}

static Uri? ParseUrl(string? address) =>
    Uri.TryCreate(address, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" &&
        uri.UserInfo.Length == 0 && uri.AbsolutePath == "/" && uri.Query.Length == 0 && uri.Fragment.Length == 0
        ? uri : null;

static string ReadPassword() {
    var password = new List<char>();
    Console.Error.Write("Password: ");
    while (true) {
        var key = Console.ReadKey(intercept: true);
        if (key.Key == ConsoleKey.Enter) { break; }
        if (key.Key == ConsoleKey.Backspace && password.Count > 0) { password.RemoveAt(password.Count - 1); }
        if (!char.IsControl(key.KeyChar)) { password.Add(key.KeyChar); }
    }
    Console.Error.WriteLine();
    var result = new string(password.ToArray());
    password.Clear();
    return result;
}

static async Task<int> PrintErrors(string operation, HttpResponseMessage response) {
    Console.Error.WriteLine($"{operation} failed (HTTP {(int)response.StatusCode}).");
    try {
        var result = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        foreach (var error in result?.Errs ?? []) {
            if (error?.Code is not { Length: > 0 and <= 100 } code ||
                !code.All(character => char.IsAsciiLetterOrDigit(character) || character is '.' or '_' or '-')) {
                continue;
            }
            var field = error.Field;
            var safeField = field is { Length: > 0 and <= 128 } &&
                field.All(character => char.IsAsciiLetterOrDigit(character) || character is '.' or '[' or ']');
            Console.Error.WriteLine(safeField ? $"{field}: {code}" : code);
        }
    }
    catch (JsonException) { }
    return response.StatusCode == HttpStatusCode.BadRequest ? 2 : 1;
}

internal sealed record Options(string File, bool ValidateOnly, Uri? BaseUrl, Uri? AuthUrl, string? Email);
internal sealed record LoginResponse(string? AccessToken);
internal sealed record ImportResponse(ImportedWork? Work, bool? Changed);
internal sealed record ImportedWork(Guid Id);
internal sealed record ErrorResponse(ErrorItem?[]? Errs);
internal sealed record ErrorItem(string? Code, string? Field);
