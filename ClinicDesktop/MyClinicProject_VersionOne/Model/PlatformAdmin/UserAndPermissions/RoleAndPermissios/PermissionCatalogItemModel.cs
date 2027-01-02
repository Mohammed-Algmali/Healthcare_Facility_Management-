using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.PlatformAdmin.UserAndPermissions.RoleAndPermissios
{
    /// <summary>
    /// نموذج بيانات صلاحية واحدة ضمن كتالوج الصلاحيات.
    /// يستقبل البيانات القادمة من GET /permissions/catalog.
    /// </summary>
    public class PermissionCatalogItemModel
    {
        // المعرف الفريد للصلاحية
        [JsonPropertyName("PermissionId")]
        public int PermissionId { get; set; }

        // الكود البرمجي للصلاحية
        [JsonPropertyName("PermissionCode")]
        public string PermissionCode { get; set; } = string.Empty;

        // اسم الصلاحية المعروض للمستخدم
        [JsonPropertyName("PermissionName")]
        public string PermissionName { get; set; } = string.Empty;

        // وصف الصلاحية
        [JsonPropertyName("PermissionDescription")]
        public string? PermissionDescription { get; set; }

        // الوحدة التي تتبع لها الصلاحية
        [JsonPropertyName("ModuleCode")]
        public string ModuleCode { get; set; } = string.Empty;

        // نوع الصلاحية: PAGE أو ACTION أو FIELD
        [JsonPropertyName("PermissionType")]
        public string PermissionType { get; set; } = string.Empty;

        // معرف الصلاحية الأب
        [JsonPropertyName("ParentPermissionId")]
        public int? ParentPermissionId { get; set; }

        // اسم الحقل المرتبط بصلاحيات FIELD
        [JsonPropertyName("TargetField")]
        public string? TargetField { get; set; }
    }
}