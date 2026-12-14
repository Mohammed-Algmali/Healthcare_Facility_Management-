using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.Authentication
{
    /// <summary>
    /// نموذج استلام البيانات (Response Model):
    /// يستقبل الرد القادم من FastAPI بعد تسجيل الدخول أو تبديل المنشأة
    /// ويحوّل كود الـ JSON إلى كائن C# متطابق مع مخطط Token في الباك-إند.
    /// </summary>
    public class LoginResponseModel
    {
        /// <summary>
        /// رمز التحقق الرقمي (JWT Token) المرفق مع جميع الطلبات اللاحقة.
        /// </summary>
        [JsonPropertyName("access_token")]
        public string AccessToken { get; set; } = string.Empty;

        /// <summary>
        /// نوع رمز التحقق (الافتراضي "bearer").
        /// </summary>
        [JsonPropertyName("token_type")]
        public string TokenType { get; set; } = "bearer";

        /// <summary>
        /// رقم الدور الوظيفي (للمرجعية فقط ولا يُعتمد عليه في شروط الصلاحيات).
        /// </summary>
        [JsonPropertyName("role_id")]
        public int RoleId { get; set; }

        /// <summary>
        /// اسم الدور الوظيفي القادم من جدول الأدوار (مثل: FacilityManager).
        /// </summary>
        [JsonPropertyName("role_name")]
        public string RoleName { get; set; } = string.Empty;

        /// <summary>
        /// الاسم الكامل للمستخدم المسجل دخوله لعرضه في الواجهة.
        /// </summary>
        [JsonPropertyName("full_name")]
        public string FullName { get; set; } = string.Empty;

        /// <summary>
        /// رقم المنشأة الطبية النشطة حالياً للمستخدم.
        /// </summary>
        [JsonPropertyName("facility_id")]
        public long? FacilityId { get; set; }

        /// <summary>
        /// مؤشر قادم من PermissionService يحدد هل المنشأة النشطة من نوع Platform
        /// (تطبيقاً للقاعدة الذهبية دون الاعتماد على رقم RoleId).
        /// </summary>
        [JsonPropertyName("is_platform_facility")]
        public bool IsPlatformFacility { get; set; }

        /// <summary>
        /// قائمة أكواد الصلاحيات المسموحة فعلياً للعضوية النشطة بعد تطبيق التسلسل الهرمي والاستثناءات.
        /// </summary>
        [JsonPropertyName("permissions")]
        public List<string> Permissions { get; set; } = new List<string>();

        /// <summary>
        /// قاموس نطاق البيانات (ALL أو ASSIGNED) لكل صلاحية عملية (ACTION).
        /// </summary>
        [JsonPropertyName("permission_scopes")]
        public Dictionary<string, string> PermissionScopes { get; set; } = new Dictionary<string, string>();
    }
}