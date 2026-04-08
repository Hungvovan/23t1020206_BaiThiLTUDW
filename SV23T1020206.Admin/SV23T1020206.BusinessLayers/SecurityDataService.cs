using SV23T1020206.DataLayers.Interfaces;
using SV23T1020206.DataLayers.SQLServer;
using SV23T1020206.Models.Partner;
using SV23T1020206.Models.Security;

namespace SV23T1020206.BusinessLayers
{
    /// <summary>
    /// Lớp cung cấp các chức năng/ nghiệp vụ liên quan đến quản lý bảo mật của hệ thống
    /// </summary>
    public static class SecurityDataService
    {
        public static class UserAccountService
        {
            private static readonly IUserAccountRepository employeeAccountDB;
            private static readonly IUserAccountRepository customerAccountDB;
            static UserAccountService()
            {
                employeeAccountDB = new EmployeeAccountRepository(Configuration.ConnectionString);
                customerAccountDB = new CustomerAccountRepository(Configuration.ConnectionString);
            }

            public static async Task<UserAccount?> Authorize(UserTypes userType, string username, string password)
            {
                if (userType == UserTypes.Employee)
                    return await employeeAccountDB.AuthorizeAsync(username, password);
                else
                    return await customerAccountDB.AuthorizeAsync(username, password);
            }

            public static async Task<bool> ChangePassword(UserTypes userType, string username, string password, string newPassword)
            {
                if (userType == UserTypes.Employee)
                    return await employeeAccountDB.ChangePasswordAsync(username, password);
                else
                    return await customerAccountDB.ChangePasswordAsync(username, password);
            }

            public static async Task<int> Register(Customer data, string password)
            {
                // Vì CustomerRepository của bạn không có cột Password trong hàm AddAsync,
                // Ta phải thực hiện 2 bước để không vi phạm quy tắc:
                // Bước 1: Thêm thông tin khách hàng vào bảng Customers (Password sẽ null)
                // Bước 2: Gọi ChangePasswordAsync để cập nhật mật khẩu vừa nhập vào

                // 1. Thêm khách hàng (Sử dụng CustomerRepository có sẵn)
                var customerRepo = new CustomerRepository(Configuration.ConnectionString);
                int customerId = await customerRepo.AddAsync(data);

                if (customerId > 0)
                {
                    // 2. Cập nhật mật khẩu (Sử dụng CustomerAccountRepository có sẵn hàm ChangePasswordAsync)
                    var accountRepo = new CustomerAccountRepository(Configuration.ConnectionString);
                    await accountRepo.ChangePasswordAsync(data.Email, password);
                    return customerId;
                }
                return -1;
            }

            public static async Task<bool> UpdateCustomerProfile(Customer data)
            {
                var customerRepo = new CustomerRepository(Configuration.ConnectionString);
                return await customerRepo.UpdateAsync(data);
            }


            public enum UserTypes
            {
                Employee,
                Customer
            }

        }
    }
}
