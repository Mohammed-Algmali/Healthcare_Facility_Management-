using System.Collections.Generic;
using System.Threading.Tasks;

namespace MyClinicProject_VersionOne.Services
{
    /// <summary>
    /// خدمة التواصل مع واجهات برمجة التطبيقات الخاصة بإدارة المستخدمين
    /// </summary>
    public class UserService : BaseService
    {
        /// <summary>
        /// جلب جميع المستخدمين مع اسم المنشأة واسم الصلاحية
        /// </summary>
        public async Task<(bool Success, List<UserManagementModel>? Data, string ErrorMessage)> GetAllUsersAsync()
        {
            return await SendGetRequestAsync<List<UserManagementModel>>("user/"); // جلب جميع المستخدمين من السيرفر
        }

        /// <summary>
        /// تعديل بيانات مستخدم محدد من شاشة إدارة المستخدمين الموحدة
        /// </summary>
        public async Task<(bool Success, UserManagementModel? Data, string ErrorMessage)> UpdateUserAdminAsync(
            int userId,
            UserAdminUpdateModel request)
        {
            return await SendPutRequestAsync<UserManagementModel, UserAdminUpdateModel>($"user/{userId}", request); // إرسال طلب PUT لتحديث بيانات المستخدم
        }

        /// <summary>
        /// إعادة تعيين كلمة مرور المستخدم عبر المدير
        /// </summary>
        public async Task<(bool Success, object? Data, string ErrorMessage)> ResetPasswordAsync(
            int userId,
            ResetPasswordRequest request)
        {
            return await SendPutRequestAsync<object, ResetPasswordRequest>($"user/{userId}/reset-password", request); // إرسال طلب PUT لتغيير كلمة المرور
        }
    }
}