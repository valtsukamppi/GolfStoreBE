using Microsoft.AspNetCore.Authorization; // Käytetään, jos halutaan suojata päätepisteitä
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using GolfStore.Models; // Osoitemallin (Address) sijainti
using System.Linq; // Tarvitaan LINQ-kyselyihin
using Microsoft.EntityFrameworkCore; // Tarvitaan Entity Framework Core -toiminnallisuuksiin (ei käytetty tässä, mutta hyvä olla mukana)
using System.Security.Claims; // Käytetään käyttäjätunnuksen (Claim) hakemiseen autentikaatiossa (ei käytössä, mutta lisätty vaadittujen usingien joukkoon)
using System;
using System.Collections.Generic; // Tarvitaan IEnumerable:lle

namespace GolfStore.Controllers
{
    [Route("api/[controller]")] // Määrittelee reitin: /api/addresses
    [ApiController]
    public class AddressesController : ControllerBase
    {
        private readonly GolfStoreContext _db; // Tietokantayhteyden instanssi

        // Konstruktori: Injektoi GolfStoreContext-tietokantayhteyden
        public AddressesController(GolfStoreContext db)
        {
            _db = db;
        }

        // =======================
        // GET: api/addresses
        // Hakee kaikki osoitteet (yleensä käytetään vain hallintapaneelissa)
        // =======================
        [HttpGet]
        public ActionResult<IEnumerable<Address>> GetAll()
        {
            try
            {
                return Ok(_db.Addresses.ToList()); // Palauttaa 200 OK ja kaikki osoitteet
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Virhe haettaessa osoitteita: {ex.Message}"); // Palauttaa 500 Internal Server Error
            }
        }

        // =======================
        // GET: api/addresses/user/{userId}
        // Hakee kaikki tietyn käyttäjän osoitteet
        // =======================
        [HttpGet("user/{userId}")]
        public ActionResult<IEnumerable<Address>> GetByUserId(int userId)
        {
            try
            {
                // Suodatetaan osoitteet UserId:n perusteella
                var addresses = _db.Addresses
          .Where(a => a.UserId == userId)
          .ToList();

                return Ok(addresses); // Palauttaa 200 OK ja käyttäjän osoitteet
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Virhe haettaessa käyttäjän osoitteita: {ex.Message}");
            }
        }

        // =======================
        // GET: api/addresses/{id}
        // Hakee yhden osoitteen ID:n perusteella
        // =======================
        [HttpGet("{id}")]
        public ActionResult<Address> GetById(int id)
        {
            try
            {
                var address = _db.Addresses.Find(id); // Etsitään osoite ID:n perusteella

                if (address == null)
                    return NotFound($"Osoitetta id:llä {id} ei löydy."); // Palauttaa 404 Not Found

                return Ok(address); // Palauttaa 200 OK ja osoiteobjektin
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Virhe haettaessa osoitetta: {ex.Message}");
            }
        }

        // =======================
        // POST: api/addresses
        // Lisää uuden osoitteen (olettaen, että Address-malli sisältää tarvittavat kentät kuten UserId)
        // =======================
        [HttpPost]
        public ActionResult<Address> Create([FromBody] Address address)
        {
            try
            {
                if (address == null)
                    return BadRequest("Osoitetiedot puuttuvat."); // Palauttaa 400 Bad Request

                _db.Addresses.Add(address); // Lisätään uusi osoite
                _db.SaveChanges(); // Tallennetaan muutokset tietokantaan

                // Palauttaa 201 Created -vastauksen
                return CreatedAtAction(nameof(GetById), new { id = address.AddressId }, address);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Osoitteen lisäys epäonnistui: {ex.InnerException?.Message ?? ex.Message}");
            }
        }

        // =======================
        // PUT: api/addresses/{id}
        // Muokkaa olemassa olevaa osoitetta ID:n perusteella
        // =======================
        [HttpPut("{id}")]
        public ActionResult Update(int id, [FromBody] Address updatedAddress)
        {
            try
            {
                var address = _db.Addresses.Find(id); // Etsitään päivitettävä osoite

                if (address == null)
                    return NotFound($"Osoitetta id:llä {id} ei löydy."); // 404 jos ei löydy

                // Päivitetään Address-olion kentät
                address.StreetAddress = updatedAddress.StreetAddress;
                address.City = updatedAddress.City;
                address.PostalCode = updatedAddress.PostalCode;
                address.Country = updatedAddress.Country;
                address.IsDefault = updatedAddress.IsDefault;

                _db.SaveChanges(); // Tallennetaan muutokset
                return Ok($"Osoite (id {id}) päivitetty onnistuneesti."); // Palauttaa 200 OK
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Osoitteen päivitys epäonnistui: {ex.Message}");
            }
        }

        // =======================
        // DELETE: api/addresses/{id}
        // Poistaa osoitteen ID:n perusteella
        // =======================
        [HttpDelete("{id}")]
        public ActionResult Delete(int id)
        {
            try
            {
                var address = _db.Addresses.Find(id); // Etsitään poistettava osoite

                if (address == null)
                    return NotFound($"Osoitetta id:llä {id} ei löydy."); // 404 jos ei löydy

                _db.Addresses.Remove(address); // Poistetaan osoite
                _db.SaveChanges(); // Tallennetaan muutokset

                return Ok($"Osoite (id {id}) poistettu onnistuneesti."); // Palauttaa 200 OK
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Osoitteen poisto epäonnistui: {ex.Message}");
            }
        }

        // =======================
        // PUT: api/addresses/user/{userId}/default
        // Päivittää tai lisää käyttäjän oletusosoitteen.
        // Jos oletusosoite on jo olemassa, se päivitetään. Muuten luodaan uusi.
        // =======================
        [HttpPut("user/{userId}/default")]
        public ActionResult UpdateDefaultAddress(int userId, [FromBody] Address updatedAddress)
        {
            try
            {
                // Hae käyttäjän kaikki osoitteet
                var userAddresses = _db.Addresses.Where(a => a.UserId == userId).ToList();

                // Hae olemassa oleva oletusosoite (pitäisi olla vain yksi per käyttäjä)
                var defaultAddress = userAddresses.FirstOrDefault(a => a.IsDefault);

                if (defaultAddress == null)
                {
                    // Ei oletusosoitetta -> luodaan uusi osoite ja asetetaan se oletukseksi
                    updatedAddress.UserId = userId;
                    updatedAddress.IsDefault = true;
                    _db.Addresses.Add(updatedAddress);
                }
                else
                {
                    // Päivitetään olemassa oleva oletusosoite
                    defaultAddress.StreetAddress = updatedAddress.StreetAddress;
                    defaultAddress.City = updatedAddress.City;
                    defaultAddress.PostalCode = updatedAddress.PostalCode;
                    defaultAddress.Country = updatedAddress.Country;
                    defaultAddress.IsDefault = true; // Varmistetaan, että pysyy oletuksena
                }

                _db.SaveChanges(); // Tallennetaan muutokset
                return Ok("Oletusosoite päivitetty onnistuneesti.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Oletusosoitteen päivitys epäonnistui: {ex.Message}");
            }
        }
    }
}
