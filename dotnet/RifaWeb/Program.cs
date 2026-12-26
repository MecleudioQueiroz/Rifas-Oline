using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;

var builder = WebApplication.CreateBuilder(args);

// A senha do vendedor fica em senha.json (fora do Git). Veja senha.exemplo.json.
builder.Configuration.AddJsonFile("senha.json", optional: true, reloadOnChange: true);

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "RifaVendedor";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromDays(30);
        options.SlidingExpiration = true;
        // Chamadas da API nunca devem ser redirecionadas para uma página de login: sempre 401 em JSON.
        options.Events.OnRedirectToLogin = ctx => JsonUnauthorized(ctx);
        options.Events.OnRedirectToAccessDenied = ctx => JsonUnauthorized(ctx);

        static Task JsonUnauthorized(RedirectContext<CookieAuthenticationOptions> ctx)
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            ctx.Response.ContentType = "application/json; charset=utf-8";
            return ctx.Response.WriteAsync("""{"erro":"Faça login como vendedor."}""");
        }
    });
builder.Services.AddAuthorization();

// Guarda a chave de proteção dos cookies em disco, para o login de 30 dias
// sobreviver a um reinício do site (sem isso, toda reinicialização desconectaria o vendedor).
builder.Services
    .AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "Data", "keys")));

var app = builder.Build();

app.UseDefaultFiles();   // "/" -> wwwroot/index.html
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

// ---------- dados: um único arquivo JSON, como o data/rifa.json da versão PHP ----------
var dataDir = Path.Combine(app.Environment.ContentRootPath, "Data");
Directory.CreateDirectory(dataDir);
var dataFile = Path.Combine(dataDir, "rifa.json");
var dataLock = new SemaphoreSlim(1, 1);

int Total() => app.Configuration.GetValue("Rifa:Total", 200);
decimal Valor() => app.Configuration.GetValue("Rifa:Valor", 10m);
string SenhaConfigurada() => app.Configuration["Senha"] ?? "TROCAR-ESTA-SENHA";

bool SenhasIguais(string a, string b)
{
    var ba = Encoding.UTF8.GetBytes(a);
    var bb = Encoding.UTF8.GetBytes(b);
    return ba.Length == bb.Length && CryptographicOperations.FixedTimeEquals(ba, bb);
}

async Task<Dictionary<int, string>> LerSemTravarAsync()
{
    if (!File.Exists(dataFile)) return new();
    var json = await File.ReadAllTextAsync(dataFile);
    if (string.IsNullOrWhiteSpace(json)) return new();
    return JsonSerializer.Deserialize<Dictionary<int, string>>(json) ?? new();
}

async Task<Dictionary<int, string>> LerAsync()
{
    await dataLock.WaitAsync();
    try { return await LerSemTravarAsync(); }
    finally { dataLock.Release(); }
}

// Lê, altera e grava com trava — igual ao flock() da versão PHP, para dois vendedores não se atropelarem.
async Task AlterarAsync(Func<Dictionary<int, string>, Dictionary<int, string>> alterar)
{
    await dataLock.WaitAsync();
    try
    {
        var dados = alterar(await LerSemTravarAsync());
        var ordenado = dados.OrderBy(kv => kv.Key).ToDictionary(kv => kv.Key, kv => kv.Value);
        await File.WriteAllTextAsync(dataFile, JsonSerializer.Serialize(ordenado));
    }
    finally { dataLock.Release(); }
}

// ---------- API ----------

app.MapGet("/api/list", async (HttpContext ctx) =>
{
    var isAdmin = ctx.User.Identity?.IsAuthenticated == true;
    var dados = await LerAsync();
    // Para o comprador, só diz quais números estão vendidos, nunca o nome.
    object vendidos = isAdmin
        ? dados.ToDictionary(kv => kv.Key.ToString(), kv => (object)kv.Value)
        : dados.ToDictionary(kv => kv.Key.ToString(), kv => (object)true);
    return Results.Ok(new { vendedor = isAdmin, total = Total(), valor = Valor(), vendidos });
});

app.MapPost("/api/login", async (HttpContext ctx, LoginBody body) =>
{
    var senha = SenhaConfigurada();
    if (senha == "TROCAR-ESTA-SENHA")
        return Results.Json(new { erro = "Defina a senha no arquivo senha.json." }, statusCode: StatusCodes.Status500InternalServerError);

    if (body.Senha is not null && SenhasIguais(senha, body.Senha))
    {
        var identidade = new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.Name, "vendedor") },
            CookieAuthenticationDefaults.AuthenticationScheme);
        await ctx.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identidade),
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddDays(30) });
        return Results.Ok(new { ok = true });
    }

    await Task.Delay(1000); // dificulta tentativas repetidas de senha
    return Results.Json(new { erro = "Senha incorreta." }, statusCode: StatusCodes.Status401Unauthorized);
});

app.MapPost("/api/logout", async (HttpContext ctx) =>
{
    await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Ok(new { ok = true });
});

app.MapPost("/api/set", async (SetBody body) =>
{
    var total = Total();
    if (body.N < 1 || body.N > total)
        return Results.Json(new { erro = "Número inválido." }, statusCode: StatusCodes.Status400BadRequest);

    var nome = (body.Nome ?? "").Trim();
    if (nome.Length > 60) nome = nome[..60];
    await AlterarAsync(d => { d[body.N] = nome; return d; });
    return Results.Ok(new { ok = true });
}).RequireAuthorization();

app.MapPost("/api/unset", async (UnsetBody body) =>
{
    await AlterarAsync(d => { d.Remove(body.N); return d; });
    return Results.Ok(new { ok = true });
}).RequireAuthorization();

app.MapPost("/api/import", async (ImportBody body) =>
{
    var total = Total();
    var novo = new Dictionary<int, string>();
    foreach (var (chave, valor) in body.Vendidos ?? new())
    {
        if (int.TryParse(chave, out var n) && n >= 1 && n <= total)
        {
            var nome = (valor ?? "").Trim();
            novo[n] = nome.Length > 60 ? nome[..60] : nome;
        }
    }
    await AlterarAsync(_ => novo);
    return Results.Ok(new { ok = true });
}).RequireAuthorization();

app.Run();

record LoginBody(string? Senha);
record SetBody(int N, string? Nome);
record UnsetBody(int N);
record ImportBody(Dictionary<string, string>? Vendidos);
