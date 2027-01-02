# ==============================================================================
# خدمة نظام الصلاحيات الهرمي (PermissionService)
#
# مسؤولة عن:
# 1. تحميل صلاحيات العضوية والدور والكتالوج النشط ونوع المنشأة بشكل مجمّع (Bulk Fetch)
#    مرة واحدة لكل طلب لمنع مشكلة N+1 بالكامل.
# 2. تقييم الصلاحيات والتسلسل الهرمي (PAGE -> ACTION -> FIELD) في الذاكرة.
# 3. تطبيق القاعدة الذهبية لنطاق البيانات: لا يُسمح بنطاق ALL إلا إذا كانت
#    منشأة المستخدم من نوع Platform فقط، وإلا يُقيّد تلقائياً إلى ASSIGNED.
# 4. فرض التحقق من الصلاحيات ورفع ForbiddenException (403) برسالة عامة آمنة
#    لا تكشف الأكواد الداخلية للنظام.
# 5. استخراج الحقول المسموح تعديلها (FIELD) بدون استعلامات إضافية.
# ==============================================================================

# استيراد أدوات تعريف هياكل البيانات والأنواع
from dataclasses import dataclass
from typing import NoReturn, Optional

# استيراد نوع جلسة قاعدة البيانات
from sqlalchemy.orm import Session

# استيراد الخدمة الأساسية (تأكد أن اسم الملف الفعلي في app/core يطابق حالة الأحرف)
from app.core.BaseService import BaseService

# استيراد استثناء المنع الموحد من منظومة الأخطاء المركزية
from app.core.exceptions import ForbiddenException

# استيراد موديلات الصلاحيات لتوضيح الأنواع (Type Hinting)
from app.modules.permissions.models import (
    Permission,
    RolePermission,
    UserFacilityPermission,
)

# استيراد مستودع الصلاحيات
from app.modules.permissions.repository import PermissionRepository


@dataclass(frozen=True)
class PermissionAccessResult:
    """
    نتيجة فحص صلاحية المستخدم.

    is_allowed:
        هل الصلاحية مسموحة للمستخدم؟

    data_scope:
        نطاق البيانات المسموح به عند منح صلاحية من نوع ACTION،
        ويكون None لصلاحيات PAGE و FIELD أو عند المنع.
    """

    is_allowed: bool
    data_scope: Optional[str] = None

@dataclass(frozen=True)
class EffectivePermissionsPayload:
    """
    حزمة الصلاحيات الفعلية النهائية للعضوية النشطة بعد تطبيق:
    1. استثناءات العضوية (UserFacilityPermission) بالمنح أو المنع.
    2. صلاحيات الدور (RolePermission).
    3. التسلسل الهرمي (PAGE -> ACTION -> FIELD).
    4. القاعدة الذهبية لنطاق البيانات (ALL مقتصر حصرياً على منشأة Platform).
    """

    is_platform_facility: bool                                       # هل المنشأة النشطة من نوع Platform؟
    permissions: list[str]                                           # قائمة أكواد الصلاحيات المسموحة فعلياً
    permission_scopes: dict[str, str]                                # قاموس نطاق البيانات (ALL/ASSIGNED) لكل صلاحية ACTION


@dataclass(frozen=True)
class _ActivePermissionsCatalog:
    """
    فهرس داخلي في الذاكرة لجميع الصلاحيات النشطة في النظام
    لتسريع الوصول بالرمز أو المعرف أو الصلاحية الأب بدون استعلامات إضافية.
    """

    by_id: dict[int, Permission]
    by_code: dict[str, Permission]
    children_by_parent_id: dict[int, list[Permission]]


@dataclass(frozen=True)
class _PermissionSnapshot:
    """
    لقطة مجمّعة في الذاكرة المؤقتة للطلب (Request-Scoped Cache)
    تجمع كتالوج الصلاحيات النشطة مع استثناءات العضوية وصلاحيات الدور
    وما إذا كانت العضوية تابعة لمنشأة المنصة (Platform).
    """

    catalog: _ActivePermissionsCatalog
    user_permissions_by_perm_id: dict[int, UserFacilityPermission]
    role_permissions_by_perm_id: dict[int, RolePermission]
    is_platform_facility: bool


class PermissionService(BaseService):
    """
    خدمة التحقق من صلاحيات المستخدم وتطبيق عزل البيانات.

    تعتمد على الجلب المجمّع (Bulk Fetch) وتخزين النتيجة في الذاكرة
    طوال عمر الطلب الواحد، مع فرض قاعدة أن نطاق ALL مقتصر حصرياً
    على منشآت من نوع Platform.
    """

    # النطاقات المعتمدة في النظام
    VALID_DATA_SCOPES = {"ALL", "ASSIGNED"}

    # النطاق الافتراضي الأكثر تقييداً عند عدم تحديد نطاق أو لغير منشأة المنصة
    DEFAULT_DATA_SCOPE = "ASSIGNED"

    # نوع المنشأة الوحيد المسموح له باستخدام نطاق ALL
    PLATFORM_FACILITY_TYPE = "PLATFORM"

    # أنواع الصلاحيات التي يرتبط بها نطاق بيانات (DataScope)
    SCOPED_PERMISSION_TYPES = {"ACTION"}

    # رسائل المنع العامة (لا تكشف أسماء الصلاحيات أو البنية الداخلية للنظام)
    DEFAULT_FORBIDDEN_MESSAGE = "ليس لديك الصلاحية اللازمة لتنفيذ هذا الإجراء."
    DEFAULT_SCOPE_FORBIDDEN_MESSAGE = "غير مصرح لك بالوصول إلى بيانات هذه المنشأة."

    def __init__(self, db: Session) -> None:
        """
        تهيئة الخدمة واستقبال جلسة قاعدة البيانات.
        """

        # الاستفادة من وظائف الخدمة الأساسية
        super().__init__(db)

        # إنشاء مستودع الصلاحيات
        self.permission_repo = PermissionRepository(db)

        # ذاكرة مؤقتة على مستوى الطلب (تُفرغ تلقائياً بانتهاء الطلب)
        self._catalog_cache: Optional[_ActivePermissionsCatalog] = None
        self._snapshot_cache: dict[tuple[int, int], _PermissionSnapshot] = {}
        self._facility_type_cache: dict[int, Optional[str]] = {}

        # ==========================================================================
    # جلب كتالوج الصلاحيات لواجهات إدارة الأدوار
    # ==========================================================================

    def get_permissions_catalog(self) -> list[Permission]:
        """
        جلب جميع الصلاحيات النشطة في النظام لعرضها
        في واجهات إنشاء وتعديل الأدوار.

        تعيد تعريفات الصلاحيات كما هي في الكتالوج المركزي،
        دون احتساب صلاحيات المستخدم الحالي أو ربطها بدور معين.
        """

        return self.permission_repo.get_all_active_permissions()


        
    # ==========================================================================
    # دوال التحميل المجمّع وبناء الذاكرة المؤقتة للطلب
    # ==========================================================================

    def _is_platform_type(self, facility_type: Optional[str]) -> bool:
        """
        التحقق مما إذا كان نوع المنشأة هو منشأة المنصة (Platform).
        """

        return (facility_type or "").strip().upper() == self.PLATFORM_FACILITY_TYPE

    def _is_platform_facility_by_id(self, facility_id: int) -> bool:
        """
        التحقق مما إذا كانت المنشأة صاحبة المعرف المحدد من نوع Platform
        باستخدام الكاش المؤقت للطلب أولاً لتفادي الاستعلامات المتكررة.
        """

        if facility_id not in self._facility_type_cache:
            self._facility_type_cache[facility_id] = (
                self.permission_repo.get_facility_type_by_id(facility_id)
            )

        return self._is_platform_type(self._facility_type_cache[facility_id])

    def _get_active_catalog(self) -> _ActivePermissionsCatalog:
        """
        جلب وبناء فهرس الصلاحيات النشطة مرة واحدة فقط خلال الطلب.
        """

        if self._catalog_cache is not None:
            return self._catalog_cache

        active_permissions = self.permission_repo.get_all_active_permissions()

        by_id: dict[int, Permission] = {}
        by_code: dict[str, Permission] = {}
        children_by_parent_id: dict[int, list[Permission]] = {}

        for perm in active_permissions:
            by_id[perm.PermissionId] = perm
            by_code[perm.PermissionCode] = perm

            if perm.ParentPermissionId is not None:
                children_by_parent_id.setdefault(perm.ParentPermissionId, []).append(perm)

        self._catalog_cache = _ActivePermissionsCatalog(
            by_id=by_id,
            by_code=by_code,
            children_by_parent_id=children_by_parent_id,
        )
        return self._catalog_cache

    def _get_snapshot(
        self,
        user_facility_id: int,
        role_id: int,
    ) -> _PermissionSnapshot:
        """
        جلب اللقطة المجمّعة لصلاحيات عضوية ودور محددين مع نوع المنشأة
        (مع التخزين المؤقت طوال عمر الطلب).
        """

        cache_key = (user_facility_id, role_id)
        cached_snapshot = self._snapshot_cache.get(cache_key)
        if cached_snapshot is not None:
            return cached_snapshot

        # 1. فهرس الصلاحيات النشطة
        catalog = self._get_active_catalog()

        # 2. التحقق من نوع المنشأة المرتبطة بالعضوية وتخزينها في كاش المنشآت
        facility_context = self.permission_repo.get_facility_context_by_user_facility_id(
            user_facility_id=user_facility_id
        )
        if facility_context is not None:
            facility_id, facility_type = facility_context
            self._facility_type_cache[facility_id] = facility_type
            is_platform_facility = self._is_platform_type(facility_type)
        else:
            # في حال عدم العثور على المنشأة، نطبّق الوضع الأكثر تقييداً (Fail-Safe)
            is_platform_facility = False

        # 3. جميع استثناءات العضوية دفعة واحدة
        user_permissions_list = self.permission_repo.get_all_user_facility_permissions(
            user_facility_id=user_facility_id
        )
        user_permissions_by_perm_id = {
            item.PermissionId: item for item in user_permissions_list
        }

        # 4. جميع صلاحيات الدور دفعة واحدة
        role_permissions_list = self.permission_repo.get_all_role_permissions(
            role_id=role_id
        )
        role_permissions_by_perm_id = {
            item.PermissionId: item for item in role_permissions_list
        }

        snapshot = _PermissionSnapshot(
            catalog=catalog,
            user_permissions_by_perm_id=user_permissions_by_perm_id,
            role_permissions_by_perm_id=role_permissions_by_perm_id,
            is_platform_facility=is_platform_facility,
        )
        self._snapshot_cache[cache_key] = snapshot
        return snapshot

    # ==========================================================================
    # دوال داخلية مساعدة لمنطق التقييم في الذاكرة والمنع
    # ==========================================================================

    def _raise_forbidden(self, message: str) -> NoReturn:
        """
        رفع استثناء المنع الموحد ForbiddenException (403 Forbidden)
        الوارث من AppException ليتم التعامل معه مركزياً دون تحويله إلى خطأ 500.
        """

        raise ForbiddenException(message=message)

    def _is_scoped_permission(self, permission: Permission) -> bool:
        """
        تحديد ما إذا كانت الصلاحية تتطلب نطاق بيانات (DataScope).

        فقط صلاحيات العمليات (ACTION) تمتلك نطاق بيانات (ALL / ASSIGNED)،
        بينما صلاحيات الصفحات (PAGE) والحقول (FIELD) نتيجتها سماح أو منع فقط.
        """

        permission_type = (permission.PermissionType or "").strip().upper()
        return permission_type in self.SCOPED_PERMISSION_TYPES

    def _resolve_data_scope(
        self,
        data_scope: Optional[str],
        is_platform_facility: bool = False,
    ) -> str:
        """
        تحديد وتوحيد نطاق البيانات لصلاحيات العمليات (ACTION) مع تطبيق القاعدة الذهبية:

        - عند عدم تحديد النطاق أو كونه نصاً فارغاً نستخدم ASSIGNED.
        - لا يُسمح بنطاق ALL نهائياً إلا إذا كانت is_platform_facility = True
          (أي FacilityType == "Platform")، وإلا يتم تقييده تلقائياً إلى ASSIGNED.
        """

        if data_scope is None or not data_scope.strip():
            return self.DEFAULT_DATA_SCOPE

        normalized_scope = data_scope.strip().upper()

        self.ensure_condition(
            normalized_scope in self.VALID_DATA_SCOPES,
            "نطاق البيانات غير صحيح. القيم المسموحة هي ALL أو ASSIGNED.",
        )

        # القاعدة الذهبية: منع تفعيل ALL لأي منشأة ليست من نوع Platform
        if normalized_scope == "ALL" and not is_platform_facility:
            return self.DEFAULT_DATA_SCOPE

        return normalized_scope

    def _evaluate_single_from_snapshot(
        self,
        snapshot: _PermissionSnapshot,
        permission: Permission,
    ) -> PermissionAccessResult:
        """
        تقييم صلاحية واحدة في الذاكرة مباشرة بالاعتماد على اللقطة المجمّعة
        (بدون أي استعلام لقاعدة البيانات).
        """

        requires_scope = self._is_scoped_permission(permission)
        perm_id = permission.PermissionId
        is_platform = snapshot.is_platform_facility

        # ----------------------------------------------------------------------
        # أولاً: فحص استثناء العضوية من الذاكرة
        # ----------------------------------------------------------------------
        user_permission = snapshot.user_permissions_by_perm_id.get(perm_id)

        if user_permission is not None:
            # الاستثناء الذي يمنع الصلاحية له الأولوية المطلقة
            if not user_permission.IsGranted:
                return PermissionAccessResult(is_allowed=False)

            # صلاحيات PAGE و FIELD لا تحتاج إلى DataScope
            if not requires_scope:
                return PermissionAccessResult(is_allowed=True, data_scope=None)

            # إذا حدد الاستثناء نطاقاً صريحاً لصلاحية ACTION نطبّق عليه القاعدة الذهبية
            if user_permission.DataScope is not None and user_permission.DataScope.strip():
                return PermissionAccessResult(
                    is_allowed=True,
                    data_scope=self._resolve_data_scope(
                        data_scope=user_permission.DataScope,
                        is_platform_facility=is_platform,
                    ),
                )

            # إذا لم يحدد الاستثناء نطاقاً، نرث النطاق من صلاحية الدور في الذاكرة إن وجدت
            role_permission = snapshot.role_permissions_by_perm_id.get(perm_id)
            inherited_scope = (
                role_permission.DataScope
                if role_permission is not None
                else None
            )

            return PermissionAccessResult(
                is_allowed=True,
                data_scope=self._resolve_data_scope(
                    data_scope=inherited_scope,
                    is_platform_facility=is_platform,
                ),
            )

        # ----------------------------------------------------------------------
        # ثانياً: الرجوع إلى صلاحيات الدور من الذاكرة
        # ----------------------------------------------------------------------
        role_permission = snapshot.role_permissions_by_perm_id.get(perm_id)

        # عدم وجود الصلاحية ضمن الدور يعني المنع
        if role_permission is None:
            return PermissionAccessResult(is_allowed=False)

        resolved_scope = (
            self._resolve_data_scope(
                data_scope=role_permission.DataScope,
                is_platform_facility=is_platform,
            )
            if requires_scope
            else None
        )

        return PermissionAccessResult(
            is_allowed=True,
            data_scope=resolved_scope,
        )

    def _has_allowed_ancestors_from_snapshot(
        self,
        snapshot: _PermissionSnapshot,
        permission: Permission,
    ) -> bool:
        """
        التحقق في الذاكرة من أن جميع الصلاحيات الأبوية في التسلسل الهرمي
        نشطة ومسموحة للمستخدم (PAGE -> ACTION -> FIELD) بدون أي Lazy Loading.
        """

        visited_ids: set[int] = {permission.PermissionId}
        parent_id = permission.ParentPermissionId

        while parent_id is not None:
            # منع الدخول في حلقة مفرغة عند وجود مرجع دائري في البيانات
            if parent_id in visited_ids:
                return False

            visited_ids.add(parent_id)

            # البحث عن الصلاحية الأب في فهرس الصلاحيات النشطة
            parent_permission = snapshot.catalog.by_id.get(parent_id)
            if parent_permission is None:
                return False

            # تقييم الصلاحية الأب في الذاكرة
            parent_access = self._evaluate_single_from_snapshot(
                snapshot=snapshot,
                permission=parent_permission,
            )

            if not parent_access.is_allowed:
                return False

            # الانتقال إلى المستوى الأعلى في السلسلة الهرمية
            parent_id = parent_permission.ParentPermissionId

        return True

    # ==========================================================================
    # الدوال العامة للتحقق من الصلاحيات وفرضها
    # ==========================================================================

    def get_permission_access(
        self,
        user_facility_id: int,
        role_id: int,
        permission_code: str,
    ) -> PermissionAccessResult:
        """
        فحص صلاحية مستخدم داخل منشأة محددة مع احترام التسلسل الهرمي
        وتطبيق القاعدة الذهبية لنطاق ALL بالاعتماد الكامل على اللقطة المجمّعة.
        """

        normalized_code = permission_code.strip()
        if not normalized_code:
            return PermissionAccessResult(is_allowed=False)

        # تحميل اللقطة المجمّعة (أو استرجاعها من كاش الطلب)
        snapshot = self._get_snapshot(
            user_facility_id=user_facility_id,
            role_id=role_id,
        )

        # 1. البحث عن الصلاحية المطلوبة في فهرس الصلاحيات النشطة
        permission = snapshot.catalog.by_code.get(normalized_code)
        if permission is None:
            return PermissionAccessResult(is_allowed=False)

        # 2. تقييم الصلاحية المطلوبة مباشرة في الذاكرة (خروج مبكر عند المنع)
        direct_access = self._evaluate_single_from_snapshot(
            snapshot=snapshot,
            permission=permission,
        )
        if not direct_access.is_allowed:
            return PermissionAccessResult(is_allowed=False)

        # 3. التحقق في الذاكرة من السلسلة الهرمية للصلاحيات الأبوية
        if not self._has_allowed_ancestors_from_snapshot(
            snapshot=snapshot,
            permission=permission,
        ):
            return PermissionAccessResult(is_allowed=False)

        # 4. إرجاع النتيجة النهائية بعد اجتياز جميع الفحوصات
        return direct_access

    def has_permission(
        self,
        user_facility_id: int,
        role_id: int,
        permission_code: str,
    ) -> bool:
        """
        التحقق مما إذا كان المستخدم يمتلك صلاحية محددة (True أو False فقط).
        """

        result = self.get_permission_access(
            user_facility_id=user_facility_id,
            role_id=role_id,
            permission_code=permission_code,
        )

        return result.is_allowed

    def require_permission(
        self,
        user_facility_id: int,
        role_id: int,
        permission_code: str,
        error_message: Optional[str] = None,
    ) -> PermissionAccessResult:
        """
        فرض امتلاك صلاحية محددة، مع رفع ForbiddenException (403)
        برسالة عامة آمنة لا تكشف رمز الصلاحية الداخلي للمستخدم النهائي.
        """

        access_result = self.get_permission_access(
            user_facility_id=user_facility_id,
            role_id=role_id,
            permission_code=permission_code,
        )

        if not access_result.is_allowed:
            self._raise_forbidden(
                error_message or self.DEFAULT_FORBIDDEN_MESSAGE
            )

        return access_result

    def ensure_facility_scope(
        self,
        data_scope: Optional[str],
        current_facility_id: int,
        target_facility_id: int,
        error_message: Optional[str] = None,
    ) -> None:
        """
        التحقق من أن المنشأة المستهدفة تقع ضمن نطاق البيانات المسموح للمستخدم
        لضمان عزل البيانات (Multi-Tenancy).

        القواعد:
        - ALL      : يُقبل فقط إذا كانت current_facility_id من نوع Platform.
        - ASSIGNED : مسموح فقط إذا كانت target_facility_id تطابق current_facility_id.
        """

        # التحقق الفعلي من نوع منشأة المستخدم (من كاش الطلب بدون استعلام إضافي غالباً)
        is_platform = self._is_platform_facility_by_id(current_facility_id)

        resolved_scope = self._resolve_data_scope(
            data_scope=data_scope,
            is_platform_facility=is_platform,
        )

        if resolved_scope == "ALL":
            return

        if target_facility_id != current_facility_id:
            self._raise_forbidden(
                error_message or self.DEFAULT_SCOPE_FORBIDDEN_MESSAGE
            )

    def get_allowed_fields(
        self,
        user_facility_id: int,
        role_id: int,
        parent_permission_code: str,
    ) -> set[str]:
        """
        استخراج أسماء الحقول (FIELD) المسموح للمستخدم بتعديلها تحت صلاحية عملية معينة
        بالكامل من الذاكرة (بدون أي استعلامات إضافية مهما كان عدد الحقول).
        """

        normalized_code = parent_permission_code.strip()
        if not normalized_code:
            return set()

        # 1. التحقق من السماح بالصلاحية الأب وآبائها (يحمّل اللقطة في الكاش تلقائياً)
        parent_access = self.get_permission_access(
            user_facility_id=user_facility_id,
            role_id=role_id,
            permission_code=normalized_code,
        )
        if not parent_access.is_allowed:
            return set()

        # 2. استرجاع اللقطة من كاش الطلب وجلب الصلاحية الأب وأبنائها من الذاكرة
        snapshot = self._get_snapshot(
            user_facility_id=user_facility_id,
            role_id=role_id,
        )
        parent_permission = snapshot.catalog.by_code.get(normalized_code)
        if parent_permission is None:
            return set()

        child_permissions = snapshot.catalog.children_by_parent_id.get(
            parent_permission.PermissionId,
            [],
        )

        # 3. تقييم جميع الحقول الفرعية في الذاكرة فقط
        allowed_fields: set[str] = set()
        for child in child_permissions:
            child_type = (child.PermissionType or "").strip().upper()
            if child_type != "FIELD":
                continue

            if not child.TargetField or not child.TargetField.strip():
                continue

            child_access = self._evaluate_single_from_snapshot(
                snapshot=snapshot,
                permission=child,
            )

            if child_access.is_allowed:
                allowed_fields.add(child.TargetField.strip())

        return allowed_fields
    



    def get_effective_permissions(
        self,
        user_facility_id: int,
        role_id: int,
    ) -> EffectivePermissionsPayload:
        """
        حساب وإرجاع جميع الصلاحيات الفعلية المسموحة للعضوية النشطة دفعة واحدة
        بالاعتماد الكامل على اللقطة المجمّعة في الذاكرة (بدون أي استعلامات إضافية)،
        لتمريرها مع رد تسجيل الدخول وتبديل المنشأة إلى تطبيق WPF.
        """

        # 1. تحميل اللقطة المجمّعة مرة واحدة (الكتالوج + نوع المنشأة + استثناءات العضوية + صلاحيات الدور)
        snapshot = self._get_snapshot(
            user_facility_id=user_facility_id,
            role_id=role_id,
        )

        # تهيئة قائمة الصلاحيات المسموحة وقاموس النطاقات النهائي
        allowed_codes: list[str] = []
        permission_scopes: dict[str, str] = {}

        # 2. المرور على جميع الصلاحيات النشطة مرتبة بالمعرف وتقييم كل منها في الذاكرة فقط
        for perm_id in sorted(snapshot.catalog.by_id.keys()):
            permission = snapshot.catalog.by_id[perm_id]             # جلب كائن الصلاحية من الفهرس

            # تقييم الصلاحية مباشرة (فحص استثناء العضوية أولاً ثم صلاحية الدور)
            direct_access = self._evaluate_single_from_snapshot(
                snapshot=snapshot,
                permission=permission,
            )
            if not direct_access.is_allowed:                         # تجاوز الصلاحية إذا كانت غير مسموحة
                continue

            # التحقق من أن جميع الصلاحيات الأبوية في التسلسل الهرمي مسموحة أيضاً
            if not self._has_allowed_ancestors_from_snapshot(
                snapshot=snapshot,
                permission=permission,
            ):
                continue

            # تنظيف كود الصلاحية وإضافته إلى القائمة النهائية
            code = permission.PermissionCode.strip()
            allowed_codes.append(code)

            # إذا كانت الصلاحية من نوع ACTION وتمتلك نطاق بيانات (بعد تطبيق القاعدة الذهبية) نضيفه للقاموس
            if direct_access.data_scope is not None:
                permission_scopes[code] = direct_access.data_scope

        # 3. إرجاع الحزمة النهائية المتطابقة 100% مع قواعد التحقق في الباك-إند
        return EffectivePermissionsPayload(
            is_platform_facility=snapshot.is_platform_facility,
            permissions=allowed_codes,
            permission_scopes=permission_scopes,
        )