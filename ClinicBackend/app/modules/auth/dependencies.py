# ==============================================================================
# اعتمادات المصادقة والصلاحيات (Auth & Permission Dependencies)
#
# يحتوي هذا الملف على:
# 1. get_current_user       : التحقق من التوكن والهوية والعضوية والمنشأة والدور.
# 2. get_permission_service : توفير نسخة واحدة من PermissionService لكل طلب (Request-Scoped).
# 3. require_permission     : فرض امتلاك صلاحية محددة على مستوى المسارات (Routers).
# 4. require_update_access  : تجهيز سياق التعديل (النطاق + الحقول المسموحة) للخدمات.
# ==============================================================================

# استيراد أدوات إدارة الاعتمادات ورموز حالة HTTP
from typing import Callable
from fastapi import Depends, status

# استيراد مخطط استخراج توكن Bearer
from fastapi.security import OAuth2PasswordBearer

# استيراد أدوات التحقق من JWT
from jose import JWTError, jwt

# استيراد جلسة قاعدة البيانات والتحميل المسبق للعلاقات
from sqlalchemy.orm import Session, joinedload

# استيراد جلسة قاعدة البيانات
from app.core.database import get_db

# استيراد نظام الأخطاء الموحد
from app.core.exceptions import AppException, NotFoundException

# استيراد المستخدم وعضوياته في المنشآت
from app.modules.users.models import User, UserFacility

# استيراد إعدادات التشفير
from app.modules.auth.utils import SECRET_KEY, ALGORITHM

# استيراد خدمة الصلاحيات ونتيجة الفحص
from app.modules.permissions.services import (
    PermissionAccessResult,
    PermissionService,
)


# تحديد مسار تسجيل الدخول الذي يستقبل منه النظام رمز Bearer
oauth2_scheme = OAuth2PasswordBearer(tokenUrl="/auth/login")


def get_current_user(
    token: str = Depends(oauth2_scheme),
    db: Session = Depends(get_db),
) -> User:
    """
    التحقق من هوية المستخدم وصحة التوكن.
    التحقق من عضويته ونشاط المنشأة والدور.
    تحديد سياق العضوية والمنشأة والدور للطلب الحالي.
    """

    # ---------------------------------------------------------
    # 1. فك تشفير التوكن واستخراج بياناته
    # ---------------------------------------------------------
    try:
        # فك تشفير التوكن والتحقق من توقيعه وصلاحيته
        payload = jwt.decode(
            token,
            SECRET_KEY,
            algorithms=[ALGORITHM],
        )

        # استخراج بيانات المستخدم والمنشأة من التوكن
        username = payload.get("sub")
        raw_user_id = payload.get("user_id")
        raw_facility_id = payload.get("facility_id")

        # التأكد من وجود معرف للمستخدم
        if username is None and raw_user_id is None:
            raise AppException(
                message="بيانات هوية المستخدم غير موجودة في التوكن.",
                status_code=status.HTTP_401_UNAUTHORIZED,
                error_code="INVALID_TOKEN",
            )

        # تحويل معرف المستخدم إلى رقم
        user_id = int(raw_user_id) if raw_user_id is not None else None

        # تحويل معرف المنشأة إلى رقم عند وجوده
        facility_id = (
            int(raw_facility_id)
            if raw_facility_id is not None
            else None
        )

    except (JWTError, TypeError, ValueError):
        # رفض التوكن غير الصالح أو الذي يحتوي على معرفات غير صحيحة
        raise AppException(
            message="تعذر التحقق من صحة تصريح المرور.",
            status_code=status.HTTP_401_UNAUTHORIZED,
            error_code="INVALID_TOKEN",
        )

    # ---------------------------------------------------------
    # 2. جلب المستخدم من قاعدة البيانات
    # ---------------------------------------------------------
    if user_id is not None:
        user = (
            db.query(User)
            .filter(User.UserId == user_id)
            .first()
        )
    else:
        user = (
            db.query(User)
            .filter(User.Username == username)
            .first()
        )

    # التأكد من وجود المستخدم
    if user is None:
        raise NotFoundException(
            resource_name="المستخدم",
            identifier=user_id if user_id is not None else username,
        )

    # ---------------------------------------------------------
    # 3. مطابقة معرف المستخدم مع اسم المستخدم
    # ---------------------------------------------------------
    if username is not None and user.Username != username:
        raise AppException(
            message="بيانات هوية المستخدم في التوكن غير متطابقة.",
            status_code=status.HTTP_401_UNAUTHORIZED,
            error_code="USER_IDENTITY_MISMATCH",
        )

    # ---------------------------------------------------------
    # 4. التحقق من نشاط حساب المستخدم
    # ---------------------------------------------------------
    if user.UserStatus != "Active":
        raise AppException(
            message="حساب المستخدم غير نشط أو موقوف مؤقتاً.",
            status_code=status.HTTP_403_FORBIDDEN,
            error_code="ACCOUNT_INACTIVE",
        )

    # ---------------------------------------------------------
    # 5. البحث عن عضوية المستخدم في المنشأة
    # ---------------------------------------------------------
    membership_query = (
        db.query(UserFacility)
        # تحميل بيانات المنشأة والدور المرتبطين بالعضوية في استعلام واحد
        .options(
            joinedload(UserFacility.facility),
            joinedload(UserFacility.role),
        )
        .filter(
            UserFacility.user_id == user.UserId,
            UserFacility.is_active == True,
        )
    )

    if facility_id is not None:
        membership = (
            membership_query
            .filter(UserFacility.facility_id == facility_id)
            .first()
        )
    else:
        membership = (
            membership_query
            .order_by(
                UserFacility.is_default.desc(),
                UserFacility.user_facility_id.asc(),
            )
            .first()
        )

    # ---------------------------------------------------------
    # 6. التحقق من وجود عضوية نشطة
    # ---------------------------------------------------------
    if membership is None:
        raise AppException(
            message="ليس لديك عضوية نشطة في المنشأة المطلوبة.",
            status_code=status.HTTP_403_FORBIDDEN,
            error_code="ACTIVE_MEMBERSHIP_REQUIRED",
        )

    # ---------------------------------------------------------
    # 7. التحقق من نشاط المنشأة
    # ---------------------------------------------------------
    if (
        membership.facility is None
        or membership.facility.FacilityStatus != "Active"
    ):
        raise AppException(
            message="المنشأة المحددة غير نشطة أو موقوفة.",
            status_code=status.HTTP_403_FORBIDDEN,
            error_code="FACILITY_INACTIVE",
        )

    # ---------------------------------------------------------
    # 8. التحقق من نشاط الدور الوظيفي
    # ---------------------------------------------------------
    if (
        membership.role is None
        or membership.role.RoleStatus != "Active"
    ):
        raise AppException(
            message="الدور الوظيفي المرتبط بعضويتك غير نشط.",
            status_code=status.HTTP_403_FORBIDDEN,
            error_code="ROLE_INACTIVE",
        )

    # ---------------------------------------------------------
    # 9. تحديد سياق العضوية والمنشأة والدور للمستخدم الحالي
    # ---------------------------------------------------------
    # معرف العضوية النشطة في جدول tbUserFacilities (مطلوب لفحص الاستثناءات)
    user.UserFacilityId = membership.user_facility_id

    # معرف المنشأة التي يعمل المستخدم ضمنها في الطلب الحالي
    user.FacilityId = membership.facility_id

    # معرف الدور الخاص بالمستخدم داخل المنشأة
    user.RoleId = membership.role_id

    # اسم الدور من جدول الأدوار
    user.RoleName = membership.role.RoleName

    # إرجاع المستخدم بعد اكتمال جميع التحققات
    return user


# ==============================================================================
# اعتمادات خدمة الصلاحيات (Permission Dependencies)
# ==============================================================================

def get_permission_service(
    db: Session = Depends(get_db),
) -> PermissionService:
    """
    توفير نسخة واحدة من PermissionService لكل طلب HTTP.

    بفضل التخزين المؤقت للاعتمادات في FastAPI، ستتشارك دالة require_permission
    وخدمات الموديولات نفس النسخة ونفس اللقطة المجمّعة في الذاكرة طوال الطلب.
    """

    return PermissionService(db)


def require_permission(
    permission_code: str,
) -> Callable[..., PermissionAccessResult]:
    """
    دالة مولّدة لاعتماد التحقق من الصلاحية على مستوى المسارات (Routers).

    تقوم بـ:
    1. استخراج المستخدم الحالي وسياق عضويته ودوره عبر get_current_user.
    2. فحص الصلاحية عبر PermissionService ورفع ForbiddenException (403) عند المنع.
    3. إرجاع PermissionAccessResult (يحتوي على data_scope) لاستخدامه داخل المسار.
    """

    def _permission_checker(
        current_user: User = Depends(get_current_user),
        permission_service: PermissionService = Depends(get_permission_service),
    ) -> PermissionAccessResult:
        return permission_service.require_permission(
            user_facility_id=current_user.UserFacilityId,
            role_id=current_user.RoleId,
            permission_code=permission_code,
        )

    return _permission_checker


def require_update_access(
    permission_code: str,
) -> Callable[..., dict]:
    """
    دالة مولّدة لاعتماد التعديل (Update Access Dependency).

    تقوم تلقائياً بـ:
    1. التحقق من امتلاك الصلاحية الأساسية للتعديل (مثل: facilities.update) ورفع 403 عند المنع.
    2. استخراج نطاق البيانات المعتمد (ALL لمنشأة المنصة فقط، أو ASSIGNED لبقية المنشآت).
    3. استخراج الحقول المسموح تعديلها (FIELD) من الذاكرة المؤقتة للطلب بدون استعلامات إضافية.
    4. إرجاع قاموس موحد (update_access) جاهز للتمرير مباشرة إلى طبقة الخدمات.
    """

    def _update_access_checker(
        current_user: User = Depends(get_current_user),
        permission_service: PermissionService = Depends(get_permission_service),
    ) -> dict:
        # 1. فرض الصلاحية الأساسية للتعديل وجلب نطاق البيانات المقيّد بالقاعدة الذهبية
        access = permission_service.require_permission(
            user_facility_id=current_user.UserFacilityId,
            role_id=current_user.RoleId,
            permission_code=permission_code,
        )

        # 2. جلب الحقول المسموح تعديلها من كاش الطلب (0 استعلام إضافي)
        allowed_fields = permission_service.get_allowed_fields(
            user_facility_id=current_user.UserFacilityId,
            role_id=current_user.RoleId,
            parent_permission_code=permission_code,
        )

        # 3. إرجاع سياق التعديل الموحد لاستخدامه في الخدمة
        return {
            "user_id": current_user.UserId,
            "user_facility_id": current_user.UserFacilityId,
            "facility_id": current_user.FacilityId,
            "role_id": current_user.RoleId,
            "data_scope": access.data_scope,
            "allowed_fields": allowed_fields,
        }

    return _update_access_checker