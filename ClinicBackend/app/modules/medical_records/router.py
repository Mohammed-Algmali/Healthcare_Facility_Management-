from fastapi import APIRouter, Depends, status,Path
from sqlalchemy.orm import Session
from app.core.database import get_db
from app.modules.auth.dependencies import get_current_user
from typing import List
from fastapi import Depends
from app.modules.medical_records.services import SurgeryService,AllergyService,ChronicDiseaseService,PatientAllergyService
from app.modules.medical_records.schemas import SurgeryListResponse,ChronicDiseaseListResponse,AllergyListResponse,PatientAllergyCreate,PatientAllergyListResponse

from app.modules.medical_records.Enums import AllergySeverity, ChronicDiseaseStatus

from app.modules.medical_records.services import (PatientSurgeryService,
    PatientChronicDiseaseService
    
    )


from app.modules.medical_records.schemas import MedicalHistoryUpdate
from app.modules.medical_records.services import MedicalHistoryService

from app.modules.medical_records.schemas import (
    PatientSurgeryCreate,
    PatientSurgeryListResponse,
    PatientChronicDiseaseCreate,
    PatientChronicDiseaseListResponse
)
from app.modules.users.models import User




from app.modules.medical_records.schemas import VisitCreate, VisitResponse
from app.modules.medical_records.services import VisitService




router_surger = APIRouter(
    prefix="/surgery",
    tags=[" جلب العمليات (Surgery)"]
)




# ==========================================
# عرض جميع العمليات المسجله في النظام
# ==========================================
@router_surger.get("/surgeries/", response_model=list[SurgeryListResponse])
def get_surgeries(
    db: Session = Depends(get_db),
    current_user: User = Depends(get_current_user)
):
    surgery_service = SurgeryService(db)

    return surgery_service.get_surgeries()

# ==========================================
# اضافه عملية جراحية خاصة بالمريض
# ==========================================
@router_surger.post(
    "/patient/",
    status_code=201,
    summary="تسجيل عملية جراحية خاصة بالمريض"
)
def create_patient_surgery(
    data: PatientSurgeryCreate,
    db: Session = Depends(get_db),
    current_user: User = Depends(get_current_user)
):
    service = PatientSurgeryService(db)

    return service.create_patient_surgery(data)
# ==========================================
#البحث والفلترة في كتالوج العمليات الجراحيه
# ==========================================
@router_surger.get("/search", summary="البحث والفلترة في كتالوج العمليات الجراحية")
def search_surgeries_endpoint(
    search: str | None = None,
    department: str | None = None,
    is_active: bool | None = None,
    page: int = 1,
    page_size: int = 20,
    current_user = Depends(get_current_user),
    db: Session = Depends(get_db)
):
    return SurgeryService(db).search_surgeries(
        search=search,
        department=department,
        is_active=is_active,
        page=page,
        page_size=page_size
    )
# ==========================================
# عرض العمليات الجراحية الخاصة بالمريض
# ==========================================
@router_surger.get(
    "/patient/{medical_file_id}",
    response_model=list[PatientSurgeryListResponse],
    summary="عرض العمليات الجراحية الخاصة بالمريض"
)
def get_patient_surgeries(
    medical_file_id: int,
    db: Session = Depends(get_db),
    current_user: User = Depends(get_current_user)
):
    service = PatientSurgeryService(db)

    return service.get_patient_surgeries(medical_file_id)








# ==========================================
# جلب جميع مسببات الحساسية المسجلة في قاعدة البيانات
# ==========================================
allergies_router = APIRouter(
    prefix="/allergies",
    tags=[" جلب العمليات (Surgery)"]
)
@allergies_router.get("/", response_model=list[AllergyListResponse])
def get_allergies(
    db: Session = Depends(get_db),
    current_user: User = Depends(get_current_user)
):
    allergy_service = AllergyService(db)

    return allergy_service.get_allergies()
# ==========================================
# إضافة حساسية خاصة بالمريض
# ==========================================
@allergies_router.post(
    "/patient/",
    status_code=201,
    summary="إضافة حساسية خاصة بالمريض"
)
def create_patient_allergy(
    data: PatientAllergyCreate,
    db: Session = Depends(get_db),
    current_user: User = Depends(get_current_user)
):
    service = PatientAllergyService(db)

    return service.create_patient_allergy(data)
# ==========================================
# عرض الحساسيات الخاصة بالمريض
# ==========================================
@allergies_router.get(
    "/patient/{medical_file_id}",
    response_model=list[PatientAllergyListResponse],
    summary="عرض الحساسيات الخاصة بالمريض"
)
def get_patient_allergies(
    medical_file_id: int,
    db: Session = Depends(get_db),
    current_user: User = Depends(get_current_user)
):
    service = PatientAllergyService(db)

    return service.get_patient_allergies(medical_file_id)

# جلب درجات خطورة الحساسية لتعبئة القائمة المنسدلة
@allergies_router.get("/severity-options", response_model=list[str])
def get_allergy_severity_options(
    current_user: User = Depends(get_current_user)
):
    return [severity.value for severity in AllergySeverity]






# ==========================================
# جلب جميع الأمراض المزمنة المسجلة في قاعدة البيانات
# ==========================================
chronic_router = APIRouter(
    prefix="/chronic-diseases",
    tags=[" جلب العمليات (Surgery)"]
)
@chronic_router.get("/", response_model=list[ChronicDiseaseListResponse])
def get_chronic_diseases(
    db: Session = Depends(get_db),
    current_user: User = Depends(get_current_user)
):
    chronic_disease_service = ChronicDiseaseService(db)

    return chronic_disease_service.get_chronic_diseases()
# ==========================================
# إضافة مرض مزمن خاص بالمريض
# ==========================================
@chronic_router.post(
    "/patient/",
    status_code=201,
    summary="تسجيل مرض مزمن خاص بالمريض"
)
def create_patient_chronic_disease(
    data: PatientChronicDiseaseCreate,
    db: Session = Depends(get_db),
    current_user: User = Depends(get_current_user)
):

    service = PatientChronicDiseaseService(db)

    return service.create_patient_chronic_disease(data)
# ==========================================
# عرض الأمراض المزمنة الخاصة بالمريض
# ==========================================
@chronic_router.get(
    "/patient/{medical_file_id}",
    response_model=list[PatientChronicDiseaseListResponse],
    summary="عرض الأمراض المزمنة الخاصة بالمريض"
)
def get_patient_chronic_diseases(
    medical_file_id: int,
    db: Session = Depends(get_db),
    current_user: User = Depends(get_current_user)
):

    service = PatientChronicDiseaseService(db)

    return service.get_patient_chronic_diseases(medical_file_id)
# ==========================================
# جلب حالات المرض المزمن لتعبئة القائمة المنسدلة
# ==========================================
@chronic_router.get(
    "/status-options",
    response_model=list[str],
    summary="جلب حالات المرض المزمن"
)
def get_chronic_disease_status_options(
    current_user: User = Depends(get_current_user)
):
    return [item.value for item in ChronicDiseaseStatus]




medical_history_router = APIRouter(
    prefix="/medical-files",
    tags=["التاريخ المرضي"]
)
# ==========================================
# حفظ بيانات التاريخ المرضي للمريض
# ==========================================
@medical_history_router.put(
    "/{medical_file_id}/history",
    status_code=status.HTTP_200_OK,
    summary="حفظ بيانات التاريخ المرضي"
)
def save_medical_history(
    data: MedicalHistoryUpdate,
    medical_file_id: int = Path(..., ge=1),
    db: Session = Depends(get_db),
    current_user: User = Depends(get_current_user)
) -> dict[str, bool]:

    service = MedicalHistoryService(db)

    service.save_medical_history(
        medical_file_id=medical_file_id,
        data=data,
        current_user=current_user
    )

    return {"success": True}

















# ==============================================================================
# 1. إنشاء Router خاص بالزيارات الطبية
# ==============================================================================
visits_router = APIRouter(
    prefix="/visits",
    tags=["إدارة الزيارات الطبية"]
)
# ==============================================================================
# 2. إضافة زيارة طبية جديدة
# ==============================================================================
@visits_router.post(
    "/",
    response_model=VisitResponse,
    status_code=status.HTTP_201_CREATED,
    summary="إضافة زيارة طبية جديدة"
)
def create_visit(
    data: VisitCreate,
    db: Session = Depends(get_db),
    current_user: User = Depends(get_current_user)
):
    """
    إضافة زيارة طبية جديدة:
    1. استقبال بيانات الزيارة من واجهة WPF.
    2. استدعاء VisitService للتحقق من البيانات.
    3. حفظ الزيارة في جدول tbVisits.
    4. إرجاع بيانات الزيارة بعد الحفظ.
    """

    service = VisitService(db)

    return service.create_visit(data)



