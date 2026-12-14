using MyClinicProject_VersionOne.Model.Enums;
using System;
using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.PlatformAdmin.UserAndPermissions.PlatformTeam
{
    /// <summary>
    /// نموذج عرض المستخدم في جدول إدارة المستخدمين الموحدة
    /// </summary>
    public class UserManagementModel
    {
        [JsonPropertyName("UserId")]
        public int UserId { get; set; }                          // رقم المستخدم الفريد

        [JsonPropertyName("FacilityId")]
        public int? FacilityId { get; set; }                     // رقم المنشأة (1 = المنصة)

        [JsonPropertyName("FacilityName")]
        public string? FacilityName { get; set; }                // اسم المنشأة أو المنصة

        [JsonPropertyName("RoleId")]
        public int RoleId { get; set; }                          // رقم الدور / الصلاحية

        [JsonPropertyName("RoleName")]
        public string? RoleName { get; set; }                    // اسم الدور / الصلاحية للعرض

        [JsonPropertyName("UserFullName")]
        public string FullName { get; set; } = string.Empty;     // الاسم الكامل للمستخدم

        [JsonPropertyName("Username")]
        public string UserName { get; set; } = string.Empty;     // اسم الدخول للنظام

        [JsonPropertyName("UserEmail")]
        public string? UserEmail { get; set; }                   // البريد الإلكتروني

        [JsonPropertyName("UserPhone")]
        public string? UserPhone { get; set; }                   // رقم الهاتف

        [JsonPropertyName("gender")]
        public string? Gender { get; set; }                      // الجنس

        [JsonPropertyName("birth_date")]
        public string? BirthDate { get; set; }                   // تاريخ الميلاد

        [JsonPropertyName("UserAddress")]
        public string? UserAddress { get; set; }                 // العنوان

        [JsonPropertyName("UserStatus")]
        public string UserStatus { get; set; } = "Active";       // حالة الحساب (Active / Inactive)

        [JsonPropertyName("CreatedAt")]
        public DateTime? UserCreatedAt { get; set; }             // تاريخ إنشاء الحساب
    }


    /// <summary>
    /// نموذج تعديل بيانات المستخدم من شاشة إدارة المستخدمين
    /// </summary>
    public class UserAdminUpdateModel
    {
        [JsonPropertyName("RoleId")]
        public int? RoleId { get; set; }                         // تعديل الدور / الصلاحية

        [JsonPropertyName("FacilityId")]
        public int? FacilityId { get; set; }                     // تعديل المنشأة (1 للمنصة أو رقم العيادة)

        [JsonPropertyName("UserFullName")]
        public string? UserFullName { get; set; }                // تعديل الاسم الكامل

        [JsonPropertyName("Username")]
        public string? Username { get; set; }                    // تعديل اسم الدخول

        [JsonPropertyName("UserEmail")]
        public string? UserEmail { get; set; }                   // تعديل البريد الإلكتروني

        [JsonPropertyName("UserPhone")]
        public string? UserPhone { get; set; }                   // تعديل رقم الهاتف

        [JsonPropertyName("gender")]
        public string? Gender { get; set; }                      // تعديل الجنس

        [JsonPropertyName("birth_date")]
        public string? BirthDate { get; set; }                   // تعديل تاريخ الميلاد

        [JsonPropertyName("UserAddress")]
        public string? UserAddress { get; set; }                 // تعديل العنوان

        [JsonPropertyName("UserStatus")]
        public string? UserStatus { get; set; }                  // تفعيل أو تعطيل الحساب (Active / Inactive)
    }



    /// <summary>
    /// نموذج طلب إعادة تعيين كلمة مرور مستخدم
    /// </summary>
    public class ResetPasswordRequest
    {
        [JsonPropertyName("NewPassword")]
        public string NewPassword { get; set; } = string.Empty;      // كلمة المرور الجديدة (6 أحرف على الأقل)

        [JsonPropertyName("ConfirmPassword")]
        public string ConfirmPassword { get; set; } = string.Empty;  // تأكيد كلمة المرور الجديدة
    }

}
