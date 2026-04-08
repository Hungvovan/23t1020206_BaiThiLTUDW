using Microsoft.AspNetCore.Mvc;
using SV23T1020206.DataLayers.SQLServer;
using SV23T1020206.Models.Common;

namespace SV23T1020206.Admin.Controllers
{
    public class TestController : Controller
    {
        public async Task<IActionResult> Index(int page = 1, int pageSize = 10, string searchValue = "")
        {
            var input = new PaginationSearchInput()
            {
                Page = page,
                PageSize = pageSize,
                SearchValue = searchValue
            };
            string connectionString = "Server=LAPTOP-1V3LMTNP\\SQLEXPRESS;Database=LiteCommerceDB;User Id=sa;Password=123;MultipleActiveResultSets=true;TrustServerCertificate=True";
            var repository = new CustomerRepository(connectionString);
            var result = await repository.ListAsync(input);
            return Json(result);
        }
    }
}
