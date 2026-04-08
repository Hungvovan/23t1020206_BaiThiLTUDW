using Microsoft.AspNetCore.Mvc;
using SV23T1020206.BusinessLayers;
using SV23T1020206.Models.Catalog;
using SV23T1020206.Models.Common;
using SV23T1020206.Shop.AppCodes;

namespace SV23T1020206.Shop.Controllers
{
    public class ProductController : Controller
    {
        // Fix: Đổi tên hằng số đúng chính tả và dùng trong toàn bộ class
        private const string CUSTOMER_SEARCH = "CustomerSearchInput";
        private const int PAGE_SIZE = 8;

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            ViewBag.Categories = await SelectListHelper.Categories();
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(CUSTOMER_SEARCH);

            input ??= new ProductSearchInput
            {
                Page = 1,
                PageSize = PAGE_SIZE,
                SearchValue = "",
                CategoryID = 0,
                SupplierID = 0,
                MinPrice = 0,
                MaxPrice = 0
            };

            return View(input);
        }

        public async Task<IActionResult> Search(ProductSearchInput condition, int sort = 0)
        {
            condition.PageSize = PAGE_SIZE;

            // Lấy dữ liệu từ Service (DAL/BBL)
            var model = await CatalogDataService.ListProductsAsync(condition);
            var productList = model.DataItems;

            // --- ĐÃ XÓA: Logic RemoveAll sản phẩm trong giỏ hàng ---
            // (Vì khách hàng thường muốn thấy lại sản phẩm để so sánh hoặc mua thêm)

            // --- ĐÃ XÓA: Logic RemoveAll sản phẩm đã từng mua ---
            // (Đây chính là nguyên nhân làm mất sản phẩm của bạn!)

            // Xử lý sắp xếp thủ công trên danh sách
            switch (sort)
            {
                case 1: // Giá tăng dần
                    productList.Sort((a, b) => a.Price.CompareTo(b.Price));
                    break;
                case 2: // Giá giảm dần
                    productList.Sort((a, b) => b.Price.CompareTo(a.Price));
                    break;
                case 3: // Tên A-Z
                    productList.Sort((a, b) => (a.ProductName ?? "").CompareTo(b.ProductName ?? ""));
                    break;
                case 4: // Tên Z-A
                    productList.Sort((a, b) => (b.ProductName ?? "").CompareTo(a.ProductName ?? ""));
                    break;
            }

            ViewBag.Sort = sort;

            // Lưu lại điều kiện tìm kiếm vào Session
            ApplicationContext.SetSessionData(CUSTOMER_SEARCH, condition);

            return PartialView(model);
        }


        public async Task<IActionResult> Detail(int id)
        {
            // Fix: Lỗi so sánh 'int == null' luôn false. Id là kiểu int (Value Type) nên không bao giờ null.
            // Chỉ cần kiểm tra giá trị hợp lệ.
            if (id <= 0) return RedirectToAction(nameof(Index));

            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null) return RedirectToAction(nameof(Index));

            // Fix: Kiểm tra CategoryID có giá trị trước khi gọi BLL
            if (model.CategoryID.HasValue)
            {
                var category = await CatalogDataService.GetCategoryAsync(model.CategoryID.Value);
                ViewBag.CategoryName = category?.CategoryName ?? "Chưa phân loại";
            }

            return View(model);
        }
    }
}