# ==============================================================================
# مستودع نظام الصلاحيات (PermissionRepository)
#
# مسؤول عن الوصول إلى بيانات نظام الصلاحيات فقط:
# 1. الاستعلامات الفردية (بالرمز، استثناء العضوية، صلاحية الدور، الصلاحيات الفرعية).
# 2. الاستعلامات المجمّعة (Bulk Fetch) لمنع مشكلة N+1 داخل PermissionService.
# 3. جلب نوع المنشأة المرتبطة بالعضوية أو بالمعرف للتحقق من قاعدة نطاق ALL (Platform فقط).
#
# لا يحتوي هذا الملف على منطق السماح والمنع؛
# فهذا من مسؤولية PermissionService.
# ==============================================================================

from typing import Optional

from sqlalchemy import select
from sqlalchemy.orm import Session

# المستودع الأساسي العام
from app.core.BaseRepository import BaseRepository                   # استيراد المستودع الأساسي الموحد

# موديلات الصلاحيات
from app.modules.permissions.models import (
    Permission,
    RolePermission,
    UserFacilityPermission,
)

# موديلات المنشآت والعضويات (لجلب FacilityType فقط)
from app.modules.facilities.models import Facility
from app.modules.users.models import UserFacility


class PermissionRepository(BaseRepository[Permission]):
    """
    مستودع مخصص للتعامل مع جداول نظام الصلاحيات
    والبيانات المرجعية اللازمة لتقييم نطاق الوصول.
    """

    def __init__(self, db: Session) -> None:
        # تهيئة المستودع الأساسي باستخدام موديل Permission
        super().__init__(Permission, db)

    # ==========================================================================
    # 1. البحث عن صلاحية بواسطة رمزها
    # ==========================================================================

    def get_by_code(self, permission_code: str) -> Optional[Permission]:
        """
        البحث عن صلاحية بواسطة PermissionCode.

        مثال:
            facilities.update
        """

        statement = select(Permission).where(
            Permission.PermissionCode == permission_code
        )

        return self.db.scalars(statement).first()

    # ==========================================================================
    # 2. البحث عن استثناء صلاحية عضوية معينة
    # ==========================================================================

    def get_user_facility_permission(
        self,
        user_facility_id: int,
        permission_id: int,
    ) -> Optional[UserFacilityPermission]:
        """
        البحث عن استثناء صلاحية لعضوية محددة.

        إذا وُجد السجل:
            IsGranted = True  يعني منح الصلاحية.
            IsGranted = False يعني منع الصلاحية.

        إذا لم يوجد:
            يرجع None، وتتم مراجعة صلاحيات الدور.
        """

        statement = select(UserFacilityPermission).where(
            UserFacilityPermission.UserFacilityId == user_facility_id,
            UserFacilityPermission.PermissionId == permission_id,
        )

        return self.db.scalars(statement).first()

    # ==========================================================================
    # 3. البحث عن صلاحية الدور
    # ==========================================================================

    def get_role_permission(
        self,
        role_id: int,
        permission_id: int,
    ) -> Optional[RolePermission]:
        """
        البحث عن ربط صلاحية بدور معين.

        يرجع سجل الربط إذا كان الدور يمتلك الصلاحية،
        أو None إذا لم يكن لديه هذا الربط.
        """

        statement = select(RolePermission).where(
            RolePermission.RoleId == role_id,
            RolePermission.PermissionId == permission_id,
        )

        return self.db.scalars(statement).first()

    # ==========================================================================
    # 4. جلب الصلاحيات الفرعية النشطة
    # ==========================================================================

    def get_child_permissions(
        self,
        parent_permission_id: int,
    ) -> list[Permission]:
        """
        جلب الصلاحيات الفرعية النشطة التابعة لصلاحية رئيسية.

        مثال:
            facilities.update
                ├── facilities.update.phone
                ├── facilities.update.email
                └── facilities.update.address
        """

        statement = select(Permission).where(
            Permission.ParentPermissionId == parent_permission_id,
            Permission.IsActive.is_(True),
        )

        return list(self.db.scalars(statement).all())

    # ==========================================================================
    # 5. دوال الجلب المجمّع (Bulk Fetch) لمنع مشكلة N+1
    # ==========================================================================

    def get_all_active_permissions(self) -> list[Permission]:
        """
        جلب جميع الصلاحيات النشطة في النظام دفعة واحدة.

        تُستخدم داخل PermissionService لبناء فهرس الشجرة الهرمية
        والحقول الفرعية في الذاكرة المؤقتة للطلب دون Lazy Loading.

        كما يمكن الاستفادة منها في تجهيز كتالوج الصلاحيات
        المعروض في واجهة إنشاء وتعديل الأدوار.
        """

        statement = (
            select(Permission)
            .where(
                Permission.IsActive.is_(True)
            )
            .order_by(
                Permission.ModuleCode.asc(),
                Permission.PermissionId.asc(),
            )
        )

        return list(self.db.scalars(statement).all())

    def get_all_user_facility_permissions(
        self,
        user_facility_id: int,
    ) -> list[UserFacilityPermission]:
        """
        جلب جميع استثناءات الصلاحيات لعضوية مستخدم محددة في استعلام واحد.
        """

        statement = select(UserFacilityPermission).where(
            UserFacilityPermission.UserFacilityId == user_facility_id
        )

        return list(self.db.scalars(statement).all())

    def get_all_role_permissions(
        self,
        role_id: int,
    ) -> list[RolePermission]:
        """
        جلب جميع الصلاحيات المرتبطة بدور محدد في استعلام واحد.
        """

        statement = select(RolePermission).where(
            RolePermission.RoleId == role_id
        )

        return list(self.db.scalars(statement).all())

    # ==========================================================================
    # 6. جلب سياق ونوع المنشأة للتحقق من قاعدة نطاق ALL (Platform فقط)
    # ==========================================================================

    def get_facility_context_by_user_facility_id(
        self,
        user_facility_id: int,
    ) -> Optional[tuple[int, str]]:
        """
        جلب معرف المنشأة ونوعها (FacilityId, FacilityType) المرتبطين بعضوية المستخدم
        في استعلام واحد خفيف للتحقق مما إذا كانت المنشأة من نوع Platform.
        """

        statement = (
            select(Facility.FacilityId, Facility.FacilityType)
            .join(UserFacility, UserFacility.facility_id == Facility.FacilityId)
            .where(UserFacility.user_facility_id == user_facility_id)
        )

        row = self.db.execute(statement).first()
        if row is None:
            return None

        return (row[0], row[1])

    def get_facility_type_by_id(
        self,
        facility_id: int,
    ) -> Optional[str]:
        """
        جلب نوع المنشأة (FacilityType) مباشرة بواسطة معرف المنشأة.

        تُستخدم عند استدعاء ensure_facility_scope بشكل مستقل
        دون تحميل لقطة الصلاحيات المجمّعة مسبقاً.
        """

        statement = select(Facility.FacilityType).where(
            Facility.FacilityId == facility_id
        )

        return self.db.scalars(statement).first()