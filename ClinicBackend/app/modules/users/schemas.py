from datetime import datetime, date
from typing import Optional, Literal
from pydantic import Field, field_validator, model_validator

from app.core.BaseSchema import BaseSchema, BaseResponseSchema
from app.core.Validators import ClinicValidators
from app.modules.medical_records.Enums import (
    BloodGroup,
    SmokingStatus,
    MedicalFileStatus,
)


from datetime import datetime
from typing import Optional, Literal

from pydantic import Field, field_validator

from app.core.BaseSchema import BaseSchema, BaseResponseSchema
from app.core.Validators import ClinicValidators


# ==============================================================================
# 1. مخطط إسناد صلاحية واحدة إلى دور
# ==============================================================================

class RolePermissionCreate(BaseSchema):
    """
    بيانات إسناد صلاحية واحدة إلى دور.

    PermissionId:
        معرف الصلاحية في tbPermissions.

    DataScope:
        نطاق البيانات الخاص بصلاحيات ACTION.
        يكون null بالنسبة إلى PAGE و FIELD.
    """

    PermissionId: int = Field(
        ...,
        gt=0,
        description="المعرف الفريد للصلاحية"
    )

    DataScope: Optional[Literal["ALL", "ASSIGNED"]] = Field(
        default=None,
        description="نطاق البيانات المسموح به"
    )


# ==============================================================================
# 2. مخطط أساسي مشترك للأدوار
# ==============================================================================

class RoleBase(BaseSchema):

    RoleName: ClinicValidators.required_text(
        2,
        100,
        "اسم الدور"
    )

    RoleDescription: ClinicValidators.optional_text(
        max_len=255,
        field_name="وصف الدور"
    ) = None

    RoleLevel: ClinicValidators.int_range(
        1,
        10,
        required=False,
        field_name="مستوى الدور"
    ) = 1


# ==============================================================================
# 3. مخطط إنشاء دور جديد
# ==============================================================================

class RoleCreate(RoleBase):
    """
    إنشاء دور جديد مع الصلاحيات المحددة له.
    """

    RolePermissions: list[RolePermissionCreate] = Field(
        default_factory=list,
        description="الصلاحيات التي سيتم إسنادها إلى الدور"
    )

    @field_validator("RolePermissions")
    @classmethod
    def validate_unique_permissions(
        cls,
        permissions: list[RolePermissionCreate]
    ):
        """منع تكرار الصلاحية نفسها."""

        permission_ids = [
            permission.PermissionId
            for permission in permissions
        ]

        if len(permission_ids) != len(set(permission_ids)):
            raise ValueError(
                "لا يمكن إسناد الصلاحية نفسها إلى الدور أكثر من مرة."
            )

        return permissions


# ==============================================================================
# 4. مخطط تحديث دور موجود
# ==============================================================================

class RoleUpdate(BaseSchema):
    """
    تحديث بيانات دور موجود وصلاحياته.

    RolePermissions:
        None:
            عدم تغيير الإسنادات الحالية.

        []:
            إلغاء جميع إسنادات الصلاحيات.

        قائمة تحتوي على صلاحيات:
            استبدال الإسنادات الحالية بالقائمة الجديدة.
    """

    RoleName: ClinicValidators.optional_text(
        max_len=100,
        min_len=2,
        field_name="اسم الدور"
    ) = None

    RoleDescription: ClinicValidators.optional_text(
        max_len=255,
        field_name="وصف الدور"
    ) = None

    RoleStatus: ClinicValidators.optional_text(
        max_len=50,
        field_name="حالة الدور"
    ) = None

    RoleLevel: ClinicValidators.int_range(
        1,
        10,
        required=False,
        field_name="مستوى الدور"
    ) = None

    # None تعني عدم تغيير الصلاحيات الحالية.
    # [] تعني إزالة جميع الصلاحيات المسندة.
    RolePermissions: Optional[list[RolePermissionCreate]] = Field(
        default=None,
        description="الصلاحيات الجديدة للدور عند الرغبة في تحديثها"
    )

    @field_validator("RolePermissions")
    @classmethod
    def validate_unique_permissions(
        cls,
        permissions: Optional[list[RolePermissionCreate]]
    ):
        """منع تكرار معرف الصلاحية في طلب التحديث."""

        if permissions is None:
            return None

        permission_ids = [
            permission.PermissionId
            for permission in permissions
        ]

        if len(permission_ids) != len(set(permission_ids)):
            raise ValueError(
                "لا يمكن إسناد الصلاحية نفسها إلى الدور أكثر من مرة."
            )

        return permissions


# ==============================================================================
# 5. مخطط بيانات الصلاحية عند عرض تفاصيل الدور
# ==============================================================================

class RolePermissionResponse(BaseResponseSchema):
    """
    بيانات الصلاحية المسندة إلى الدور عند جلب تفاصيله.
    """

    PermissionId: int

    DataScope: Optional[Literal["ALL", "ASSIGNED"]] = None


# ==============================================================================
# 6. مخطط استجابة الأدوار
# ==============================================================================

class RoleResponse(BaseResponseSchema):
    """
    البيانات الأساسية للدور، وتستخدم في قائمة الأدوار.
    """

    RoleId: int
    FacilityId: int

    RoleName: str

    RoleDescription: Optional[str] = None

    RoleLevel: Optional[int] = None

    RoleStatus: str = "Active"

    RoleCreatedAt: datetime


# ==============================================================================
# 7. مخطط استجابة تفاصيل الدور مع صلاحياته
# ==============================================================================

class RoleDetailResponse(RoleResponse):
    """
    بيانات الدور كاملة مع الصلاحيات المسندة إليه.

    يستخدم عند فتح نافذة تعديل الدور
    لتحديد الصلاحيات الحالية وإظهار نطاقاتها.
    """

    RolePermissions: list[RolePermissionResponse] = Field(
        default_factory=list
    )






# ==============================================================================
# 2. مخططات المستخدمين (Users)
# ==============================================================================

class UserFieldsBase(BaseSchema):
    """الحقول الأساسية المشتركة للمستخدم بدون RoleId."""
    UserFullName: ClinicValidators.required_text(3, 100, "الاسم الكامل")
    Username: ClinicValidators.username(True, 4, 50, "اسم المستخدم")
    UserEmail: ClinicValidators.email(required=True, max_len=100, field_name="البريد الإلكتروني")
    UserPhone: ClinicValidators.phone(
        required=True,
        min_len=9,
        max_len=9,
        starts_with="7",
        field_name="رقم الهاتف",
    )
    gender: str = "Male"
    birth_date: Optional[date] = None
    UserAddress: ClinicValidators.optional_text(max_len=255, min_len=2, field_name="العنوان") = None

    @field_validator("gender", mode="before")
    @classmethod
    def _default_gender_if_empty(cls, value):
        if value is None or (isinstance(value, str) and not value.strip()):
            return "Male"
        return value

    @field_validator("birth_date", mode="before")
    @classmethod
    def _empty_birth_date_to_none(cls, value):
        if isinstance(value, str) and not value.strip():
            return None
        return value


class UserBase(UserFieldsBase):
    RoleId: ClinicValidators.positive_id(field_name="رقم الدور")


class FacilityManagerCreate(UserFieldsBase):
    """بيانات مدير العيادة عند تسجيل منشأة جديدة (يُعيَّن الدور 2 تلقائياً من الخادم)."""
    Password: ClinicValidators.password(field_name="كلمة المرور")


class ManagerCreate(UserBase):
    Password: ClinicValidators.password(field_name="كلمة المرور")



#\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\


class EmployeeUserCreate(UserBase):
    """مخطط التحقق من بيانات حساب الموظف الأساسية عند الإنشاء."""
    Password: ClinicValidators.password(field_name="كلمة المرور")
    FacilityId: ClinicValidators.positive_id(required=False, field_name="رقم المنشأة") = None
    gender: Literal["Male", "Female"] = "Male"

    @field_validator("birth_date")
    @classmethod
    def _validate_employee_birth_date(cls, value: Optional[date]) -> Optional[date]:
        """التحقق من أن تاريخ الميلاد في الماضي وأن عمر الموظف 18 سنة على الأقل."""
        if value is None:
            return None
        today = date.today()
        if value >= today:
            raise ValueError("تاريخ الميلاد يجب أن يكون في الماضي.")
        age = today.year - value.year - ((today.month, today.day) < (value.month, value.day))
        if age < 18:
            raise ValueError("عمر الموظف يجب ألا يقل عن 18 سنة.")
        return value



class EmployeeUserUpdate(UserBase):
    UserStatus: Optional[str] = None


class UserResponse(BaseResponseSchema):
    UserId: int
    RoleId: int
    UserFullName: str
    Username: str
    UserEmail: Optional[str] = None
    UserPhone: Optional[str] = None
    gender: str = "Male"
    birth_date: Optional[date] = None
    UserAddress: Optional[str] = None
    CreatedAt: datetime

































# ==============================================================================
# 3. مخططات المرضى (Patients)
# ==============================================================================

class PatientCreate(UserBase):
    Password: ClinicValidators.password(field_name="كلمة المرور")
    emergency_content_phone: ClinicValidators.phone(
        required=False,
        min_len=6,
        max_len=20,
        starts_with=None,
        allow_plus=True,
        field_name="رقم هاتف الطوارئ",
    ) = None
    status: Literal["Active", "Inactive"] = "Active"


class PatientListResponse(BaseResponseSchema):
    """البيانات التي يعيدها السيرفر عند عرض المرضى المسجلين في العيادة الحالية"""
    UserId: int
    UserFullName: str
    medical_file_id: int
    emergency_content_phone: Optional[str] = None
    record_num: str
    UserPhone: Optional[str] = None
    birth_date: Optional[date] = None
    gender: str
    status: str


class PatientUserUpdate(UserBase):
    """بيانات المستخدم الأساسية للمريض عند التعديل"""
    pass


class PatientMedicalFileUpdate(BaseSchema):
    """بيانات الملف الطبي للمريض عند التعديل"""
    emergency_content_phone: ClinicValidators.phone(
        required=False,
        min_len=6,
        max_len=20,
        starts_with=None,
        allow_plus=True,
        field_name="رقم هاتف الطوارئ",
    ) = None
    status: Literal["Active", "Inactive"] = "Active"


class PatientUpdateRequest(BaseSchema):
    """تجميع بيانات الجدولين (المستخدم + الملف الطبي) في طلب واحد"""
    User: PatientUserUpdate
    MedicalFile: PatientMedicalFileUpdate


class PatientDetailResponse(BaseResponseSchema):
    """الاستجابة الكاملة لتفاصيل الملف الطبي للمريض"""
    UserId: int
    RoleId: int
    FacilityId: Optional[int] = None
    UserFullName: str
    Username: str
    UserEmail: Optional[str] = None
    UserPhone: Optional[str] = None
    gender: str = "Male"
    birth_date: Optional[date] = None
    UserAddress: Optional[str] = None
    medical_file_id: int
    record_num: str
    emergency_content_phone: Optional[str] = None
    status: MedicalFileStatus
    groub_blood: Optional[str] = None
    smoking_status: Optional[str] = None
    blood_groups: list[str] = Field(
        default_factory=lambda: [item.value for item in BloodGroup]
    )
    smoking_statuses: list[str] = Field(
        default_factory=lambda: [item.value for item in SmokingStatus]
    )
    medical_file_statuses: list[str] = Field(
        default_factory=lambda: [item.value for item in MedicalFileStatus]
    )


# ==============================================================================
# 4. مخطط تغيير كلمة المرور (Reset Password)
# ==============================================================================

class ResetPasswordRequest(BaseSchema):
    """نموذج التحقق الخاص بطلب إعادة تعيين كلمة المرور لحساب مستخدم"""
    NewPassword: ClinicValidators.password(field_name="كلمة المرور الجديدة")
    ConfirmPassword: ClinicValidators.password(field_name="تأكيد كلمة المرور الجديدة")

    @model_validator(mode="after")
    def passwords_match(self):
        """التحقق التلقائي من تطابق كلمتي المرور قبل وصول الطلب إلى الخدمة"""
        if self.NewPassword != self.ConfirmPassword:
            raise ValueError("كلمتا المرور غير متطابقتين.")
        return self


# ==============================================================================
# 5. مخططات واجهة إدارة المستخدمين الموحدة
# ==============================================================================

class UserAdminUpdate(BaseSchema):
    """مخطط تعديل بيانات المستخدم من شاشة إدارة المستخدمين الموحدة"""
    RoleId: ClinicValidators.positive_id(required=False, field_name="رقم الدور") = None
    FacilityId: ClinicValidators.positive_id(required=False, field_name="رقم المنشأة") = None
    UserFullName: ClinicValidators.optional_text(max_len=100, min_len=3, field_name="الاسم الكامل") = None
    Username: ClinicValidators.username(required=False, min_len=4, max_len=50, field_name="اسم المستخدم") = None
    UserEmail: ClinicValidators.email(required=False, max_len=100, field_name="البريد الإلكتروني") = None
    UserPhone: ClinicValidators.phone(
        required=False,
        min_len=9,
        max_len=9,
        starts_with="7",
        field_name="رقم الهاتف",
    ) = None
    gender: ClinicValidators.optional_text(max_len=50, field_name="الجنس") = None
    birth_date: Optional[date] = None
    UserAddress: ClinicValidators.optional_text(max_len=255, min_len=2, field_name="العنوان") = None
    UserStatus: ClinicValidators.optional_text(max_len=50, field_name="حالة الحساب") = None

    @field_validator("birth_date", mode="before")
    @classmethod
    def _empty_birth_date_to_none(cls, value):
        if isinstance(value, str) and not value.strip():
            return None
        return value


class UserManagementResponse(BaseResponseSchema):
    """مخطط استجابة عرض المستخدمين في الجدول مع اسم المنشأة واسم الصلاحية"""
    UserId: int
    FacilityId: Optional[int] = None
    FacilityName: Optional[str] = None
    RoleId: int
    RoleName: Optional[str] = None
    UserFullName: str
    Username: str
    UserEmail: Optional[str] = None
    UserPhone: Optional[str] = None
    gender: Optional[str] = "Male"
    birth_date: Optional[date] = None
    UserAddress: Optional[str] = None
    UserStatus: Optional[str] = "Active"
    CreatedAt: Optional[datetime] = None
