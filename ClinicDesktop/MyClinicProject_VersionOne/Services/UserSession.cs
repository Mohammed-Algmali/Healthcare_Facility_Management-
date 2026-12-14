using System;
using System.Collections.Generic;
using System.Linq;

namespace MyClinicProject_VersionOne.Services
{
    /// <summary>
    /// كلاس الجلسة المركزية للمستخدم (Static):
    /// يحتفظ ببيانات الجلسة والصلاحيات الفعلية القادمة من PermissionService في FastAPI،
    /// دون أي اعتماد على أرقام أدوار ثابتة مثل RoleId == 1.
    /// </summary>
    public static class UserSession
    {
        // رمز الأمان الرقمي (JWT Token) المستخدم للمصادقة مع الخادم
        public static string Token { get; private set; } = string.Empty;

        // رقم الدور الوظيفي للمستخدم (للمرجعية فقط ولا يُستخدم في شروط الصلاحيات)
        public static int RoleId { get; private set; }

        // اسم الدور الوظيفي القادم من الخادم
        public static string RoleName { get; private set; } = string.Empty;

        // الاسم الكامل للمستخدم لعرضه في شريط الترحيب بالواجهة
        public static string FullName { get; private set; } = string.Empty;

        // رقم المنشأة الطبية النشطة حالياً للمستخدم
        public static long? FacilityId { get; private set; }

        // مؤشر قادم من PermissionService يحدد هل المنشأة النشطة من نوع Platform
        public static bool IsPlatformFacility { get; private set; }

        // مخزن داخلي سريع (HashSet) لحفظ أكواد الصلاحيات المسموحة فعلياً دون حساسية لحالة الأحرف
        private static HashSet<string> _permissions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // مخزن داخلي (Dictionary) لحفظ نطاق البيانات (ALL/ASSIGNED) لكل صلاحية ACTION
        private static Dictionary<string, string> _permissionScopes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // خاصية للتحقق هل المستخدم مسجل دخوله حالياً أم لا
        public static bool IsAuthenticated => !string.IsNullOrEmpty(Token);

        // خاصية للقراءة فقط تتيح استعراض جميع الصلاحيات المحفوظة دون تعديلها من خارج الكلاس
        public static IReadOnlyCollection<string> Permissions => _permissions;

        /// <summary>
        /// تثبيت بيانات الجلسة والصلاحيات الفعلية فور نجاح تسجيل الدخول أو تبديل المنشأة.
        /// </summary>
        public static void SetSession(LoginResponseModel response)
        {
            // تخزين التوكن وبيانات الهوية الأساسية
            Token = response.AccessToken ?? string.Empty;
            RoleId = response.RoleId;
            RoleName = response.RoleName ?? string.Empty;
            FullName = response.FullName ?? string.Empty;
            FacilityId = response.FacilityId;

            // اعتماد مؤشر منشأة المنصة مباشرة من الباك-إند
            IsPlatformFacility = response.IsPlatformFacility;

            // تعبئة مخزن الصلاحيات الفعلية بعد تنظيف أي مسافات زائدة
            _permissions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (response.Permissions != null)
            {
                foreach (var code in response.Permissions)
                {
                    if (!string.IsNullOrWhiteSpace(code))
                        _permissions.Add(code.Trim());
                }
            }

            // تعبئة مخزن نطاقات البيانات لصلاحيات العمليات (ACTION)
            _permissionScopes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (response.PermissionScopes != null)
            {
                foreach (var kv in response.PermissionScopes)
                {
                    if (!string.IsNullOrWhiteSpace(kv.Key) && !string.IsNullOrWhiteSpace(kv.Value))
                        _permissionScopes[kv.Key.Trim()] = kv.Value.Trim();
                }
            }

            // حقن التوكن داخل عميل الـ API ليرفق تلقائياً مع كل الطلبات اللاحقة
            ApiClient.Instance.SetToken(Token);
        }

        /// <summary>
        /// التحقق من امتلاك المستخدم لصلاحية محددة (مثال: "facilities.update.type").
        /// </summary>
        public static bool HasPermission(string permissionCode)
        {
            if (string.IsNullOrWhiteSpace(permissionCode))
                return false;

            return _permissions.Contains(permissionCode.Trim());
        }

        /// <summary>
        /// التحقق من امتلاك أي صلاحية واحدة على الأقل من القائمة (مفيد لإظهار أقسام القائمة الجانبية).
        /// </summary>
        public static bool HasAnyPermission(params string[] permissionCodes)
        {
            if (permissionCodes == null || permissionCodes.Length == 0)
                return false;

            return permissionCodes.Any(HasPermission);
        }

        /// <summary>
        /// التحقق من امتلاك جميع الصلاحيات المذكورة معاً.
        /// </summary>
        public static bool HasAllPermissions(params string[] permissionCodes)
        {
            if (permissionCodes == null || permissionCodes.Length == 0)
                return false;

            return permissionCodes.All(HasPermission);
        }

        /// <summary>
        /// جلب نطاق البيانات (ALL أو ASSIGNED) لصلاحية عملية محددة.
        /// </summary>
        public static string GetScope(string permissionCode)
        {
            if (string.IsNullOrWhiteSpace(permissionCode))
                return string.Empty;

            return _permissionScopes.TryGetValue(permissionCode.Trim(), out var scope)
                ? scope
                : string.Empty;
        }

        /// <summary>
        /// التحقق من أن صلاحية محددة تعمل بنطاق معين (مثل التحقق من النطاق "ALL").
        /// </summary>
        public static bool HasScope(string permissionCode, string expectedScope)
        {
            if (string.IsNullOrWhiteSpace(permissionCode) || string.IsNullOrWhiteSpace(expectedScope))
                return false;

            var actualScope = GetScope(permissionCode);
            return string.Equals(actualScope, expectedScope.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// إنهاء الجلسة وتفريغ كافة البيانات والصلاحيات والتوكن بالكامل.
        /// </summary>
        public static void ClearSession()
        {
            Token = string.Empty;
            RoleId = 0;
            RoleName = string.Empty;
            FullName = string.Empty;
            FacilityId = null;
            IsPlatformFacility = false;

            _permissions.Clear();
            _permissionScopes.Clear();

            ApiClient.Instance.ClearToken();
        }
    }
}