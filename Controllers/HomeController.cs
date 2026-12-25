using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using QuanTraSua.Models;

namespace QuanTraSua.Controllers
{
    public class HomeController : Controller
    {
        private TraSuaDbContext db = new TraSuaDbContext();

        private bool IsLoggedIn() => Session["UserID"] != null;

        private List<CartItem> GetCart()
        {
            var cart = Session["Cart"] as List<CartItem>;
            if (cart == null)
            {
                cart = new List<CartItem>();
                Session["Cart"] = cart;
            }
            return cart;
        }

        public ActionResult Index()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var products = db.Products.OrderBy(p => p.ProductID).ToList();
            ViewBag.CartCount = GetCart().Sum(x => x.Quantity);
            return View(products);
        }

        [HttpPost]
        public ActionResult AddToCart(int id, int quantity = 1)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (quantity < 1) quantity = 1;

            var product = db.Products.Find(id);
            if (product != null)
            {
                var cart = GetCart();
                var item = cart.FirstOrDefault(x => x.ProductID == id);
                if (item != null)
                    item.Quantity += quantity;
                else
                    cart.Add(new CartItem
                    {
                        ProductID = product.ProductID,
                        ProductName = product.ProductName,
                        Price = product.Price,
                        Quantity = quantity
                    });

                TempData["Success"] = $"Đã thêm {quantity} ly {product.ProductName} vào giỏ hàng.";
            }
            return RedirectToAction("Index");
        }

        public ActionResult Cart()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            var cart = GetCart();
            ViewBag.CartCount = cart.Sum(x => x.Quantity);
            return View(cart);
        }

        public ActionResult RemoveFromCart(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            var cart = GetCart();
            var item = cart.FirstOrDefault(x => x.ProductID == id);
            if (item != null) cart.Remove(item);
            return RedirectToAction("Cart");
        }

        [HttpPost]
        public ActionResult Checkout()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            var cart = GetCart();
            if (!cart.Any())
            {
                TempData["Error"] = "Giỏ hàng đang trống.";
                return RedirectToAction("Cart");
            }

            var order = new QuanTraSua.Models.Order
            {
                OrderDate = DateTime.Now,
                TotalAmount = cart.Sum(x => x.SubTotal),
                UserID = (int)Session["UserID"]
            };

            db.Orders.Add(order);
            db.SaveChanges();

            foreach (var item in cart)
            {
                db.OrderDetails.Add(new QuanTraSua.Models.OrderDetail
                {
                    OrderID = order.OrderID,
                    ProductID = item.ProductID,
                    Quantity = item.Quantity,
                    UnitPrice = item.Price
                });
            }
            db.SaveChanges();

            Session["Cart"] = null;
            return RedirectToAction("Invoice", new { id = order.OrderID });
        }

        public ActionResult Invoice(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var order = db.Orders
                .Include(o => o.User)
                .Include(o => o.OrderDetails.Select(d => d.Product))
                .FirstOrDefault(o => o.OrderID == id);

            if (order == null) return HttpNotFound();
            ViewBag.CartCount = GetCart().Sum(x => x.Quantity);
            return View(order);
        }

        public ActionResult Orders()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var orders = db.Orders
                .Include(o => o.User)
                .OrderByDescending(o => o.OrderDate)
                .ToList();

            ViewBag.CartCount = GetCart().Sum(x => x.Quantity);
            return View(orders);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}