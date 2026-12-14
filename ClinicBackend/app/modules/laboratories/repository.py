from typing import Optional, List                                    # استخدام Optional و List في المعاملات والقوائم
from sqlalchemy import select                                        # استيراد select لبناء استعلامات SQLAlchemy 2.0
from sqlalchemy.orm import Session, aliased, joinedload              # استيراد الجلسة و aliased و joinedload لمنع مشكلة N+1
from app.core.BaseRepository import BaseRepository                   # استيراد المستودع الأساسي الموحد
from app.modules.laboratories.models import (
    LabTest,
    LabTestComponent,
    LabOrder,
    LabOrderItem,
    LabResult,
)
from app.modules.medical_records.models import Visit, MedicalFile    # استيراد الزيارة والملف الطبي للربط
from app.modules.human_resources.models import Employee              # استيراد الموظف/الطبيب الطالب للفحص
from app.modules.users.models import User                            # استيراد المستخدم لجلب اسم المريض واسم الطبيب والمنشأة


class LabTestRepository(BaseRepository[LabTest]):
    """مستودع جدول دليل الأقسام المخبرية (tbLabTests)"""

    def __init__(self, db: Session):
        super().__init__(LabTest, db)                                # تمرير موديل LabTest وجلسة قاعدة البيانات

    def get_all_with_components(self) -> List[LabTest]:
        """جلب جميع الأقسام المخبرية مع تحاليلها الفردية في استعلام واحد"""
        statement = (
            select(LabTest)
            .options(joinedload(LabTest.components))                 # تحميل التحاليل الفردية لكل قسم تلقائياً
            .order_by(LabTest.lab_test_id.asc())                     # ترتيب تصاعدي حسب رقم القسم
        )
        return list(self.db.scalars(statement).unique().all())       # إرجاع القائمة بدون تكرار

    def get_by_code(self, test_code: str) -> Optional[LabTest]:
        """البحث عن قسم بواسطة كوده المختصر لمنع التكرار"""
        statement = select(LabTest).where(LabTest.test_code == test_code) # استعلام البحث بالكود
        return self.db.scalar(statement)                             # إرجاع القسم أو None


class LabTestComponentRepository(BaseRepository[LabTestComponent]):
    """مستودع جدول التحاليل الفردية (tbLabTestComponents)"""

    def __init__(self, db: Session):
        super().__init__(LabTestComponent, db)                       # تمرير موديل LabTestComponent


class LabOrderRepository(BaseRepository[LabOrder]):
    """مستودع جدول طلبات الفحص المخبري (tbLabOrders)"""

    def __init__(self, db: Session):
        super().__init__(LabOrder, db)                               # تمرير موديل LabOrder

    def get_orders_with_details(
        self,
        facility_id: Optional[int] = None,
        order_status: Optional[str] = None,
        medical_file_id: Optional[int] = None,
    ):
        """
        جلب طلبات المختبر مع بيانات المريض والطبيب والتحاليل الفردية والنتائج:
        - facility_id: لعزل طلبات كل عيادة (عبر منشأة الطبيب).
        - order_status: لفلترة شاشة المخبري (Pending / SampleCollected / In-Progress / Completed).
        - medical_file_id: لجلب طلبات مريض محدد داخل ملفه الطبي.
        """
        patient_user = aliased(User)                                 # اسم مستعار لجدول Users خاص بالمريض
        doctor_user = aliased(User)                                  # اسم مستعار لجدول Users خاص بالطبيب

        statement = (
            select(
                LabOrder,                                            # كائن طلب المختبر الكامل
                patient_user.UserFullName.label("patient_name"),     # اسم المريض
                MedicalFile.record_num.label("record_num"),          # رقم الملف الطبي (MRN)
                doctor_user.UserFullName.label("doctor_name"),       # اسم الطبيب الطالب للفحص
            )
            .join(Visit, LabOrder.visit_id == Visit.visit_id)        # ربط الطلب بالزيارة الطبية
            .join(MedicalFile, Visit.medical_file_id == MedicalFile.medical_file_id) # ربط الزيارة بالملف الطبي
            .join(patient_user, MedicalFile.user_id == patient_user.UserId)          # جلب اسم المريض
            .join(Employee, Visit.Employee_id == Employee.EmployeeId)                # ربط الزيارة بالطبيب
            .join(doctor_user, Employee.UserId == doctor_user.UserId)                # جلب اسم الطبيب ومنشأته
            .options(
                joinedload(LabOrder.items)                           # تحميل بنود الطلب
                .joinedload(LabOrderItem.component)                  # تحميل التحليل الفردي المطلوب
                .joinedload(LabTestComponent.lab_test),              # تحميل القسم التابع له للعرض
                joinedload(LabOrder.items)
                .joinedload(LabOrderItem.results),                   # تحميل النتائج المحفوظة إن وجدت
            )
        )

        if facility_id is not None:
            statement = statement.where(doctor_user.FacilityId == facility_id) # عزل الطلبات حسب العيادة

        if order_status and order_status != "الكل":
            statement = statement.where(LabOrder.order_status == order_status) # فلتر الحالة

        if medical_file_id is not None:
            statement = statement.where(Visit.medical_file_id == medical_file_id) # طلبات ملف طبي محدد

        statement = statement.order_by(LabOrder.lab_order_id.desc()) # ترتيب من الأحدث للأقدم
        return self.db.execute(statement).unique().all()             # إرجاع النتائج بدون تكرار الصفوف

    def get_order_with_details_by_id(self, lab_order_id: int):
        """جلب تفاصيل طلب مختبر واحد محدّد برقمه مع جميع بنوده ونتائجه"""
        patient_user = aliased(User)                                 # اسم مستعار للمريض
        doctor_user = aliased(User)                                  # اسم مستعار للطبيب

        statement = (
            select(
                LabOrder,                                            # كائن طلب المختبر
                patient_user.UserFullName.label("patient_name"),     # اسم المريض
                MedicalFile.record_num.label("record_num"),          # رقم الملف الطبي
                doctor_user.UserFullName.label("doctor_name"),       # اسم الطبيب
            )
            .join(Visit, LabOrder.visit_id == Visit.visit_id)
            .join(MedicalFile, Visit.medical_file_id == MedicalFile.medical_file_id)
            .join(patient_user, MedicalFile.user_id == patient_user.UserId)
            .join(Employee, Visit.Employee_id == Employee.EmployeeId)
            .join(doctor_user, Employee.UserId == doctor_user.UserId)
            .options(
                joinedload(LabOrder.items)
                .joinedload(LabOrderItem.component)
                .joinedload(LabTestComponent.lab_test),
                joinedload(LabOrder.items)
                .joinedload(LabOrderItem.results),
            )
            .where(LabOrder.lab_order_id == lab_order_id)            # تحديد الطلب المطلوب
        )
        return self.db.execute(statement).unique().first()           # إرجاع صف الطلب أو None


class LabOrderItemRepository(BaseRepository[LabOrderItem]):
    """مستودع جدول بنود طلبات المختبر (tbLabOrderItems)"""

    def __init__(self, db: Session):
        super().__init__(LabOrderItem, db)                           # تمرير موديل LabOrderItem


class LabResultRepository(BaseRepository[LabResult]):
    """مستودع جدول النتائج المخبرية (tbLabResults)"""

    def __init__(self, db: Session):
        super().__init__(LabResult, db)                              # تمرير موديل LabResult