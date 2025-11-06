using GolfStore.Models; // Mallit, kuten Model ja Brand
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore; // Tarvitaan Include()-metodia varten
using System;
using System.Linq;
using System.Threading.Tasks;

namespace GolfStore.Controllers
{
    [Route("api/[controller]")] // Määrittelee reitin: /api/Models
    [ApiController]
    public class ModelsController : ControllerBase
    {
        private readonly GolfStoreContext db; // Tietokantakonteksti

        // Konstruktori: Injektoi GolfStoreContextin
        public ModelsController(GolfStoreContext context)
        {
            db = context;
        }

        // =======================
        // GET: api/models
        // Hakee kaikki mallit liitettyine Brand-tietoineen
        // =======================
        [HttpGet]
        public ActionResult GetAllModels()
        {
            try
            {
                var models = db.Models
        // Liittää Brand-entiteetin Model-entiteettiin
                            .Include(m => m.Brand)
        // Valikoidaan vain tarvittavat kentät (anonyymi olio), jotta vältytään
        // syklisiltä viittauksilta, ja annetaan Brand-tiedot selkeämmin
                            .Select(m => new
                            {
                                m.ModelID,
                                m.Name,
                                // Liitetty Brand-objekti
                                Brand = new
                                {
                                    m.Brand.BrandID,
                                    m.Brand.Name
                                }
                            })
                  .ToList(); // Suoritetaan kysely ja muutetaan listaksi

                return Ok(models); // Palauttaa 200 OK ja mallit
            }
            catch (Exception ex)
            {
                return BadRequest($"Tapahtui virhe: {ex.Message}"); // Palauttaa 400 Bad Request
            }
        }

        // =======================
        // POST: api/models
        // Lisää uuden Model-entiteetin tietokantaan
        // =======================
        [HttpPost]
        public async Task<ActionResult<Model>> AddModel([FromBody] Model model)
        {
            // Tarkistetaan, että annettu BrandID on olemassa tietokannassa
            if (!db.Brands.Any(b => b.BrandID == model.BrandID))
                return BadRequest("Annettu BrandID ei löydy."); // Palauttaa 400 Bad Request

            db.Models.Add(model); // Lisää uuden olion kontekstiin
            await db.SaveChangesAsync(); // Tallentaa asynkronisesti tietokantaan

            // Palauttaa 201 Created ja luodun olion, sekä headerin sijainnilla
            return CreatedAtAction(nameof(GetAllModels), new { id = model.ModelID }, model);
        }

        // =======================
        // DELETE: api/models/{id}
        // Poistaa mallin ID:n perusteella
        // =======================
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteModel(int id)
        {
            // Etsii poistettavan mallin asynkronisesti
            var model = await db.Models.FindAsync(id);

            if (model == null)
                return NotFound($"Modelia id:llä {id} ei löydy."); // Palauttaa 404 Not Found

            db.Models.Remove(model); // Poistaa olion kontekstista
            await db.SaveChangesAsync(); // Tallentaa asynkronisesti muutokset

            return NoContent(); // Palauttaa 204 No Content (onnistunut poisto ilman palautettavaa dataa)
        }
    }
}
