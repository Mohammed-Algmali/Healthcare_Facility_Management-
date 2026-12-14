

using System.Collections.Generic;
using System.Threading.Tasks;

namespace MyClinicProject_VersionOne.Services
{
    public class ShiftService:BaseService
    {
        /// <summary>
        /// دالة إنشاء وردية جديدة وإرسالها إلى FastAPI بنفس أسلوب إنشاء المنشأة
        /// </summary>
        public async Task<(bool Success, ShiftResponseModel? Data, string ErrorMessage)> CreateShiftAsync(ShiftCreateRequestModel newShift)
        {
            return await SendPostRequestAsync<ShiftResponseModel, ShiftCreateRequestModel>("/shifts/", newShift);
        }

        /// <summary>
        /// جلب جميع قوالب المناوبات (صباحي، مسائي، ليلي) التابعة للمنشأة الحالية
        /// </summary>
        public async Task<(bool Success, List<ShiftResponseModel>? Data, string ErrorMessage)> GetAllShiftsAsync()
        {
            return await SendGetRequestAsync<List<ShiftResponseModel>>("/shifts/");
        }









        // 1. جلب التفاصيل الكاملة للوردية لفتح نافذة التعديل (يحتاج كل الحقول لتعبئة المربعات)
        public async Task<(bool Success, ShiftResponseModel? Data, string ErrorMessage)> GetShiftByIdAsync(int shiftId)
        {
            return await SendGetRequestAsync<ShiftResponseModel>($"/shifts/{shiftId}");
        }

        // 2. إرسال التعديلات وحفظها في الخادم
        public async Task<(bool Success, ShiftResponseModel? Data, string ErrorMessage)> UpdateShiftAsync(int shiftId,
            ShiftUpdateRequestModel model)
        {
            return await SendPutRequestAsync<ShiftResponseModel, ShiftUpdateRequestModel>(
                $"/shifts/{shiftId}",
                model
            );
        }


       













        /// <summary>
        /// إرسال طلب إسناد مناوبة جديدة للموظف وحفظها في قاعدة البيانات
        /// </summary>
        /// <param name="request">بيانات الإسناد (الموظف، الوردية، الأيام، التواريخ)</param>
        /// <returns>تفاصيل الإسناد بعد الحفظ أو رسالة الخطأ</returns>
        public async Task<(bool Success, EmployeeShiftResponseModel? Data, string ErrorMessage)> AssignEmployeeShiftAsync(EmployeeShiftCreateModel request)

        {
            // إرسال طلب POST عبر القالب الموحد في BaseService
            return await SendPostRequestAsync<EmployeeShiftResponseModel, EmployeeShiftCreateModel>("/employee-shifts/assign", request);


        }

       /// <summary>
        /// جلب جدول جميع المناوبات المسندة لموظفي المنشأة الحالية لعرضها في DataGrid
        /// </summary>
        /// <returns>قائمة الإسنادات مع أسماء الموظفين والورديات</returns>
        public async Task<(bool Success, List<EmployeeShiftResponseModel>? Data, string ErrorMessage)> GetFacilityAssignmentsAsync()
        {
            // إرسال طلب GET (التوكن يحدد المنشأة تلقائياً في الباك إند)
            return await SendGetRequestAsync<List<EmployeeShiftResponseModel>>("/employee-shifts/assignments");
        }



        ///
        /// 
        /// 

        public async Task<(bool Success, EmployeeShiftResponseModel? Data, string ErrorMessage)> UpdateEmployeeShiftAsync(int employeeShiftId,EmployeeShiftUpdateRequestModel model)
        {
            return await SendPutRequestAsync<EmployeeShiftResponseModel, EmployeeShiftUpdateRequestModel>($"/employee-shifts/{employeeShiftId}",model);
        }


    }
}
