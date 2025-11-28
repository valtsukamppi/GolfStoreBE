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
        private readonly GolfStoreContext db;

        public ProductsController(GolfStoreContext dbparametri)
        {
            db = dbparametri;
        }

        //================================================================================
        // GET: api/products
        // Palauttaa KAIKKI AKTIIVISET tuotteet (InventoryCount > 0).
        //================================================================================
        [HttpGet]
        public ActionResult GetAllProducts()
        {
            try
            {
                var tuotteet = db.Products
                    // SUODATUS: Näytä vain tuotteet, joilla on varastosaldoa (> 0)
                    .Where(p => p.InventoryCount > 0)
                    .Select(p => new
                    {
                        p.ProductId,
                        p.Title,
                        p.Description,
                        p.Price,
                        p.ImageUrl,
                        p.ListingDate,
                        p.InventoryCount, // UUSI KENTTÄ

                        // Käytetään suoraa avainta ja navigaatio-ominaisuuksia tiedon hakuun
                        p.BrandId,
                        Brand = p.Brand != null ? new { p.Brand.BrandID, p.Brand.Name } : null,

                        p.ModelId,
                        Model = p.Model != null ? new { p.Model.ModelID, p.Model.Name } : null,

                        p.UserId,
                        // Seller-tiedot
                        Seller = p.User != null ? new
                        {
                            p.User.UserId,
                            p.User.FirstName,
                            p.User.LastName,
                            p.User.Email,
                            p.User.PhoneNumber
                        } : null
                    })
                    .ToList();

                return Ok(tuotteet);
            }
            catch (Exception e)
            {
                return BadRequest($"Tapahtui virhe: {e.Message}");
            }
        }

        //================================================================================
        // GET: api/products/{id}
        // Palauttaa yhden tuotteen id:n perusteella (vain jos InventoryCount > 0).
        //================================================================================
        [HttpGet("{id}")]
        public ActionResult GetOneProductById(int id)
        {
            try
            {
                var tuote = db.Products
                    .Where(p => p.ProductId == id && p.InventoryCount > 0) // SUODATUS: Vain aktiiviset
                    .Select(p => new
                    {
                        p.ProductId,
                        p.Title,
                        p.Description,
                        p.Price,
                        p.ImageUrl,
                        p.ListingDate,
                        p.InventoryCount, // UUSI KENTTÄ

                        p.BrandId,
                        BrandName = p.Brand != null ? p.Brand.Name : null,

                        p.ModelId,
                        ModelName = p.Model != null ? p.Model.Name : null,

                        p.UserId,
                        Seller = p.User != null ? new
                        {
                            p.User.UserId,
                            p.User.FirstName,
                            p.User.LastName,
                            p.User.Email,
                            p.User.PhoneNumber
                        } : null
                    })
                    .FirstOrDefault();

                if (tuote == null)
                    return NotFound($"Tuotetta id:llä {id} ei löytynyt tai se on myyty loppuun.");

                return Ok(tuote);
            }
            catch (Exception e)
            {
                return BadRequest($"Tapahtui virhe: {e.Message}");
            }
        }

        //================================================================================
        // POST: api/products
        // Lisää uuden tuotteen. Asettaa InventoryCountin oletusarvon (1), jos se on nolla.
        //================================================================================
        [HttpPost]
        public ActionResult AddNew([FromBody] Product pro)
        {
            // Varmistetaan, että uusi tuote on aktiivinen, jos ei muuta aseteta
            if (pro.InventoryCount == 0)
            {
                pro.InventoryCount = 1;
            }

            db.Products.Add(pro);
            db.SaveChanges();
            return Ok(pro);
        }

        // PUT: api/products/{id}
        // Muokkaa olemassa olevaa tuotetta annetulla ID:llä.    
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
                tuote.BrandId = product.BrandId;
                tuote.ModelId = product.ModelId;
                tuote.InventoryCount = product.InventoryCount;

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

        //================================================================================
        // PUT: api/products/setsold/{id}
        // Merkitsee tuotteen myydyksi (InventoryCount = 0).
        //================================================================================
        [HttpPut("setsold/{id}")]
        public ActionResult SetProductSold(int id)
        {
            try
            {
                var tuote = db.Products.FirstOrDefault(p => p.ProductId == id);

                if (tuote == null)
                    return NotFound($"Tuotetta id:llä {id} ei löydy.");

                // Pehmeä poisto: Asetetaan InventoryCount nollaan (myyty/ei näy listalla)
                tuote.InventoryCount = 0;

                db.SaveChanges();

                return Ok(new { message = $"Tuote '{tuote.Title}' merkittiin myydyksi (InventoryCount = 0)." });
            }
            catch (DbUpdateException e)
            {
                return BadRequest($"Päivitys epäonnistui: {e.InnerException?.Message ?? e.Message}");
            }
            catch (Exception e)
            {
                return BadRequest($"Tapahtui virhe: {e.Message}");
            }
        }

        //================================================================================
        // DELETE: api/products/{id}
        // Fyysinen poisto (palauttaa virheen, jos viittaus olemassa).
        //================================================================================
        [HttpDelete("{id}")]
        public ActionResult Delete(int id)
        {
            try
            {
                var tuote = db.Products.FirstOrDefault(p => p.ProductId == id);

                if (tuote == null)
                    return NotFound($"Tuotetta id:llä {id} ei löydy.");

                db.Products.Remove(tuote);
                db.SaveChanges();

                return Ok(new { message = $"Tuote '{tuote.Title}' poistettiin." });
            }
            catch (DbUpdateException e)
            {
                // Selkeä virheviesti viite-eheysrikkomukselle
                return BadRequest($"Poisto epäonnistui (Viite-eheysrikkomus): Käytä 'setsold'-päätepistettä piilottaaksesi tuotteen. Virhe: {e.InnerException?.Message ?? e.Message}");
            }
            catch (Exception e)
            {
                return BadRequest($"Tapahtui virhe: {e.Message}");
            }
        }

        //================================================================================
        // GET: api/products/title/{title}
        // Palauttaa tuotteet, joiden otsikko sisältää annetun merkkijonon (InventoryCount > 0).
        //================================================================================
        [HttpGet("title/{title}")]
        public ActionResult GetByTitle(string title)
        {
            try
            {
                var prod = db.Products
                    .Where(p => p.Title.Contains(title) && p.InventoryCount > 0) // SUODATUS: Vain aktiiviset
                    .Select(p => new
                    {
                        p.ProductId,
                        p.Title,
                        p.Description,
                        p.Price,
                        p.ImageUrl,
                        p.ListingDate,
                        p.InventoryCount, // UUSI KENTTÄ

                        p.BrandId,
                        BrandName = p.Brand != null ? p.Brand.Name : null,

                        p.ModelId,
                        ModelName = p.Model != null ? p.Model.Name : null,

                        p.UserId,
                        Seller = p.User != null ? new
                        {
                            p.User.UserId,
                            p.User.FirstName,
                            p.User.LastName,
                            p.User.Email,
                            p.User.PhoneNumber
                        } : null
                    })
                    .ToList();

                return Ok(prod);
            }
            catch (Exception ex)
            {
                return BadRequest($"Tapahtui virhe: {ex.Message}");
            }
        }
    }
}