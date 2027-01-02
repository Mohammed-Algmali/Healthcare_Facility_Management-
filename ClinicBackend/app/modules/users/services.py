from typing import Any, Dict, List, Optional                                 # استيراد أنواع القوائم والاختيارات
from uuid import uuid4                                               # استيراد uuid4 لتوليد رقم طبي مؤقت
from fastapi import HTTPException, status                            # استيراد استثناءات ورموز HTTP
from sqlalchemy.exc import IntegrityError                            # استيراد خطأ قيود قاعدة البيانات
from sqlalchemy.orm import Session                                   # استيراد جلسة SQLAlchemy
from app.core.BaseService import BaseService
from app.core.exceptions import (
    DuplicateException,
    NotFoundException,
    ForbiddenException,
    BusinessRuleException,
)
from app.modules.facilities.models import Facility
from app.modules.permissions.models import Permission, RolePermission
from app.modules.auth.utils import verify_password, get_password_hash # أدوات كلمات المرور
from app.modules.medical_records.models import MedicalFile           # موديل الملف الطبي
from app.modules.medical_records.repository import MedicalFileRepository # مستودع الملفات الطبية
from app.modules.users.models import User, UserFacility              # موديل المستخدم وجدول العضويات
from app.modules.users.repository import RoleRepository, UserRepository # مستودعات الأدوار والمستخدمين
from app.modules.users.schemas import (                              # مخططات البيانات
    RoleCreate, RoleUpdate, ManagerCreate,
    PatientListResponse, PatientCreate,RoleResponse,
    PatientUpdateRequest, PatientDetailResponse,
    ResetPasswordRequest, UserAdminUpdate, UserManagementResponse,
)




class RoleService(BaseService):
    """
    خدمة إدارة الأدوار الوظيفية.

    المسؤوليات:
    1. جلب أدوار المنشأة الحالية.
    2. جلب الأدوار النشطة لاستخدامها عند تسجيل الموظفين.
    3. إنشاء دور جديد داخل المنشأة الحالية.
    4. تعديل بيانات الدور وفق صلاحيات FIELD.
    5. التحقق من ملكية الدور للمنشأة قبل التعامل معه.
    6. جلب الصلاحيات المسندة إلى الدور.
    7. إسناد الصلاحيات إلى الدور ومزامنتها.
    8. تنفيذ العمليات المركبة داخل معاملة واحدة.

    تعتمد الخدمة على الصلاحيات الفعلية التي يتحقق منها Router
    وPermissionService، ولا تعتمد على RoleId ثابت.
    """

    # النطاقات المعتمدة للبيانات
    VALID_DATA_SCOPES = {"ALL", "ASSIGNED"}

    # أنواع الصلاحيات المعتمدة
    VALID_PERMISSION_TYPES = {"PAGE", "ACTION", "FIELD"}

    def __init__(self, db: Session) -> None:
        # تهيئة الخدمة الأساسية
        super().__init__(db)

        # تهيئة مستودع الأدوار
        self.repo = RoleRepository(db)

    # =====================================================================
    # 1. دوال التحقق المساعدة
    # =====================================================================

    @staticmethod
    def _normalize_value(value) -> str:
        """
        توحيد قيمة النص أو Enum إلى نص.
        """

        return str(
            getattr(value, "value", value)
        ).strip()

    @staticmethod
    def _normalize_data_scope(data_scope) -> str:
        """
        توحيد نطاق البيانات سواء وصل كنص أو Enum
        أو نتيجة فحص الصلاحية.
        """

        # دعم نتيجة PermissionAccessResult
        if hasattr(data_scope, "data_scope"):
            data_scope = data_scope.data_scope

        # دعم Enum
        if hasattr(data_scope, "value"):
            data_scope = data_scope.value

        normalized_scope = str(
            data_scope or "ASSIGNED"
        ).strip().upper()

        if normalized_scope not in RoleService.VALID_DATA_SCOPES:
            raise ForbiddenException(
                "نطاق البيانات المسموح به غير صالح."
            )

        return normalized_scope

    def _get_facility_context(
        self,
        facility_id: int,
        data_scope: Optional[str] = "ASSIGNED",
    ):
        """
        التحقق من المنشأة الحالية ونطاق البيانات.

        القاعدة:
        - ALL لا يسمح به إلا داخل منشأة من نوع Platform.
        - إذا كان المستخدم تابعاً لمنشأة طبية، يتم تقييد ALL إلى ASSIGNED.
        """

        # التأكد من تحديد المنشأة
        self.ensure_condition(
            facility_id is not None and facility_id > 0,
            "لا يمكن تحديد المنشأة الحالية للمستخدم.",
        )

        # توحيد نطاق البيانات
        normalized_scope = self._normalize_data_scope(
            data_scope
        )

        # التأكد من وجود المنشأة
        facility = self.ensure_exists(
            lambda fid: self.db.get(Facility, fid),
            facility_id,
            "منشأة المستخدم الحالي",
        )

        # تحديد نوع المنشأة
        facility_type = self._normalize_value(
            facility.FacilityType
        ).upper()

        is_platform_facility = (
            facility_type == "PLATFORM"
        )

        # تطبيق قاعدة حصر ALL على منشأة المنصة
        if (
            normalized_scope == "ALL"
            and not is_platform_facility
        ):
            normalized_scope = "ASSIGNED"

        return (
            facility,
            normalized_scope,
            is_platform_facility,
        )

    def _get_role_in_facility(
        self,
        role_id: int,
        facility_id: int,
        with_permissions: bool = False,
    ):
        """
        جلب الدور بشرط انتمائه إلى المنشأة المحددة.

        لا يتم استخدام get_by_id وحدها هنا؛
        لأن رقم الدور وحده لا يكفي لإثبات ملكية المنشأة.
        """

        return self.ensure_exists(
            lambda rid: self.repo.get_by_id_and_facility(
                role_id=rid,
                facility_id=facility_id,
                with_permissions=with_permissions,
            ),
            role_id,
            "الدور الوظيفي",
        )

    # =====================================================================
    # 2. جلب جميع أدوار المنشأة
    # =====================================================================

    def list_all_roles(
        self,
        facility_id: int,
    ) -> List[RoleResponse]:
        """
        جلب جميع أدوار المنشأة الحالية،
        بما فيها الأدوار النشطة والمتوقفة.
        """

        # التحقق من المنشأة الحالية
        self._get_facility_context(
            facility_id=facility_id,
            data_scope="ASSIGNED",
        )

        # جلب أدوار المنشأة المحددة فقط
        roles = self.repo.get_all_by_facility(
            facility_id
        )

        return [
            RoleResponse.model_validate(role)
            for role in roles
        ]

    # =====================================================================
    # 3. جلب الأدوار النشطة للمنشأة
    # =====================================================================

    def get_active_roles_by_facility(
        self,
        facility_id: int,
    ) -> List[RoleResponse]:
        """
        جلب الأدوار النشطة التابعة للمنشأة الحالية فقط.

        تستخدم عند تسجيل موظف جديد.
        """

        # التحقق من المنشأة الحالية
        self._get_facility_context(
            facility_id=facility_id,
            data_scope="ASSIGNED",
        )

        # جلب الأدوار النشطة
        roles = self.repo.get_active_by_facility(
            facility_id
        )

        return [
            RoleResponse.model_validate(role)
            for role in roles
        ]

    # =====================================================================
    # 4. إنشاء دور جديد داخل المنشأة الحالية
    # =====================================================================

    def create_new_role(
        self,
        data: RoleCreate,
        current_user_facility_id: int,
        data_scope: Optional[str] = "ASSIGNED",
    ) -> RoleResponse:
        """
        إنشاء دور جديد داخل المنشأة الحالية.

        يتم:
        1. التحقق من المنشأة ونطاق الصلاحية.
        2. منع تكرار اسم الدور داخل المنشأة.
        3. ربط الدور بالمنشأة الحالية.
        4. تمرير حقول موديل Role المعتمدة فقط.
        5. تنفيذ الإنشاء داخل معاملة واحدة.

        صلاحية roles.create يتم فرضها في Router.
        """

        # ================================================================
        # 1. تحديد المنشأة الحالية والتحقق من نطاق الصلاحية
        # ================================================================

        facility, normalized_scope, is_platform = (
            self._get_facility_context(
                facility_id=current_user_facility_id,
                data_scope=data_scope,
            )
        )

        # تحديد المنشأة المالكة للدور من الخادم
        target_facility_id = facility.FacilityId

        # ================================================================
        # 2. التحقق من عدم تكرار اسم الدور داخل المنشأة
        # ================================================================

        self.ensure_unique(
            lambda name: self.repo.get_by_name(
                role_name=name,
                facility_id=target_facility_id,
            ),
            data.RoleName,
            "اسم الدور الوظيفي داخل المنشأة",
        )

        # ================================================================
        # 3. تجهيز حقول موديل Role فقط
        # ================================================================

        role_data = {
            "RoleName": data.RoleName,
            "RoleDescription": data.RoleDescription,
            "RoleLevel": data.RoleLevel,

            # تحديد المنشأة من المستخدم الحالي
            "FacilityId": target_facility_id,
        }

        # ================================================================
        # 4. تنفيذ الإنشاء داخل معاملة واحدة
        # ================================================================

        def operation():

            # إنشاء الدور دون Commit مستقل
            return self.repo.create_without_commit(
                role_data
            )

        new_role = self.run_in_transaction(
            operation,
            "إنشاء دور وظيفي جديد",
        )

        # تحديث الكائن بعد الحفظ
        self.db.refresh(new_role)

        # تجهيز استجابة الدور
        return RoleResponse.model_validate(new_role)

        # =====================================================================
        # 5. تعديل بيانات دور وفق صلاحيات FIELD
        # =====================================================================

    def update_role(
        self,
        role_id: int,
        data: RoleUpdate,
        update_access: dict,
    ) -> RoleResponse:
        """
        تعديل بيانات دور موجود وفق الصلاحيات الفعلية.

        يتم:
        1. استخراج نطاق البيانات والمنشأة من سياق الصلاحيات.
        2. جلب الدور من المنشأة المسموح بها فقط.
        3. استخراج الحقول المرسلة.
        4. مقارنة القيم الجديدة بالقيم الموجودة.
        5. التحقق من allowed_fields.
        6. فحص تكرار اسم الدور عند تغييره.
        7. تطبيق التعديلات داخل معاملة واحدة.

        صلاحية roles.update يتم فرضها في Router،
        بينما تحدد allowed_fields الحقول المسموح بتعديلها.
        """

        # ================================================================
        # 1. التحقق من سياق الصلاحيات
        # ================================================================

        if not isinstance(update_access, dict):
            raise ForbiddenException(
                "سياق صلاحيات تعديل الدور غير صالح."
            )

        # استخراج المنشأة من سياق الصلاحيات
        facility_id = update_access.get("facility_id")

        if facility_id is None:
            raise ForbiddenException(
                "لم يتم تحديد المنشأة المرتبطة بصلاحية تعديل الدور."
            )

        # استخراج نطاق البيانات
        normalized_scope = self._normalize_data_scope(
            update_access.get("data_scope")
        )

        # التحقق من المنشأة ونطاقها
        self._get_facility_context(
            facility_id=facility_id,
            data_scope=normalized_scope,
        )

        # ================================================================
        # 2. التأكد من وجود قائمة الحقول المسموح بتعديلها
        # ================================================================

        if "allowed_fields" not in update_access:
            raise ForbiddenException(
                "لم يتم تحديد الحقول المسموح بتعديلها في الدور."
            )

        raw_allowed_fields = update_access["allowed_fields"]

        allowed_fields = set(
            raw_allowed_fields or []
        )

        # ================================================================
        # 3. تنفيذ التعديل داخل معاملة واحدة
        # ================================================================

        def operation():

            # ------------------------------------------------------------
            # جلب الدور من المنشأة الحالية فقط
            # ------------------------------------------------------------

            role = self._get_role_in_facility(
                role_id=role_id,
                facility_id=facility_id,
            )

            # ------------------------------------------------------------
            # استخراج الحقول المرسلة فقط
            # ------------------------------------------------------------

            update_dict = data.model_dump(
                exclude_unset=True
            )

            # ------------------------------------------------------------
            # تحديد الحقول التي تغيرت فعلياً
            # ------------------------------------------------------------

            changed_fields = {
                field: new_value
                for field, new_value in update_dict.items()
                if getattr(role, field) != new_value
            }

            # لا توجد تغييرات فعلية
            if not changed_fields:
                return role

            # ============================================================
            # 4. فحص الحقول التي تغيرت مقابل allowed_fields
            # ============================================================

            forbidden_fields = (
                set(changed_fields.keys()) - allowed_fields
            )

            if forbidden_fields:
                raise ForbiddenException(
                    "غير مسموح لك بتعديل الحقول التالية: "
                    + ", ".join(sorted(forbidden_fields))
                )

            # ============================================================
            # 5. التحقق من القيم الأساسية
            # ============================================================

            # لا نسمح بتفريغ اسم الدور
            if "RoleName" in changed_fields:

                self.ensure_condition(
                    changed_fields["RoleName"] is not None
                    and bool(str(changed_fields["RoleName"]).strip()),
                    "اسم الدور مطلوب ولا يمكن أن يكون فارغاً.",
                )

            # لا نسمح بتفريغ حالة الدور
            if "RoleStatus" in changed_fields:

                self.ensure_condition(
                    changed_fields["RoleStatus"] is not None
                    and bool(str(changed_fields["RoleStatus"]).strip()),
                    "حالة الدور مطلوبة ولا يمكن أن تكون فارغة.",
                )

            # ============================================================
            # 6. فحص تكرار اسم الدور عند تغييره
            # ============================================================

            if "RoleName" in changed_fields:

                self.ensure_unique(
                    lambda name: self.repo.get_by_name(
                        role_name=name,
                        facility_id=facility_id,
                        exclude_role_id=role.RoleId,
                    ),
                    changed_fields["RoleName"],
                    "اسم الدور الوظيفي داخل المنشأة",
                )

            # ============================================================
            # 7. إنشاء مخطط جزئي بالحقول المتغيرة فقط
            # ============================================================

            role_patch = RoleUpdate.model_construct(
                _fields_set=set(changed_fields.keys()),
                **changed_fields,
            )

            # ============================================================
            # 8. تطبيق التغييرات باستخدام BaseService
            # ============================================================

            self.apply_patch(
                db_obj=role,
                schema_data=role_patch,
                repo=self.repo,
            )

            return role

        # ================================================================
        # 9. حفظ التغييرات داخل معاملة واحدة
        # ================================================================

        updated_role = self.run_in_transaction(
            operation,
            "تعديل بيانات الدور الوظيفي",
        )

        # تحديث الكائن بعد الحفظ
        self.db.refresh(updated_role)

        # إرجاع الدور بعد التعديل
        return RoleResponse.model_validate(updated_role)

    # =====================================================================
    # 6. جلب الصلاحيات المسندة إلى دور
    # =====================================================================

    def get_role_permissions(
        self,
        role_id: int,
        facility_id: int,
    ) -> List[RolePermission]:
        """
        جلب الصلاحيات المسندة إلى دور محدد داخل المنشأة الحالية.

        صلاحية roles.view_permissions يتم فرضها في Router.
        """

        # التحقق من المنشأة الحالية
        self._get_facility_context(
            facility_id=facility_id,
            data_scope="ASSIGNED",
        )

        # التأكد من أن الدور تابع للمنشأة
        self._get_role_in_facility(
            role_id=role_id,
            facility_id=facility_id,
        )

        # جلب الإسنادات بشرط تطابق الدور والمنشأة
        return self.repo.get_role_permissions(
            role_id=role_id,
            facility_id=facility_id,
        )

    # =====================================================================
    # 7. التحقق من التسلسل الهرمي للصلاحيات
    # =====================================================================

    def _validate_permission_hierarchy(
        self,
        permissions: List[Permission],
        permission_ids: set,
    ) -> None:
        """
        التأكد من إسناد الصلاحيات الأبوية المطلوبة.

        لأن PermissionService يتحقق من التسلسل الهرمي:
        PAGE -> ACTION -> FIELD

        لذلك لا يكفي إسناد FIELD أو ACTION دون صلاحياته الأبوية.
        """

        # تجهيز فهرس الصلاحيات المطلوبة
        permissions_by_id = {
            permission.PermissionId: permission
            for permission in permissions
        }

        for permission in permissions:

            # بدء الفحص من الصلاحية الأب
            parent_id = permission.ParentPermissionId

            # منع الدوران عند وجود علاقة أبوية دائرية
            visited_ids = {
                permission.PermissionId
            }

            while parent_id is not None:

                if parent_id in visited_ids:
                    raise BusinessRuleException(
                        "يوجد تسلسل هرمي دائري في تعريف الصلاحيات."
                    )

                visited_ids.add(parent_id)

                # يجب أن تكون الصلاحية الأبوية ضمن الصلاحيات المسندة
                if parent_id not in permission_ids:
                    raise BusinessRuleException(
                        "يجب إسناد الصلاحيات الأبوية قبل إسناد "
                        f"الصلاحية التابعة. معرف الصلاحية الأب: {parent_id}"
                    )

                parent_permission = permissions_by_id.get(
                    parent_id
                )

                if parent_permission is None:
                    raise BusinessRuleException(
                        "تعذر التحقق من إحدى الصلاحيات الأبوية."
                    )

                parent_id = parent_permission.ParentPermissionId

    # =====================================================================
    # 8. إسناد الصلاحيات إلى دور ومزامنتها
    # =====================================================================

    def assign_permissions_to_role(
        self,
        role_id: int,
        permissions: List[Dict[str, Any]],
        current_user_facility_id: int,
        created_by: Optional[int] = None,
        data_scope: Optional[str] = "ASSIGNED",
    ) -> List[RolePermission]:
        """
        إسناد الصلاحيات إلى دور محدد ومزامنة الإسنادات السابقة.

        يتم:
        1. التحقق من المنشأة ونطاق البيانات.
        2. التأكد من ملكية الدور للمنشأة.
        3. التأكد من وجود الصلاحيات وأنها نشطة.
        4. منع تكرار معرفات الصلاحيات.
        5. التحقق من التسلسل الهرمي PAGE -> ACTION -> FIELD.
        6. تحديد DataScope المناسب لكل صلاحية.
        7. مزامنة الإسنادات داخل معاملة واحدة.

        صلاحية roles.assign_permissions يتم فرضها في Router.

        permissions:
            [
                {
                    "PermissionId": 1,
                    "DataScope": None
                },
                {
                    "PermissionId": 2,
                    "DataScope": "ASSIGNED"
                }
            ]

        ملاحظة:
        تمرير قائمة فارغة يعني إزالة جميع صلاحيات الدور.
        """

        # ================================================================
        # 1. التحقق من المنشأة ونطاق البيانات
        # ================================================================

        facility, normalized_scope, is_platform = (
            self._get_facility_context(
                facility_id=current_user_facility_id,
                data_scope=data_scope,
            )
        )

        facility_id = facility.FacilityId

        # ================================================================
        # 2. التحقق من شكل بيانات الصلاحيات
        # ================================================================

        self.ensure_condition(
            isinstance(permissions, list),
            "قائمة صلاحيات الدور غير صحيحة.",
        )

        permission_ids: List[int] = []
        requested_scopes: Dict[int, Optional[str]] = {}

        for item in permissions:

            self.ensure_condition(
                isinstance(item, dict),
                "بيانات إحدى الصلاحيات غير صحيحة.",
            )

            permission_id = item.get("PermissionId")

            # التحقق من معرف الصلاحية
            self.ensure_condition(
                isinstance(permission_id, int)
                and not isinstance(permission_id, bool)
                and permission_id > 0,
                "معرف الصلاحية غير صحيح.",
            )

            permission_ids.append(permission_id)

            requested_scopes[permission_id] = item.get(
                "DataScope"
            )

        # منع تكرار الصلاحية داخل الطلب
        if len(permission_ids) != len(set(permission_ids)):
            raise BusinessRuleException(
                "لا يمكن إسناد الصلاحية نفسها أكثر من مرة للدور."
            )

        permission_id_set = set(permission_ids)

        # ================================================================
        # 3. تنفيذ المزامنة داخل معاملة واحدة
        # ================================================================

        def operation():

            # ------------------------------------------------------------
            # التأكد من أن الدور تابع للمنشأة الحالية
            # ------------------------------------------------------------

            role = self._get_role_in_facility(
                role_id=role_id,
                facility_id=facility_id,
                with_permissions=True,
            )

            # ------------------------------------------------------------
            # جلب الصلاحيات النشطة المطلوبة
            # ------------------------------------------------------------

            active_permissions = (
                self.repo.get_active_permissions_by_ids(
                    permission_ids
                )
            )

            # يجب أن تكون جميع المعرفات موجودة وصلاحياتها نشطة
            if len(active_permissions) != len(permission_ids):
                raise BusinessRuleException(
                    "توجد صلاحيات غير موجودة أو غير نشطة ضمن القائمة المرسلة."
                )

            # ------------------------------------------------------------
            # التحقق من صحة أنواع الصلاحيات
            # ------------------------------------------------------------

            for permission in active_permissions:

                permission_type = self._normalize_value(
                    permission.PermissionType
                ).upper()

                if permission_type not in self.VALID_PERMISSION_TYPES:
                    raise BusinessRuleException(
                        "يوجد نوع صلاحية غير معتمد في الكتالوج."
                    )

            # ------------------------------------------------------------
            # التحقق من التسلسل الهرمي للصلاحيات
            # ------------------------------------------------------------

            self._validate_permission_hierarchy(
                permissions=active_permissions,
                permission_ids=permission_id_set,
            )

            # ------------------------------------------------------------
            # تجهيز الإسنادات الجديدة
            # ------------------------------------------------------------

            permissions_data = []

            for permission in active_permissions:

                permission_type = self._normalize_value(
                    permission.PermissionType
                ).upper()

                # PAGE و FIELD لا تحتاج إلى DataScope
                if permission_type != "ACTION":

                    data_scope_value = None

                else:

                    # صلاحيات ACTION فقط تحتاج نطاق بيانات
                    requested_scope = self._normalize_data_scope(
                        requested_scopes.get(
                            permission.PermissionId
                        )
                    )

                    # منع ALL عن أدوار المنشآت الطبية
                    if (
                        requested_scope == "ALL"
                        and not is_platform
                    ):
                        requested_scope = "ASSIGNED"

                    data_scope_value = requested_scope

                permissions_data.append(
                    {
                        "PermissionId": permission.PermissionId,
                        "DataScope": data_scope_value,
                    }
                )

            # ------------------------------------------------------------
            # استبدال الإسنادات القديمة بالإسنادات الجديدة
            # ------------------------------------------------------------

            self.repo.sync_role_permissions(
                role=role,
                permissions=permissions_data,
                created_by=created_by,
            )

            return role

        # ================================================================
        # 4. حفظ المزامنة داخل معاملة واحدة
        # ================================================================

        self.run_in_transaction(
            operation,
            "إسناد صلاحيات الدور",
        )

        # ------------------------------------------------------------
        # إعادة جلب الإسنادات بعد نجاح الحفظ
        # ------------------------------------------------------------

        return self.repo.get_role_permissions(
            role_id=role_id,
            facility_id=facility_id,
        )




















#//////////////////////////////////////////////////////////////////////////////////////////////

class UserService:                                                   # خدمة إدارة المستخدمين
    """خدمة إدارة المستخدمين وتعديلهم وإعادة تعيين كلمات المرور"""

    def __init__(self, db: Session):                                 # مشيد الخدمة
        self.repo = UserRepository(db)                               # تهيئة مستودع المستخدمين

    def create_new_user(self, data: ManagerCreate):                  # دالة إنشاء مستخدم جديد
        """إنشاء حساب مستخدم وربطه بالمنشأة والدور في جدول tbUserFacilities"""
        if self.repo.get_by_username(data.Username):                 # التحقق من عدم تكرار اسم المستخدم
            raise DuplicateException("اسم المستخدم ", data.Username) # إطلاق استثناء التكرار

        hashed_password = get_password_hash(data.Password)           # تشفير كلمة المرور
        user_dict = data.dict()                                      # تحويل البيانات لقاموس
        role_id = user_dict.pop("RoleId", 2)                         # استخراج الدور لحفظه في جدول العضويات
        facility_id = user_dict.pop("FacilityId", 1)                 # استخراج المنشأة لحفظها في جدول العضويات
        user_dict["Password"] = hashed_password                      # وضع كلمة المرور المشفرة

        new_user = self.repo.create_without_commit(user_dict)        # إنشاء المستخدم وتوليد UserId
        self.repo.db.add(UserFacility(                               # إضافة سجل العضوية في tbUserFacilities
            user_id=new_user.UserId,                                 # رقم المستخدم
            facility_id=facility_id,                                 # رقم المنشأة
            role_id=role_id,                                         # رقم الدور
            is_active=True,                                          # تفعيل العضوية
            is_default=True,                                         # جعلها افتراضية
        ))
        self.repo.db.commit()                                        # تثبيت الحفظ
        self.repo.db.refresh(new_user)                               # تحديث الكائن
        return new_user                                              # إرجاع المستخدم المنشأ

    def reset_user_password(
        self,
        target_user_id: int,                                         # رقم المستخدم المستهدف
        data: ResetPasswordRequest,                                  # كلمة المرور الجديدة
        current_user,                                                # المستخدم الحالي
    ):                                                               # دالة إعادة تعيين كلمة المرور
        """إعادة تعيين كلمة مرور موظف أو مدير مع التحقق من عزل المنشآت عبر tbUserFacilities"""
        user = self.repo.get_by_id(target_user_id)                   # البحث عن المستخدم المستهدف
        if not user:                                                 # إذا لم يوجد
            raise HTTPException(
                status_code=status.HTTP_404_NOT_FOUND,               # رمز 404
                detail="المستخدم غير موجود.",                        # رسالة الخطأ
            )

        if current_user.RoleId != 1:                                 # إذا لم يكن مدير منصة عام
            membership = self.repo.get_membership(target_user_id, current_user.FacilityId) # فحص انتمائه لنفس المنشأة
            if not membership:                                       # رفض إذا كان خارج المنشأة
                raise HTTPException(
                    status_code=status.HTTP_403_FORBIDDEN,           # رمز المنع 403
                    detail="غير مصرح لك بإعادة تعيين كلمة مرور مستخدم خارج منشأتك.", # رسالة الرفض
                )

        user.Password = get_password_hash(data.NewPassword)          # تشفير وحفظ كلمة المرور الجديدة
        self.repo.db.commit()                                        # تثبيت التعديل
        return {"message": "تم إعادة تعيين كلمة المرور بنجاح."}      # تأكيد النجاح

    def get_all_users_management(self, current_user: User) -> List[UserManagementResponse]: # دالة جلب المستخدمين
        """جلب المستخدمين مع عزل المنشآت عبر tbUserFacilities"""
        facility_filter = None if current_user.RoleId == 1 else current_user.FacilityId # تحديد نطاق المنشأة
        rows = self.repo.get_all_users_with_details(facility_id=facility_filter) # جلب البيانات من المستودع
        return [UserManagementResponse.model_validate(row) for row in rows] # تحويل النتيجة لنموذج الاستجابة

    def update_user_admin(
        self,
        user_id: int,                                                # رقم المستخدم المراد تعديله
        data: UserAdminUpdate,                                       # البيانات الجديدة
    ) -> UserManagementResponse:                                     # دالة تحديث بيانات المستخدم
        """تحديث بيانات المستخدم وتحديث عضويته في tbUserFacilities عند تغيير الدور أو المنشأة"""
        user = self.repo.get_by_id(user_id)                          # جلب المستخدم
        if not user:                                                 # التحقق من الوجود
            raise HTTPException(
                status_code=status.HTTP_404_NOT_FOUND,               # رمز 404
                detail="المستخدم غير موجود في النظام.",              # رسالة الخطأ
            )

        if data.Username is not None:                                # التحقق من عدم تكرار اسم المستخدم
            existing_user = self.repo.get_by_username(data.Username) # البحث باسم المستخدم
            if existing_user and existing_user.UserId != user_id:    # إذا كان محجوزاً لغيره
                raise DuplicateException("اسم المستخدم", data.Username) # إطلاق استثناء التكرار

        try:                                                         # بدء محاولة التحديث
            safe_user_data = data.model_copy(update={"RoleId": None, "FacilityId": None}) # استبعاد RoleId و FacilityId من Users
            self.repo.apply_updates(user, safe_user_data)            # تطبيق تعديلات Users

            if data.RoleId is not None or data.FacilityId is not None: # إذا طُلب تحديث الدور أو المنشأة
                membership = (
                    self.repo.db.query(UserFacility)                 # البحث عن العضوية الافتراضية للمستخدم
                    .filter(UserFacility.user_id == user_id)         # مطابقة المستخدم
                    .order_by(UserFacility.is_default.desc())        # تفضيل الافتراضية
                    .first()                                         # جلب السجل
                )
                if membership:                                       # تحديث العضوية إذا وُجدت
                    if data.RoleId is not None:                      # تحديث الدور
                        membership.role_id = data.RoleId             # تعيين الدور الجديد
                    if data.FacilityId is not None:                  # تحديث المنشأة
                        membership.facility_id = data.FacilityId     # تعيين المنشأة الجديدة

            self.repo.db.commit()                                    # تثبيت التعديلات
            self.repo.db.refresh(user)                               # تحديث الكائن

        except IntegrityError:                                       # عند تعارض التكرار
            self.repo.db.rollback()                                  # التراجع
            raise HTTPException(
                status_code=status.HTTP_409_CONFLICT,                # رمز 409
                detail="اسم المستخدم أو البريد الإلكتروني مستخدم مسبقاً.", # رسالة التعارض
            )
        except HTTPException:                                        # إعادة تمرير استثناءات HTTP
            self.repo.db.rollback()                                  # التراجع
            raise                                                    # رفع الاستثناء
        except Exception as error:                                   # عند أي خطأ غير متوقع
            self.repo.db.rollback()                                  # التراجع
            raise InternalServerException("تعديل بيانات المستخدم", error) # رفع خطأ خادم موحد

        updated_row = self.repo.get_user_with_details_by_id(user_id) # جلب السجل المحدث بالتفاصيل
        return UserManagementResponse.model_validate(updated_row)    # إرجاع النتيجة الكاملة


class PatientService:                                                # خدمة إدارة المرضى وملفاتهم الطبية
    """خدمة تسجيل وإدارة المرضى وربطهم بالعيادة عبر tbUserFacilities"""

    PATIENT_ROLE_ID = 5                                              # معرف دور المريض (عدّله إذا اختلف في tbRoles)

    def __init__(self, db: Session):                                 # مشيد الخدمة
        self.db = db                                                 # حفظ جلسة قاعدة البيانات
        self.user_repo = UserRepository(db)                          # تهيئة مستودع المستخدمين
        self.medical_file_repo = MedicalFileRepository(db)           # تهيئة مستودع الملفات الطبية

    def create_patient(self, data: PatientCreate, current_user: User): # دالة تسجيل مريض جديد
        """إنشاء حساب المريض وربطه بالمنشأة الحالية وفتح ملف طبي له"""
        if self.user_repo.get_by_username(data.Username):            # التحقق من عدم تكرار اسم المستخدم
            raise DuplicateException("اسم المستخدم", data.Username)  # إطلاق استثناء التكرار

        hashed_password = get_password_hash(data.Password)           # تشفير كلمة المرور
        user_dict = data.model_dump(exclude={"emergency_content_phone", "status"}) # استبعاد حقول الملف الطبي
        role_id = user_dict.pop("RoleId", self.PATIENT_ROLE_ID)      # استخراج دور المريض
        user_dict.pop("FacilityId", None)                            # إزالة FacilityId من قاموس Users
        user_dict["Password"] = hashed_password                      # وضع كلمة المرور المشفرة

        try:                                                         # بدء المعاملة الذرية
            new_user = self.user_repo.create_without_commit(user_dict) # إنشاء المريض في Users

            self.db.add(UserFacility(                                # ربط المريض بالمنشأة الحالية في الجدول الوسيط
                user_id=new_user.UserId,                             # رقم المريض
                facility_id=current_user.FacilityId,                 # رقم المنشأة الحالية
                role_id=role_id,                                     # دور المريض
                is_active=True,                                      # تفعيل العضوية
                is_default=True,                                     # جعلها افتراضية
            ))

            new_medical_file = self.medical_file_repo.create_without_commit({ # إنشاء الملف الطبي للمريض
                "user_id": new_user.UserId,                          # رقم المريض
                "record_num": f"TEMP-{uuid4().hex}",                 # رقم مؤقت قبل التوليد
                "emergency_content_phone": data.emergency_content_phone, # هاتف الطوارئ
                "status": data.status,                               # حالة الملف
            })

            new_medical_file.record_num = f"MRN-{new_medical_file.medical_file_id:08d}" # توليد رقم MRN القياسي
            self.db.flush()                                          # إرسال التعديل
            self.db.commit()                                         # تثبيت المعاملة

            return {                                                 # إرجاع نتيجة الإنشاء
                "message": "Patient created successfully",           # رسالة النجاح
                "UserId": new_user.UserId,                           # رقم المريض
                "record_num": new_medical_file.record_num,           # الرقم الطبي
            }
        except Exception:                                            # عند حدوث أي خطأ
            self.db.rollback()                                       # التراجع عن المعاملة
            raise                                                    # رفع الاستثناء

    def get_patients(self, current_user: User) -> List[PatientListResponse]: # دالة جلب مرضى العيادة
        """جلب قائمة المرضى المسجلين في المنشأة الحالية"""
        results = self.user_repo.get_patients_by_facility(current_user.FacilityId) # جلب المرضى حسب المنشأة
        return [
            PatientListResponse(
                UserId=r.UserId,                                     # رقم المريض
                UserFullName=r.UserFullName,                         # اسم المريض
                medical_file_id=r.medical_file_id,                   # رقم الملف الطبي
                record_num=r.record_num,                             # الرقم الطبي
                UserPhone=r.UserPhone,                               # هاتف المريض
                emergency_content_phone=r.emergency_contact_phone,   # هاتف الطوارئ
                birth_date=r.birth_date,                             # تاريخ الميلاد
                gender=r.gender,                                     # الجنس
                status=r.status,                                     # حالة الملف
            )
            for r in results                                         # تحويل كل سجل
        ]

    def get_patient_by_id(self, user_id: int, current_user: User) -> PatientDetailResponse: # دالة جلب تفاصيل مريض
        """جلب بيانات مريض محدد مع التحقق من انتمائه للمنشأة الحالية"""
        user = self.user_repo.get_by_id(user_id)                     # جلب المستخدم
        if not user:                                                 # التحقق من وجوده
            raise HTTPException(status_code=404, detail="المستخدم غير موجود في النظام.") # خطأ 404

        membership = (
            self.user_repo.get_membership(user_id, current_user.FacilityId) # التحقق من عضوية المريض بالمنشأة
            if current_user.FacilityId is not None else None
        )
        if not membership:                                           # رفض الوصول إذا لم يكن بالمنشأة
            raise HTTPException(status_code=403, detail="ليس لديك صلاحية الوصول إلى هذا المريض.") # خطأ 403

        medical_file = self.medical_file_repo.get_by_user_id(user_id) # جلب الملف الطبي
        if not medical_file:                                         # التحقق من وجود الملف
            raise HTTPException(status_code=404, detail="الملف الطبي للمريض غير موجود.") # خطأ 404

        return PatientDetailResponse(                                # إرجاع التفاصيل الكاملة
            UserId=user.UserId,                                      # رقم المستخدم
            RoleId=membership.role_id,                               # دوره في المنشأة الحالية
            FacilityId=membership.facility_id,                       # رقم المنشأة الحالية
            UserFullName=user.UserFullName,                          # الاسم الكامل
            Username=user.Username,                                  # اسم المستخدم
            UserPhone=user.UserPhone or "",                          # رقم الهاتف
            UserEmail=user.UserEmail or "",                          # البريد الإلكتروني
            gender=user.gender,                                      # الجنس
            birth_date=user.birth_date,                              # تاريخ الميلاد
            UserAddress=user.UserAddress,                            # العنوان
            medical_file_id=medical_file.medical_file_id,            # رقم الملف الطبي
            record_num=medical_file.record_num,                      # الرقم الطبي
            emergency_contact_phone=medical_file.emergency_contact_phone, # هاتف الطوارئ
            status=medical_file.status,                              # حالة الملف
            blood_group=medical_file.blood_group,                    # فصيلة الدم
            smoking_status=medical_file.smoking_status,              # حالة التدخين
        )

    def update_patient(self, user_id: int, data: PatientUpdateRequest, current_user: User) -> PatientDetailResponse: # دالة تعديل مريض
        """تحديث بيانات المريض وملفه الطبي داخل المنشأة الحالية"""
        user = self.user_repo.get_by_id(user_id)                     # جلب المستخدم
        if not user:                                                 # التحقق من وجوده
            raise HTTPException(status_code=404, detail="المستخدم غير موجود في النظام.") # خطأ 404

        membership = (
            self.user_repo.get_membership(user_id, current_user.FacilityId) # التحقق من عضوية المريض بالمنشأة
            if current_user.FacilityId is not None else None
        )
        if not membership:                                           # رفض التعديل إذا كان خارج المنشأة
            raise HTTPException(status_code=403, detail="ليس لديك صلاحية تعديل هذا المريض.") # خطأ 403

        medical_file = self.medical_file_repo.get_by_user_id(user_id) # جلب الملف الطبي
        if not medical_file:                                         # التحقق من وجود الملف
            raise HTTPException(status_code=404, detail="الملف الطبي للمريض غير موجود.") # خطأ 404

        existing_user = self.user_repo.get_by_username(data.User.Username) # فحص تكرار اسم المستخدم
        if existing_user and existing_user.UserId != user_id:        # إذا كان محجوزاً لغيره
            raise DuplicateException("اسم المستخدم", data.User.Username) # إطلاق استثناء التكرار

        safe_user_data = data.User.model_copy(update={"RoleId": None}) # استبعاد RoleId من تعديل جدول Users

        try:                                                         # بدء محاولة التحديث
            self.user_repo.apply_updates(user, safe_user_data)       # تحديث بيانات المستخدم
            self.medical_file_repo.apply_updates(medical_file, data.MedicalFile) # تحديث بيانات الملف الطبي
            self.db.commit()                                         # تثبيت الحفظ
            self.db.refresh(user)                                    # تحديث كائن المستخدم
            self.db.refresh(medical_file)                            # تحديث كائن الملف الطبي
        except IntegrityError:                                       # عند تعارض التكرار
            self.db.rollback()                                       # التراجع
            raise HTTPException(status_code=409, detail="اسم المستخدم أو البريد الإلكتروني مستخدم مسبقاً.") # خطأ 409
        except HTTPException:                                        # إعادة تمرير استثناءات HTTP
            self.db.rollback()                                       # التراجع
            raise                                                    # رفع الاستثناء
        except Exception as error:                                   # عند أي خطأ غير متوقع
            self.db.rollback()                                       # التراجع
            raise InternalServerException("تعديل بيانات المريض", error) # خطأ خادم موحد

        return self.get_patient_by_id(user_id, current_user)         # إرجاع البيانات المحدثة