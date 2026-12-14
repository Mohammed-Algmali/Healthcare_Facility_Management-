#from typing import Dict, Any, List
from sqlalchemy.orm import Session
from sqlalchemy import select
from app.modules.users.models import User
from app.core.BaseRepository import BaseRepository
from app.modules.medical_records.models import (
    MedicalFile,
    SurgeryCatalog,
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