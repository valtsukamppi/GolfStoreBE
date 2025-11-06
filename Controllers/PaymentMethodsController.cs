using Microsoft.AspNetCore.Authorization; // Tarvitaan käyttöoikeuksien hallintaan (esim. [AllowAnonymous] ja [Authorize]).
using Microsoft.AspNetCore.Http; // Sisältää HTTP-pyyntöihin liittyvät tyypit.
using Microsoft.AspNetCore.Mvc; // Sisältää API-kontrollerin perustoiminnot.
using GolfStore.Models; // Mallit (PaymentMethod, GolfStoreContext jne.)
using System.Linq; // LINQ-kyselyihin (ToList, Any).
using Microsoft.EntityFrameworkCore; // Entity Framework Core -toimintoihin (Include).
using System.Security.Claims; // Käyttäjän tunnistetietojen käsittelyyn.

namespace GolfStore.Controllers
{
    // Määrittelee reitin: /api/PaymentMethods
    [Route("api/[controller]")]
    [ApiController] // Määrittää luokan API-kontrolleriksi.
    public class PaymentMethodsController : ControllerBase
    {
        // Tietokantakonteksti injektoidaan konstruktorin kautta.
        private readonly GolfStoreContext db;

        // Konstruktori: ottaa GolfStoreContext-instanssin käyttöön.
        public PaymentMethodsController(GolfStoreContext dbparametri)
        {
            db = dbparametri; // Asetetaan tietokantakonteksti.
        }

        // ==========================================
        // GET: api/PaymentMethods
        // Hakee kaikki maksutavat
        // ==========================================
        [HttpGet] // Määrittää HTTP GET -päätepisteen.
        [AllowAnonymous] // Sallii anonyymin pääsyn tähän päätepisteeseen (ei vaadi kirjautumista).
        public ActionResult GetAllPaymentMethods()
        {
            try
            {
                // Haetaan kaikki maksutavat tietokannasta.
                var methods = db.PaymentMethods.ToList();
                return Ok(methods); // Palauttaa 200 OK ja maksutavat JSON-muodossa.
            }
            catch (Exception ex)
            {
                // Virhetilanteessa palautetaan 400 Bad Request ja virheviesti.
                return BadRequest($"Tapahtui virhe. Lue lisää: {ex.Message}");
            }
        }

        // ==========================================
        // GET: api/PaymentMethods/{id}
        // Hakee yhden maksutavan ID:n perusteella
        // ==========================================
        [HttpGet("{id}")] // Määrittää GET-päätepisteen ID-parametrille.
        [AllowAnonymous] // Sallii anonyymin pääsyn.
        public ActionResult GetPaymentMethodById(int id)
        {
            try
            {
                // Etsitään maksutapa ID:n perusteella.
                var method = db.PaymentMethods.Find(id);
                if (method == null)
                {
                    // Palauttaa 404 Not Found, jos maksutapaa ei löydy.
                    return NotFound($"Maksutapaa id:llä {id} ei löydy.");
                }
                return Ok(method); // Palauttaa 200 OK ja maksutavan tiedot.
            }
            catch (Exception ex)
            {
                return BadRequest($"Tapahtui virhe. Lue lisää: {ex.Message}");
            }
        }

        // ==========================================
        // POST: api/PaymentMethods
        // Lisää uuden maksutavan
        // ==========================================
        [HttpPost] // Määrittää HTTP POST -päätepisteen.
        // Huom: Tähän päätepisteeseen ei ole määritetty [Authorize]-rajoitusta, joten se on julkinen, ellei ylemmällä tasolla ole.
        public ActionResult AddNew([FromBody] PaymentMethod method)
        {
            try
            {
                // Lisätään uusi maksutapa tietokantakontekstiin.
                db.PaymentMethods.Add(method);
                db.SaveChanges(); // Tallennetaan muutokset tietokantaan.
                return Ok($"Maksutapa '{method.Name}' lisätty onnistuneesti."); // Palauttaa 200 OK.
            }
            catch (Exception ex)
            {
                // Palautetaan 400 Bad Request, jos tallennus epäonnistuu (esim. tietokantavirhe).
                return BadRequest($"Maksutapaa ei voitu lisätä. Lue lisää: {ex.InnerException?.Message ?? ex.Message}");
            }
        }

        // ==========================================
        // PUT: api/PaymentMethods/{id}
        // Muokkaa maksutapaa ID:n perusteella
        // ==========================================
        [HttpPut("{id}")] // Määrittää HTTP PUT -päätepisteen ID-parametrilla.
        public ActionResult UpdatePaymentMethod(int id, [FromBody] PaymentMethod updatedMethod)
        {
            try
            {
                // Tarkistetaan syötteen kelpoisuus.
                if (updatedMethod == null || string.IsNullOrWhiteSpace(updatedMethod.Name))
                {
                    return BadRequest("Uusi maksutapa ei voi olla tyhjä.");
                }

                // Etsitään olemassa oleva maksutapa.
                var method = db.PaymentMethods.Find(id);
                if (method == null)
                {
                    return NotFound($"Maksutapaa id:llä {id} ei löydy.");
                }

                // Päivitetään nimi: Name-kenttä päivitetään ja trimataan.
                method.Name = updatedMethod.Name.Trim();

                db.SaveChanges(); // Tallennetaan muutos.
                return Ok($"Maksutapa '{method.Name}' päivitetty onnistuneesti."); // Palauttaa 200 OK.
            }
            catch (Exception ex)
            {
                return BadRequest($"Päivitys epäonnistui. Lue lisää: {ex.InnerException?.Message ?? ex.Message}");
            }
        }

        // ==========================================
        // DELETE: api/PaymentMethods/{id}
        // Poistaa maksutavan ID:n perusteella
        // ==========================================
        [HttpDelete("{id}")] // Määrittää HTTP DELETE -päätepisteen.
        public ActionResult DeletePaymentMethod(int id)
        {
            try
            {
                // Etsitään poistettava maksutapa ja ladataan siihen liittyvät tilaukset (Orders).
                var method = db.PaymentMethods
          .Include(m => m.Orders) // Ladataan tilaukset Eager Loadingilla.
                    .FirstOrDefault(m => m.PaymentMethodId == id); // Etsitään ID:llä.

                if (method == null)
                    return NotFound($"Maksutapaa id:llä {id} ei löydy."); // Palauttaa 404 Not Found.

                // Tarkista onko maksutapaa käytetty tilauksissa
                // Estetään poisto, jos maksutapaan on linkitetty olemassa olevia tilauksia.
                if (method.Orders != null && method.Orders.Any())
                    return BadRequest("Maksutapaa ei voi poistaa, koska sitä käytetään olemassa olevissa tilauksissa."); // Palauttaa 400 Bad Request.

                db.PaymentMethods.Remove(method); // Poistetaan objekti kontekstista.
                db.SaveChanges(); // Tallennetaan poisto tietokantaan.
                return Ok($"Maksutapa '{method.Name}' poistettu onnistuneesti."); // Palauttaa 200 OK.
            }
            catch (Exception ex)
            {
                return BadRequest($"Poistaminen epäonnistui. Lue lisää: {ex.InnerException?.Message ?? ex.Message}");
            }
        }
    }
}
