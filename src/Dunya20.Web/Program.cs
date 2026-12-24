using System.Threading.RateLimiting;
using Dunya20.Veri;
using Dunya20.Web;
using Dunya20.Web.Uclar;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var b = WebApplication.CreateBuilder(args);
var uretim = b.Environment.IsProduction();
b.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false);   // yerel sırlar (Google anahtarı vb.); .gitignore'da, depoya girmez
if (uretim && Dunya20.Web.UretimKontrolu.Hatalar(b.Configuration) is { Count: > 0 } kotu)
    throw new InvalidOperationException("Yayın ayarları güvenli değil: " + string.Join(" | ", kotu));

b.Services.AddDbContext<DunyaDb>(o => o.UseNpgsql(b.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException("ConnectionStrings:Postgres ayarlanmadı.")));

b.Services.AddResponseCompression(o =>
{
    o.EnableForHttps = true;
    o.MimeTypes = Microsoft.AspNetCore.ResponseCompression.ResponseCompressionDefaults.MimeTypes.Concat(["model/gltf-binary", "model/gltf+json", "image/svg+xml", "application/octet-stream", "font/woff", "font/woff2"]);
});
b.Services.Configure<Microsoft.AspNetCore.ResponseCompression.BrotliCompressionProviderOptions>(o => o.Level = System.IO.Compression.CompressionLevel.Fastest);
b.Services.AddDataProtection().SetApplicationName("Dunya20").PersistKeysToDbContext<DunyaDb>();

b.Services.AddIdentityCore<Kullanici>(o =>
{
    o.Password.RequiredLength = 10;
    o.Password.RequireDigit = o.Password.RequireLowercase = o.Password.RequireUppercase = o.Password.RequireNonAlphanumeric = false;
    o.Lockout.AllowedForNewUsers = true;
    o.Lockout.MaxFailedAccessAttempts = 5;
    o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    o.User.RequireUniqueEmail = true;
    o.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyz0123456789_.";
}).AddEntityFrameworkStores<DunyaDb>().AddSignInManager().AddDefaultTokenProviders();

b.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies(o =>
    o.ApplicationCookie!.Configure(c =>
    {
        c.Cookie.HttpOnly = true;
        c.Cookie.SameSite = SameSiteMode.Lax;
        c.Cookie.SecurePolicy = uretim ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
        c.ExpireTimeSpan = TimeSpan.FromDays(30);
        c.Events.OnValidatePrincipal = async x =>                                   // tek oturum: çerezdeki oturum kimliği hesabın güncel oturum kimliğiyle eşleşmeli
        {
            await SecurityStampValidator.ValidatePrincipalAsync(x);                 // önce Identity'nin güvenlik damgası denetimi
            if (x.Principal is null) return;
            var gecerli = Guid.TryParse(x.Principal.FindFirstValue("oturum"), out var oturum) && Guid.TryParse(x.Principal.FindFirstValue(ClaimTypes.NameIdentifier), out var kim)
                && await x.HttpContext.RequestServices.GetRequiredService<DunyaDb>().Users.AsNoTracking().AnyAsync(u => u.Id == kim && u.OturumId == oturum);
            if (!gecerli) { x.RejectPrincipal(); await x.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme); }
        };
        c.Events.OnRedirectToLogin = x => { x.Response.StatusCode = 401; return Task.CompletedTask; };
        c.Events.OnRedirectToAccessDenied = x => { x.Response.StatusCode = 403; return Task.CompletedTask; };
    }));
b.Services.Configure<SecurityStampValidatorOptions>(o =>
{
    o.ValidationInterval = TimeSpan.Zero;
    o.OnRefreshingPrincipal = x =>                                              // kimlik her istekte yeniden kurulur; tek oturum kimliği yeni kimliğe taşınır
    {
        if (x.CurrentPrincipal?.FindFirst("oturum") is { } talep) x.NewPrincipal?.Identities.First().AddClaim(new Claim("oturum", talep.Value));
        return Task.CompletedTask;
    };
});
b.Services.AddSingleton<Dunya20.Web.Uclar.YoneticiListesi>();
b.Services.AddAuthorizationBuilder().AddPolicy("Yonetici", p => p.RequireAuthenticatedUser().AddRequirements(new Dunya20.Web.YoneticiGereksinimi()));
b.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, Dunya20.Web.YoneticiYetkisi>();

b.Services.AddScoped<Dunya20.Oyun.OdaKurallari>();
b.Services.AddScoped<Dunya20.Oyun.SohbetKurallari>();
b.Services.AddScoped<Dunya20.Oyun.BinaOylamaKurallari>();
b.Services.AddScoped<Dunya20.Oyun.KoyKurallari>();
b.Services.AddScoped<Dunya20.Oyun.YoneticiKurallari>();
b.Services.AddScoped<Dunya20.Oyun.DiplomasiKurallari>();
b.Services.AddScoped<Dunya20.Oyun.SecimKurallari>();
b.Services.AddSingleton<Dunya20.Oyun.AnlikOturumlari>();
b.Services.AddSingleton<Dunya20.Oyun.IstekDeposu>();
b.Services.AddScoped<Dunya20.Oyun.YardimKurallari>();
b.Services.AddScoped<Dunya20.Oyun.AnlikGorevKurallari>();
b.Services.AddSingleton(TimeProvider.System);
b.Services.AddSingleton<Dunya20.Oyun.IRastgele, Dunya20.Oyun.SistemRastgele>();
b.Services.AddSingleton<SohbetBaglantilari>();
b.Services.AddSignalR();
if (!string.IsNullOrEmpty(b.Configuration["Eposta:Sunucu"])) b.Services.AddSingleton<Dunya20.Web.IEpostaGondericisi, Dunya20.Web.SmtpEposta>();
else b.Services.AddSingleton<Dunya20.Web.IEpostaGondericisi, Dunya20.Web.DosyaEposta>();
b.Services.AddSingleton<ISesYonetimi, LiveKitSes>();
b.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    static string Ip(HttpContext c) => c.Connection.RemoteIpAddress?.ToString() ?? "yerel";
    var kayit = b.Configuration.GetValue("HizSiniri:KayitSaatlik", 5);
    var kimlik = b.Configuration.GetValue("HizSiniri:KimlikDakika", 20);
    o.AddPolicy("kayit", c => RateLimitPartition.GetFixedWindowLimiter(Ip(c), _ => new() { PermitLimit = kayit, Window = TimeSpan.FromHours(1) }));
    var api = b.Configuration.GetValue("HizSiniri:ApiDakika", 240);
    o.AddPolicy("api", c => RateLimitPartition.GetFixedWindowLimiter(c.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? Ip(c), _ => new() { PermitLimit = api, Window = TimeSpan.FromMinutes(1) }));
    o.AddPolicy("kimlik", c => RateLimitPartition.GetFixedWindowLimiter(Ip(c), _ => new() { PermitLimit = kimlik, Window = TimeSpan.FromMinutes(1) }));
});

var app = b.Build();

// Proxy arkasında (Render) gerçek istemci IP'si için; yalnızca ayar açıkça açılırsa güvenilir.
if (b.Configuration.GetValue("GuvenilirProxy", uretim))   // Render gibi proxy arkasında gerçek IP için; yayında varsayılan açık
{
    var fh = new ForwardedHeadersOptions { ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto, ForwardLimit = 1 };
    fh.KnownNetworks.Clear(); fh.KnownProxies.Clear();
    app.UseForwardedHeaders(fh);
}

// Tarayıcının bağlanabileceği yerler: kendimiz ve (varsa) ses sunucusu.
var sesUrl = b.Configuration["LiveKit:Url"];
var baglanti = "'self'" + (Uri.TryCreate(sesUrl, UriKind.Absolute, out var su)
    ? $" {su.Scheme}://{su.Authority} {(su.Scheme == "wss" ? "https" : "http")}://{su.Authority}" : "") + " blob:";
var csp = $"default-src 'self'; connect-src {baglanti}; img-src 'self' data: blob:; style-src 'self' 'unsafe-inline'; object-src 'none'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'";

if (b.Configuration.GetValue("Migrasyon", true))
    using (var kapsam = app.Services.CreateScope()) kapsam.ServiceProvider.GetRequiredService<DunyaDb>().Database.Migrate();

// Ayarlanan yönetici hesapları yoksa oluşturulur (şifre yalnızca ortam değişkeninden/gizli ayardan gelir, koda yazılmaz).
if (!string.IsNullOrEmpty(b.Configuration["Yonetici:Sifre"]))
    using (var kapsam = app.Services.CreateScope())
    {
        var um = kapsam.ServiceProvider.GetRequiredService<UserManager<Kullanici>>();
        var db = kapsam.ServiceProvider.GetRequiredService<DunyaDb>();
        foreach (var ad in kapsam.ServiceProvider.GetRequiredService<Dunya20.Web.Uclar.YoneticiListesi>().Adlar)
        {
            if (await um.FindByNameAsync(ad) is not null) continue;
            var k = new Kullanici { UserName = ad, YasOnay = true, Email = b.Configuration[$"Yonetici:Eposta"] is { Length: > 0 } ye && ye.Contains('@') ? ye : ad + "@yonetici.yerel", EmailConfirmed = true };
            if (!(await um.CreateAsync(k, b.Configuration["Yonetici:Sifre"]!)).Succeeded) continue;
            db.Oyuncular.Add(new Oyuncu { Id = k.Id });
            await db.SaveChangesAsync();
        }
    }

if (uretim) app.UseHsts();

app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    h["Content-Security-Policy"] = csp;
    h["X-Content-Type-Options"] = "nosniff";
    h["X-Frame-Options"] = "DENY";
    h["Referrer-Policy"] = "strict-origin-when-cross-origin";
    h["Permissions-Policy"] = "camera=(), geolocation=(), microphone=(self)";
    h["Cross-Origin-Opener-Policy"] = "same-origin";
    await next();
});

// İstek gövdesi sınırı: bu oyunda hiçbir istek 64 KB'tan büyük olmaz.
app.Use(async (ctx, next) =>
{
    if (ctx.Request.ContentLength > 64 * 1024) { ctx.Response.StatusCode = 413; return; }
    if (ctx.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } f) f.MaxRequestBodySize = 64 * 1024;
    await next();
});

// Sahte istek (CSRF) önlemi: çerezli istekler yalnızca kendi sitemizden gelebilir.
app.Use(async (ctx, next) =>
{
    if (!HttpMethods.IsGet(ctx.Request.Method) && !HttpMethods.IsHead(ctx.Request.Method) && !HttpMethods.IsOptions(ctx.Request.Method))
    {
        var origin = ctx.Request.Headers.Origin.ToString();
        if (origin != "" && !(Uri.TryCreate(origin, UriKind.Absolute, out var u) && u.Authority == ctx.Request.Host.Value))
        {
            ctx.Response.StatusCode = 403;
            return;
        }
    }
    await next();
});
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseResponseCompression();                                                  // metin, betik ve 3B model dosyaları sıkıştırılarak gider (telefonda ilk açılış hızlanır)
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = Dunya20.Web.StatikDosyalar.Saglayici,
    OnPrepareResponse = x =>
    {
        var yol = x.Context.Request.Path;
        x.Context.Response.Headers.CacheControl = yol.StartsWithSegments("/assets") ? "public,max-age=31536000,immutable"                      // adı içeriğe bağlı dosyalar: bir yıl
            : yol.StartsWithSegments("/modeller") || yol.StartsWithSegments("/dunya") || yol.StartsWithSegments("/gorsel") ? "public,max-age=604800"   // modeller ve dokular: bir hafta
            : "no-cache";                                                                                                                              // index.html: her seferinde yeni sürüm kontrolü
    },
});

HesapUclari.Ekle(app);
OdaUclari.Ekle(app);
KoyUclari.Ekle(app);
YoneticiUclari.Ekle(app);
EpostaUclari.Ekle(app);
app.MapHub<OdaHub>("/hub/oda");
// tek sayfa uygulaması: bilinmeyen sayfa adresleri (/giris, /oda, yenileme, kısayol) "Not Found" yerine ana sayfayı açar; API ve dosya adresleri 404 kalır
app.MapFallback(async ctx =>
{
    var yol = ctx.Request.Path;
    if (yol == "/favicon.ico") { ctx.Response.StatusCode = StatusCodes.Status204NoContent; return; }
    var index = app.Environment.WebRootFileProvider.GetFileInfo("index.html");
    if (yol.StartsWithSegments("/api") || yol.StartsWithSegments("/hub") || Path.HasExtension(yol) || !index.Exists) { ctx.Response.StatusCode = StatusCodes.Status404NotFound; return; }
    ctx.Response.ContentType = "text/html; charset=utf-8";
    await ctx.Response.SendFileAsync(index);
});
app.Run();

namespace Dunya20.Web
{
    public sealed class YoneticiGereksinimi : Microsoft.AspNetCore.Authorization.IAuthorizationRequirement { }
    public sealed class YoneticiYetkisi(Dunya20.Web.Uclar.YoneticiListesi liste) : Microsoft.AspNetCore.Authorization.AuthorizationHandler<YoneticiGereksinimi>
    {
        protected override Task HandleRequirementAsync(Microsoft.AspNetCore.Authorization.AuthorizationHandlerContext c, YoneticiGereksinimi r)
        { if (liste.Mi(c.User.Identity?.Name)) c.Succeed(r); return Task.CompletedTask; }
    }
}

public partial class Program { }
