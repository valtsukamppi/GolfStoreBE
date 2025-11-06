using Microsoft.AspNetCore.Authorization; // Tarvitaan käyttöoikeuksien hallintaan (esim. roolipohjainen esto).
using Microsoft.AspNetCore.Http; // Tarjoaa perustoimintoja HTTP-pyynnöille ja vastauksille.
using Microsoft.AspNetCore.Mvc; // Sisältää API-kontrollerien tarvitsemat perusluokat (esim. ControllerBase, ActionResult).
using GolfStore.Models; // Sisältää tietokantataulujen mallit (esim. OrderItem, Order, Product).
using System.Linq; // Sisältää LINQ-toiminnot (esim. Where, ToList).
using Microsoft.EntityFrameworkCore; // Sisältää Entity Framework Core -toiminnot (esim. Include).
using System.Security.Claims; // Tarvitaan käyttäjän tunnistetietojen ja roolien käsittelyyn.
using System; // Tarvitaan poikkeusten (Exception) käsittelyyn.

namespace GolfStore.Controllers
{
    // Määrittelee reitin tälle kontrollerille, eli päätepiste on /api/OrderItems
    [Route("api/[controller]")]
    [ApiController] // Ilmaisee, että tämä on API-kontrolleri, joka käyttää oletuksena JSON-muotoa.
    public class OrderItemsController : ControllerBase
    {
        // Tietokantayhteyden konteksti (dependency injectionin avulla)
        private readonly GolfStoreContext db;

        // Konstruktori, joka ottaa vastaan tietokantakontekstin.
        public OrderItemsController(GolfStoreContext dbparametri)
        {
            db = dbparametri; // Alustetaan tietokantayhteys.
        }

        // Hakee kaikki rivit tietystä tilauksesta
        // HTTP GET-pyyntö: /api/OrderItems/order/{orderId}
        [HttpGet("order/{orderId}")]
        public ActionResult GetOrderItemsByOrderId(int orderId)
        {
            try
            {
                // Etsitään tilaus OrderId:n perusteella.
                var order = db.Orders.Find(orderId);

                if (order == null)
                {
                    // Palautetaan 404 Not Found, jos tilausta ei löydy.
                    return NotFound($"Tilausta id:llä {orderId} ei löydy.");
                }

                // Varmista, että pyytäjä on joko tilaaja itse tai ylläpitäjä
                // Tarkistetaan, vastaako käyttäjän ID tilauksen tekijän ID:tä TAI onko käyttäjä Admin-roolissa.
                if (User.FindFirst(ClaimTypes.NameIdentifier)?.Value != order.BuyerId.ToString() && !User.IsInRole("Admin"))
                {
                    // Palautetaan 403 Forbid, jos käyttöoikeus puuttuu.
                    return Forbid("Sinulla ei ole oikeuksia tarkastella tämän tilauksen rivejä.");
                }

                // Haetaan OrderItems-rivit, jotka kuuluvat tähän tilaukseen.
                var orderItems = db.OrderItems
          .Where(oi => oi.OrderId == orderId)
                // Ladataan liitetyt Product-tiedot mukaan samaan kyselyyn (Eager loading).
                    .Include(oi => oi.Product)
          .ToList(); // Suoritetaan kysely ja muutetaan lista.

                // Palautetaan 200 OK ja tilauksen rivit.
                return Ok(orderItems);
            }
            catch (Exception ex)
            {
                // Palautetaan 400 Bad Request, jos tapahtuu odottamaton virhe.
                return BadRequest($"Virhe: {ex.Message}");
            }
        }

        // Lisää uuden tuoterivin tilaukseen
        // HTTP POST-pyyntö: /api/OrderItems
        [HttpPost]
        // Ottaa vastaan OrderItem-objektin pyynnön rungosta ([FromBody]).
        public ActionResult AddNew([FromBody] OrderItem item)
        {
            try
            {
                // Etsitään kohdetilaus OrderId:n perusteella.
                var order = db.Orders.Find(item.OrderId);
                if (order == null)
                {
                    // Palautetaan 404, jos tilausta ei löydy.
                    return NotFound($"Tilausta id:llä {item.OrderId} ei löydy.");
                }

                // Varmista, että pyytäjä on tilauksen tekijä tai ylläpitäjä
                if (User.FindFirst(ClaimTypes.NameIdentifier)?.Value != order.BuyerId.ToString() && !User.IsInRole("Admin"))
                {
                    // Palautetaan 403 Forbid, jos käyttäjällä ei ole oikeutta muokata tilausta.
                    return Forbid("Sinulla ei ole oikeuksia lisätä tuotteita tähän tilaukseen.");
                }

                // Tarkista, että tuote on olemassa
                var product = db.Products.Find(item.ProductId);
                if (product == null)
                {
                    // Palautetaan 404, jos tuotetta ei löydy.
                    return NotFound($"Tuotetta id:llä {item.ProductId} ei löydy.");
                }

                // Aseta hinta automaattisesti myyntihetken mukaan
                // Tallennettava hinta otetaan tuotteen nykyisestä hinnasta.
                item.PriceAtPurchase = product.Price;

                // Lisätään uusi rivi OrderItems-kokoelmaan.
                db.OrderItems.Add(item);
                // Tallennetaan muutokset tietokantaan.
                db.SaveChanges();

                // Palautetaan 200 OK viestillä.
                return Ok("Tuote lisätty onnistuneesti tilaukseen.");
            }
            catch (Exception ex)
            {
                // Palautetaan 400 Bad Request ja virheviesti.
                return BadRequest($"Tuotetta ei voitu lisätä tilaukseen. Lue lisää: {ex.InnerException?.Message ?? ex.Message}");
            }
        }
    }
}
