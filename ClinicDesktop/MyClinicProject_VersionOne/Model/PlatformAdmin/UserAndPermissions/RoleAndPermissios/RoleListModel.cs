
using System;
using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.PlatformAdmin.UserAndPermissions.RoleAndPermissios
{
    /// <summary>
    /// نموذج الدور الموحد للعرض والإنشاء والتحديث المحلي (يطابق RoleResponse في FastAPI)
    /// </summary>
    public class RoleListModel : CreateRoleModel
    {
        [JsonPropertyName("RoleId")]
        public int RoleId { get; set; }                                // المعرف الفريد للدور

        [JsonPropertyName("RoleStatus")]
        public string? RoleStatus { get; set; } = "Active";            // حالة الدور (Active / Inactive / Cancelled)

        [JsonPropertyName("RoleCreatedAt")]
        public DateTime RoleCreatedAt { get; set; }                    // تاريخ إنشاء الدور (مطابق لـ XAML و FastAPI)
    }




    /// <summary>
    /// نموذج بيانات الدور الوظيفي القادم من الباك إند (GET /roles/)
    /// </summary>
    public class RoleResponseModel
    {
        [JsonPropertyName("RoleId")]
        public int RoleId { get; set; }                                // المعرف الفريد للدور

        [JsonPropertyName("RoleName")]
        public string RoleName { get; set; } = string.Empty;           // اسم الدور (مثل: Admin, Clinic Manager, Doctor)

        [JsonPropertyName("RoleDescription")]
        public string? RoleDescription { get; set; }                   // وصف صلاحيات ومسؤوليات الدور

        [JsonPropertyName("RoleLevel")]
        public int? RoleLevel { get; set; }                            // المستوى الإداري للدور


        [JsonPropertyName("RoleStatus")]
        public string? RoleStatus { get; set; } = "Active"; // حالة الدور

        [JsonPropertyName("RoleCreatedAt")]
        public DateTime RoleCreatedAt { get; set; }                    // تاريخ وتوقيت إنشاء الدور
    }
}
