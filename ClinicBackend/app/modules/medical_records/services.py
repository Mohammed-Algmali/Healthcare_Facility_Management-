
from typing import List
from datetime import datetime

from sqlalchemy import select
from sqlalchemy.orm import Session

from app.modules.users.models import User

from fastapi import HTTPException, status

# ==============================================================================
# 1. استيراد Schemas الخاصة بالسجلات الطبية
# ==============================================================================
from app.modules.medical_records.schemas import (
    SurgeryListResponse,
    AllergyListResponse,
    ChronicDiseaseListResponse,
    PatientAllergyCreate,
    PatientAllergyListResponse,
    PatientChronicDiseaseCreate,
    PatientSurgeryCreate,
    PatientSurgeryListResponse,
    PatientChronicDiseaseListResponse,
    VisitCreate,
    VisitResponse,
    MedicalHistoryUpdate,
)

# ==============================================================================
# 2. استيراد Repositories الخاصة بالسجلات الطبية
# ==============================================================================
from app.modules.medical_records.repository import (
    SurgeryRepository,
    AllergyRepository,
    ChronicDiseaseRepository,
    PatientAllergyRepository,
    PatientChronicDiseaseRepository,
    PatientSurgeryRepository,
    MedicalFileRepository,
    VisitRepository
)

# ==============================================================================
# 3. استيراد Repositories الخاصة بالمستخدمين والموظفين
# ==============================================================================
from app.modules.users.repository import UserRepository
from app.modules.human_resources.repository import EmployeeRepository

# ==============================================================================
# 4. استيراد معالجة الأخطاء
# ==============================================================================
from app.core.exceptions import InternalServerException




# ==========================================
#طبقة منطق العمل الخاصة بالعمليات الجراحيه. البحث 
# ==========================================
class SurgeryService:

    """
    طبقة منطق العمل الخاصة بالعمليات الجراحية.
    """

    def __init__(self, db: Session):
        self.db = db
        self.surgery_repo = SurgeryRepository(db)

    def get_surgeries(self) -> List[SurgeryListResponse]:

        results = self.surgery_repo.get_all()

        return [
            SurgeryListResponse(
                surgery_catalog_id=r.surgery_catalog_id,
                surgery_code=r.surgery_code,
		        description=r.description,
                surgery_name=r.surgery_name,
                is_active=r.is_active
            )
            for r in results
        ]



    def search_surgeries(
        self,
        search: str | None = None,
        department: str | None = None,
        is_active: bool | None = None,
        page: int = 1,
        page_size: int = 20
    ):
        skip = (page - 1) * page_size
        items, total = self.surgery_repo.search_surgeries(
            search_term=search,
            department=department,
            is_active=is_active,
            skip=skip,
            limit=page_size
        )
        return {
            "total": total,
            "page": page,
            "page_size": page_size,
            "data": items
        }
# ==========================================
# العمليات الجراحية الخاصة بالمريض
# تسجيل عملية جراحية خاصة بالمريض
# عرض العمليات الجراحية الخاصة بالمريض
# ==========================================
class PatientSurgeryService:

    def __init__(self, db: Session):
        self.patient_surgery_repo = PatientSurgeryRepository(db)

    # تسجيل عملية جراحية خاصة بالمريض
    def create_patient_surgery(self, data: PatientSurgeryCreate):

        return self.patient_surgery_repo.create(
            data.model_dump()
        )

    # عرض العمليات الجراحية الخاصة بالمريض
    def get_patient_surgeries(
        self, medical_file_id: int
    ) -> list[PatientSurgeryListResponse]:

        results = self.patient_surgery_repo.get_patient_surgeries(
            medical_file_id
        )

        return [
            PatientSurgeryListResponse(
                id=r.id,
                medical_file_id=r.medical_file_id,
                surgery_catalog_id=r.surgery_catalog_id,
                surgery_name=r.surgery.surgery_name,
                surgery_date=r.surgery_date,
                hospital_name=r.hospital_name,
                surgeon_name=r.surgeon_name,
                indication=r.indication,
                complications=r.complications,
                notes=r.notes,
                created_at=r.created_at
            )
            for r in results
        ]








# ==========================================
# جلب مسببات الحساسية المسجلة في النظام
# ==========================================
class AllergyService:

    def __init__(self, db: Session):
        self.db = db
        self.allergy_repo = AllergyRepository(db)

    def get_allergies(self) -> list[AllergyListResponse]:

        results = self.allergy_repo.get_all()

        return [
            AllergyListResponse(
                allergy_catalog_id=r.allergy_catalog_id,
                allergy_code=r.allergy_code,
                allergen_name=r.allergen_name,
                category=r.category,
                description=r.description,
                is_active=r.is_active
            )
            for r in results
        ]
# ==========================================
# إضافة حساسية خاصة بالمريض
# عرض الحساسيات الخاصة بالمريض
# ==========================================
class PatientAllergyService:

    def __init__(self, db: Session):
        self.patient_allergy_repo = PatientAllergyRepository(db)

    # إضافة حساسية خاصة بالمريض
    # def create_patient_allergy(self, data: PatientAllergyCreate):
    #     # return self.patient_allergy_repo.create(
    #     #     data.model_dump()
    #     # )
        # إضافة حساسية خاصة بالمريض
    def create_patient_allergy(self, data: PatientAllergyCreate):
        allergy_data = data.model_dump()
        allergy_data["severity"] = data.severity.value
        return self.patient_allergy_repo.create(allergy_data)

    # عرض الحساسيات الخاصة بالمريض
    def get_patient_allergies(
        self, medical_file_id: int
    ) -> list[PatientAllergyListResponse]:

        results = self.patient_allergy_repo.get_patient_allergies(
            medical_file_id
        )

        return [
            PatientAllergyListResponse(
                id=r.id,
                medical_file_id=r.medical_file_id,
                allergy_catalog_id=r.allergy_catalog_id,
                allergen_name=r.allergy.allergen_name,
                severity=r.severity,
                reaction=r.reaction,
                diagnosed_date=r.diagnosed_date,
                notes=r.notes,
                created_at=r.created_at
            )
            for r in results
        ]





# ==========================================
# جلب الأمراض المزمنة المسجلة في النظام
# ==========================================
class ChronicDiseaseService:

    def __init__(self, db: Session):
        self.db = db
        self.chronic_disease_repo = ChronicDiseaseRepository(db)

    def get_chronic_diseases(self) -> list[ChronicDiseaseListResponse]:

        results = self.chronic_disease_repo.get_all()

        return [
            ChronicDiseaseListResponse(
                disease_catalog_id=r.disease_catalog_id,
                disease_code=r.disease_code,
                disease_name=r.disease_name,
                system_category=r.system_category,
                description=r.description,
                is_active=r.is_active
            )
            for r in results
        ]
# ==========================================
# اضافه مرض مزمن لمريض محدد
# عرض الأمراض المزمنة الخاصة بالمريض
# ==========================================
class PatientChronicDiseaseService:

    def __init__(self, db: Session):
        self.patient_chronic_disease_repo = PatientChronicDiseaseRepository(db)


    # إضافة مرض مزمن خاص بالمريض
    def create_patient_chronic_disease(self, data: PatientChronicDiseaseCreate):
        # تجهيز بيانات المرض المزمن
        disease_data = data.model_dump()

        # أخذ القيمة النصية للحالة المختارة، مثل Controlled
        disease_data["status"] = data.status.value

        # إرسال البيانات المجهزة إلى الريبو للحفظ
        return self.patient_chronic_disease_repo.create(disease_data)


    # عرض الأمراض المزمنة الخاصة بالمريض
    def get_patient_chronic_diseases(
        self, medical_file_id: int
    ) -> list[PatientChronicDiseaseListResponse]:

        results = self.patient_chronic_disease_repo.get_patient_chronic_diseases(
            medical_file_id
        )

        return [
            PatientChronicDiseaseListResponse(
                id=r.id,
                medical_file_id=r.medical_file_id,
                disease_catalog_id=r.disease_catalog_id,
                disease_name=r.disease.disease_name,
                diagnosed_date=r.diagnosed_date,
                status=r.status,
                current_treatment=r.current_treatment,
                notes=r.notes,
                created_at=r.created_at
            )
            for r in results
        ]










# ==============================================================================
# حفظ بيانات التاريخ المرضي في الملف الطبي للمريض
# ==============================================================================
class MedicalHistoryService:

    def __init__(self, db: Session):
        self.db = db
        self.medical_file_repo = MedicalFileRepository(db)

    def save_medical_history(
        self,
        medical_file_id: int,
        data: MedicalHistoryUpdate,
        current_user: User
    ) -> None:

        # 1. تحديد المنشأة من حساب المستخدم المسجّل دخوله.
        facility_id = current_user.FacilityId

        if facility_id is None:
            raise HTTPException(
                status_code=status.HTTP_403_FORBIDDEN,
                detail="حسابك غير مرتبط بمنشأة."
            )

        # 2. جلب الملف الطبي للمريض من ملفات المنشأة الحالية.
        medical_file = self.medical_file_repo.get_medical_file_by_facility(
            medical_file_id=medical_file_id,
            facility_id=facility_id
        )

        if medical_file is None:
            raise HTTPException(
                status_code=status.HTTP_404_NOT_FOUND,
                detail="الملف الطبي للمريض غير موجود."
            )

        try:
            # 3. تحديث الحقول المرسلة في الطلب وتثبيت المعاملة.
            self.medical_file_repo.apply_updates(medical_file, data)
            self.db.commit()

        except Exception as error:
            # التراجع عن التعديلات إذا تعذر الحفظ.
            self.db.rollback()
            raise InternalServerException(
                "حفظ التاريخ المرضي"
            ) from error












# ==============================================================================
# 1. كلاس إدارة الزيارات الطبية (VisitService)
# ==============================================================================
class VisitService:
    """
    خدمة إدارة الزيارات الطبية:
    تتولى التحقق من وجود الملف الطبي والموظف المسؤول،
    ثم تسجيل الزيارة داخل جدول tbVisits.
    """

    def __init__(self, db: Session):
        self.db = db

        # تهيئة المستودعات عبر جلسة قاعدة البيانات المشتركة
        self.visit_repo = VisitRepository(db)
        self.medical_file_repo = MedicalFileRepository(db)
        self.employee_repo = EmployeeRepository(db)


    # ==============================================================================
    # 2. دالة إضافة زيارة طبية جديدة
    # ==============================================================================
    def create_visit(self, data: VisitCreate) -> VisitResponse:
        """
        تسجيل زيارة طبية جديدة:
        1. التحقق من وجود الملف الطبي للمريض.
        2. التحقق من وجود الموظف المسؤول عن الزيارة.
        3. تجهيز بيانات الزيارة الجديدة.
        4. حفظ الزيارة داخل جدول tbVisits.
        5. بناء وإرجاع كائن الاستجابة VisitResponse.
        """

        # ----------------------------------------------------------------------
        # 1. التحقق من صحة البيانات
        # ----------------------------------------------------------------------

        # أ. التأكد من وجود الملف الطبي للمريض
        medical_file = self.medical_file_repo.get_by_id(
            data.medical_file_id
        )

        if not medical_file:
            raise HTTPException(
                status_code=status.HTTP_404_NOT_FOUND,
                detail="الملف الطبي للمريض غير موجود في النظام."
            )

        # ب. التأكد من وجود الموظف المسؤول عن الزيارة
        employee = self.employee_repo.get_by_id(
            data.Employee_id
        )

        if not employee:
            raise HTTPException(
                status_code=status.HTTP_404_NOT_FOUND,
                detail="الموظف المسؤول عن الزيارة غير موجود في النظام."
            )

        try:
            # ----------------------------------------------------------------------
            # 2. تجهيز بيانات الزيارة الطبية الجديدة
            # ----------------------------------------------------------------------

            # تحويل بيانات الطلب إلى قاموس
            visit_dict = data.dict()

            # تحديد وقت بداية الزيارة
            visit_dict["visit_checkintime"] = datetime.now()

            # وقت انتهاء الزيارة فارغ لأنها لم تنته بعد
            visit_dict["visit_checkouttime"] = None

            # الحالة الافتراضية للزيارة عند إنشائها
            visit_dict["visit_status"] = "Waiting"

            # ----------------------------------------------------------------------
            # 3. إنشاء سجل الزيارة في قاعدة البيانات
            # ----------------------------------------------------------------------

            # إضافة الزيارة مؤقتاً دون تنفيذ Commit
            new_visit = self.visit_repo.create_without_commit(
                visit_dict
            )

            # ----------------------------------------------------------------------
            # 4. تثبيت الحفظ النهائي للزيارة
            # ----------------------------------------------------------------------

            self.db.commit()

            # تحديث بيانات الزيارة بعد الحفظ
            self.db.refresh(new_visit)

            # ----------------------------------------------------------------------
            # 5. بناء وإرجاع كائن الاستجابة
            # ----------------------------------------------------------------------

            return VisitResponse(
                visit_id=new_visit.visit_id,
                appointment_id=new_visit.appointment_id,
                medical_file_id=new_visit.medical_file_id,
                Employee_id=new_visit.Employee_id,
                visit_checkintime=new_visit.visit_checkintime,
                visit_checkouttime=new_visit.visit_checkouttime,
                visit_type=new_visit.visit_type,
                visit_status=new_visit.visit_status,
                created_at=new_visit.created_at
            )

        except HTTPException:
            # التراجع عن المعاملة عند وجود خطأ معروف
            self.db.rollback()
            raise

        except Exception as error:
            # التراجع عن العملية إذا فشل الحفظ
            self.db.rollback()

            raise InternalServerException(
                "إضافة الزيارة الطبية",
                error
            )
