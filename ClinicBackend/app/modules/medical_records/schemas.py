from datetime import datetime, date
from typing import Optional, Literal
from pydantic import BaseModel,Field
from app.modules.medical_records.Enums import (
    AllergySeverity,
    BloodGroup,
    MedicalFileStatus,
    SmokingStatus,
    ChronicDiseaseStatus
)





# ==========================================
#البيانات التي يعيدها السيرفر عند عرض العمليات
#الجراحية المسجلة في النظام.
# ==========================================
class SurgeryListResponse(BaseModel):
    """
    البيانات التي يعيدها السيرفر عند عرض العمليات
    الجراحية المسجلة في النظام.
    """

    surgery_catalog_id: int
    surgery_code: str
    surgery_name: str
    description: str | None = None
    is_active: bool

    class Config:
        from_attributes = True
# ==========================================
# تسجيل عملية جراحية خاصة بالمريض
# ==========================================
class PatientSurgeryCreate(BaseModel):

    medical_file_id: int
    surgery_catalog_id: int
    surgery_date: date
    hospital_name: Optional[str] = None
    surgeon_name: Optional[str] = None
    indication: Optional[str] = None
    complications: Optional[str] = None
    notes: Optional[str] = None
# ==========================================
# عرض العمليات الجراحية الخاصة بالمريض
# ==========================================
class PatientSurgeryListResponse(BaseModel):

    id: int
    medical_file_id: int
    surgery_catalog_id: int
    surgery_name: str
    surgery_date: date
    hospital_name: Optional[str] = None
    surgeon_name: Optional[str] = None
    indication: Optional[str] = None
    complications: Optional[str] = None
    notes: Optional[str] = None
    created_at: datetime

    class Config:
        from_attributes = True





# ==========================================
# عرض جميع مسببات الحساسية المسجلة في النظام
# ==========================================
class AllergyListResponse(BaseModel):

    allergy_catalog_id: int
    allergy_code: str
    allergen_name: str
    category: str
    description: str | None = None
    is_active: bool

    class Config:
        from_attributes = True
# ==========================================
# إضافة حساسية خاصة بالمريض
# ==========================================
class PatientAllergyCreate(BaseModel):

    medical_file_id: int
    allergy_catalog_id: int
        # درجة شدة الحساسية المختارة من الواجهة
    severity: AllergySeverity
    reaction: Optional[str] = None
    diagnosed_date: Optional[date] = None
    notes: Optional[str] = None
# ==========================================
# عرض الحساسيات الخاصة بالمريض
# ==========================================
class PatientAllergyListResponse(BaseModel):

    id: int
    medical_file_id: int
    allergy_catalog_id: int
    allergen_name: str
    severity: str
    reaction: Optional[str] = None
    diagnosed_date: Optional[date] = None
    notes: Optional[str] = None
    created_at: datetime

    class Config:
        from_attributes = True






# ==========================================
# عرض جميع الأمراض المزمنة المسجلة في النظام
# ==========================================
class ChronicDiseaseListResponse(BaseModel):

    disease_catalog_id: int
    disease_code: str
    disease_name: str
    system_category: str | None = None
    description: str | None = None
    is_active: bool

    class Config:
        from_attributes = True
# ==========================================
#إضافة مرض مزمن لمريض محدد    
# ==========================================
class PatientChronicDiseaseCreate(BaseModel):
    medical_file_id: int
    disease_catalog_id: int
    diagnosed_date: Optional[date] = None
    status: str = "Active"
    # الحالة المختارة للمرض المزمن
    status: ChronicDiseaseStatus
    current_treatment: Optional[str] = None
    notes: Optional[str] = None
# ==========================================
# عرض الامراض المزمنه للمريض المحدد 
# ==========================================
class PatientChronicDiseaseListResponse(BaseModel):
    id: int
    medical_file_id: int
    disease_catalog_id: int
    disease_name: str
    diagnosed_date: Optional[date] = None
    status: str
    current_treatment: Optional[str] = None
    notes: Optional[str] = None
    created_at: datetime

    class Config:
        from_attributes = True






# ==============================================================================
# لاضافه فصيله الدم و حاله التدخين و الملاحات في الملف الطبي الخاص بالمريض
# ==============================================================================
class MedicalHistoryUpdate(BaseModel):
    # فصيلة الدم، واسم الحقل مطابق للعمود الموجود في قاعدة البيانات
    groub_blood: Optional[BloodGroup] = None

    # حالة التدخين: مدخن أو غير مدخن
    smoking_status: Optional[SmokingStatus] = None

    # حالة الملف الطبي: نشط أو مؤرشف
    status: Optional[MedicalFileStatus] = None

    # ملاحظات طبية عامة للمريض
    notes: Optional[str] = Field(default=None, max_length=255)





















# ==============================================================================
# 2. مخطط الاستجابة بعد إضافة زيارة طبية (VisitResponse)
# ==============================================================================
class VisitResponse(BaseModel):
    visit_id: int
    appointment_id: Optional[int] = None
    medical_file_id: int
    Employee_id: int
    visit_checkintime: Optional[datetime] = None
    visit_checkouttime: Optional[datetime] = None
    visit_type: str
    visit_status: str
    created_at: datetime

    class Config:
        from_attributes = True


class VisitCheckInResponse(BaseModel):
    appointment_id: int


from decimal import Decimal  # يوضع أعلى الملف


class VisitListItemResponse(VisitResponse):
    patient_id: int
    patient_name: str
    record_num: str
    doctor_name: str
    appointment_datetime: datetime
    appointment_fee: Decimal

class VisitStartResponse(BaseModel):
    visit_id: int





from app.modules.medical_records.Enums import DiagnosisType, DiagnosisStatus
# ==========================================
# عرض التشخيصات المسجلة في كتالوج النظام
# ==========================================
class DiagnosisListResponse(BaseModel):
    """بيانات التشخيص التي تظهر عند تحميل قائمة التشخيصات."""

    # نستخدم هذا الرقم عند ربط التشخيص بزيارة المريض.
    diagnosis_catalog_id: int

    # الكود والاسم المعروضان للتعرّف على التشخيص.
    diagnosis_code: str
    diagnosis_name: str

    # التصنيف والوصف اختياريان حسب المودل الموجود في المشروع.
    category: Optional[str] = None
    description: Optional[str] = None

    # يبيّن ما إذا كان التشخيص مفعّلًا في الكتالوج.
    is_active: bool


    # يسمح بقراءة البيانات مباشرة من كائن DiagnosisCatalog.
    class Config:
        from_attributes = True



# ==========================================
# بيانات تسجيل تشخيص أثناء الكشف على المريض
# ==========================================
class PatientDiagnosisCreate(BaseModel):
    """البيانات التي ترسلها شاشة الكشف عند إضافة تشخيص للزيارة."""

    # رقم الزيارة المفتوحة عند الطبيب.
    visit_id: int = Field(gt=0)

    # رقم التشخيص المختار من الكتالوج.
    diagnosis_catalog_id: int = Field(gt=0)

    # نوع التشخيص. القيمة الافتراضية «أولي» كما في جدول المشروع.
    diagnosis_type: DiagnosisType = DiagnosisType.PRELIMINARY

    # حالة التشخيص. القيمة الافتراضية «نشط» كما في جدول المشروع.
    status: DiagnosisStatus = DiagnosisStatus.ACTIVE

    # ملاحظات الطبيب على هذا التشخيص تحديدًا.
    notes: Optional[str] = None


# ==========================================
# بيانات تشخيص مسجّل للمريض أثناء الزيارة
# ==========================================
class PatientDiagnosisListResponse(BaseModel):
    """البيانات التي تحتاجها الواجهة لعرض التشخيص المحفوظ ضمن الزيارة."""

    # رقم سجل التشخيص ورقم الزيارة التي أُضيف إليها.
    id: int
    visit_id: int

    # رقم التشخيص في الكتالوج، واسمه الذي سيظهر للطبيب في الجدول.
    diagnosis_catalog_id: int
    diagnosis_name: str

    # النوع والحالة اللذان اختارهما الطبيب عند الإضافة.
    diagnosis_type: DiagnosisType
    status: DiagnosisStatus

    # بيانات التسجيل والملاحظات الخاصة بهذا التشخيص.
    diagnosis_date: date
    doctor_name: Optional[str] = None
    notes: Optional[str] = None
    created_at: datetime

    class Config:
        from_attributes = True