using GolfStore.Models; // Sisältää Credentials- ja mahdollisesti User/LoginResult-mallit
using GolfStore.Services.Interfaces; // Tunnistuspalvelun rajapinta (esim. IAuthenticateService)
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography; // Tarvitaan MD5-hashaukseen
using System.Text; // Tarvitaan merkkijonon muuttamiseen tavutaulukoksi

namespace GolfStore.Controllers
{
    [Route("api/[controller]")] // Määrittelee reitin: /api/authentication
    [ApiController]
    public class AuthenticationController : ControllerBase
    {
        // Yksityinen kenttä tunnistuslogiikan sisältävälle palvelulle
        private readonly IAuthenticateService _authenticateService;

        // Konstruktori: Injektoi IAuthenticateService-palvelun
        public AuthenticationController(IAuthenticateService authenticateService)
        {
            _authenticateService = authenticateService;
        }

        // =======================
        // POST: api/authentication
        // Tunnistautumispiste (sisäänkirjautuminen).
        // Ottaa vastaan käyttäjätunnukset (Credentials) pyynnön rungosta.
        // =======================
        [HttpPost]
        public ActionResult Post([FromBody] Credentials tunnukse)
        {
            // 1. Yritetään tunnistautumista suoraan annetulla salasanalla (olettaen, että se on selväkielinen tai jo hashattu)
            var loggedUser = _authenticateService.Authenticate(tunnukse.Username, tunnukse.Password);

            if (loggedUser == null)
            {
                // 2. Jos tunnistautuminen epäonnistui, kokeillaan MD5-hashattua versiota
                // Tämä logiikka sallii käyttäjän kirjautua sisään, vaikka hänen selväkielinen salasanansa
                // olisi tallennettu MD5-muodossa tietokantaan. (Huom: MD5 on heikko, ja SHA256 olisi suositeltavampi)

                var md5Password = CreateMd5(tunnukse.Password);
                loggedUser = _authenticateService.Authenticate(tunnukse.Username, md5Password);
            }

            if (loggedUser == null)
                // Tunnistautuminen epäonnistui molemmilla tavoilla
                return BadRequest(new { message = "Käyttäjätunnus tai salasana on virheellinen" }); // Palauttaa 400 Bad Request

            // Tunnistautuminen onnistui. Palauttaa käyttäjätiedot (esim. nimen ja JWT-tokenin)
            return Ok(loggedUser); // Palauttaa 200 OK
        }

        // =======================
        // Yksityinen apumetodi: Luo MD5-hashin annetusta merkkijonosta
        // =======================
        private string CreateMd5(string input)
        {
            using (var md5 = MD5.Create()) // Luodaan MD5-hashausolio
            {
                // Muutetaan syötemerkkijono UTF8-tavutaulukoksi
                var inputBytes = Encoding.UTF8.GetBytes(input);

                // Lasketaan MD5-hash
                var hashBytes = md5.ComputeHash(inputBytes);

                // Muutetaan tavutaulukko heksadesimaalimuotoiseksi merkkijonoksi
                var sb = new StringBuilder();
                foreach (var b in hashBytes)
                    sb.Append(b.ToString("x2")); // "x2" varmistaa 2-merkkisen heksadesimaalimuodon (pienillä kirjaimilla)

                return sb.ToString(); // Palautetaan valmis MD5-hash-merkkijono
            }
        }
    }
}
