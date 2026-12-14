# استيراد أنواع البيانات المستخدمة في الخدمة
from typing import List, Optional

# استيراد جلسة قاعدة البيانات وأداة حقن الاعتماد
from sqlalchemy.orm import Session
from fastapi import Depends

# استيراد الخدمة الأساسية المشتركة
from app.core.BaseService import BaseService

# استيراد دالة فتح جلسة قاعدة البيانات
from app.core.database import get_db

# استيراد الاستثناءات الموحدة للمشروع
from app.core.exceptions import (
    DuplicateException,
    NotFoundException,
    BusinessRuleException,
    InternalServerException,ForbiddenException
)

# استيراد مستودع المنشآت
from app.modules.facilities.repository import FacilityRepository

# استيراد مستودعات المستخدمين والأدوار
from app.modules.users.repository import UserRepository, RoleRepository

# استيراد موديل عضوية المستخدم في المنشأة
from app.modules.users.models import UserFacility

# استيراد مخططات المنشآت
from app.modules.facilities.schemas import (
    FacilityRegisterRequest,
    FacilityRegisterResponse,
    FacilityListItemResponse,
    FacilityUpdateRequest,
    FacilityResponse,
)

# استيراد دالة تشفير كلمة المرور
from app.modules.auth.utils import get_password_hash



class FacilityService(BaseService):
    """
    خدمة إدارة المنشآت الطبية وتسجيلها مع مديريها.

    ترث إدارة معاملات قاعدة البيانات من BaseService،
    وتستخدم المستودعات لتنفيذ عمليات الوصول إلى البيانات.
    """

    def __init__(self, db: Session) -> None:
        # تهيئة الخدمة الأساسية وحفظ جلسة قاعدة البيانات
        super().__init__(db)

        # تهيئة مستودع المنشآت
        self.facility_repo = FacilityRepository(db)

        # تهيئة مستودع المستخدمين
        self.user_repo = UserRepository(db)

        # تهيئة مستودع الأدوار
        self.role_repo = RoleRepository(db)                   # تهيئة مستودع الأدوار

    def register_facility_with_manager(
        self,
        data: FacilityRegisterRequest
    ) -> FacilityRegisterResponse:
        """
        تسجيل منشأة جديدة وإنشاء حساب مديرها وربطهما بعضوية
        باستخدام دور FacilityManager القياسي التابع لمنشأة المنصة.
        """

        # =========================================================
        # أولاً: التحقق من عدم تكرار بيانات المنشأة
        # =========================================================

        self.ensure_unique(
            self.facility_repo.get_by_name,
            data.Facility.FacilityName,
            "اسم المنشأة"
        )

        if data.Facility.FacilityLicenseNumber:
            self.ensure_unique(
                self.facility_repo.get_by_license_number,
                data.Facility.FacilityLicenseNumber,
                "رقم ترخيص المنشأة"
            )

        # =========================================================
        # ثانياً: التحقق من عدم تكرار بيانات مدير المنشأة
        # =========================================================

        self.ensure_unique(
            self.user_repo.get_by_username,
            data.Manager.Username,
            "اسم المستخدم"
        )

        self.ensure_unique(
            self.user_repo.get_by_phone,
            data.Manager.UserPhone,
            "رقم هاتف المدير"
        )

        self.ensure_unique(
            self.user_repo.get_by_email,
            data.Manager.UserEmail,
            "البريد الإلكتروني"
        )

        # =========================================================
        # ثالثاً: جلب منشأة المنصة والتأكد من وجود دور FacilityManager التابع لها
        # =========================================================

        platform_facility = self.facility_repo.get_platform_facility()
        self.ensure_condition(
            platform_facility is not None,
            "منشأة المنصة غير مهيأة في النظام."
        )

        manager_role = self.role_repo.get_by_name(
            role_name="FacilityManager",
            facility_id=platform_facility.FacilityId,
        )
        self.ensure_condition(
            manager_role is not None,
            "دور مدير المنشأة (FacilityManager) غير موجود ضمن أدوار المنصة."
        )

        # =========================================================
        # رابعاً: تنفيذ عملية التسجيل داخل معاملة واحدة
        # =========================================================

        def create_registration():
            # تحويل بيانات المنشأة إلى قاموس وتعيين الحالة الافتراضية
            facility_dict = data.Facility.model_dump()
            facility_dict["FacilityStatus"] = "Active"

            # إنشاء المنشأة دون تنفيذ Commit نهائي
            new_facility = self.facility_repo.create_without_commit(
                facility_dict
            )

            # تشفير كلمة مرور المدير وتحويل بياناته إلى قاموس
            hashed_password = get_password_hash(data.Manager.Password)
            manager_dict = data.Manager.model_dump()
            manager_dict["Password"] = hashed_password

            # إنشاء حساب المدير دون تنفيذ Commit نهائي
            new_manager = self.user_repo.create_manager_user(
                manager_dict
            )

            # ربط المدير بالمنشأة الجديدة باستخدام دور FacilityManager التابع للمنصة
            membership = UserFacility(
                user_id=new_manager.UserId,
                facility_id=new_facility.FacilityId,
                role_id=manager_role.RoleId,
                is_active=True,
                is_default=True
            )

            # إضافة العضوية إلى جلسة قاعدة البيانات
            self.db.add(membership)

            # تجهيز بيانات الاستجابة
            return FacilityRegisterResponse(
                FacilityId=new_facility.FacilityId,
                FacilityName=new_facility.FacilityName,
                ManagerFullName=new_manager.UserFullName,
                FacilityPhone=new_facility.FacilityPhone,
                FacilityCode=new_facility.FacilityCode,
                FacilityStatus=new_facility.FacilityStatus
            )

        # تنفيذ العملية وحفظ جميع التغييرات معاً
        return self.run_in_transaction(
            operation=create_registration,
            operation_name="تسجيل المنشأة وإنشاء حساب المدير"
        )



    def get_facilities_with_manager_list(
        self,
        current_facility_id: int,
        data_scope: Optional[str],
    ) -> List[FacilityListItemResponse]:
        """جلب قائمة المنشآت مع مدرائها مع تطبيق عزل البيانات حسب النطاق."""

        target_facility_id = None if data_scope == "ALL" else current_facility_id

        results = self.facility_repo.get_facilities_with_manager(
            facility_id=target_facility_id
        )

        return [
            FacilityListItemResponse(
                FacilityId=r.FacilityId,
                FacilityName=r.FacilityName,
                FacilityCode=r.FacilityCode,
                ManagerFullName=r.ManagerFullName,
                FacilityCity=r.FacilityCity,
                FacilityAddress=r.FacilityAddress,
                FacilityStatus=r.FacilityStatus,
            )
            for r in results
        ]
    

    def get_facility_details(
        self,
        facility_id: int,
        current_facility_id: int,
        data_scope: Optional[str],
    ) -> FacilityResponse:
        """
        جلب التفاصيل الكاملة لمنشأة طبية محددة مع تطبيق عزل البيانات:
        - نطاق ALL (منشأة المنصة): يسمح بعرض تفاصيل أي منشأة.
        - نطاق ASSIGNED: يحصر العرض بمنشأة المستخدم الحالية فقط.
        """

        # 1. فحص العزل قبل الاستعلام لمنع تخمين أو كشف وجود معرفات منشآت أخرى
        if data_scope != "ALL" and facility_id != current_facility_id:
            raise ForbiddenException(
                "غير مصرح لك بعرض تفاصيل هذه المنشأة."
            )

        # 2. جلب المنشأة من قاعدة البيانات والتأكد من وجودها (يرفع 404 عند عدم الوجود)
        facility = self.ensure_exists(
            self.facility_repo.get_by_id,
            facility_id,
            "المنشأة",
        )

        # 3. تحويل كائن SQLAlchemy إلى نموذج الاستجابة وإرجاعه
        return FacilityResponse.model_validate(facility)




    def update_facility(
        self,
        facility_id: int,
        data: FacilityUpdateRequest,
        update_access: dict,
    ) -> FacilityResponse:
        """
        تحديث بيانات المنشأة وفق معلومات التفويض القادمة من PermissionService.
        يتم فحص النطاق، ثم الحقول المتغيرة فعلياً فقط، ثم التكرار قبل الحفظ.
        """

        # 1. استخراج وتوحيد نطاق الصلاحية (يدعم الأحرف الكبيرة/الصغيرة وكائنات Enum)
        raw_scope=update_access.get("data_scope")
        if hasattr(raw_scope, "value"):
            raw_scope = raw_scope.value
        data_scope = str(raw_scope).strip().upper() if raw_scope is not None else ""

        # التحقق من أحقية تعديل المنشأة المستهدفة حسب النطاق
        if data_scope == "ALL":
            pass  # مدير المنصة مخوّل لتعديل جميع المنشآت
        elif data_scope == "ASSIGNED":
            # دعم تمرير معرف منشأة واحد (facility_id) أو مجموعة معرفات (facility_ids)
            assigned_facility_id = update_access.get("facility_id")
            assigned_facility_ids = update_access.get("facility_ids")

            is_assigned = (
                (assigned_facility_id is not None and facility_id == assigned_facility_id)
                or (assigned_facility_ids is not None and facility_id in assigned_facility_ids)
            )
            if not is_assigned:
                raise ForbiddenException("غير مصرح لك بتعديل بيانات هذه المنشأة.")
        else:
            raise ForbiddenException("نطاق صلاحية تعديل المنشأة غير صالح.")

        def operation():
            # 2. جلب المنشأة الحالية من قاعدة البيانات والتأكد من وجودها
            facility = self.ensure_exists(
                self.facility_repo.get_by_id,
                facility_id,
                "المنشأة",
            )

            # 3. استخراج الحقول المرسلة وتحديد الحقول التي تغيّرت قيمتها فعلياً فقط
            update_dict = data.model_dump(exclude_unset=True)
            changed_fields = {
                field: new_value
                for field, new_value in update_dict.items()
                if getattr(facility, field) != new_value
            }

            # في حال لم تتغير أي قيمة فعلية، نعيد المنشأة كما هي دون تنفيذ تحديث
            if not changed_fields:
                return facility

            # 4. التحقق من صلاحية تعديل الحقول المتغيرة فقط (مبدأ الإغلاق الافتراضي Fail-Closed)
            if "allowed_fields" not in update_access:
                raise ForbiddenException("لم يتم تحديد صلاحيات تعديل حقول المنشأة.")

            raw_allowed = update_access["allowed_fields"]
            if raw_allowed is not None:
                forbidden_fields = set(changed_fields.keys()) - set(raw_allowed)
                if forbidden_fields:
                    raise ForbiddenException(
                        "غير مسموح لك بتعديل الحقول التالية: "
                        + ", ".join(sorted(forbidden_fields))
                    )

            # 5. فحص عدم تكرار الحقول الفريدة عند تعديلها فقط (مع استثناء المنشأة الحالية)
            if "FacilityName" in changed_fields and changed_fields["FacilityName"] is not None:
                self.ensure_unique(
                    lambda name: self.facility_repo.get_by_name(name, exclude_id=facility_id),
                    changed_fields["FacilityName"],
                    "اسم المنشأة",
                )

            if "FacilityCode" in changed_fields and changed_fields["FacilityCode"] is not None:
                self.ensure_unique(
                    lambda code: self.facility_repo.get_by_code(code, exclude_id=facility_id),
                    changed_fields["FacilityCode"],
                    "كود المنشأة",
                )

            if "FacilityLicenseNumber" in changed_fields and changed_fields["FacilityLicenseNumber"] is not None:
                self.ensure_unique(
                    lambda lic: self.facility_repo.get_by_license_number(lic, exclude_id=facility_id),
                    changed_fields["FacilityLicenseNumber"],
                    "رقم ترخيص المنشأة",
                )

            # 6. تطبيق التحديث الجزئي للحقول المتغيرة فقط على كائن المنشأة
            changed_data = FacilityUpdateRequest.model_validate(changed_fields)
            self.apply_patch(facility, changed_data, self.facility_repo)
            return facility

        # 7. تنفيذ العملية وحفظها داخل معاملة قاعدة بيانات واحدة
        facility = self.run_in_transaction(operation, "تعديل بيانات المنشأة")
        return FacilityResponse.model_validate(facility)



    def search_facilities_as_super_admin(
        self,
        current_user,                                                # المستخدم الحالي
        search: Optional[str] = None,                                # نص البحث
        facility_type: Optional[str] = None,                         # فلتر النوع
        status: Optional[str] = None,                                # فلتر الحالة
        city: Optional[str] = None,                                  # فلتر المدينة
        page: int = 1,                                               # رقم الصفحة
        page_size: int = 20,                                         # حجم الصفحة
    ):                                                               # دالة البحث المرقم لمدير المنصة
        """بحث واستعراض المنشآت لمدير المنصة العام"""
        if current_user.RoleId != 1 and getattr(current_user, "RoleName", "") != "SuperAdmin": # التحقق من الصلاحية
            raise HTTPException(
                status_code=403,                                     # رمز المنع 403
                detail="هذه العملية مخصصة حصرياً لمدير المنصة الرئيسي." # رسالة المنع
            )

        skip = (page - 1) * page_size                                # حساب الإزاحة للترقيم
        facilities, total = self.facility_repo.search_facilities_for_admin( # استدعاء البحث من المستودع
            search_term=search,                                      # تمرير نص البحث
            facility_type=facility_type,                             # تمرير نوع المنشأة
            facility_status=status,                                  # تمرير الحالة
            city=city,                                               # تمرير المدينة
            skip=skip,                                               # تمرير الإزاحة
            limit=page_size,                                         # تمرير الحد
        )

        return {                                                     # إرجاع النتيجة المرقمة
            "total": total,                                          # إجمالي النتائج
            "page": page,                                            # الصفحة الحالية
            "page_size": page_size,                                  # حجم الصفحة
            "data": facilities,                                      # قائمة المنشآت
        }


def get_facility_service(db: Session = Depends(get_db)) -> FacilityService: # دالة حقن الخدمة
    return FacilityService(db)                                       # إرجاع نسخة من خدمة المنشآت