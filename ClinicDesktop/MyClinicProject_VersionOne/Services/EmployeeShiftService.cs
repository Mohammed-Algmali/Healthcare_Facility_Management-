/*
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MyClinicProject_VersionOne.Services
{
    /// <summary>
    /// خدمة إدارة إسناد مناوبات الموظفين (Employee Shifts).
    ///
    /// مسؤولة عن:
    /// 1. إسناد وردية إلى عضوية موظف داخل المنشأة.
    /// 2. جلب إسنادات المناوبات التابعة للمنشأة الحالية.
    /// 3. تعديل بيانات إسناد مناوبة موجود.
    ///
    /// يتم التحقق من صلاحيات المستخدم قبل إرسال الطلبات
    /// إلى الباك إند من خلال UserSession.
    /// </summary>
    public class EmployeeShiftService : BaseService
    {
        // =====================================================================
        // 1. إسناد وردية إلى موظف (Assign Employee Shift)
        // =====================================================================

        /// <summary>
        /// إرسال طلب إسناد وردية إلى موظف وحفظ الإسناد في قاعدة البيانات.
        ///
        /// يعتمد الإسناد على UserFacilityId لتحديد عضوية الموظف
        /// داخل المنشأة، وليس EmployeeId.
        /// </summary>
        /// <param name="request">بيانات إسناد المناوبة.</param>
        /// <returns>نتيجة العملية وبيانات الإسناد أو رسالة الخطأ.</returns>
        public async Task<(
            bool Success,
            EmployeeShiftResponseModel? Data,
            string ErrorMessage
        )> AssignEmployeeShiftAsync(EmployeeShiftCreateModel request)
        {
            // التحقق من امتلاك صلاحية إسناد وردية إلى موظف
            if (!UserSession.HasPermission(
                PermissionCodes.EmployeeShifts.Assign))
            {
                return (
                    false,
                    null,
                    "ليس لديك صلاحية إسناد وردية إلى موظف."
                );
            }

            // إرسال طلب POST إلى الباك إند لإسناد المناوبة
            return await SendPostRequestAsync<
                EmployeeShiftResponseModel,
                EmployeeShiftCreateModel
            >(
                "/employee-shifts/assign",
                request
            );
        }

        // =====================================================================
        // 2. عرض إسنادات المناوبات (Get Facility Assignments)
        // =====================================================================

        /// <summary>
        /// جلب جميع إسنادات المناوبات التابعة للمنشأة الحالية.
        ///
        /// يتم تحديد المنشأة ونطاق البيانات اعتماداً على
        /// التوكن وصلاحيات المستخدم في الباك إند.
        /// </summary>
        /// <returns>قائمة إسنادات المناوبات أو رسالة الخطأ.</returns>
        public async Task<(
            bool Success,
            List<EmployeeShiftResponseModel>? Data,
            string ErrorMessage
        )> GetFacilityAssignmentsAsync()
        {
            // التحقق من امتلاك صلاحية عرض إسنادات المناوبات
            if (!UserSession.HasPermission(
                PermissionCodes.EmployeeShifts.ViewAssignments))
            {
                return (
                    false,
                    null,
                    "ليس لديك صلاحية عرض إسنادات المناوبات."
                );
            }

            // إرسال طلب GET لجلب إسنادات المناوبات
            // التوكن يحدد المنشأة الحالية في الباك إند
            return await SendGetRequestAsync<
                List<EmployeeShiftResponseModel>
            >(
                "/employee-shifts/assignments"
            );
        }

        // =====================================================================
        // 3. تعديل إسناد مناوبة (Update Employee Shift)
        // =====================================================================

        /// <summary>
        /// إرسال تعديلات إسناد مناوبة موظف إلى الباك إند.
        ///
        /// يتحقق الباك إند من الحقول التي تغيرت فعلياً
        /// ومن صلاحية المستخدم على كل حقل قبل الحفظ.
        /// </summary>
        /// <param name="employeeShiftId">رقم سجل إسناد المناوبة.</param>
        /// <param name="model">الحقول المطلوب تعديلها.</param>
        /// <returns>بيانات الإسناد بعد التعديل أو رسالة الخطأ.</returns>
        public async Task<(
            bool Success,
            EmployeeShiftResponseModel? Data,
            string ErrorMessage
        )> UpdateEmployeeShiftAsync(
            int employeeShiftId,
            EmployeeShiftUpdateRequestModel model)
        {
            // التحقق من امتلاك صلاحية تعديل إسناد المناوبات
            if (!UserSession.HasPermission(
                PermissionCodes.EmployeeShifts.Update))
            {
                return (
                    false,
                    null,
                    "ليس لديك صلاحية تعديل إسناد المناوبات."
                );
            }

            // إرسال طلب PUT إلى الباك إند لتعديل الإسناد
            return await SendPutRequestAsync<
                EmployeeShiftResponseModel,
                EmployeeShiftUpdateRequestModel
            >(
                $"/employee-shifts/{employeeShiftId}",
                model
            );
        }
    }
}
*/


using System.Collections.Generic;
using System.Threading.Tasks;


namespace MyClinicProject_VersionOne.Services
{
    /// <summary>
    /// خدمة إدارة إسناد مناوبات الموظفين (Employee Shifts).
    ///
    /// مسؤولة عن:
    /// 1. إسناد وردية إلى عضوية موظف داخل المنشأة.
    /// 2. جلب إسنادات المناوبات التابعة للمنشأة الحالية.
    /// 3. تعديل بيانات إسناد مناوبة موجود.
    /// 4. إنهاء أو إلغاء إسناد مناوبة.
    ///
    /// يتم التحقق من صلاحيات المستخدم قبل إرسال الطلبات
    /// إلى الباك إند من خلال UserSession.
    /// </summary>
    public class EmployeeShiftService : BaseService
    {
        // =====================================================================
        // 1. إسناد وردية إلى موظف (Assign Employee Shift)
        // =====================================================================

        /// <summary>
        /// إرسال طلب إسناد وردية إلى موظف وحفظ الإسناد في قاعدة البيانات.
        ///
        /// يعتمد الإسناد على UserFacilityId لتحديد عضوية الموظف
        /// داخل المنشأة، وليس EmployeeId.
        /// </summary>
        public async Task<(
            bool Success,
            EmployeeShiftResponseModel? Data,
            string ErrorMessage
        )> AssignEmployeeShiftAsync(EmployeeShiftCreateModel request)
        {
            // التحقق من امتلاك صلاحية إسناد وردية إلى موظف
            if (!UserSession.HasPermission(
                PermissionCodes.EmployeeShifts.Assign))
            {
                return (
                    false,
                    null,
                    "ليس لديك صلاحية إسناد وردية إلى موظف."
                );
            }

            // إرسال طلب POST إلى الباك إند لإسناد المناوبة
            return await SendPostRequestAsync<
                EmployeeShiftResponseModel,
                EmployeeShiftCreateModel
            >(
                "/employee-shifts/assign",
                request
            );
        }

        // =====================================================================
        // 2. عرض إسنادات المناوبات (Get Facility Assignments)
        // =====================================================================

        /// <summary>
        /// جلب جميع إسنادات المناوبات التابعة للمنشأة الحالية.
        ///
        /// يتم تحديد المنشأة ونطاق البيانات اعتماداً على
        /// التوكن وصلاحيات المستخدم في الباك إند.
        /// </summary>
        public async Task<(
            bool Success,
            List<EmployeeShiftResponseModel>? Data,
            string ErrorMessage
        )> GetFacilityAssignmentsAsync()
        {
            // التحقق من امتلاك صلاحية عرض إسنادات المناوبات
            if (!UserSession.HasPermission(
                PermissionCodes.EmployeeShifts.ViewAssignments))
            {
                return (
                    false,
                    null,
                    "ليس لديك صلاحية عرض إسنادات المناوبات."
                );
            }

            // إرسال طلب GET لجلب إسنادات المناوبات
            return await SendGetRequestAsync<
                List<EmployeeShiftResponseModel>
            >(
                "/employee-shifts/assignments"
            );
        }

        // =====================================================================
        // 3. تعديل إسناد مناوبة (Update Employee Shift)
        // =====================================================================

        /// <summary>
        /// إرسال تعديلات إسناد مناوبة موظف إلى الباك إند.
        ///
        /// يتحقق الباك إند من الحقول التي تغيرت فعلياً
        /// ومن صلاحية المستخدم على كل حقل قبل الحفظ.
        /// </summary>
        public async Task<(
            bool Success,
            EmployeeShiftResponseModel? Data,
            string ErrorMessage
        )> UpdateEmployeeShiftAsync(
            int employeeShiftId,
            EmployeeShiftUpdateRequestModel model)
        {
            // التحقق من امتلاك صلاحية تعديل إسناد المناوبات
            if (!UserSession.HasPermission(
                PermissionCodes.EmployeeShifts.Update))
            {
                return (
                    false,
                    null,
                    "ليس لديك صلاحية تعديل إسناد المناوبات."
                );
            }

            // إرسال طلب PUT إلى الباك إند لتعديل الإسناد
            return await SendPutRequestAsync<
                EmployeeShiftResponseModel,
                EmployeeShiftUpdateRequestModel
            >(
                $"/employee-shifts/{employeeShiftId}",
                model
            );
        }

        // =====================================================================
        // 4. إنهاء أو إلغاء إسناد مناوبة (Cancel Employee Shift)
        // =====================================================================

        /// <summary>
        /// إنهاء إسناد المناوبة من خلال تغيير حالته إلى Cancelled.
        ///
        /// نرسل حقل Status فقط دون إرسال بقية الحقول؛
        /// حتى لا تتأثر بيانات الوردية أو أيام العمل أو فترة السريان.
        /// </summary>
        /// <param name="employeeShiftId">
        /// رقم سجل إسناد المناوبة المطلوب إنهاؤه.
        /// </param>
        /// <returns>
        /// نتيجة العملية وبيانات الإسناد بعد الإنهاء أو رسالة الخطأ.
        /// </returns>
        public async Task<(
            bool Success,
            EmployeeShiftResponseModel? Data,
            string ErrorMessage
        )> CancelEmployeeShiftAsync(int employeeShiftId)
        {
            // التحقق من صحة رقم الإسناد
            if (employeeShiftId <= 0)
            {
                return (
                    false,
                    null,
                    "رقم إسناد المناوبة غير صحيح."
                );
            }

            // التحقق من صلاحية تعديل الإسناد
            if (!UserSession.HasPermission(
                PermissionCodes.EmployeeShifts.Update))
            {
                return (
                    false,
                    null,
                    "ليس لديك صلاحية تعديل إسناد المناوبات."
                );
            }

            // التحقق من صلاحية تعديل حالة الإسناد تحديداً
            if (!UserSession.HasPermission(
                PermissionCodes.EmployeeShifts.UpdateStatus))
            {
                return (
                    false,
                    null,
                    "ليس لديك صلاحية إنهاء أو إيقاف إسناد المناوبة."
                );
            }

            // تجهيز طلب يحتوي على الحالة فقط
            // لا نرسل ShiftId أو WorkDays أو تواريخ السريان
            var request = new
            {
                Status = "Cancelled"
            };

            // إرسال طلب PUT لتغيير حالة الإسناد فقط
            return await SendPutRequestAsync<
                EmployeeShiftResponseModel,
                object
            >(
                $"/employee-shifts/{employeeShiftId}",
                request
            );
        }
    }
}
