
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
#from app.modules.medical_records.schemas import VisitResponse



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






























from app.modules.medical_records.repository import DiagnosisRepository
from app.modules.medical_records.schemas import DiagnosisListResponse
from app.modules.appointments.enums import VisitStatus
from datetime import date
from typing import List
from app.modules.medical_records.schemas import VisitListItemResponse

# ==============================================================================
# 1. كلاس إدارة الزيارات الطبية (VisitService)
# ==============================================================================
class VisitService:
    """
    خدمة إدارة الزيارات الطبية:
    تتولى التحقق من وجود الملف الطبي والموظف المسؤول،
    ثم تسجيل الزيارة داخل جدول tbVisits.
    """

    # def __init__(self, db: Session):
    #     self.db = db

    #     # تهيئة المستودعات عبر جلسة قاعدة البيانات المشتركة
    #     self.visit_repo = VisitRepository(db)
    #     self.medical_file_repo = MedicalFileRepository(db)
    #     self.employee_repo = EmployeeRepository(db)

    def __init__(self, db: Session):
        self.db = db
        self.visit_repo = VisitRepository(db)

    # عند ضغط «تأكيد الحضور»، تسجّل وقت وصول المريض وتنقل الزيارة إلى قيد الانتظار وترجع رقم الموعد.
    def confirm_check_in(self, visit_id: int, current_user: User) -> int:
        # نأخذ العيادة من حساب الموظف المسجّل دخوله
        facility_id = current_user.FacilityId
        if facility_id is None:
            raise HTTPException(
                status_code=status.HTTP_403_FORBIDDEN,
                detail="حساب الموظف غير مرتبط بعيادة."
            )

        try:
            appointment_id = self.visit_repo.confirm_check_in(
                visit_id=visit_id,
                facility_id=facility_id
            )

            if appointment_id is None:
                raise HTTPException(
                    status_code=status.HTTP_409_CONFLICT,
                    detail="لا توجد زيارة مجدولة متاحة لتأكيد الحضور بهذا الرقم في عيادتك."
                )

            # نثبّت الحضور قبل إرجاع رقم الموعد للطباعة
            self.db.commit()
            return appointment_id

        except HTTPException:
            self.db.rollback()
            raise

        except Exception as error:
            self.db.rollback()
            raise InternalServerException("تأكيد حضور المريض", error)

    # عند ضغط الطبيب «بدء الكشف»، تحوّل زيارته المختارة من قيد الانتظار إلى قيد الكشف وترجع رقم الزيارة.
    def start_visit(self, visit_id: int, current_user: User) -> int:
        facility_id = current_user.FacilityId
        role = current_user.role
        role_name = role.RoleName.strip().casefold() if role else ""

        if facility_id is None or role_name not in {"طبيب", "doctor"}:
            raise HTTPException(
                status_code=status.HTTP_403_FORBIDDEN,
                detail="بدء الكشف متاح للطبيب المرتبط بعيادة فقط."
            )

        try:
            started_visit_id = self.visit_repo.start_visit(
                visit_id=visit_id,
                doctor_user_id=current_user.UserId,
                facility_id=facility_id,
            )

            if started_visit_id is None:
                raise HTTPException(
                    status_code=status.HTTP_409_CONFLICT,
                    detail="لا توجد زيارة قيد الانتظار متاحة لك بهذا الرقم."
                )

            self.db.commit()
            return started_visit_id

        except HTTPException:
            self.db.rollback()
            raise

        except Exception as error:
            self.db.rollback()
            raise InternalServerException("بدء الكشف", error)



    # تعرض للاستقبال والإدارة زيارات جميع أطباء عيادتهم في تاريخ الموعد المختار.
    def get_visits_by_date(
        self, visit_date: date, current_user: User
    ) -> List[VisitListItemResponse]:
        facility_id = current_user.FacilityId
        role = current_user.role
        role_name = role.RoleName.strip().casefold() if role else ""

        if facility_id is None or role_name not in {"manger", "موظف استقبال", "receptionist"}:
            raise HTTPException(
                status_code=status.HTTP_403_FORBIDDEN,
                detail="عرض زيارات العيادة متاح للاستقبال والإدارة فقط."
            )

        rows = self.visit_repo.get_visits_by_facility(
            facility_id=facility_id,
            visit_date=visit_date,
        )
        return [VisitListItemResponse.model_validate(row) for row in rows]



    # عرض السجل الشامل لزيارات العيادة
    def get_all_clinic_visits(
        self, current_user: User
    ) -> List[VisitListItemResponse]:

        facility_id = current_user.FacilityId

        role_name = (current_user.RoleName or "").strip().casefold()

        if facility_id is None or role_name not in {
            "facilitymanager",
            "manger",
            "receptionist",
            "موظف استقبال"
        }:
            raise HTTPException(
                status_code=status.HTTP_403_FORBIDDEN,
                detail="عرض سجل الزيارات متاح للإدارة والاستقبال فقط."
            )

        rows = self.visit_repo.get_all_clinic_visits(
            facility_id=facility_id
        )

        return [
            VisitListItemResponse.model_validate(row)
            for row in rows
        ]


    # تعرض للطبيب مرضاه المنتظرين في عيادته للتاريخ المختار، وتُظهر أول من سجّل حضوره أولًا.
    def get_my_waiting_visits(
        self, visit_date: date, current_user: User
    ) -> List[VisitListItemResponse]:
        facility_id = current_user.FacilityId
        role = current_user.role
        role_name = role.RoleName.strip().casefold() if role else ""

        if facility_id is None or role_name not in {"طبيب", "doctor"}:
            raise HTTPException(
                status_code=status.HTTP_403_FORBIDDEN,
                detail="قائمة انتظار الطبيب تتطلب حساب طبيب مرتبط بعيادة."
            )

        rows = self.visit_repo.get_visits_by_facility(
            facility_id=facility_id,
            visit_date=visit_date,
            doctor_user_id=current_user.UserId,
        )

        # قراءة الحالتين waiting وWaiting الموجودتين في كود المشروع
        waiting_visits = [
            VisitListItemResponse.model_validate(row)
            for row in rows
            if row["visit_status"].strip().casefold() == VisitStatus.WAITING.value
            and row["visit_checkintime"] is not None
        ]

        # أول مريض سجّل حضوره يظهر أولًا
        waiting_visits.sort(key=lambda visit: (visit.visit_checkintime, visit.visit_id))
        return waiting_visits




    # تعرض للطبيب زياراته التي بدأ الكشف فيها ولم يُنهِها بعد، حسب تاريخ الموعد المختار.
    def get_my_inprogress_visits(
        self, visit_date: date, current_user: User
    ) -> List[VisitListItemResponse]:
        facility_id = current_user.FacilityId
        role = current_user.role
        role_name = role.RoleName.strip().casefold() if role else ""

        if facility_id is None or role_name not in {"طبيب", "doctor"}:
            raise HTTPException(
                status_code=status.HTTP_403_FORBIDDEN,
                detail="عرض الزيارات قيد الكشف يتطلب حساب طبيب مرتبط بعيادة.",
            )

        rows = self.visit_repo.get_visits_by_facility(
            facility_id=facility_id,
            visit_date=visit_date,
            doctor_user_id=current_user.UserId,
        )

        return [
            VisitListItemResponse.model_validate(row)
            for row in rows
            if row["visit_status"].strip().casefold() == VisitStatus.INPROGRESS.value
            and row["visit_checkouttime"] is None
        ]







# ==========================================
# خدمة عرض كتالوج التشخيصات الطبية
# ==========================================
class DiagnosisService:

    def __init__(self, db: Session):
        # ربط مستودع التشخيصات بجلسة قاعدة البيانات الخاصة بالطلب الحالي.
        self.diagnosis_repo = DiagnosisRepository(db)

    def get_diagnoses(self) -> List[DiagnosisListResponse]:
        """جلب التشخيصات المسجلة في الكتالوج وتجهيز بياناتها للعرض."""
        diagnoses = self.diagnosis_repo.get_all()

        # يقرأ model_validate حقول كل تشخيص حسب تعريف DiagnosisListResponse.
        return [
            DiagnosisListResponse.model_validate(diagnosis)
            for diagnosis in diagnoses
        ]




from datetime import date

from fastapi import HTTPException, status
from sqlalchemy.orm import Session

from app.core.exceptions import InternalServerException
from app.modules.medical_records.repository import (
    DiagnosisRepository,
    PatientDiagnosisRepository,
)
from app.modules.medical_records.schemas import (
    PatientDiagnosisCreate,
    PatientDiagnosisListResponse,
)
from app.modules.users.models import User


class PatientDiagnosisService:

    def __init__(self, db: Session):
        # المستودع الأول لقراءة التشخيص من الكتالوج، والثاني لحفظه على زيارة المريض.
        self.diagnosis_repo = DiagnosisRepository(db)
        self.patient_diagnosis_repo = PatientDiagnosisRepository(db)

    # حفظ تشخيص واحد للزيارة المفتوحة وإرجاع بياناته لعرضها في جدول التشخيصات.
    def create_patient_diagnosis(
        self,
        data: PatientDiagnosisCreate,
        current_user: User,
    ) -> PatientDiagnosisListResponse:
        facility_id = current_user.FacilityId
        role = current_user.role
        role_name = role.RoleName.strip().casefold() if role else ""

        if facility_id is None or role_name not in {"طبيب", "doctor"}:
            raise HTTPException(
                status_code=status.HTTP_403_FORBIDDEN,
                detail="إضافة التشخيص متاحة للطبيب المرتبط بعيادة فقط.",
            )

        try:
            # الدالة التي أضفناها في الخطوة السابقة تتحقق من الطبيب والعيادة
            # وحالة الكشف، وتقفل صف الزيارة حتى تنتهي عملية الحفظ.
            visit_id = self.patient_diagnosis_repo.get_inprogress_visit_for_diagnosis(
                visit_id=data.visit_id,
                doctor_user_id=current_user.UserId,
                facility_id=facility_id,
            )

            if visit_id is None:
                raise HTTPException(
                    status_code=status.HTTP_409_CONFLICT,
                    detail="لا توجد زيارة قيد الكشف متاحة لك بهذا الرقم.",
                )

            # التحقق أن التشخيص الذي اختاره الطبيب موجود ومفعّل في الكتالوج.
            diagnosis = self.diagnosis_repo.get_by_id(data.diagnosis_catalog_id)

            if diagnosis is None or not diagnosis.is_active:
                raise HTTPException(
                    status_code=status.HTTP_404_NOT_FOUND,
                    detail="التشخيص المحدد غير متاح في قائمة التشخيصات.",
                )

            # نسجّل اسم الطبيب من حساب الدخول، وتاريخ التشخيص من السيرفر.
            saved = self.patient_diagnosis_repo.create_without_commit({
                "visit_id": visit_id,
                "diagnosis_catalog_id": diagnosis.diagnosis_catalog_id,
                "diagnosis_type": data.diagnosis_type.value,
                "status": data.status.value,
                "notes": data.notes,
                "doctor_name": current_user.UserFullName,
                "diagnosis_date": date.today(),
            })

            # نجهّز الصف الذي ستعرضه واجهة الكشف، بما فيه اسم التشخيص من الكتالوج.
            response = PatientDiagnosisListResponse(
                id=saved.id,
                visit_id=saved.visit_id,
                diagnosis_catalog_id=saved.diagnosis_catalog_id,
                diagnosis_name=diagnosis.diagnosis_name,
                diagnosis_type=saved.diagnosis_type,
                status=saved.status,
                diagnosis_date=saved.diagnosis_date,
                doctor_name=saved.doctor_name,
                notes=saved.notes,
                created_at=saved.created_at,
            )

            self.patient_diagnosis_repo.commit()
            return response

        except HTTPException:
            # ننهي المعاملة ونحرّر قفل الزيارة عند فشل التحقق.
            self.patient_diagnosis_repo.rollback()
            raise

        except Exception as error:
            self.patient_diagnosis_repo.rollback()
            raise InternalServerException("إضافة تشخيص للزيارة", error) from error