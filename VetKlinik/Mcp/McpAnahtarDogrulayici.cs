using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Mcp
{
    // /mcp ucuna gelen isteklerde "Authorization: Bearer vk_..." basligini kontrol eden kimlik dogrulama.
    // anahtar dogruysa istegi o kullanici (ve rolleri) adina yapilmis sayiyoruz
    public class McpAnahtarDogrulayici : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SemaAdi = "McpAnahtar";

        private readonly VeritabaniContext _db;
        private readonly UserManager<Kullanici> _kullaniciYonetici;

        public McpAnahtarDogrulayici(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            VeritabaniContext db,
            UserManager<Kullanici> kullaniciYonetici)
            : base(options, logger, encoder)
        {
            _db = db;
            _kullaniciYonetici = kullaniciYonetici;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            string? baslik = Request.Headers.Authorization;

            if (string.IsNullOrEmpty(baslik) || !baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                return AuthenticateResult.NoResult();   // anahtar yok -> 401
            }

            string anahtar = baslik.Substring("Bearer ".Length).Trim();
            if (!anahtar.StartsWith("vk_"))
            {
                return AuthenticateResult.Fail("Geçersiz MCP anahtarı.");
            }

            string ozet = McpAnahtari.Ozetle(anahtar);
            var kullanici = await _db.Users.FirstOrDefaultAsync(k => k.McpAnahtarHash == ozet);

            if (kullanici == null)
            {
                return AuthenticateResult.Fail("Geçersiz MCP anahtarı.");
            }

            // kullanicinin kimligi ve rolleri: araclar bunlara gore sadece kendi verisini dondurecek
            var bilgiler = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, kullanici.Id),
                new Claim(ClaimTypes.Name, kullanici.Email ?? kullanici.Id)
            };

            foreach (var rol in await _kullaniciYonetici.GetRolesAsync(kullanici))
            {
                bilgiler.Add(new Claim(ClaimTypes.Role, rol));
            }

            var kimlik = new ClaimsIdentity(bilgiler, Scheme.Name);
            var bilet = new AuthenticationTicket(new ClaimsPrincipal(kimlik), Scheme.Name);
            return AuthenticateResult.Success(bilet);
        }
    }
}
