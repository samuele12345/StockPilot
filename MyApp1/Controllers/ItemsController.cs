using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;
using MyApp1.Data;
using MyApp1.Models;
using MyApp1.Services.Interfaces;
using MyApp1.ViewModels;
using System.Security.Claims;
using System.Text.Json;
using System.Xml.Serialization;



namespace MyApp1.Controllers
{
    public class ItemsController : Controller
    {
        private readonly MyApp1Context _context;
        private readonly IBarcodeService _barcodeService;
        private readonly IBlobService _blobservice;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ItemsController> _logger;

        public ItemsController(MyApp1Context context, IBarcodeService barcodeService, IBlobService blobservice, IConfiguration configuration, ILogger<ItemsController> logger)
        {
            _context = context;
            _barcodeService = barcodeService;
            _blobservice = blobservice;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.Category = new SelectList(_context.Categories, "Id", "Name");
            return View();
        }

        /*
        public IActionResult Create()
        {
            // Crea una SelectList per il dropdown delle categorie (Id = valore, Name = testo visualizzato)
            ViewBag.Category = new SelectList(_context.Categories, "Id", "Name");
            return View();
        }
        */
        

        [HttpPost]
        // Bind limita il model binding solo alle proprietà specificate, prevenendo over-posting
        public async Task<IActionResult> Create(CreateViewModel itemViewM)
        {
            if (!ModelState.IsValid)
            {
                ModelState.AddModelError("", "Invalid data inserted");
                ViewBag.Category = new SelectList(_context.Categories, "Id", "Name", itemViewM.CategoryId);
                ViewBag.OpenCreateModal = true;

                if (itemViewM.Image == null)
                {
                    ModelState.AddModelError("Image", "Insert an image!");
                    ViewBag.Category = new SelectList(_context.Categories, "Id", "Name", itemViewM.CategoryId);
                    ViewBag.OpenCreateModal = true;

                    return View("Index", itemViewM);
                }

                if (itemViewM.Image.Length > 2097152)
                {
                    ModelState.AddModelError("Image", "Image size limit: 2Mb");
                    ViewBag.Category = new SelectList(_context.Categories, "Id", "Name", itemViewM.CategoryId);
                    ViewBag.OpenCreateModal = true;

                    return View("Index", itemViewM);
                }

                return View("Index", itemViewM);
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            itemViewM.Name = itemViewM.Name.Trim();
            bool itemExists = await _context.Item
            .AnyAsync(x => x.Name == itemViewM.Name && x.Price == itemViewM.Price && x.UserId == userId);

            if (itemExists)
            {
                ModelState.AddModelError("", "An item with the same name and price already exists.");
                ViewBag.Category = new SelectList(_context.Categories, "Id", "Name", itemViewM.CategoryId);
                ViewBag.OpenCreateModal = true;

                return View("Index", itemViewM);
            }

            bool nameExists = await _context.Item.AnyAsync(i => i.Name == itemViewM.Name);

            if (nameExists)
            {
                ModelState.AddModelError("Name", "Name is already used!");
                ViewBag.Category = new SelectList(_context.Categories, "Id", "Name", itemViewM.CategoryId);
                ViewBag.OpenCreateModal = true;

                return View("Index", itemViewM);
            }

            

            string serNumName;

            do
            {
                serNumName = $"SKP-{DateTime.Now.Year}-{Guid.NewGuid().ToString("N")[..12].ToUpperInvariant()}";
            } while(await _context.SerialNumbers.AnyAsync(s => s.Name == serNumName));

            var codeString = _barcodeService.GenerateBarcode(serNumName);

            if (codeString == null || codeString.Length == 0)
            {
                ModelState.AddModelError("Img", "Errore in barcode creation!");
                ViewBag.Category = new SelectList(_context.Categories, "Id", "Name", itemViewM.CategoryId);
                ViewBag.OpenCreateModal = true;

                return View("Index", itemViewM);
            }

            Items item = new Items
            {
                Name = itemViewM.Name,
                Price = itemViewM.Price!.Value,
                CategoryId = itemViewM.CategoryId!.Value,
                UserId = userId
            };

            using var streamCode = new MemoryStream(codeString);
            
            var imgUrl = await _blobservice.UploadFile(streamCode, itemViewM.Image.OpenReadStream(), item.UserId, serNumName, _configuration["Cdn:Endpoint"]);

            SerialNumber sNum = new SerialNumber
            {
                Name = serNumName,
                ImgUrl = imgUrl.BarcodeUrl(),
                Item = item
            };

            item.SerNumber = sNum;
            item.ProdImgPath = imgUrl.ImgProdUrl();

            _context.Item.Add(item);
            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        
        public async Task<IActionResult> Edit(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var item = await _context.Item
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);

            if(item == null)
            {
                return NotFound();
            }

            return Json(new Items
            {
                Id = item.Id,
                Name = item.Name,
                Price = item.Price,
                CategoryId = item.CategoryId
            });
        }

        

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([FromForm] CreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ModelState.AddModelError("", "Invalid data inserted!");
                ViewBag.Category = new SelectList(_context.Categories, "Id", "Name", model.CategoryId);
                ViewBag.OpenEditModal = true;
                
                return View("Index", model);
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var existingItem = await _context.Item
                .FirstOrDefaultAsync(x => x.Id == model.Id && x.UserId == userId);

            if(existingItem == null)
            {
                return NotFound();
            }

            model.Name = model.Name.Trim();
            bool itemExists = await _context.Item
            .AnyAsync(x => x.Name == model.Name && x.Price == model.Price && x.UserId == userId && x.Id != model.Id);

            if (itemExists)
            {
                ModelState.AddModelError("", "An item with the same name and price already exists.");
                ViewBag.Category = new SelectList(_context.Categories, "Id", "Name", model.CategoryId);
                ViewBag.OpenEditModal = true;

                return View("Index", model);
            }

            bool nameExists = await _context.Item.AnyAsync(i => i.Name == model.Name && i.Id != model.Id);

            if (nameExists)
            {
                ModelState.AddModelError("Name", "Name is already used!");
                ViewBag.Category = new SelectList(_context.Categories, "Id", "Name", model.CategoryId);
                ViewBag.OpenEditModal = true;

                return View("Index", model);
            }

            if (existingItem.Name == model.Name && existingItem.Price == model.Price!.Value && existingItem.CategoryId == model.CategoryId!.Value && model.Image == null)
            {
                ModelState.AddModelError("", "No item values were modified!");
                ViewBag.Category = new SelectList(_context.Categories, "Id", "Name", model.CategoryId);
                ViewBag.OpenEditModal = true;
                ViewBag.Id = model.Id;

                return View("Index", model);
            }
            if (existingItem.Name != model.Name)
            {
                existingItem.Name = model.Name;
            }
            if (existingItem.Price != model.Price!.Value)
            {
                existingItem.Price = model.Price!.Value;
            }
            if (existingItem.CategoryId != model.CategoryId!.Value)
            {
                existingItem.CategoryId = model.CategoryId!.Value;
            }
            if(model.Image != null)
            {
                await _blobservice.UpdateImg(existingItem.ProdImgPath.Replace($"{_configuration["Cdn:Endpoint"]}/stockpilot-images/", ""), model.Image.OpenReadStream());
                existingItem.ImageVersion++;
            }

            var response = await _context.SaveChangesAsync();


            ViewBag.Success = true;
            return RedirectToAction("Index");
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
                        Image = i.ProdImgPath,
                        Name = i.Name,
                        Price = i.Price,
                        SerNum = i.SerNumber.Name,
                        Categ = i.Category.Name,
                        ImageVers = i.ImageVersion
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
                        Categ = i.Category.Name,
                        Image = i.ProdImgPath
                    })
                    .ToListAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteItem(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var item = await _context.Item.Include(i => i.SerNumber).FirstOrDefaultAsync(i => i.UserId.Equals(userId) && i.Id == id);

            if(item == null)
            {
                return NotFound();
            }

            _context.Remove(item);

            await _context.SaveChangesAsync();
            
            var itemBarcodeName = item.SerNumber?.ImgUrl.Replace($"{_configuration["Cdn:Endpoint"]}/stockpilot-images/", "");
            var itemProdName = item.ProdImgPath?.Replace($"{_configuration["Cdn:Endpoint"]}/stockpilot-images/", "");

            if (string.IsNullOrWhiteSpace(itemBarcodeName) || string.IsNullOrWhiteSpace(itemProdName))
            {
                return BadRequest("Invalid image paths!");
            }

            try
            {
                // implementare Background Service e retry o Azure Storage Queue?
                await _blobservice.DeleteFile(itemBarcodeName, itemProdName);
            }
            catch(Exception e)
            {
                _logger.LogError(e, "Error in item {SerialNumberName} images deletion!", item.SerNumber.Name);
            }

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
