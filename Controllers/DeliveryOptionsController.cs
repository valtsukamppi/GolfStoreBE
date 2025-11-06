using Microsoft.AspNetCore.Authorization; // Tarvitaan [Authorize] ja [AllowAnonymous] attribuuteille
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using GolfStore.Models; // Sisältää DeliveryOption-mallin ja GolfStoreContext-kontekstin
using System.Linq; // Tarvitaan LINQ-kyselyihin
using Microsoft.EntityFrameworkCore; // Tarvitaan Entity Framework Core -toiminnallisuuksiin (esim. DbContext)
using System.Security.Claims; // Tarvitaan käyttäjän tietojen käsittelyyn autentikaation jälkeen
using System;
using System.Collections.Generic;

namespace GolfStore.Controllers
{
    [Route("api/[controller]")] // Määrittelee reitin: /api/DeliveryOptions
    [ApiController]
    public class DeliveryOptionsController : ControllerBase
    {
        private readonly GolfStoreContext db; // Tietokantakonteksti

        // Konstruktori: Injektoi GolfStoreContextin
        public DeliveryOptionsController(GolfStoreContext dbparametri)
        {
            db = dbparametri;
        }

        // =======================
        // GET: api/deliveryoptions
        // Hakee kaikki toimitusvaihtoehdot (saatavilla kaikille käyttäjille)
        // =======================
        [HttpGet]
        [AllowAnonymous] // Sallii pääsyn kaikille (ei vaadi kirjautumista)
        public ActionResult GetAllDeliveryOptions()
        {
            try
            {
                // Hakee kaikki DeliveryOptions-entiteetit tietokannasta
                var options = db.DeliveryOptions.ToList();
                return Ok(options); // Palauttaa 200 OK ja toimitusvaihtoehdot
            }
            catch (Exception ex)
            {
                // Palauttaa 400 Bad Request virhetilanteessa
                return BadRequest($"Tapahtui virhe toimitusvaihtoehtoja haettaessa. Lue lisää: {ex.Message}");
            }
        }

        // =======================
        // GET: api/deliveryoptions/{id}
        // Hakee yhden toimitusvaihtoehdon ID:n perusteella
        // =======================
        [HttpGet("{id}")]
        [AllowAnonymous]
        public ActionResult GetDeliveryOptionById(int id)
        {
            try
            {
                var option = db.DeliveryOptions.Find(id); // Etsii vaihtoehdon ID:n perusteella

                if (option == null)
                {
                    return NotFound($"Toimitusvaihtoehtoa id:llä {id} ei löydy."); // Palauttaa 404 Not Found
                }
                return Ok(option); // Palauttaa 200 OK ja vaihtoehdon
            }
            catch (Exception ex)
            {
                return BadRequest($"Tapahtui virhe toimitusvaihtoehtoa haettaessa. Lue lisää: {ex.Message}");
            }
        }

        // =======================
        // POST: api/deliveryoptions
        // Lisää uuden toimitusvaihtoehdon (vaatii Admin-oikeudet, tällä hetkellä kommentoitu pois)
        // =======================
        [HttpPost]
        // [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Admin")]
        public ActionResult AddNew([FromBody] DeliveryOption option)
        {
            try
            {
                db.DeliveryOptions.Add(option); // Lisää uuden olion kontekstiin
                db.SaveChanges(); // Tallentaa tietokantaan
                return Ok($"Toimitusvaihtoehto '{option.Name}' lisätty onnistuneesti."); // Palauttaa 200 OK
            }
            catch (Exception ex)
            {
                return BadRequest($"Toimitusvaihtoehtoa ei voitu lisätä. Lue lisää: {ex.InnerException?.Message ?? ex.Message}");
            }
        }

        // =======================
        // PUT: api/deliveryoptions/{id}
        // Muokkaa olemassa olevaa toimitusvaihtoehtoa (vaatii Admin-oikeudet, tällä hetkellä kommentoitu pois)
        // =======================
        [HttpPut("{id}")]
        // [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Admin")]
        public ActionResult UpdateDeliveryOption(int id, [FromBody] DeliveryOption updatedOption)
        {
            try
            {
                var option = db.DeliveryOptions.Find(id); // Etsii päivitettävän vaihtoehdon

                if (option == null)
                {
                    return NotFound($"Toimitusvaihtoehtoa id:llä {id} ei löydy.");
                }

                // Päivitetään kentät
                option.Name = updatedOption.Name;
                option.Cost = updatedOption.Cost;

                db.SaveChanges(); // Tallentaa muutokset
                return Ok($"Toimitusvaihtoehto '{option.Name}' päivitetty onnistuneesti."); // Palauttaa 200 OK
            }
            catch (Exception ex)
            {
                return BadRequest($"Päivitys epäonnistui: {ex.Message}");
            }
        }

        // =======================
        // DELETE: api/deliveryoptions/{id}
        // Poistaa toimitusvaihtoehdon 
        // =======================
        [HttpDelete("{id}")]
        
        public ActionResult DeleteDeliveryOption(int id)
        {
            try
            {
                var option = db.DeliveryOptions.Find(id); // Etsii poistettavan vaihtoehdon

                if (option == null)
                {
                    return NotFound($"Toimitusvaihtoehtoa id:llä {id} ei löydy.");
                }

                db.DeliveryOptions.Remove(option); // Poistaa olion kontekstista
                db.SaveChanges(); // Tallentaa muutokset
                return Ok($"Toimitusvaihtoehto '{option.Name}' poistettu onnistuneesti."); // Palauttaa 200 OK
            }
            catch (Exception ex)
            {
                return BadRequest($"Poistaminen epäonnistui. Lue lisää: {ex.Message}");
            }
        }
    }
}
