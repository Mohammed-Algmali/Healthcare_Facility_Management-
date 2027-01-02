
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace MyClinicProject_VersionOne.Services
{
    /// <summary>
    /// خدمة إدارة الأدوار الوظيفية (Role Service):
    /// وظيفته:
    /// التواصل مع مسارات الأدوار في FastAPI لحفظ واسترجاع الأدوار والصلاحيات.
    /// الميزة الهامة:
    /// تعتمد تلقائياً على التوكن المحفوظ في ApiClient دون الحاجة لإعادة تمريره يدوياً.
    /// </summary>
    public class RoleService:BaseService
    {
        // =====================================================================
        // جلب الأدوار النشطة لاستخدامها عند إضافة موظف
        // =====================================================================

        /// <summary>
        /// جلب الأدوار النشطة التابعة للمنشأة الحالية
        /// لتعبئة قائمة اختيار الدور في واجهة إضافة الموظف.
        /// </summary>
        public async Task<(bool Success,List<RoleResponseModel>? Data,string ErrorMessage)> GetActiveRolesForEmployeeAsync()
        {
            // التحقق المسبق من صلاحية إضافة موظف
            if (!UserSession.HasPermission(PermissionCodes.Employees.Create))
            {
                return (false, null,"ليس لديك صلاحية إضافة موظف أو الاطلاع على الأدوار المتاحة.");

            }

            return await SendGetRequestAsync<List<RoleResponseModel>>("/roles/active-for-employee");

        }










        public async Task<(bool Success, RoleListModel? Data,string ErrorMessage)> CreateRoleAsync(CreateRoleModel newRole)
        {
            return await SendPostRequestAsync<RoleListModel, CreateRoleModel>("/roles/", newRole);
        }


        /// <summary>
        /// جلب جميع الأدوار المسجلة في النظام لتعبئة القوائم المنسدلة أو جدول الأدوار
        /// </summary>
        public async Task<(bool Success, List<RoleListModel>? Data, string ErrorMessage)> GetAllRolesAsync()
        {
            return await SendGetRequestAsync<List<RoleListModel>>("/roles/"); // توحيد الموديل إلى RoleListModel
        }



        // =====================================================================
        // جلب كتالوج الصلاحيات لاستخدامه في واجهة إنشاء وتعديل الأدوار
        // =====================================================================

        /// <summary>
        /// جلب جميع الصلاحيات النشطة من كتالوج الصلاحيات في النظام.
        /// تستخدم البيانات لبناء شجرة الصلاحيات داخل واجهة إدارة الأدوار.
        /// </summary>
        public async Task<(bool Success, List<PermissionCatalogItemModel>? Data, string ErrorMessage)>
            GetPermissionsCatalogAsync()
        {
            return await SendGetRequestAsync<List<PermissionCatalogItemModel>>(
                "/permissions/catalog"
            );
        }







    }
    
}


