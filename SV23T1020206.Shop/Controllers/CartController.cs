using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV23T1020206.BusinessLayers;
using SV23T1020206.Models.Sales;
using SV23T1020206.Shop.AppCodes;

namespace SV23T1020206.Shop.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        /// <summary>
        /// Hiển thị danh sách mặt hàng hiện có trong giỏ hàng
        /// </summary>
        public IActionResult Index()
        {

            var model = ShoppingCartHelper.GetShoppingCart();

            // Đảm bảo model truyền vào View là IEnumerable<OrderDetailViewInfo>
            return View(model);
        }

        /// <summary>
        /// Thêm sản phẩm vào giỏ hàng 
        /// </summary>

        public async Task<IActionResult> AddToCart(int id, int quantity = 1)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return RedirectToAction("Index", "Product"); // Nếu ko thấy SP thì về trang chủ SP

            var data = new OrderDetailViewInfo()
            {
                ProductID = product.ProductID,
                ProductName = product.ProductName,
                Unit = product.Unit,
                Photo = product.Photo,
                Quantity = quantity,
                SalePrice = product.Price
            };

            ShoppingCartHelper.AddItemToCart(data);

            return RedirectToAction("Index");
        }

        /// <summary>
        /// Cập nhật số lượng mặt hàng
        /// </summary>
        [HttpPost]
        public IActionResult UpdateQuantity(int productID, int quantity)
        {
            if (quantity > 0)
            {
                var cart = ShoppingCartHelper.GetShoppingCart();
                var item = cart.FirstOrDefault(x => x.ProductID == productID);
                if (item != null)
                {
                    ShoppingCartHelper.UpdateCartItem(productID, quantity, item.SalePrice);
                }
            }
            return RedirectToAction("Index");
        }

        /// <summary>
        /// Xóa sản phẩm khỏi giỏ
        /// </summary>
        public IActionResult RemoveFromCart(int id)
        {
            ShoppingCartHelper.DeleteCartItem(id);
            return RedirectToAction("Index");
        }

        /// <summary>
        /// Làm trống giỏ hàng
        /// </summary>
        public IActionResult ClearCart()
        {
            ShoppingCartHelper.ClearCart();
            return RedirectToAction("Index");
        }

        /// <summary>
        /// Chốt đơn hàng
        /// </summary>
        // GET: /Cart/Checkout
        // Hiển thị trang xác nhận và chọn phương thức thanh toán
        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var cart = ShoppingCartHelper.GetShoppingCart();
            if (cart.Count == 0) return RedirectToAction("Index");

            return View(cart);
        }

        // POST: /Cart/Checkout
        // Xử lý lưu đơn hàng khi người dùng bấm nút "Xác nhận"
        [HttpPost]
        public async Task<IActionResult> Checkout(string paymentMethod)
        {
            try
            {
                var cart = ShoppingCartHelper.GetShoppingCart();
                if (cart.Count == 0) return RedirectToAction("Index");

                var userData = User.GetUserData();
                if (userData == null) return RedirectToAction("Login", "Account");

                int userID = int.Parse(userData.UserId);
                var customer = await PartnerDataService.GetCustomerAsync(userID);

                // 1. Tạo đơn hàng
                Order order = new()
                {
                    CustomerID = customer.CustomerID,
                    OrderTime = DateTime.Now,
                    DeliveryProvince = customer.Province ?? "",
                    DeliveryAddress = customer.Address ?? "",
                    Status = OrderStatusEnum.New
                };

                int orderID = await SalesDataService.AddOrderAsync(order);

                if (orderID > 0)
                {
                    // 2. Lưu chi tiết đơn hàng
                    foreach (var item in cart)
                    {
                        await SalesDataService.AddDetailAsync(new OrderDetail()
                        {
                            OrderID = orderID,
                            ProductID = item.ProductID,
                            Quantity = item.Quantity,
                            SalePrice = item.SalePrice
                        });
                    }

                    // 3. Dọn dẹp giỏ hàng
                    ShoppingCartHelper.ClearCart();

                    // 4. Chuyển hướng sang trang thành công (Để khách chọn tiếp tục mua hoặc xem lịch sử)
                    return RedirectToAction("OrderSuccess", new { id = orderID });
                }

                TempData["ErrorMessage"] = "Không thể tạo đơn hàng.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi: " + ex.Message;
                return RedirectToAction("Index");
            }
        }
        public IActionResult OrderSuccess(int id)
        {
            ViewBag.OrderID = id;
            return View();
        }

        /// <summary>
        /// Lịch sử mua hàng
        /// </summary>
        public async Task<IActionResult> History(int page = 1)
        {
            var userData = User.GetUserData();
            if (userData == null || string.IsNullOrEmpty(userData.UserId))
                return RedirectToAction("Login", "Account");

            int userID = int.Parse(userData.UserId);
            int pageSize = 5; // Mỗi trang hiện 5 đơn hàng

            // Lấy toàn bộ danh sách đơn hàng của khách
            var allOrders = await SalesDataService.ListOrderCustomerAsyncs(userID);
            allOrders = allOrders.OrderByDescending(x => x.OrderTime).ToList();

            // Tính toán phân trang
            int totalOrders = allOrders.Count;
            var pagedOrders = allOrders.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            var history = new List<OrderDetailViewHistory>();
            foreach (var i in pagedOrders)
            {
                history.Add(new OrderDetailViewHistory()
                {
                    OrderID = i.OrderID,
                    OrderTime = i.OrderTime,
                    Status = i.Status,
                    DeliveryAddress = i.DeliveryAddress,
                    LstOrderDetails = await SalesDataService.ListDetailsAsync(i.OrderID)
                });
            }

            // Gửi thông tin phân trang qua ViewBag
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalOrders / pageSize);

            return View(history);
        }
    }
}