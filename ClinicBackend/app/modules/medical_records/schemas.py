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
# 1. مخطط إضافة زيارة طبية جديدة (VisitCreate - Request Body)
# ==============================================================================
class VisitCreate(BaseModel):
    """
    البيانات التي يتم إرسالها من واجهة إضافة زيارة طبية في WPF
    """

    appointment_id: Optional[int] = None   # رقم الموعد إذا كانت الزيارة مرتبطة بموعد مسبق
    medical_file_id: int                   # رقم الملف الطبي للمريض
    Employee_id: int                       # رقم الطبيب المسؤول عن الزيارة
    visit_type: str = "Consultation"        # نوع الزيارة (Consultation / Follow-up / Emergency)


# ==============================================================================
# 2. مخطط الاستجابة بعد إضافة زيارة طبية (VisitResponse)
# ==============================================================================
class VisitResponse(BaseModel):
    """
    البيانات التي يتم إرجاعها إلى الواجهة بعد نجاح إضافة الزيارة
    """

    visit_id: int                           # رقم الزيارة الذي تم إنشاؤه
    appointment_id: Optional[int] = None    # رقم الموعد المرتبط بالزيارة
    medical_file_id: int                    # رقم الملف الطبي للمريض
    Employee_id: int                        # رقم الطبيب المسؤول عن الزيارة
    visit_checkintime: datetime             # تاريخ ووقت حضور المريض
    visit_checkouttime: Optional[datetime] = None  # تاريخ ووقت انتهاء الزيارة
    visit_type: str                         # نوع الزيارة
    visit_status: str                       # حالة الزيارة
    created_at: datetime                    # تاريخ إنشاء الزيارة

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

