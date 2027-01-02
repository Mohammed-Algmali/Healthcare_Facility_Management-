
# ==============================================================================
# موجه مسارات نظام الصلاحيات (Permission Router)
#
# مسؤول عن:
# 1. توفير Endpoint لجلب كتالوج الصلاحيات النشطة.
# 2. التحقق من صلاحية المستخدم قبل السماح بجلب الكتالوج.
# 3. إرجاع البيانات باستخدام مخططات الاستجابة الموحدة.
#
# لا يحتوي هذا الملف على منطق الوصول إلى قاعدة البيانات مباشرة؛
# بل يعتمد على PermissionService.
# ==============================================================================

# استيراد أدوات إنشاء المسارات وحقن الاعتمادات ورموز HTTP
from typing import List
from fastapi import APIRouter, Depends, status

# استيراد اعتمادات المصادقة والتحقق من الصلاحيات
from app.modules.auth.dependencies import (
    get_permission_service,
    require_permission,
)

# استيراد خدمة الصلاحيات ونتيجة التحقق
from app.modules.permissions.services import (
    PermissionService,
    PermissionAccessResult,
)

# استيراد مخطط استجابة كتالوج الصلاحيات
from app.modules.permissions.schemas import PermissionCatalogItemResponse


# ==============================================================================
# 1. تهيئة موجه مسارات الصلاحيات
# ==============================================================================

router = APIRouter(
    prefix="/permissions",
    tags=["إدارة الصلاحيات (Permissions)"],
)


# ==============================================================================
# 2. جلب كتالوج الصلاحيات النشطة
# ==============================================================================

@router.get(
    "/catalog",
    response_model=List[PermissionCatalogItemResponse],
    status_code=status.HTTP_200_OK,
    summary="جلب كتالوج الصلاحيات النشطة",
    description="جلب الصلاحيات النشطة لعرضها في واجهات إنشاء وتعديل الأدوار.",
)
def get_permissions_catalog(
    # التحقق من امتلاك صلاحية عرض قائمة الأدوار
    permission_access: PermissionAccessResult = Depends(
         require_permission("roles.view_permissions")
    ),

    # حقن خدمة الصلاحيات
    service: PermissionService = Depends(get_permission_service),
):
    """
    جلب كتالوج الصلاحيات النشطة من جدول tbPermissions.

    يتم التحقق أولاً من صلاحية المستخدم عبر require_permission،
    ثم تُستدعى خدمة الصلاحيات لإرجاع بيانات الكتالوج.
    """

    return service.get_permissions_catalog()
