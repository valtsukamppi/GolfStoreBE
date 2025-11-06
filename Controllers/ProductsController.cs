using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GolfStore.Models;

namespace GolfStore.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private readonly GolfStoreContext db; // Tietokantayhteyden (DbContext) instanssi

        // Konstruktori, joka injektoi GolfStoreContext-tietokantayhteyden
        public ProductsController(GolfStoreContext dbparametri)
        {
            db = dbparametri;
        }

        // =======================
        // GET: api/products
        // Palauttaa kaikki tuotteet listana, sisältäen tiedot brändeistä, malleista ja myyjästä.
        // =======================
        [HttpGet]
        public ActionResult GetAllProducts()
        {
            try
            {
                // Haetaan kaikki Products-taulun tuotteet
                var tuotteet = db.Products
                    // Käytetään Select-operaatiota (projektiota) liitostaulujen (Brand, Model, User) tietojen noutamiseen
                    // ja palautusmuodon muokkaamiseen (anonyymi objekti).
                    .Select(p => new
                    {
                        p.ProductId,
                        p.Title,
                        p.Description,
                        p.Price,
                        p.ImageUrl,
                        p.ListingDate,
                        // Brand-tiedot (sisällytetään vain ID ja Name)
                        Brand = p.Brand != null
              ? new { p.Brand.BrandID, p.Brand.Name }
              : null,
                        // Model-tiedot (sisällytetään vain ID ja Name)
                        Model = p.Model != null
              ? new { p.Model.ModelID, p.Model.Name }
              : null,
                        p.UserId,
                        // Seller-tiedot (käyttäjä, joka tuotteen on listannut)
                        Seller = new
                        {
                            p.User.UserId,
                            p.User.FirstName,
                            p.User.LastName,
                            p.User.Email,
                            p.User.PhoneNumber
                        }
                    })
          .ToList(); // Suoritetaan kysely ja muutetaan lista C#:n objektiksi

                return Ok(tuotteet); // Palauttaa 200 OK ja tuotelistan
            }
            catch (Exception e)
            {
                // Palauttaa 400 Bad Request, jos tapahtuu odottamaton virhe
                return BadRequest($"Tapahtui virhe: {e.Message}");
            }
        }

        // =======================
        // GET: api/products/{id}
        // Palauttaa yhden tuotteen id:n perusteella.
        // =======================
        [HttpGet("{id}")]
        public ActionResult GetOneProductById(int id)
        {
            try
            {
                // Haetaan tuote annetulla ProductId:llä
                var tuote = db.Products
          .Where(p => p.ProductId == id)
                    // Projektio samalla tavalla kuin GetAll-metodissa
                    .Select(p => new
                    {
                        p.ProductId,
                        p.Title,
                        p.Description,
                        p.Price,
                        p.ImageUrl,
                        p.ListingDate,
                        p.BrandID,
                        BrandName = p.Brand != null ? p.Brand.Name : null,
                        p.ModelID,
                        ModelName = p.Model != null ? p.Model.Name : null,
                        p.UserId,
                        Seller = new
                        {
                            p.User.UserId,
                            p.User.FirstName,
                            p.User.LastName,
                            p.User.Email,
                            p.User.PhoneNumber
                        }
                    })
          .FirstOrDefault(); // Palauttaa ensimmäisen tai nullin

                // Jos tuotetta ei löydy, palautetaan 404 Not Found
                if (tuote == null)
                    return NotFound($"Tuotetta id:llä {id} ei löydy.");

                return Ok(tuote); // Palauttaa 200 OK ja tuoteobjektin
            }
            catch (Exception e)
            {
                // Palauttaa 400 Bad Request, jos tapahtuu odottamaton virhe
                return BadRequest($"Tapahtui virhe: {e.Message}");
            }
        }

        // =======================
        // POST: api/products
        // Lisää uuden tuotteen tietokantaan.
        // =======================
        [HttpPost]
        public ActionResult AddNew([FromBody] Product pro)
        {
            // Lisää uuden tuotteen Products-kokoelmaan
            db.Products.Add(pro);
            // Tallentaa muutokset tietokantaan
            db.SaveChanges();
            // Palauttaa 200 OK ja luodun tuoteobjektin (sisältäen uuden ID:n)
            return Ok(pro);
        }

        // =======================
        // PUT: api/products/{id}
        // Muokkaa olemassa olevaa tuotetta annetulla ID:llä.
        // =======================
        [HttpPut("{id}")]
        public ActionResult EditProduct(int id, [FromBody] Product product)
        {
            try
            {
                // Etsitään muokattava tuote ID:n perusteella
                var tuote = db.Products.FirstOrDefault(p => p.ProductId == id);

                // Jos tuotetta ei löydy, palautetaan 404 Not Found
                if (tuote == null)
                    return NotFound($"Tuotetta id:llä {id} ei löydy.");

                // Päivitetään olemassa olevan tuotteen tiedot pyynnön sisällön perusteella
                tuote.Title = product.Title;
                tuote.Description = product.Description;
                tuote.Price = product.Price;
                tuote.ImageUrl = product.ImageUrl;
                tuote.BrandID = product.BrandID;
                tuote.ModelID = product.ModelID;

                // Tallennetaan muutokset tietokantaan (EF Core seuraa muutoksia automaattisesti)
                db.SaveChanges();

                return Ok(tuote); // Palauttaa 200 OK ja päivitetyn tuotteen
            }
            catch (DbUpdateException e)
            {
                // Käsittelee tietokannan tallennukseen liittyvät virheet
                return BadRequest($"Tallennus epäonnistui: {e.InnerException?.Message ?? e.Message}");
            }
            catch (Exception e)
            {
                // Käsittelee muut odottamattomat virheet
                return BadRequest($"Tapahtui virhe: {e.Message}");
            }
        }

        // =======================
        // DELETE: api/products/{id}
        // Poistaa tuotteen annetulla ID:llä.
        // =======================
        [HttpDelete("{id}")]
        public ActionResult Delete(int id)
        {
            try
            {
                // Etsitään poistettava tuote ID:n perusteella
                var tuote = db.Products.FirstOrDefault(p => p.ProductId == id);

                // Jos tuotetta ei löydy, palautetaan 404 Not Found
                if (tuote == null)
                    return NotFound($"Tuotetta id:llä {id} ei löydy.");

                // Poistetaan tuote tietokantakokoelmasta
                db.Products.Remove(tuote);
                // Tallennetaan muutokset tietokantaan
                db.SaveChanges();

                // Palauttaa 200 OK ja poistoviestin
                return Ok(new { message = $"Tuote '{tuote.Title}' poistettiin." });
            }
            catch (DbUpdateException e)
            {
                // Käsittelee tietokannan tallennukseen liittyvät virheet (esim. ulkoisten avainten rajoitukset)
                return BadRequest($"Poisto epäonnistui: {e.InnerException?.Message ?? e.Message}");
            }
            catch (Exception e)
            {
                // Käsittelee muut odottamattomat virheet
                return BadRequest($"Tapahtui virhe: {e.Message}");
            }
        }

        // =======================
        // GET: api/products/title/{title}
        // Palauttaa tuotteet, joiden otsikko sisältää annetun merkkijonon.
        // =======================
        [HttpGet("title/{title}")]
        public ActionResult GetByTitle(string title)
        {
            try
            {
                // Hakee tuotteet, joiden Title-kenttä sisältää annetun merkkijonon (case-sensitive riippuen tietokannan asetuksista)
                var prod = db.Products
          .Where(p => p.Title.Contains(title))
                    // Projektio tietojen noutamiseksi ja muodon muokkaamiseksi
                    .Select(p => new
                    {
                        p.ProductId,
                        p.Title,
                        p.Description,
                        p.Price,
                        p.ImageUrl,
                        p.ListingDate,
                        p.BrandID,
                        BrandName = p.Brand != null ? p.Brand.Name : null,
                        p.ModelID,
                        ModelName = p.Model != null ? p.Model.Name : null,
                        p.UserId,
                        Seller = new
                        {
                            p.User.UserId,
                            p.User.FirstName,
                            p.User.LastName,
                            p.User.Email,
                            p.User.PhoneNumber
                        }
                    })
          .ToList(); // Suoritetaan kysely ja muutetaan lista C#:n objektiksi

                return Ok(prod); // Palauttaa 200 OK ja löydetyt tuotteet
            }
            catch (Exception ex)
            {
                // Palauttaa 400 Bad Request, jos tapahtuu odottamaton virhe
                return BadRequest($"Tapahtui virhe: {ex.Message}");
            }
        }
    }

}
