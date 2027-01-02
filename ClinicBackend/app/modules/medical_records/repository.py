#from typing import Dict, Any, List
from sqlalchemy.orm import Session
from sqlalchemy import select
from app.modules.users.models import User
from app.core.BaseRepository import BaseRepository
from app.modules.medical_records.models import (
    MedicalFile,
    SurgeryCatalog,
    DiagnosisCatalog,
    AllergyCatalog,
    ChronicDiseaseCatalog,
    PatientAllergy,
    PatientSurgeriesHistory,
    PatientChronicDisease,
    Visit
)
from typing import Optional
from sqlalchemy import select
# __init__	الدالة البانية
# self	يمثل الكائن الحالي
# db	جلسة التعامل مع قاعدة البيانات
# Session	نوع الجلسة في SQLAlchemy



# # ==========================================
#مستودع بيانات الملفات الطبية الإلكترونية (tbMedicalFiles):
#المسؤول عن استعلامات وإنشاء الإضبارات والسجلات الطبية للمرضى والموظفين
# ==========================================

class MedicalFileRepository(BaseRepository[MedicalFile]):

    def __init__(self, db: Session):
        super().__init__(MedicalFile, db)

    # جلب الملف الطبي باستخدام رقم المستخدم
    def get_by_user_id(self, user_id: int) -> Optional[MedicalFile]:

        statement = (
            select(MedicalFile)
            .where(MedicalFile.user_id == user_id)
        )

        return self.db.scalar(statement)

    # جلب الملف الطبي المحدد ضمن ملفات المنشأة الحالية.
    def get_medical_file_by_facility(
        self,
        medical_file_id: int,
        facility_id: int
    ) -> Optional[MedicalFile]:

        statement = (
            select(MedicalFile)
            .join(User, User.UserId == MedicalFile.user_id)
            .where(
                MedicalFile.medical_file_id == medical_file_id,
                User.FacilityId == facility_id
            )
        )

        return self.db.scalar(statement)





# ==========================================
#عرض جميع العمليات المسجله في النظام
# ==========================================
class SurgeryRepository(BaseRepository[SurgeryCatalog]):
    """
    مستودع العمليات الجراحية.
    يرث دوال الاستعلام والإضافة والتعديل من BaseRepository.
    """

    def __init__(self, db: Session):
        super().__init__(SurgeryCatalog, db)

    def search_surgeries(
        self,
        search_term: str | None = None,
        department: str | None = None,
        is_active: bool | None = None,
        skip: int = 0,
        limit: int = 20
    ):
        return self.search_and_paginate(
            search_term=search_term,
            search_columns=[
                SurgeryCatalog.surgery_name,
                SurgeryCatalog.surgery_code
            ],
            filters={
                SurgeryCatalog.department: department,
                SurgeryCatalog.is_active: is_active
            },
            order_by_col=SurgeryCatalog.surgery_catalog_id,
            skip=skip,
            limit=limit
        )
# ==========================================
# مستودع العمليات الجراحية الخاصة بالمريض
# ==========================================
class PatientSurgeryRepository(BaseRepository[PatientSurgeriesHistory]):

    def __init__(self, db: Session):
        super().__init__(PatientSurgeriesHistory, db)

    # جلب العمليات الجراحية الخاصة بالمريض
    def get_patient_surgeries(self, medical_file_id: int):

        statement = (
            select(PatientSurgeriesHistory)
            .where(
                PatientSurgeriesHistory.medical_file_id == medical_file_id
            )
            .order_by(PatientSurgeriesHistory.id.desc())
        )

        return self.db.scalars(statement).all()







# ==========================================
# مستودع جلب مسببات الحساسية المسجلة في النظام
# ==========================================
class AllergyRepository(BaseRepository[AllergyCatalog]):
    def __init__(self, db: Session):
        super().__init__(AllergyCatalog, db)
# ==========================================
# مستودع الحساسيات الخاصة بالمرضى
# جلب الحساسيات الخاصة بالمريض
# ==========================================
class PatientAllergyRepository(BaseRepository[PatientAllergy]):

    def __init__(self, db: Session):
        super().__init__(PatientAllergy, db)

    # جلب الحساسيات الخاصة بالمريض
    def get_patient_allergies(self, medical_file_id: int):

        statement = (
            select(PatientAllergy)
            .where(PatientAllergy.medical_file_id == medical_file_id)
            .order_by(PatientAllergy.id.desc())
        )

        return self.db.scalars(statement).all()







# ==========================================
# مستودع الأمراض المزمنة المسجلة في النظام
# ==========================================
class ChronicDiseaseRepository(BaseRepository[ChronicDiseaseCatalog]):
    def __init__(self, db: Session):
        super().__init__(ChronicDiseaseCatalog, db)

# ==========================================
# اضافه مرض مزمن لملريض محدد
#عرض الامراض المزمنه المسجله للمريض المحدد
# ==========================================
class PatientChronicDiseaseRepository(BaseRepository[PatientChronicDisease]):

    def __init__(self, db: Session):
        super().__init__(PatientChronicDisease, db)


    # عرض الأمراض المزمنة الخاصة بالمريض
    def get_patient_chronic_diseases(self, medical_file_id: int):

        statement = (
            select(PatientChronicDisease)
            .where(
                PatientChronicDisease.medical_file_id == medical_file_id
            )
            .order_by(PatientChronicDisease.id.desc())
        )

        return self.db.scalars(statement).all()







# ==============================================================================
# 1. كلاس التعامل مع بيانات الزيارات الطبية (VisitRepository)
# مسؤول عن عمليات قاعدة البيانات الخاصة بجدول tbVisits
# ==============================================================================
class VisitRepository(BaseRepository[Visit]):

    def __init__(self, db: Session):
        super().__init__(Visit, db)


    












from datetime import date, datetime, time, timedelta
from sqlalchemy.orm import aliased
from app.modules.human_resources.models import Employee
from typing import Optional
from sqlalchemy import func, select, update
from app.modules.appointments.models import Appointment
from app.modules.medical_records.models import MedicalFile, Visit
from app.modules.users.models import User
from app.modules.appointments.enums import VisitStatus

from app.modules.medical_records.models import PatientDiagnosis
from app.modules.appointments.models import Appointment
from app.modules.human_resources.models import Employee
from sqlalchemy.orm import aliased

# ==============================================================================
# 1. كلاس التعامل مع بيانات الزيارات الطبية (VisitRepository)
# مسؤول عن عمليات قاعدة البيانات الخاصة بجدول tbVisits
# ==============================================================================
class VisitRepository(BaseRepository[Visit]):

    def __init__(self, db: Session):
        super().__init__(Visit, db)

    def confirm_check_in(
        self, visit_id: int, facility_id: int
    ) -> Optional[int]:
        # تحديد المواعيد التابعة لعيادة الموظف
        clinic_appointments = (
            select(Appointment.appointment_id)
            .join(MedicalFile, MedicalFile.medical_file_id == Appointment.medical_file_id)
            .join(User, User.UserId == MedicalFile.user_id)
            .where(User.FacilityId == facility_id)
        )

        # تسجيل الحضور مرة واحدة للزيارة المجدولة
                # تسجيل الحضور مرة واحدة للزيارة المجدولة
        statement = (
            update(Visit)
            .where(
                Visit.visit_id == visit_id,
                Visit.appointment_id.in_(clinic_appointments),
                Visit.visit_status == VisitStatus.SCHEDULED.value,
                Visit.visit_checkintime.is_(None),
            )
            .values(
                visit_status=VisitStatus.WAITING.value,
                visit_checkintime=func.now(),
            )
            .returning(Visit.appointment_id)
        )

        return self.db.execute(statement).scalar_one_or_none()


#هذي الداله تعملعلى تحويل الزياره من قيد الانتظار الى قيد الكشف
    def start_visit(
        self,
        visit_id: int,
        doctor_user_id: int,
        facility_id: int,
    ) -> Optional[int]:
        # رقم الموظف المرتبط بحساب الطبيب في العيادة الحالية
        doctor_employee_ids = (
            select(Employee.EmployeeId)
            .join(User, User.UserId == Employee.UserId)
            .where(
                User.UserId == doctor_user_id,
                User.FacilityId == facility_id,
            )
        )

        # المواعيد التي تخص مرضى العيادة الحالية
        clinic_appointments = (
            select(Appointment.appointment_id)
            .join(
                MedicalFile,
                MedicalFile.medical_file_id == Appointment.medical_file_id,
            )
            .join(User, User.UserId == MedicalFile.user_id)
            .where(User.FacilityId == facility_id)
        )

        # تحويل الزيارة المختارة من قيد الانتظار إلى قيد الكشف
        statement = (
            update(Visit)
            .where(
                Visit.visit_id == visit_id,
                Visit.Employee_id.in_(doctor_employee_ids),
                Visit.appointment_id.in_(clinic_appointments),
                Visit.visit_checkintime.is_not(None),
                Visit.visit_checkouttime.is_(None),
                func.lower(func.trim(Visit.visit_status)) == VisitStatus.WAITING.value,
            )
            .values(visit_status=VisitStatus.INPROGRESS.value)
            .returning(Visit.visit_id)
        )

        return self.db.execute(statement).scalar_one_or_none()

    def get_visits_by_facility(
        self,
        facility_id: int,
        visit_date: date,
        doctor_user_id: Optional[int] = None,
    ):
        # نستخدم جدول المستخدمين مرتين لجلب اسم المريض واسم الطبيب
        patient = aliased(User)
        doctor = aliased(User)

        start = datetime.combine(visit_date, time.min)
        end = start + timedelta(days=1)

        statement = (
            select(
                Visit.visit_id,
                Visit.appointment_id,
                Appointment.medical_file_id,
                Visit.Employee_id,
                Visit.visit_checkintime,
                Visit.visit_checkouttime,
                Visit.visit_type,
                Visit.visit_status,
                Visit.created_at,
                patient.UserId.label("patient_id"),
                patient.UserFullName.label("patient_name"),
                MedicalFile.record_num,
                doctor.UserFullName.label("doctor_name"),
                Appointment.appointment_datetime,
                Appointment.appointment_fee.label("appointment_fee"),
            )
            .select_from(Visit)
            .join(Appointment, Appointment.appointment_id == Visit.appointment_id)
            .join(MedicalFile, MedicalFile.medical_file_id == Appointment.medical_file_id)
            .join(patient, patient.UserId == MedicalFile.user_id)
            .join(Employee, Employee.EmployeeId == Visit.Employee_id)
            .join(doctor, doctor.UserId == Employee.UserId)
            .where(
                patient.FacilityId == facility_id,
                doctor.FacilityId == facility_id,
                Appointment.appointment_datetime >= start,
                Appointment.appointment_datetime < end,
            )
            .order_by(Appointment.appointment_datetime, Visit.visit_id)
        )

        # الاستقبال يرى زيارات العيادة، والطبيب يرى الزيارات المسندة إليه
        if doctor_user_id is not None:
            statement = statement.where(doctor.UserId == doctor_user_id)

        return self.db.execute(statement).mappings().all()


    # عرض جميع زيارات المنشأة
    def get_all_clinic_visits(self, facility_id: int):

        patient = aliased(User)
        doctor = aliased(User)

        statement = (
            select(
                Visit.visit_id,
                Visit.appointment_id,
                Appointment.medical_file_id,
                Visit.Employee_id,
                Visit.visit_checkintime,
                Visit.visit_checkouttime,
                Visit.visit_type,
                Visit.visit_status,
                Visit.created_at,
                patient.UserId.label("patient_id"),
                patient.UserFullName.label("patient_name"),
                MedicalFile.record_num,
                doctor.UserFullName.label("doctor_name"),
                Appointment.appointment_datetime,
                Appointment.appointment_fee,
            )
            .select_from(Visit)
            .join(Appointment,
                Appointment.appointment_id == Visit.appointment_id)
            .join(MedicalFile,
                MedicalFile.medical_file_id == Appointment.medical_file_id)
            .join(patient,
                patient.UserId == MedicalFile.user_id)
            .join(Employee,
                Employee.EmployeeId == Visit.Employee_id)
            .join(doctor,
                doctor.UserId == Employee.UserId)
            .where(MedicalFile.facility_id == facility_id)
            .order_by(
                Appointment.appointment_datetime.desc(),
                Visit.visit_id.desc()
            )
        )

        return self.db.execute(statement).mappings().all()




# ==========================================
# مستودع كتالوج التشخيصات الطبية
# ==========================================
class DiagnosisRepository(BaseRepository[DiagnosisCatalog]):

    def __init__(self, db: Session):
        # ربط دوال المستودع الأساسية مثل get_all بجدول كتالوج التشخيصات.
        super().__init__(DiagnosisCatalog, db)

    def search_diagnoses(
        self,
        search_term: str | None = None,
        category: str | None = None,
        is_active: bool | None = None,
        skip: int = 0,
        limit: int = 20,
    ):
        """يبحث باسم التشخيص أو كوده، مع إمكانية التصفية حسب التصنيف وحالة التفعيل."""
        return self.search_and_paginate(
            search_term=search_term,
            search_columns=[
                DiagnosisCatalog.diagnosis_name,
                DiagnosisCatalog.diagnosis_code,
            ],
            filters={
                DiagnosisCatalog.category: category,
                DiagnosisCatalog.is_active: is_active,
            },
            order_by_col=DiagnosisCatalog.diagnosis_catalog_id,
            skip=skip,
            limit=limit,
        )



# ==========================================
# مستودع التشخيصات التي يسجّلها الطبيب أثناء الزيارة
# ==========================================
class PatientDiagnosisRepository(BaseRepository[PatientDiagnosis]):

    def __init__(self, db: Session):
        # ربط المستودع بجدول patient_diagnoses.
        super().__init__(PatientDiagnosis, db)

    def get_visit_diagnoses(
        self,
        visit_id: int,
        doctor_user_id: int,
        facility_id: int,
    ):
        """جلب تشخيصات زيارة محددة للطبيب المسجّل دخوله داخل عيادته."""

        # نستخدم جدول المستخدمين مرتين للتحقق من عيادة الطبيب وعيادة المريض.
        doctor = aliased(User)
        patient = aliased(User)

        statement = (
            select(
                PatientDiagnosis.id,
                PatientDiagnosis.visit_id,
                PatientDiagnosis.diagnosis_catalog_id,
                DiagnosisCatalog.diagnosis_name,
                PatientDiagnosis.diagnosis_type,
                PatientDiagnosis.status,
                PatientDiagnosis.diagnosis_date,
                PatientDiagnosis.doctor_name,
                PatientDiagnosis.notes,
                PatientDiagnosis.created_at,
            )
            .select_from(PatientDiagnosis)

            # اسم التشخيص يأتي من الكتالوج بواسطة رقم التشخيص المحفوظ.
            .join(
                DiagnosisCatalog,
                DiagnosisCatalog.diagnosis_catalog_id
                == PatientDiagnosis.diagnosis_catalog_id,
            )

            # الوصول إلى حساب الطبيب المسؤول عن الزيارة.
            .join(Visit, Visit.visit_id == PatientDiagnosis.visit_id)
            .join(Employee, Employee.EmployeeId == Visit.Employee_id)
            .join(doctor, doctor.UserId == Employee.UserId)

            # الوصول إلى حساب المريض من الموعد والملف الطبي المرتبط به.
            .join(Appointment, Appointment.appointment_id == Visit.appointment_id)
            .join(
                MedicalFile,
                MedicalFile.medical_file_id == Appointment.medical_file_id,
            )
            .join(patient, patient.UserId == MedicalFile.user_id)

            # حصر النتائج في الزيارة المطلوبة والطبيب الحالي ومرضى عيادته.
            .where(
                PatientDiagnosis.visit_id == visit_id,
                doctor.UserId == doctor_user_id,
                doctor.FacilityId == facility_id,
                patient.FacilityId == facility_id,
            )

            # آخر تشخيص أضافه الطبيب يظهر أولًا.
            .order_by(PatientDiagnosis.id.desc())
        )

        return self.db.execute(statement).mappings().all()
    # قبل حفظ التشخيص: جلب رقم الزيارة إذا كانت مفتوحة للطبيب في عيادته.
    def get_inprogress_visit_for_diagnosis(
        self,
        visit_id: int,
        doctor_user_id: int,
        facility_id: int,
    ) -> int | None:
        # نستخدم جدول المستخدمين مرتين لأن للطبيب والمريض حسابين مختلفين.
        doctor = aliased(User)
        patient = aliased(User)

        statement = (
            select(Visit.visit_id)
            .select_from(Visit)
            .join(Employee, Employee.EmployeeId == Visit.Employee_id)
            .join(doctor, doctor.UserId == Employee.UserId)
            .join(Appointment, Appointment.appointment_id == Visit.appointment_id)
            .join(MedicalFile, MedicalFile.medical_file_id == Appointment.medical_file_id)
            .join(patient, patient.UserId == MedicalFile.user_id)
            .where(
                Visit.visit_id == visit_id,
                doctor.UserId == doctor_user_id,
                doctor.FacilityId == facility_id,
                patient.FacilityId == facility_id,
                func.lower(func.trim(Visit.visit_status)) == VisitStatus.INPROGRESS.value,
                Visit.visit_checkouttime.is_(None),
            )
            # نقفل صف الزيارة حتى يكتمل حفظ التشخيص في نفس المعاملة.
            .with_for_update(of=Visit)
        )

        return self.db.scalar(statement)
