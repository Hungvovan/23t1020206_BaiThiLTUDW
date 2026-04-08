using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV23T1020206.BusinessLayers;
using SV23T1020206.Models.Partner;
using SV23T1020206.Shop.AppCodes;
using static SV23T1020206.BusinessLayers.SecurityDataService.UserAccountService;

namespace SV23T1020206.Shop.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        /// <summary>
        /// Giao diện đăng nhập
        /// </summary>
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login() => View();

        /// <summary>
        /// Xử lý đăng nhập khách hàng
        /// </summary>
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> Login(string userName, string password)
        {
            ViewBag.UserName = userName;
            if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập tên đăng nhập và mật khẩu");
                return View();
            }

            // Sử dụng MD5 để khớp với mật khẩu trong DB
            var result = await SecurityDataService.UserAccountService.Authorize(UserTypes.Customer, userName, CryptHelper.HashMD5(password));
            if (result == null)
            {
                ModelState.AddModelError("Error", "Đăng nhập thất bại. Sai tài khoản hoặc mật khẩu.");
                return View();
            }

            var userData = new WebUserData()
            {
                UserId = result.UserId,
                UserName = result.UserName,
                DisplayName = result.DisplayName,
                Photo = result.Photo,
                Roles = result.RoleNames.Split(',').ToList()
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, userData.CreatePrincipal());
            return RedirectToAction("Index", "Home");
        }

        /// <summary>
        /// Đăng xuất
        /// </summary>
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        /// <summary>
        /// Giao diện đăng ký
        /// </summary>
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Register()
        {
            ViewBag.ProvinceList = await DictionaryDataService.ListProvincesAsync();
            return View();
        }

        /// <summary>
        /// Xử lý đăng ký tài khoản mới
        /// </summary>
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(string userName, string password, string confirmPassword,
                                           string displayName, string phone, string province, string address)
        {
            // 1. Kiểm tra mật khẩu khớp
            if (password != confirmPassword)
            {
                ModelState.AddModelError("Error", "Mật khẩu xác nhận không khớp");
                ViewBag.ProvinceList = await DictionaryDataService.ListProvincesAsync();
                return View();
            }

            // 2. Kiểm tra email tồn tại (Tránh lỗi SqlException Unique Key)
            bool isEmailAvailable = await PartnerDataService.ValidatelCustomerEmailAsync(userName);
            if (!isEmailAvailable)
            {
                ModelState.AddModelError("Error", "Email này đã được sử dụng bởi một tài khoản khác.");
                ViewBag.ProvinceList = await DictionaryDataService.ListProvincesAsync();
                return View();
            }

            // 3. Chuẩn bị dữ liệu
            var customerData = new Customer()
            {
                CustomerName = displayName,
                ContactName = displayName,
                Email = userName,
                Phone = phone,
                Province = province,
                Address = address,
                IsLocked = false
            };

            // 4. Gọi hàm Register từ BBL (Hàm này đã được sửa để lưu cả mật khẩu băm MD5)
            int id = await SecurityDataService.UserAccountService.Register(customerData, CryptHelper.HashMD5(password));

            if (id > 0)
            {
                TempData["Success"] = "Đăng ký thành công! Vui lòng đăng nhập.";
                return RedirectToAction("Login");
            }
            else
            {
                ModelState.AddModelError("Error", "Đăng ký thất bại. Vui lòng thử lại sau.");
                ViewBag.ProvinceList = await DictionaryDataService.ListProvincesAsync();
                return View();
            }
        }

        /// <summary>
        /// Giao diện thông tin cá nhân
        /// </summary>
        public async Task<IActionResult> Profile()
        {
            var userData = User.GetUserData();
            if (userData == null) return RedirectToAction("Login");

            // Lấy dữ liệu thực tế từ Database thay vì chỉ lấy từ Cookie
            var customer = await PartnerDataService.GetCustomerAsync(int.Parse(userData.UserId));

            ViewBag.ProvinceList = await DictionaryDataService.ListProvincesAsync();
            return View(customer); // Truyền Model Customer vào View Profile.cshtml
        }

        /// <summary>
        /// Cập nhật thông tin cá nhân
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(string displayName, string phone, string province, string address)
        {
            var userData = User.GetUserData();

            var customerData = new Customer()
            {
                CustomerID = int.Parse(userData.UserId),
                CustomerName = displayName,
                ContactName = displayName,
                Email = userData.UserName, // Email không đổi
                Phone = phone,
                Province = province,
                Address = address,
                IsLocked = false
            };

            // Tận dụng hàm Update đã sửa trong BBL
            bool success = await SecurityDataService.UserAccountService.UpdateCustomerProfile(customerData);

            if (success)
            {
                // Thông báo thành công (có thể dùng TempData để hiện Alert ở View)
                return RedirectToAction("Profile");
            }

            ModelState.AddModelError("Error", "Cập nhật thông tin không thành công.");
            ViewBag.ProvinceList = await DictionaryDataService.ListProvincesAsync();
            return View("Profile", customerData);
        }

        /// <summary>
        /// Giao diện đổi mật khẩu
        /// </summary>
        public IActionResult ChangePassword() => View();

        /// <summary>
        /// Xử lý đổi mật khẩu
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            var userData = User.GetUserData();

            // 1. Kiểm tra khớp mật khẩu mới
            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError("Error", "Xác nhận mật khẩu mới không khớp");
                return View();
            }

            // 2. Kiểm tra mật khẩu cũ (Authorize)
            var authorizeResult = await SecurityDataService.UserAccountService.Authorize(UserTypes.Customer, userData.UserName, CryptHelper.HashMD5(oldPassword));
            if (authorizeResult == null)
            {
                ModelState.AddModelError("Error", "Mật khẩu cũ không chính xác");
                return View();
            }

           
            bool success = await SecurityDataService.UserAccountService.ChangePassword(
                                UserTypes.Customer,
                                userData.UserName,
                                CryptHelper.HashMD5(oldPassword),
                                CryptHelper.HashMD5(newPassword)
                            );

            if (!success)
            {
                ModelState.AddModelError("Error", "Đổi mật khẩu thất bại, vui lòng thử lại.");
                return View();
            }

            // Đổi thành công thì về trang chủ hoặc Profile
            TempData["Success"] = "Đổi mật khẩu thành công!";
            return RedirectToAction("Profile");
        }
    }
}