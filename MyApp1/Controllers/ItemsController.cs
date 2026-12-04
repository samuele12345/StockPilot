using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using MyApp1.Data;
using MyApp1.Models;
using MyApp1.Services.Interfaces;
using System.Security.Claims;
using System.Xml.Serialization;
using Microsoft.Extensions.Configuration.Json;


namespace MyApp1.Controllers
{
    public class ItemsController : Controller
    {
        private readonly MyApp1Context _context;
        private readonly IBarcodeService _barcodeService;
        private readonly IConfiguration _configuration;

        public ItemsController(MyApp1Context context, IBarcodeService barcodeService, IConfiguration configuration)
        {
            _context = context;
            _barcodeService = barcodeService;
            _configuration = configuration;
        }

        public async Task<IActionResult> Index()
        {
            return View();
        }

        public IActionResult Create()
        {
            // Crea una SelectList per il dropdown delle categorie (Id = valore, Name = testo visualizzato)
            ViewBag.Category = new SelectList(_context.Categories, "Id", "Name");
            return View();
        }

        [HttpPost]
        // Bind limita il model binding solo alle proprietà specificate, prevenendo over-posting
        public async Task<IActionResult> Create([Bind("Id", "Name", "Price", "CategoryId", "Img")] Items item)
        {
            if (!ModelState.IsValid)
            {
                ModelState.AddModelError("", "Invalid data inserted");
                ViewBag.Category = new SelectList(_context.Categories, "Id", "Name", item.CategoryId);
                return View(item);
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            item.Name = item.Name.Trim();
            bool itemExists = await _context.Item
            .AnyAsync(x => x.Name == item.Name && x.Price == item.Price && x.UserId == userId);

            if (itemExists)
            {
                ModelState.AddModelError("", "An item with the same name and price already exists.");
                ViewBag.Category = new SelectList(_context.Categories, "Id", "Name", item.CategoryId);
                return View(item);
            }

            bool nameExists = await _context.Item.AnyAsync(i => i.Name == item.Name);

            if (nameExists)
            {
                ModelState.AddModelError("Name", "Name is already used!");
                return View(item);
            }

            item.UserId = userId;
            string serNumName;

            do
            {
                serNumName = $"SKP-{DateTime.Now.Year}-{Guid.NewGuid().ToString("N")[..12].ToUpperInvariant()}";
            } while(await _context.SerialNumbers.AnyAsync(s => s.Name == serNumName));

            // AGGIUNGERE SALVATAGGIO BLOB

            SerialNumber sNum = new SerialNumber
            {
                Name = serNumName,
                ImgUrl = $"{_configuration["Cdn:Endpoint"]}/{User.FindFirstValue(ClaimTypes.NameIdentifier)}/{serNumName}.png",
                Item = item
            };

            item.SerNumber = sNum;

            _context.Item.Add(item);
            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Edit(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var item = await _context.Item.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);

            if(item == null)
            {
                return NotFound();
            }

            ViewBag.Category = new SelectList(_context.Categories, "Id", "Name", item?.CategoryId);
            return View(item);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, [Bind("Id", "Name", "Price", "CategoryId", "Img")] Items item)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var existingItem = await _context.Item
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);

            if(existingItem == null)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                item.UserId = userId;
                //item.SerialId = existingItem.SerialId;

                _context.Update(item);
                await _context.SaveChangesAsync();
                return RedirectToAction("Index", "Items");
            }
            ViewBag.Category = new SelectList(_context.Categories, "Id", "Name", item.CategoryId);
            return RedirectToAction("Index", "Items");
        }

        public async Task<IActionResult> GetItems(string input)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(input))
            {
                return Json(await _context.Item
                    .Where(it => it.UserId == userId)
                    .Select(i => new
                    {
                        Id = i.Id,
                        Image = i.Img,
                        Name = i.Name,
                        Price = i.Price,
                        SerNum = i.SerNumber.Name,
                        Categ = i.Category.Name,

                    })
                    .ToListAsync());
            }

            return Json(await _context.Item
                    .Where(it => it.UserId == userId && (it.Name.Contains(input) || (it.Category != null && it.Category.Name.Contains(input)) || (it.SerNumber != null && it.SerNumber.Name.Contains(input))))
                    .Select(i => new
                    {
                        Id = i.Id,
                        Name = i.Name,
                        Price = i.Price,
                        SerNum = i.SerNumber.Name,
                        Categ = i.Category.Name

                    })
                    .ToListAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteItem(int id)
        {
            var UserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var item = await _context.Item.FirstOrDefaultAsync(i => i.UserId.Equals(UserId) && i.Id == id);

            if(item == null)
            {
                return NotFound();
            }

            _context.Remove(item);

            await _context.SaveChangesAsync();

            return Ok();
        }


        /*
        public async Task<IActionResult> Delete(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var item = await _context.Item.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);

            if(item == null)
            {
                return NotFound();
            }

            return View(item);
        }

        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var item = await _context.Item.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
         
            if(item != null)
            {
                _context.Item.Remove(item);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Index");
        }

        */

        public IActionResult AboutUs()
        {
            return View();
        }


        [HttpGet]
        public async Task<IActionResult> GetImage(int id)
        {
            var product = await _context.Item.FirstOrDefaultAsync(p => p.Id == id);

            if(product == null)
            {
                return NotFound();
            }

            var barcode = _barcodeService.GenerateBarcode(product.SerNumber.Name);

            return File(barcode, "image/png");
        }


        /*
        public IActionResult Overview() // IActionResult cntienen tutte le tipologie di possibili dati ritornabili
        {
            var item = new Items() { Name="Keyboard", isLogged=true};
            return View(item);
        }

        // Action parameters: actions utili a ricevere dati da diverse sorgenti: url, query e form
        // Il nome del parametro 'id' deve corrispondere al nome nella route {id?} o nella query string
        // Funziona con: /Items/Edit/3 (route param) oppure /Items/Edit?id=3 (query string)

        public IActionResult Edit(int id)
        {
            return Content("id: " + id);
        }

        [HttpPost]
        public IActionResult Submit(string name)
        {
            var item = new Items();
            if(name != null)
            {
                item.Name = name;
            }
            else
            {
                item.Name = "Inserire un valore";
            }
            
            item.isLogged = true;
            return View("Overview", item);
        }

        */
    }
}
