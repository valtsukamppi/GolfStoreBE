using GolfStore.Models; // Mallitiedot (esim. User, GolfStoreContext)
using Microsoft.AspNetCore.Authorization; // Käyttöoikeusattribuutit ([AllowAnonymous], [Authorize])
using Microsoft.AspNetCore.Http; // HTTP-kontekstiin liittyvät toiminnot
using Microsoft.AspNetCore.Mvc; // API-kontrollerin perustoiminnot ([ApiController], ControllerBase, ActionResult)
using Microsoft.EntityFrameworkCore; // Entity Framework Core -toiminnot (esim. Include)
using System.Security.Claims; // Käyttäjän tunnistetiedot (Claims)
using System.Linq; // LINQ-kyselyt (FirstOrDefault, AsEnumerable, foreach)
using System; // Poikkeusten (Exception) käsittelyyn

namespace GolfStore.Controllers
{

    [Route("api/[controller]")] // Määrittelee reitin: /api/Users
    [ApiController] // Määrittää luokan API-kontrolleriksi
    public class UsersController : ControllerBase
    {
        private readonly GolfStoreContext db; // Tietokantakonteksti

        // Konstruktori, joka ottaa vastaan tietokantakontekstin (Dependency Injection)
        public UsersController(GolfStoreContext dbparametri)
        {
            db = dbparametri; // Asetetaan tietokantakonteksti
        }

        // ==========================================
        // GET: api/Users
        // Hakee kaikki käyttäjät. Piilottaa salasanat.
        // ==========================================
        [HttpGet]
        public ActionResult GetAll()
        {
            var users = db.Users; // Haetaan kaikki käyttäjät

            // Kiertää kaikkien käyttäjien läpi ja nollaa salasanakentän turvallisuussyistä.
            foreach (var user in users)
            {
                user.Password = null;
            }
            return Ok(users); // Palauttaa 200 OK ja käyttäjälistan
        }

        // ==========================================
        // POST: api/Users
        // Uuden käyttäjän rekisteröinti
        // ==========================================
        [HttpPost]
        [AllowAnonymous] // Kuka tahansa voi rekisteröityä (ei vaadi autentikointia)
        public ActionResult AddNew([FromBody] User u) // Ottaa käyttäjän tiedot pyynnön rungosta
        {
            try
            {
                // Voit lisätä tähän logiikan salasanan hashaukseen
                // Esim. u.Password = HashSalasana(u.Password);

                db.Users.Add(u); // Lisätään uusi käyttäjä kontekstiin
                db.SaveChanges(); // Tallennetaan muutokset tietokantaan
                return Ok($"Käyttäjä '{u.UserName}' rekisteröity onnistuneesti."); // Palautetaan onnistumisviesti
            }
            catch (Exception ex)
            {
                // Palautetaan 400 Bad Request virheen sattuessa
                return BadRequest($"Rekisteröinti epäonnistui: {ex.InnerException?.Message ?? ex.Message}");
            }
        }

        // ==========================================
        // GET: api/Users/{id}
        // Hakee yksittäisen käyttäjän tiedot ID:n perusteella
        // ==========================================
        [HttpGet("{id}")]
        public ActionResult GetOne(int id)
        {
            try
            {
                var user = db.Users
                  .Include(u => u.Addresses) // Ladataan osoitteet Eager Loadingilla
                            .FirstOrDefault(u => u.UserId == id); // Etsitään käyttäjä ID:n perusteella

                if (user == null)
                {
                    return NotFound($"Käyttäjää id:llä {id} ei löydy."); // Palauttaa 404
                }

                user.Password = null; // Piilotetaan salasana vastauksesta

                // Haetaan oletusosoite, jos sellainen on (isDefault = true)
                var defaultAddress = user.Addresses.FirstOrDefault(a => a.IsDefault);

                // Palautetaan käyttäjätiedot ja oletusosoite anonyymina objektina
                return Ok(new
                {
                    user.UserId,
                    user.FirstName,
                    user.LastName,
                    user.Email,
                    user.PhoneNumber,
                    user.UserName,
                    user.AccesslevelId,
                    // Sisällytetään oletusosoite, jos se löytyi
                    DefaultAddress = defaultAddress != null ? new
                    {
                        defaultAddress.StreetAddress,
                        defaultAddress.City,
                        defaultAddress.PostalCode,
                        defaultAddress.Country
                    } : null // Jos oletusosoitetta ei ole, palautetaan null
                });
            }
            catch (Exception ex)
            {
                return BadRequest($"Virhe: {ex.Message}");
            }
        }


        // ==========================================
        // DELETE: api/Users/{id}
        // Käyttäjän poistaminen
        // ==========================================
        [HttpDelete("{id}")]
        public ActionResult DeleteUser(int id)
        {
            try
            {
                var user = db.Users.Find(id); // Etsitään käyttäjä
                if (user == null)
                {
                    return NotFound($"Käyttäjää id:llä {id} ei löytynyt."); // Palauttaa 404
                }

                db.Users.Remove(user); // Poistetaan käyttäjä kontekstista
                db.SaveChanges(); // Tallennetaan poisto
                return Ok($"Käyttäjä {user.FirstName} poistettiin onnistuneesti."); // Palauttaa onnistumisviestin
            }
            catch (Exception ex)
            {
                return BadRequest($"Poistaminen epäonnistui: {ex.Message}"); // Palauttaa virheen
            }
        }

        // ==========================================
        // PUT: api/Users/{id}
        // Käyttäjän tietojen muokkaaminen
        // ==========================================
        [HttpPut("{id}")]
        public ActionResult UpdateUser(int id, [FromBody] User updatedUser) // id on URL-reitistä, updatedUser pyynnön rungosta
        {
            try
            {
                var user = db.Users.Find(id); // Etsitään olemassa oleva käyttäjä
                if (user == null)
                {
                    return NotFound("Käyttäjää ei löytynyt.");
                }

                // Varmista, että pyytäjä on itse käyttäjä tai ylläpitäjä
                // Tarkistetaan, vastaako käyttäjän ID päivitettävän käyttäjän ID:tä TAI onko käyttäjä Admin-roolissa.
                if (User.FindFirst(ClaimTypes.NameIdentifier)?.Value != id.ToString() && !User.IsInRole("Admin"))
                {
                    return Forbid(); // Palauttaa 403 Forbidden, jos oikeudet puuttuvat
                }

                // Päivitetään vain sallitut kentät pyynnön tiedoilla
                user.FirstName = updatedUser.FirstName;
                user.LastName = updatedUser.LastName;
                user.Email = updatedUser.Email;
                user.PhoneNumber = updatedUser.PhoneNumber;
                user.UserName = updatedUser.UserName;

                // Salasanan päivitys vain jos uusi salasana on annettu
                if (!string.IsNullOrEmpty(updatedUser.Password))
                {
                    // Tässä tulisi käyttää salasana-hashing-funktiota
                    // user.Password = HashSalasana(updatedUser.Password);
                    user.Password = updatedUser.Password; // VAROITUS: Käytä hashausta
                }

                // Adminin oikeudet käyttäjäroolin muokkaamiseen
                // Vain Admin voi päivittää AccesslevelId:n.
                if (User.IsInRole("Admin"))
                {
                    user.AccesslevelId = updatedUser.AccesslevelId;
                }

                db.SaveChanges(); // Tallennetaan muutokset
                return Ok($"Käyttäjän '{user.UserName}' tiedot on päivitetty."); // Palauttaa onnistumisviestin
            }
            catch (Exception ex)
            {
                return BadRequest($"Päivitys epäonnistui: {ex.Message}"); // Palauttaa virheen
            }
        }

        // ==========================================
        // PUT: api/Users/{id}/password
        // Salasanan päivittäminen erillisellä päätepisteellä
        // ==========================================
        [HttpPut("{id}/password")]
        public ActionResult UpdatePassword(int id, [FromBody] User updatePassword) // Ottaa vastaan uuden salasanan sisältävän User-objektin
        {
            var user = db.Users.Find(id); // Etsitään käyttäjä
            if (user == null) return NotFound(); // Palauttaa 404, jos käyttäjää ei löydy

            // Huomaa: Tässä puuttuu valtuutustarkistus, joka pitäisi lisätä.

            // Päivitetään vain salasana, jos se on annettu
            if (!string.IsNullOrEmpty(updatePassword.Password))
                // Tässä oletetaan, että salasana on jo hashattu ennen tallennusta.
                user.Password = updatePassword.Password; // Tallennetaan sellaisenaan (hashattu frontendissä)

            db.SaveChanges(); // Tallennetaan muutos
            return Ok("Käyttäjä päivitetty onnistuneesti."); // Palauttaa onnistumisviestin
        }
    }
}
