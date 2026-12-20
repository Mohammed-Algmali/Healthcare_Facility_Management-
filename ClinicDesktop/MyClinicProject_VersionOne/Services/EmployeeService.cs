// ==============================================================================
// خدمة التواصل مع نقاط نهاية الموظفين والأطباء في خادم FastAPI (EmployeeService)
//
// المسؤوليات الرئيسية:
// 1. التحقق المسبق من صلاحيات المستخدم في الجلسة (UserSession) قبل إرسال الطلبات.
// 2. إرسال طلبات تسجيل موظف جديد (POST /employees/).
// 3. جلب قائمة الموظفين وتفاصيلهم وتحديث بياناتهم (تُستكمل صلاحياتها في المراحل القادمة).
// ==============================================================================

using System.Collections.Generic;
using System.Threading.Tasks;


namespace MyClinicProject_VersionOne.Services
{
    /// <summary>
    /// طبقة الخدمة المسؤولة عن تنفيذ عمليات CRUD الخاصة بالموظفين والأطباء عبر HTTP.
    /// </summary>
    public class EmployeeService : BaseService
    {
        // =====================================================================
        // 1. تسجيل موظف أو طبيب جديد (محمي بصلاحية employees.create)
        // =====================================================================

        /// <summary>
        /// إرسال بيانات حساب الموظف وبياناته المهنية إلى السيرفر لإنشاء سجله وعضويته في المنشأة.
        /// </summary>
        public async Task<(bool Success, EmployeeResponseModel? Data, string ErrorMessage)> CreateEmployeeAsync(
            EmployeeRegistrationRequestModel newEmployee)
        {
            // 1. التحقق المسبق من امتلاك صلاحية إضافة موظف قبل إجراء أي اتصال بالشبكة
            if (!UserSession.HasPermission(PermissionCodes.Employees.Create))
            {
                return (false, null, "ليس لديك صلاحية إضافة موظف أو طبيب جديد.");
            }

            // 2. التحقق من عدم تمرير كائن طلب فارغ
            if (newEmployee == null)
            {
                return (false, null, "بيانات الموظف المرسلة غير مكتملة.");
            }

            // 3. إرسال طلب الإنشاء إلى مسار FastAPI واستقبال بيانات الموظف المسجّل
            return await SendPostRequestAsync<EmployeeResponseModel, EmployeeRegistrationRequestModel>(
                "/employees/",
                newEmployee
            );
        }


        /// <summary>
        /// استرجاع قائمة الموظفين المسجلين وفق نطاق صلاحية المستخدم الحالي.
        /// </summary>
        // =============================================================================
        // جلب قائمة الموظفين
        // =============================================================================
        public async Task<(bool Success, List<EmployeeListModel>? Data, string ErrorMessage)> GetEmployeesAsync()
        {
            // التحقق من امتلاك المستخدم صلاحية عرض قائمة الموظفين
            if (!UserSession.HasPermission(PermissionCodes.Employees.ViewList))
                return (false, null, "ليس لديك صلاحية عرض قائمة الموظفين.");

            // إرسال طلب جلب قائمة الموظفين إلى Backend
            return await SendGetRequestAsync<List<EmployeeListModel>>("/employees/");
        }














        // =====================================================================
        // 3. جلب التفاصيل الكاملة لموظف محدد
        // =====================================================================

        /// <summary>
        /// جلب كامل بيانات الموظف وحسابه لتعبئة نافذة العرض أو التعديل.
        /// </summary>
        public async Task<(bool Success, EmployeeDetailResponseModel? Data, string ErrorMessage)> GetEmployeeByIdAsync(int employeeId)

        {
            // التحقق من امتلاك المستخدم صلاحية عرض تفاصيل الموظف
            if (!UserSession.HasPermission(PermissionCodes.Employees.ViewDetails))
            {
                return (false, null, "ليس لديك صلاحية عرض تفاصيل الموظف.");

            }

            // إرسال طلب جلب تفاصيل الموظف إلى Backend
            return await SendGetRequestAsync<EmployeeDetailResponseModel>($"/employees/{employeeId}");


        }

        // =====================================================================
        // 4. تحديث بيانات الموظف وحسابه
        // =====================================================================

        /// <summary>
        /// إرسال تعديلات بيانات الموظف وحسابه إلى الخادم.
        /// </summary>
        public async Task<(bool Success,EmployeeDetailResponseModel? Data,string ErrorMessage)> UpdateEmployeeAsync( int employeeId,EmployeeUpdateRequestModel model)
        {
            // التحقق من امتلاك المستخدم صلاحية تعديل بيانات الموظف
            if (!UserSession.HasPermission(PermissionCodes.Employees.Update))
            {
                return (false, null, "ليس لديك صلاحية تعديل بيانات الموظف.");



            }

            // إرسال طلب التعديل واستقبال الاستجابة الشاملة للموظف
            return await SendPutRequestAsync<EmployeeDetailResponseModel, EmployeeUpdateRequestModel >($"/employees/{employeeId}", model);
        }








    }
}
