using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
// using Microsoft.AspNetCore.Authorization; // Poistettu
using GolfStore.Models; // Mallit, kuten Order, OrderItem, User jne.
using System.Linq;
using Microsoft.EntityFrameworkCore; // Tarvitaan Include() ja ThenInclude() -metodeille
using System.Security.Claims; // Tarvitaan käyttäjän rooli- ja ID-tietojen lukemiseen
using System; // Tarvitaan DateTime.Now varten

namespace GolfStore.Controllers
{
    
    [Route("api/[controller]")] // Määrittelee reitin: /api/Orders
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private readonly GolfStoreContext db; // Tietokantakonteksti

        // Konstruktori: Injektoi GolfStoreContextin
        public OrdersController(GolfStoreContext dbparametri)
        {
            db = dbparametri;
        }

        // =======================
        // GET: api/orders
        // Hakee kaikki tilaukset. Huom: Käyttöoikeustarkistukset on poistettu.
        // =======================
        [HttpGet]
        // [Authorize(Roles = "Admin")] // Poistettu: Ei vaadi Admin-roolia
        public ActionResult GetAll()
        {
            try
            {
                // Haetaan kaikki tilaukset ja liitetään niihin liittyvät tiedot (Eager Loading)
                var orders = db.Orders
          .Include(o => o.Buyer) // Sisällytä ostajan tiedot
                    .Include(o => o.DeliveryOption) // Sisällytä toimitusvaihtoehto
                    .Include(o => o.PaymentMethod) // Sisällytä maksutapa
                                                   // Muotoillaan vastausolio (anonyymi tyyppi), jotta vältetään sykliset viittaukset
                    .Select(o => new
                    {
                        o.OrderId,
                        // Valikoidaan ostajan keskeiset tiedot
                        Buyer = o.Buyer != null ? new
                        {
                            o.Buyer.UserId,
                            o.Buyer.FirstName,
                            o.Buyer.LastName,
                            o.Buyer.Email
                        } : null,
                        o.Status,
                        // Valikoidaan toimitusvaihtoehdon tiedot
                        DeliveryOption = o.DeliveryOption != null ? new
                        {
                            o.DeliveryOption.DeliveryOptionId,
                            o.DeliveryOption.Name,
                            o.DeliveryOption.Cost
                        } : null,
                        // Valikoidaan maksutavan tiedot
                        PaymentMethod = o.PaymentMethod != null ? new
                        {
                            o.PaymentMethod.PaymentMethodId,
                            o.PaymentMethod.Name
                        } : null,
                        o.TotalAmount
                    })
          .ToList(); // Suoritetaan kysely

                return Ok(orders); // Palauttaa 200 OK
            }
            catch (Exception ex)
            {
                // Palauttaa 500 Internal Server Error, jos virhe tapahtuu
                return StatusCode(500, $"Tilauksien haku epäonnistui: {ex.Message}");
            }
        }

        // =======================
        // GET: api/orders/{id}
        // Hakee yhden tilauksen ID:n perusteella. Huom: Käyttöoikeustarkistus on poistettu.
        // =======================
        [HttpGet("{id}")]
        public ActionResult GetOneOrderById(int id)
        {
            try
            {
                // Haetaan tilaus ja sisällytetään kaikki siihen liittyvät tiedot
                var tilaus = db.Orders
          .Include(o => o.OrderItems) // Tuo tuoterivit
                        .ThenInclude(oi => oi.Product) // Tuo tuoterivien tuotetiedot
                    .Include(o => o.DeliveryOption)
          .Include(o => o.PaymentMethod)
          .FirstOrDefault(o => o.OrderId == id);

                if (tilaus == null)
                {
                    return NotFound($"Tilausta id:llä {id} ei löydy."); // Palauttaa 404 Not Found
                }

                // HUOM: Käyttöoikeustarkistus poistettu. Kaikki näkevät tilauksen.
                /*
                string currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (currentUserId != tilaus.BuyerId.ToString() && !User.IsInRole("Admin"))
                {
                    return Forbid("Sinulla ei ole oikeuksia tarkastella tätä tilausta.");
                }
                */

                return Ok(tilaus); // Palauttaa 200 OK
            }
            catch (Exception e)
            {
                return BadRequest($"Tapahtui virhe. Lue lisää: {e.Message}");
            }
        }

        // =======================
        // POST: api/orders
        // Luo uuden tilauksen
        // =======================
        [HttpPost]
        public ActionResult CreateOrder([FromBody] Order order)
        {
            try
            {
                // 1. Varmista, että ostaja (User) on olemassa
                var ostaja = db.Users.Find(order.BuyerId);
                if (ostaja == null)
                {
                    return BadRequest("Ostajaa ei löytynyt annetulla BuyerId-tunnuksella.");
                }

                // 2. Varmista, että osoite (Address) on olemassa ja kuuluu käyttäjälle (tarkistaa tietokantaeheyden)
                var address = db.Addresses.Find(order.AddressId);
                if (address == null || address.UserId != order.BuyerId)
                {
                    return BadRequest("Osoitetta ei löytynyt annetulla AddressId-tunnuksella tai se ei kuulu ostajalle.");
                }

                // 3. Aseta automaattiset kentät
                order.OrderDate = DateTime.Now; // Asetetaan luontiaika
                order.Status = "Pending"; // Asetetaan oletusstatus

                // 4. Käsittele OrderItems (Varmistetaan, että käytetään vain tarvittavia kenttiä)
                var items = order.OrderItems.Select(i => new OrderItem
                {
                    ProductId = i.ProductId,
                    Quantity = i.Quantity,
                    PriceAtPurchase = i.PriceAtPurchase // Hinta myyntihetkellä
                }).ToList();

                order.OrderItems = items; // Liitetään uudet OrderItems-oliot tilaukseen

                // 5. Lisää ja tallenna
                db.Orders.Add(order);
                db.SaveChanges();

                return Ok(new { orderId = order.OrderId }); // Palauttaa 200 OK ja uuden tilauksen ID:n
            }
            catch (Exception e)
            {
                // Palauttaa 400 Bad Request yksityiskohtaisella virheellä
                return BadRequest($"Tilausta ei voitu luoda. Lue lisää: {e.InnerException?.Message ?? e.Message}");
            }
        }

        // =======================
        // DELETE: api/orders/{id}
        // Poistaa tilauksen. Huom: Käyttöoikeustarkistus on poistettu.
        // =======================
        [HttpDelete("{id}")]
        // [Authorize(Roles = "Admin")] // Poistettu: Ei vaadi Admin-roolia
        public ActionResult DeleteOrder(int id)
        {
            try
            {
                // 1. Hae tilaus ja sen OrderItems
                var tilaus = db.Orders
          .Include(o => o.OrderItems)
          .FirstOrDefault(o => o.OrderId == id);

                if (tilaus == null)
                {
                    return NotFound($"Tilausta id:llä {id} ei löytynyt."); // Palauttaa 404 Not Found
                }

                // HUOM: Käyttöoikeustarkistus poistettu. Kuka tahansa voi poistaa.

                // 2. Poista kaikki OrderItems ennen tilauksen poistoa
                db.OrderItems.RemoveRange(tilaus.OrderItems);

                // 3. Poista itse tilaus
                db.Orders.Remove(tilaus);

                db.SaveChanges(); // Tallennetaan muutokset
                return Ok($"Tilaus (id: {tilaus.OrderId}) ja sen tuotteet poistettiin onnistuneesti."); // Palauttaa 200 OK
            }
            catch (Exception e)
            {
                return BadRequest($"Poistaminen epäonnistui. Lue lisää: {e.InnerException?.Message ?? e.Message}");
            }
        }

        // =======================
        // GET: api/orders/myorders/{userId}
        // Hakee kaikki tietyn käyttäjän tilaukset. Huom: Käyttöoikeustarkistus on poistettu.
        // =======================
        [HttpGet("myorders/{userId}")]
        public ActionResult GetUserOrders(int userId)
        {
            try
            {
                // HUOM: Käyttöoikeustarkistus poistettu. Kuka tahansa näkee tilaukset userId:n perusteella.
                /*
                string currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (currentUserId != userId.ToString() && !User.IsInRole("Admin"))
                {
                    return Forbid("Sinulla ei ole oikeuksia tarkastella tämän käyttäjän tilauksia.");
                }
                */

                // Haetaan tilaukset, jotka vastaavat annettua BuyerId:tä
                var orders = db.Orders
          .Where(o => o.BuyerId == userId)
          .Include(o => o.Address)        // Tuo tilauksen osoite
                    .Include(o => o.DeliveryOption)
          .Include(o => o.PaymentMethod)
          .Include(o => o.OrderItems)
// Muotoillaan vastausolio
                    .Select(o => new
                    {
                        o.OrderId,
                        o.Status,
                        // DeliveryOption tiedot
                        DeliveryOption = o.DeliveryOption != null ? new
                        {
                            o.DeliveryOption.Name,
                            o.DeliveryOption.Cost
                        } : null,
                        // PaymentMethod tiedot
                        PaymentMethod = o.PaymentMethod != null ? new
                        {
                            o.PaymentMethod.Name
                        } : null,
                        // Address tiedot
                        Address = o.Address != null ? new
                        {
                            o.Address.StreetAddress,
                            o.Address.City,
                            o.Address.PostalCode,
                            o.Address.Country
                        } : null,
                        o.TotalAmount,
                        // OrderItems tiedot
                        OrderItems = o.OrderItems.Select(oi => new
                        {
                            oi.ProductId,
                            oi.Quantity,
                            oi.PriceAtPurchase
                        })
                    })
          .ToList(); // Suoritetaan kysely

                return Ok(orders); // Palauttaa 200 OK
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Tilauksien haku epäonnistui: {ex.Message}");
            }
        }
    }
}
