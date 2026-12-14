using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MyClinicProject_VersionOne.Services
{
    public class EmployeeService:BaseService
    {

        public async Task<(bool Success, EmployeeResponseModel? Data, string ErrorMessage)> CreateEmployeeAsync(EmployeeRegistrationRequestModel newEmployee)
        {
            return await SendPostRequestAsync<EmployeeResponseModel, EmployeeRegistrationRequestModel>("/employees/", newEmployee);
        }

        public async Task<(bool Success, List<EmployeeListModel>? Data, string ErrorMessage)> GetEmployeesAsync()
        {
            // استدعاء دالة SendGetRequestAsync الموروثة من BaseService
            return await SendGetRequestAsync<List<EmployeeListModel>>("/employees/");
        }


        // 1. جلب التفاصيل الكاملة لفتح نافذة التعديل (يحتاج كل الحقول لتعبئة المربعات)
        public async Task<(bool Success, EmployeeDetailResponseModel? Data, string ErrorMessage)> GetEmployeeByIdAsync(
            int employeeId)
        {
            return await SendGetRequestAsync<EmployeeDetailResponseModel>($"/employees/{employeeId}");
        }

        // 2. إرسال التعديلات واستقبال EmployeeResponseModel كما تستخدمه في الإنشاء
        public async Task<(bool Success, EmployeeResponseModel? Data, string ErrorMessage)> UpdateEmployeeAsync(
            int employeeId,
            EmployeeUpdateRequestModel model)
        {
            return await SendPutRequestAsync<EmployeeResponseModel, EmployeeUpdateRequestModel>(
                $"/employees/{employeeId}",
                model
            );
        }
    }
}
