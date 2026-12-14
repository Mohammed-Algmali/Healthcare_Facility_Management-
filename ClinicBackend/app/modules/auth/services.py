# ==============================================================================
# خدمة المصادقة وإدارة جلسات الدخول والتبديل بين المنشآت (AuthService)
#
# مسؤولة عن:
# 1. التحقق من هوية المستخدم وكلمة المرور ونشاط الحساب باستخدام استثناءات النظام المركزية.
# 2. جلب عضويات المنشآت النشطة المرتبطة بالمستخدم واختيار المنشأة الافتراضية أو المطلوبة.
# 3. إصدار رمز JWT موحّد مرفق بالصلاحيات الفعلية ونطاقاتها عبر PermissionService.
# 4. دعم التبديل بين المنشآت وإعادة حساب الصلاحيات الفعلية تلقائياً للمنشأة الجديدة.
# ==============================================================================

from datetime import timedelta                                       # استيراد timedelta لضبط مدة صلاحية التوكن
from typing import Any, Dict, List, Optional                         # استيراد أنواع البيانات المساعدة للتوضيح (Type Hinting)

from sqlalchemy.orm import Session, joinedload                       # استيراد جلسة SQLAlchemy وأداة التحميل المسبق joinedload

from app.core.BaseService import BaseService                         # استيراد الخدمة الأساسية الموحدة للمشروع
from app.core.exceptions import (                                    # استيراد كلاسات الأخطاء المركزية بدلاً من HTTPException
    ForbiddenException,                                              # استثناء المنع الموحد (403 Forbidden)
    UnauthorizedException,                                           # استثناء فشل المصادقة الموحد (401 Unauthorized)
)
from app.modules.auth.utils import (                                 # استيراد دوال التحقق من كلمة المرور وإصدار التوكن
    ACCESS_TOKEN_EXPIRE_MINUTES,                                     # مدة صلاحية التوكن بالدقائق
    create_access_token,                                             # دالة إنشاء وتوقيع رمز JWT
    verify_password,                                                 # دالة مطابقة كلمة المرور مع التشفير المخزّن
)
from app.modules.permissions.services import PermissionService       # استيراد خدمة الصلاحيات (تأكد من تطابق اسم الملف services/service)
from app.modules.users.models import User, UserFacility              # استيراد موديل المستخدم وموديل عضويات المنشآت


class AuthService(BaseService):                                      # خدمة المصادقة الوارثة من BaseService
    """
    خدمة المصادقة وإدارة جلسات الدخول والتبديل بين المنشآت الطبية.
    """

    def __init__(self, db: Session) -> None:                         # مشيد الخدمة لاستقبال جلسة قاعدة البيانات
        """
        تهيئة خدمة المصادقة وربطها بخدمة الصلاحيات الموحدة.
        """
        super().__init__(db)                                         # تمرير جلسة قاعدة البيانات إلى الخدمة الأساسية
        self.permission_service = PermissionService(db)              # تهيئة خدمة الصلاحيات لحساب الصلاحيات الفعلية لكل جلسة

    # ==========================================================================
    # دوال داخلية مساعدة للتحقق وجلب العضويات وبناء الرد الموحد
    # ==========================================================================

    def _authenticate_user(self, username: str, password: str) -> User: # دالة التحقق من الهوية وكلمة المرور
        """
        التحقق من وجود المستخدم وصحة كلمة المرور ونشاط الحساب.
        """
        # جلب المستخدم المطابق لاسم المستخدم من قاعدة البيانات
        user = (
            self.db.query(User)
            .filter(User.Username == username)
            .first()
        )

        # رفض الدخول برسالة عامة آمنة إذا لم يوجد المستخدم أو لم تتطابق كلمة المرور
        if not user or not verify_password(password, user.Password):
            raise UnauthorizedException(                             # رفع استثناء 401 الموحد من منظومة الأخطاء
                message="اسم المستخدم أو كلمة المرور غير صحيحة."
            )

        # منع الدخول إذا كان الحساب موقوفاً أو غير نشط
        if user.UserStatus != "Active":
            raise ForbiddenException(                                # رفع استثناء 403 الموحد للحساب الموقوف
                message="هذا الحساب موقوف أو غير نشط. يرجى مراجعة إدارة النظام."
            )

        return user                                                  # إرجاع كائن المستخدم بعد نجاح التحقق

    def _get_active_memberships(self, user_id: int) -> List[UserFacility]: # دالة جلب عضويات المنشآت النشطة
        """
        جلب جميع المنشآت النشطة المرتبط بها المستخدم مع تحميل بيانات المنشأة والدور دفعة واحدة
        وترتيب العضوية الافتراضية أولاً.
        """
        return (
            self.db.query(UserFacility)                              # الاستعلام من جدول عضويات المستخدم في المنشآت
            .options(
                joinedload(UserFacility.facility),                   # تحميل بيانات المنشأة المرتبطة لمنع استعلامات N+1
                joinedload(UserFacility.role),                       # تحميل بيانات الدور المرتبط لمنع استعلامات N+1
            )
            .filter(
                UserFacility.user_id == user_id,                     # مطابقة رقم المستخدم
                UserFacility.is_active == True,                      # جلب العضويات النشطة فقط
            )
            .order_by(
                UserFacility.is_default.desc(),                      # تقديم المنشأة الافتراضية للمستخدم أولاً
                UserFacility.user_facility_id.asc(),                 # ترتيب البقية تصاعدياً حسب رقم العضوية
            )
            .all()                                                   # إرجاع القائمة كاملة
        )

    def _extract_role_name(self, membership: UserFacility) -> str:   # دالة مساعدة لاستخراج اسم الدور بأمان
        """
        استخراج اسم الدور من علاقة membership.role سواء كان اسم العمود
        بصيغة PascalCase (RoleName) أو snake_case (role_name).
        """
        return (
            getattr(membership.role, "RoleName", None)               # محاولة القراءة باسم العمود RoleName
            or getattr(membership.role, "role_name", None)           # محاولة احتياطية باسم العمود role_name
            or ""                                                    # قيمة افتراضية نص فارغ في حال عدم وجوده
        )

    def _build_token_response(
        self,
        user: User,
        membership: UserFacility,
    ) -> Dict[str, Any]:                                             # دالة بناء رد التوكن والصلاحيات الموحد
        """
        إصدار JWT وبناء الرد الموحد شاملاً الصلاحيات الفعلية ونطاقاتها
        ومؤشر منشأة المنصة للعضوية النشطة.
        """
        # حساب مدة صلاحية التوكن من إعدادات المصادقة
        expires = timedelta(minutes=ACCESS_TOKEN_EXPIRE_MINUTES)

        # توليد رمز JWT مشفر يحتوي على هوية المستخدم وسياق المنشأة والدور النشطين
        access_token = create_access_token(
            data={
                "sub": user.Username,                                # اسم المستخدم (Subject)
                "user_id": user.UserId,                              # المعرف الأساسي للمستخدم
                "role_id": membership.role_id,                       # رقم الدور داخل المنشأة النشطة
                "facility_id": membership.facility_id,               # رقم المنشأة النشطة حالياً
            },
            expires_delta=expires,                                   # تمرير مدة انتهاء الصلاحية
        )

        # استخراج الصلاحيات الفعلية بعد تطبيق الاستثناءات والتسلسل الهرمي والقاعدة الذهبية
        effective = self.permission_service.get_effective_permissions(
            user_facility_id=membership.user_facility_id,            # رقم العضوية لتطبيق الاستثناءات ونوع المنشأة
            role_id=membership.role_id,                              # رقم الدور لجلب صلاحيات الدور الأساسية
        )

        # إرجاع قاموس الرد المتطابق تماماً مع مخطط Token في FastAPI و LoginResponseModel في WPF
        return {
            "access_token": access_token,                            # رمز التوثيق الرقمي JWT
            "token_type": "bearer",                                  # نوع التوكن
            "role_id": membership.role_id,                           # رقم الدور (للمرجعية فقط ولا يُبنى عليه شرط صلاحيات)
            "role_name": self._extract_role_name(membership),        # اسم الدور الوظيفي
            "full_name": user.UserFullName,                          # الاسم الكامل للمستخدم
            "facility_id": membership.facility_id,                   # رقم المنشأة النشطة
            "is_platform_facility": effective.is_platform_facility,  # هل المنشأة النشطة من نوع Platform
            "permissions": effective.permissions,                    # قائمة أكواد الصلاحيات المسموحة فعلياً
            "permission_scopes": effective.permission_scopes,        # قاموس نطاق البيانات (ALL/ASSIGNED) لكل صلاحية ACTION
        }

    # ==========================================================================
    # الدوال العامة للمصادقة وتبديل المنشأة
    # ==========================================================================

    def login_for_token(
        self,
        username: str,
        password: str,
        facility_id: Optional[int] = None,
    ) -> Dict[str, Any]:                                             # دالة تسجيل الدخول وإصدار التوكن
        """
        تسجيل الدخول وإصدار JWT يحمل المنشأة والدور النشطين من tbUserFacilities
        مع حزمة الصلاحيات الفعلية للعضوية المختارة.
        """
        # 1. التحقق من صحة بيانات الدخول ونشاط حساب المستخدم
        user = self._authenticate_user(username, password)

        # 2. جلب جميع العضويات النشطة للمستخدم
        memberships = self._get_active_memberships(user.UserId)

        # 3. منع الدخول إذا لم يكن المستخدم مرتبطاً بأي منشأة طبية نشطة
        if not memberships:
            raise ForbiddenException(                                # رفع استثناء 403 الموحد
                message="هذا الحساب غير مرتبط بأي منشأة طبية نشطة حالياً."
            )

        # 4. اعتماد العضوية الافتراضية (أو الأولى) كخيار مبدئي
        selected = memberships[0]

        # 5. إذا حدد الطلب منشأة بعينها نتحقق من وجود عضوية نشطة للمستخدم فيها
        if facility_id is not None:
            match = next(
                (m for m in memberships if m.facility_id == facility_id),
                None,
            )
            if not match:                                            # رفض الدخول إذا لم يكن عضواً في المنشأة المطلوبة
                raise ForbiddenException(                            # رفع استثناء 403 الموحد
                    message="ليس لديك صلاحية الدخول إلى هذه المنشأة."
                )
            selected = match                                         # اعتماد المنشأة المطلوبة

        # 6. إصدار التوكن وإرجاع الرد الموحد شاملاً الصلاحيات الفعلية
        return self._build_token_response(user, selected)

    def switch_facility(
        self,
        current_user: User,
        target_facility_id: int,
    ) -> Dict[str, Any]:                                             # دالة تبديل المنشأة وإصدار توكن جديد
        """
        إصدار توكن جديد للمستخدم عند انتقاله للعمل في منشأة أخرى مرتبط بها،
        مع إعادة حساب الصلاحيات الفعلية وفق دوره الجديد في تلك المنشأة.
        """
        # 1. البحث عن عضوية نشطة للمستخدم في المنشأة المستهدفة مع تحميل المنشأة والدور
        membership = (
            self.db.query(UserFacility)
            .options(
                joinedload(UserFacility.facility),                   # تحميل بيانات المنشأة الجديدة
                joinedload(UserFacility.role),                       # تحميل بيانات الدور الجديد في تلك المنشأة
            )
            .filter(
                UserFacility.user_id == current_user.UserId,         # مطابقة رقم المستخدم الحالي
                UserFacility.facility_id == target_facility_id,      # مطابقة المنشأة المطلوب الانتقال إليها
                UserFacility.is_active == True,                      # التأكد من أن العضوية نشطة
            )
            .first()                                                 # جلب السجل المطابق
        )

        # 2. رفض التبديل إذا لم تكن لدى المستخدم عضوية نشطة في المنشأة المستهدفة
        if not membership:
            raise ForbiddenException(                                # رفع استثناء 403 الموحد
                message="ليس لديك عضوية نشطة في المنشأة المختارة."
            )

        # 3. إصدار التوكن الجديد مرفقاً بصلاحيات المنشأة الجديدة
        return self._build_token_response(current_user, membership)