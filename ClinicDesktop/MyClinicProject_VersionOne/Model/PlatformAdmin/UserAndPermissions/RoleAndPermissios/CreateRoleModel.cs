
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.PlatformAdmin.UserAndPermissions.RoleAndPermissios
{
    /// <summary>
    /// نموذج طلب إنشاء دور جديد مع الصلاحيات التابعة له.
    /// </summary>
    public class CreateRoleModel
    {
        // =====================================================================
        // بيانات الدور الأساسية
        // =====================================================================

        [JsonPropertyName("RoleName")]
        public string RoleName { get; set; } = string.Empty;

        [JsonPropertyName("RoleDescription")]
        public string? RoleDescription { get; set; }

        [JsonPropertyName("RoleLevel")]
        public int? RoleLevel { get; set; }

        // =====================================================================
        // الصلاحيات التي سيتم إسنادها إلى الدور
        // =====================================================================

        /// <summary>
        /// قائمة الصلاحيات المحددة مع نطاق البيانات الخاص بكل صلاحية.
        /// </summary>
        [JsonPropertyName("RolePermissions")]
        public List<CreateRolePermissionModel> RolePermissions { get; set; }
            = new List<CreateRolePermissionModel>();
    }

    /// <summary>
    /// نموذج إسناد صلاحية واحدة إلى دور.
    /// </summary>
    public class CreateRolePermissionModel
    {
        // معرف الصلاحية في جدول tbPermissions
        [JsonPropertyName("PermissionId")]
        public int PermissionId { get; set; }

        // نطاق البيانات: ALL أو ASSIGNED أو null
        [JsonPropertyName("DataScope")]
        public string? DataScope { get; set; }
    }
}
