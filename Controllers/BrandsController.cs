using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using GolfStore.Models;
using GolfStore.DTOs;
using System.Linq; // Tarvitaan LINQ-kyselyihin
using System;
using System.Threading.Tasks; // Tarvitaan asynkroniseen FindAsync-metodiin

namespace GolfStore.Controllers
{
    [Route("api/[controller]")] // Määrittelee reitin: /api/brands
    [ApiController]
    public class BrandsController : ControllerBase
    {
        private readonly GolfStoreContext _db; // Tietokantayhteyden (DbContext) instanssi

        // Konstruktori: Injektoi GolfStoreContext-tietokantayhteyden
        public BrandsController(GolfStoreContext context)
        {
            _db = context;
        }

        // =======================
        // GET: api/brands
        // Palauttaa kaikki brändit listana.
        // =======================
        [HttpGet]
        public ActionResult GetAllBrands()
        {
            try
            {
                // Hakee kaikki brändit tietokannasta
                var brands = _db.Brands
// Projektio: Valitaan vain BrandID ja Name
                    .Select(b => new
                    {
                        b.BrandID,
                        b.Name
                    })
          .ToList(); // Suoritetaan kysely ja muutetaan lista C#:n objekteiksi

                return Ok(brands); // Palauttaa 200 OK ja brändilistan
            }
            catch (Exception ex)
            {
                // Käsittelee odottamattomat virheet ja palauttaa 400 Bad Request
                return BadRequest($"Tapahtui virhe: {ex.Message}");
            }
        }

        // =======================
        // POST: api/brands
        // Lisää uuden brändin tietokantaan DTO-objektista.
        // =======================
        [HttpPost]
        [ProducesResponseType(typeof(BrandDto), 201)] // Määrittää, että onnistuessa palautetaan 201 Created
        public ActionResult AddNew([FromBody] BrandCreateDto dto)
        {
            // Tarkistetaan, että pyynnön runko ei ole tyhjä
            if (dto == null) return BadRequest(); // Palauttaa 400 Bad Request

            // Muunnetaan BrandCreateDto varsinaiseksi Brand-malliksi
            var brand = new Brand
            {
                Name = dto.Name
            };

            // Lisätään uusi Brand-olio tietokannan muutosten seurantaan
            _db.Brands.Add(brand);
            // Tallennetaan muutokset tietokantaan
            _db.SaveChanges();

            // Luodaan BrandDto vastausobjektiksi, joka sisältää nyt myös tietokannan antaman BrandID:n
            var resultDto = new BrandDto
            {
                BrandID = brand.BrandID,
                Name = brand.Name
            };

            // Palauttaa 201 Created -vastauksen. Sisältää Location-otsakkeen, joka osoittaa uuden resurssin sijaintiin.
            return CreatedAtAction(nameof(GetAllBrands), new { id = brand.BrandID }, resultDto);
        }

        // =======================
        // DELETE: api/brands/{id}
        // Poistaa brändin annetulla ID:llä, jos sillä ei ole liitettyjä tuotteita tai malleja.
        // =======================
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteBrand(int id)
        {
            // Etsii brändin asynkronisesti ID:n perusteella
            var brand = await _db.Brands.FindAsync(id);

            // Jos brändiä ei löydy, palautetaan 404 Not Found
            if (brand == null)
                return NotFound($"Brandia id:llä {id} ei löydy.");

            try
            {
                // TÄRKEÄ TARKISTUS: Varmistetaan, ettei brändiin ole liitetty tuotteita tai malleja
                // (jotta vältetään ulkoisten avainten rajoitusten rikkoutuminen tietokannassa)
                if (brand.Products.Any() || brand.Models.Any())
                    // Palautetaan 400 Bad Request, jos liitoksia löytyy
                    return BadRequest("Brandia ei voi poistaa, koska sillä on liitoksia tuotteisiin tai malleihin.");

                // Poistetaan brändi
                _db.Brands.Remove(brand);

                // Tallennetaan asynkronisesti muutokset tietokantaan
                await _db.SaveChangesAsync();

                // Palauttaa 200 OK ja vahvistusviestin
                return Ok($"Brand {brand.Name} poistettu onnistuneesti.");
            }
            catch (Exception e)
            {
                // Käsittelee odottamattomat virheet poiston aikana ja palauttaa 400 Bad Request
                return BadRequest($"Poisto epäonnistui: {e.Message}");
            }
        }
    }
}
