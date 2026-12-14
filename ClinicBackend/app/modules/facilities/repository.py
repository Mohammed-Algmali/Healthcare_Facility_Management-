from typing import Any, Dict, Optional                              # استيراد أنواع البيانات المساعدة
from sqlalchemy import select, or_, func, and_                       # استيراد أدوات بناء استعلامات SQLAlchemy 2.0
from sqlalchemy.orm import Session                                   # استيراد جلسة قاعدة البيانات
from app.core.BaseRepository import BaseRepository                   # استيراد المستودع الأساسي الموحد
from app.modules.facilities.models import Facility                   # استيراد موديل المنشأة الطبية
from app.modules.users.models import User, UserFacility, Role            # استيراد موديل المستخدم وجدول العضويات


class FacilityRepository(BaseRepository[Facility]):                  # مستودع جدول المنشآت الطبية
    """مستودع جدول المنشآت الطبية مع ربط المدير عبر جدول tbUserFacilities"""

    def __init__(self, db: Session):                                 # مشيد المستودع لاستقبال جلسة قاعدة البيانات
            super().__init__(Facility, db)                               # تمرير موديل Facility والجلسة للكلاس الأب
    def get_facilities_with_manager(
            self,
            facility_id: Optional[int] = None,
        ):
            """
            جلب المنشآت مع اسم مدير كل منشأة لجدول العرض.
            - إذا كانت facility_id تساوي None (نطاق ALL) تُجلب كل المنشآت.
            - إذا مُرر facility_id (نطاق ASSIGNED) تُحصر النتيجة بهذه المنشأة فقط.
            """

            statement = (
                select(
                    Facility.FacilityId,
                    Facility.FacilityName,
                    Facility.FacilityCode,
                    Facility.FacilityCity,
                    Facility.FacilityAddress,
                    Facility.FacilityStatus,
                    func.coalesce(
                        User.UserFullName,
                        "غير محدد"
                    ).label("ManagerFullName"),
                )
                .select_from(Facility)
                .outerjoin(
                    UserFacility,
                    and_(
                        UserFacility.facility_id == Facility.FacilityId,
                        # جلب اسم مدير المنشأة (أو مدير المنصة لمنشأة Platform)
                        UserFacility.role.has(
                            Role.RoleName.in_(["FacilityManager", "admin"])
                        ),
                    ),
                )
                .outerjoin(
                    User,
                    User.UserId == UserFacility.user_id
                )
            )

            # تطبيق عزل المنشآت عند نطاق ASSIGNED
            if facility_id is not None:
                statement = statement.where(Facility.FacilityId == facility_id)

            statement = (
                statement
                .distinct(Facility.FacilityId)
                .order_by(
                    Facility.FacilityId.asc(),
                    User.UserId.asc()
                )
            )

            return self.db.execute(statement).all()











    def get_platform_facility(self) -> Optional[Facility]:
        """جلب منشأة المنصة الرئيسية."""
        statement = select(Facility).where(
            Facility.FacilityType == "Platform"
        )
        return self.db.scalar(statement)



    def get_by_name(
        self,
        facility_name: str,
        exclude_id: Optional[int] = None
    ) -> Optional[Facility]:
        """
        البحث عن منشأة باستخدام الاسم،
        مع إمكانية استثناء منشأة محددة عند التعديل.
        """

        normalized_name = facility_name.strip().lower()

        statement = select(Facility).where(
            func.lower(func.trim(Facility.FacilityName))
            == normalized_name
        )

        if exclude_id is not None:
            statement = statement.where(
                Facility.FacilityId != exclude_id
            )

        return self.db.scalar(statement)



    def get_by_code(
        self,
        facility_code: str,
        exclude_id: Optional[int] = None
    ) -> Optional[Facility]:
            """
            البحث عن منشأة باستخدام كود المنشأة،
            مع إمكانية استثناء منشأة محددة عند التعديل.
            """

            normalized_code = facility_code.strip().lower()

            statement = select(Facility).where(
                func.lower(func.trim(Facility.FacilityCode))
                == normalized_code
            )

            if exclude_id is not None:
                statement = statement.where(
                    Facility.FacilityId != exclude_id
                )

            return self.db.scalar(statement)
        

    def get_by_license_number(
        self,
        license_number: str,
        exclude_id: Optional[int] = None
    ) -> Optional[Facility]:
            """
            البحث عن منشأة باستخدام رقم الترخيص،
            مع إمكانية استثناء منشأة محددة عند التعديل.
            """

            normalized_license = license_number.strip().lower()

            statement = select(Facility).where(
                func.lower(func.trim(Facility.FacilityLicenseNumber))
                == normalized_license
            )

            if exclude_id is not None:
                statement = statement.where(
                    Facility.FacilityId != exclude_id
                )

            return self.db.scalar(statement)





    def search_facilities_for_admin(
        self,
        search_term: Optional[str] = None,                           # نص البحث العام
        facility_type: Optional[str] = None,                         # فلتر نوع المنشأة
        facility_status: Optional[str] = None,                       # فلتر حالة المنشأة
        city: Optional[str] = None,                                  # فلتر المدينة
        skip: int = 0,                                               # بداية الصفحة للترقيم
        limit: int = 20,                                             # عدد النتائج في الصفحة
    ):                                                               # دالة البحث المرقم لمدير المنصة
        """بحث وفلترة المنشآت مع الترقيم لمدير المنصة العام"""
        query = select(Facility)                                     # تهيئة استعلام المنشآت

        if search_term:                                              # تطبيق البحث النصي إذا وُجد
            term = f"%{search_term.strip()}%"                        # تجهيز نمط البحث الجزئي
            query = query.where(
                or_(
                    Facility.FacilityName.ilike(term),               # البحث باسم المنشأة
                    Facility.FacilityCode.ilike(term),               # البحث بكود المنشأة
                    Facility.FacilityPhone.ilike(term),              # البحث برقم الهاتف
                    Facility.FacilityLicenseNumber.ilike(term),      # البحث برقم الترخيص
                )
            )

        if facility_type:                                            # تطبيق فلتر نوع المنشأة
            query = query.where(Facility.FacilityType == facility_type) # مطابقة النوع
        if facility_status:                                          # تطبيق فلتر الحالة
            query = query.where(Facility.FacilityStatus == facility_status) # مطابقة الحالة
        if city:                                                     # تطبيق فلتر المدينة
            query = query.where(Facility.FacilityCity == city)       # مطابقة المدينة

        total_count = self.db.execute(select(func.count()).select_from(query.subquery())).scalar() # حساب إجمالي النتائج
        facilities = (
            self.db.execute(
                query.order_by(Facility.FacilityId.desc()).offset(skip).limit(limit) # ترتيب تنازلي مع الترقيم
            )
            .scalars()
            .all()
        )
        return facilities, total_count                               # إرجاع القائمة وإجمالي العدد