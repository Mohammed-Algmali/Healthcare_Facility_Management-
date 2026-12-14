# facilities/schemas.py
from datetime import datetime
from typing import Optional
from pydantic import Field

from app.core.BaseSchema import BaseSchema, BaseResponseSchema, PagedResponse
from app.core.Validators import ClinicValidators
from app.modules.users.schemas import FacilityManagerCreate


# ==============================================================================
# 1. بيانات المنشأة الأساسية (مع قواعد التحقق المركزية)
# ==============================================================================
class FacilityBase(BaseSchema):
    """البيانات الأساسية للمنشأة الطبية مع تحققات النصوص والأرقام الموحدة."""

    FacilityName: ClinicValidators.required_text(2, 100, "اسم المنشأة")
    FacilityType: ClinicValidators.optional_text(max_len=50, min_len=2, field_name="نوع المنشأة") = None
    FacilityPhone: ClinicValidators.phone(
        required=False,
        min_len=6,
        max_len=20,
        starts_with=None,
        allow_plus=True,
        field_name="هاتف المنشأة",
    ) = None
    FacilityEmail: ClinicValidators.email(required=False, max_len=100, field_name="البريد الإلكتروني للمنشأة") = None
    FacilityCountry: ClinicValidators.optional_text(max_len=50, min_len=2, field_name="الدولة") = "اليمن"
    FacilityCity: ClinicValidators.optional_text(max_len=50, min_len=2, field_name="المدينة") = None
    FacilityAddress: ClinicValidators.optional_text(max_len=255, min_len=3, field_name="العنوان") = None
    FacilityLicenseNumber: ClinicValidators.optional_text(max_len=50, min_len=2, field_name="رقم الترخيص") = None
    FacilityCode: ClinicValidators.optional_text(max_len=50, min_len=2, field_name="كود المنشأة") = None
    FacilityWebSite: ClinicValidators.website(required=False, max_len=100, field_name="الموقع الإلكتروني") = None
    LicenseExpiryDate: Optional[datetime] = None
    LicenseIssueDate: Optional[datetime] = None


class FacilityCreate(FacilityBase):
    """نموذج إنشاء المنشأة الطبية."""
    pass


# ==============================================================================
# 2. النموذج الموحد للتسجيل المشترك (Nested Request)
# ==============================================================================
class FacilityRegisterRequest(BaseSchema):
    """يجمع بيانات المدير وبيانات المنشأة في طلب واحد."""
    Manager: FacilityManagerCreate
    Facility: FacilityCreate


# ==============================================================================
# 3. نماذج التعديل (Update)
# ==============================================================================
class FacilityUpdateRequest(FacilityBase):
    """نموذج تحديث بيانات المنشأة (يدعم التعديل الكامل أو الجزئي)."""
    FacilityName: ClinicValidators.optional_text(max_len=100, min_len=2, field_name="اسم المنشأة") = None
    FacilityStatus: str = "Active"

# ==============================================================================
# 4. نماذج الاستجابة (Responses)
# ==============================================================================
class FacilityRegisterResponse(BaseResponseSchema):
    """البيانات المعادة بعد تسجيل منشأة جديدة مع مديرها."""
    FacilityId: int
    FacilityName: str
    FacilityPhone: Optional[str] = None
    ManagerFullName: str
    FacilityCode: Optional[str] = None
    FacilityStatus: str


class FacilityResponse(BaseResponseSchema):
    """نموذج تفاصيل المنشأة الكاملة للعرض والتعديل."""
    FacilityId: int
    FacilityName: str
    FacilityType: Optional[str] = None
    FacilityPhone: Optional[str] = None
    FacilityEmail: Optional[str] = None
    FacilityCountry: Optional[str] = "اليمن"
    FacilityCity: Optional[str] = None
    FacilityAddress: Optional[str] = None
    FacilityLicenseNumber: Optional[str] = None
    FacilityCode: Optional[str] = None
    FacilityWebSite: Optional[str] = None
    LicenseExpiryDate: Optional[datetime] = None
    LicenseIssueDate: Optional[datetime] = None
    FacilityStatus: str = "Active"
    CreatedAt: Optional[datetime] = Field(None, validation_alias="FacilityCreatedAt")


class FacilityListItemResponse(BaseResponseSchema):
    """نموذج عرض صف المنشأة في الجدول الرئيسي."""
    FacilityId: int
    FacilityName: str
    FacilityCode: Optional[str] = None
    ManagerFullName: str
    FacilityCity: Optional[str] = None
    FacilityAddress: Optional[str] = None
    FacilityStatus: str


class FacilityPagedResponse(PagedResponse[FacilityResponse]):
    """نموذج استجابة البحث والترقيم للمنشآت."""
    pass
