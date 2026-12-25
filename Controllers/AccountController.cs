using System.Linq;
using System.Web.Mvc;
using QuanTraSua.Models;

namespace QuanTraSua.Controllers
{
    public class AccountController : Controller
    {
        private TraSuaDbContext db = new TraSuaDbContext();

        [HttpGet]
        public ActionResult Login()
        {
            if (Session["UserID"] != null)
                return RedirectToAction("Index", "Home");
            return View();
        }

        [HttpPost]
        public ActionResult Login(string username, string password)
        {
            username = (username ?? "").Trim();
            password = (password ?? "").Trim();

            var user = db.Users.FirstOrDefault(u => u.Username == username && u.Password == password);
            if (user != null)
            {
                Session["UserID"] = user.UserID;
                Session["Username"] = user.Username;
                Session["FullName"] = string.IsNullOrEmpty(user.FullName) ? user.Username : user.FullName;
                return RedirectToAction("Index", "Home");
            }

            ViewBag.Error = "Sai tên đăng nhập hoặc mật khẩu.";
            return View();
        }

        public ActionResult Logout()
        {
            Session.Clear();
            return RedirectToAction("Login");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}