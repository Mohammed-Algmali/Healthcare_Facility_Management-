using System.Collections.Generic;
using System.Threading.Tasks;

namespace MyClinicProject_VersionOne.Services
{
    public class ShiftService : BaseService
    {
        /// <summary>
        /// إنشاء وردية جديدة بعد التحقق من صلاحية الإنشاء.
        /// </summary>
        public async Task<(bool Success, ShiftResponseModel? Data, string ErrorMessage)>
            CreateShiftAsync(ShiftCreateRequestModel newShift)
        {
            // التحقق من امتلاك صلاحية إنشاء وردية
            if (!UserSession.HasPermission(PermissionCodes.Shifts.Create))
            {
                return (false, null, "ليس لديك صلاحية إنشاء وردية جديدة.");
            }

            return await SendPostRequestAsync<ShiftResponseModel, ShiftCreateRequestModel>(
                "/shifts/",
                newShift
            );
        }

        /// <summary>
        /// جلب جميع الورديات التابعة للمنشأة الحالية.
        /// </summary>
        public async Task<(bool Success, List<ShiftResponseModel>? Data, string ErrorMessage)>
            GetAllShiftsAsync()
        {
            // التحقق من امتلاك صلاحية عرض قائمة الورديات
            if (!UserSession.HasPermission(PermissionCodes.Shifts.ViewList))
            {
                return (false, null, "ليس لديك صلاحية عرض قائمة الورديات.");
            }

            return await SendGetRequestAsync<List<ShiftResponseModel>>("/shifts/");
        }

        /// <summary>
        /// جلب التفاصيل الكاملة لوردية محددة.
        /// </summary>
        public async Task<(bool Success, ShiftResponseModel? Data, string ErrorMessage)>
            GetShiftByIdAsync(int shiftId)
        {
            // التحقق من امتلاك صلاحية عرض تفاصيل الوردية
            if (!UserSession.HasPermission(PermissionCodes.Shifts.ViewDetails))
            {
                return (false, null, "ليس لديك صلاحية عرض تفاصيل الوردية.");
            }

            return await SendGetRequestAsync<ShiftResponseModel>(
                $"/shifts/{shiftId}"
            );
        }

        /// <summary>
        /// إرسال تعديلات الوردية إلى الخادم بعد التحقق من صلاحية التعديل.
        /// </summary>
        public async Task<(bool Success, ShiftResponseModel? Data, string ErrorMessage)>
            UpdateShiftAsync(int shiftId, ShiftUpdateRequestModel model)
        {
            // التحقق من امتلاك صلاحية تعديل الورديات
            if (!UserSession.HasPermission(PermissionCodes.Shifts.Update))
            {
                return (false, null, "ليس لديك صلاحية تعديل الورديات.");
            }

            return await SendPutRequestAsync<ShiftResponseModel, ShiftUpdateRequestModel>(
                $"/shifts/{shiftId}",
                model
            );
        }












        
    }
}