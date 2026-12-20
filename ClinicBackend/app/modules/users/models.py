from datetime import datetime, date                                  # استيراد أنواع التاريخ والوقت
from typing import Optional, List                                    # استيراد الأنواع الاختيارية والقوائم
from sqlalchemy import (                                             # استيراد أنواع الأعمدة والقيود
    BigInteger,
    Boolean,
    Integer,
    String,
    DateTime,
    Date,
    ForeignKey,
    UniqueConstraint,
    func,
    Text,
)
from sqlalchemy.orm import Mapped, mapped_column, relationship       # استيراد أدوات ORM
from app.core.database import Base                                   # استيراد الكلاس الأساسي للموديلات



class Role(Base):                                                    # تعريف موديل الأدوار الوظيفية
    """جدول الأدوار الوظيفية مع عزل الأدوار حسب المنشأة."""
    __tablename__ = "tbRoles"                                        # اسم جدول الأدوار

    __table_args__ = (
        UniqueConstraint("FacilityId", "RoleName", name="uq_facility_role_name"), # منع تكرار اسم الدور في نفس المنشأة
    )

    RoleId: Mapped[int] = mapped_column(BigInteger, primary_key=True, autoincrement=True) # المعرف الأساسي للدور
    FacilityId: Mapped[int] = mapped_column(BigInteger, ForeignKey("Facilities.FacilityId"), nullable=False, index=True) # معرف المنشأة المالكة للدور
    RoleName: Mapped[str] = mapped_column(String(100), nullable=False) # اسم الدور الوظيفي
    RoleDescription: Mapped[Optional[str]] = mapped_column(String(255), nullable=True) # وصف الدور
    RoleStatus: Mapped[str] = mapped_column(String(50), default="Active") # حالة الدور
    RoleLevel: Mapped[Optional[int]] = mapped_column(Integer, nullable=True) # المستوى الإداري للدور
    RoleCreatedAt: Mapped[datetime] = mapped_column(DateTime, server_default=func.now()) # تاريخ إنشاء الدور

    facility: Mapped["Facility"] = relationship(
    "Facility",
    back_populates="roles"
)          # العلاقة مع المنشأة المالكة للدور
    role_permissions: Mapped[List["RolePermission"]] = relationship("RolePermission", back_populates="role", cascade="all, delete-orphan", passive_deletes=True) # الصلاحيات المرتبطة بالدور





class User(Base):                                                    # موديل المستخدم الموحد بدون RoleId أو FacilityId
    """جدول الهوية الموحدة للمستخدمين (يُدار الدور والمنشأة عبر جدول tbUserFacilities)"""
    __tablename__ = "Users"                                          # اسم الجدول في PostgreSQL

    UserId: Mapped[int] = mapped_column(BigInteger, primary_key=True, autoincrement=True) # المعرف الفريد للمستخدم
    UserFullName: Mapped[str] = mapped_column(String(100), nullable=False) # الاسم الكامل
    Username: Mapped[str] = mapped_column(String(50), unique=True, nullable=False, index=True) # اسم المستخدم الفريد
    gender: Mapped[str] = mapped_column(String(50), nullable=False)  # الجنس
    birth_date: Mapped[Optional[date]] = mapped_column(Date, nullable=True) # تاريخ الميلاد (اختياري)
    UserPhone: Mapped[Optional[str]] = mapped_column(String(20), nullable=True) # رقم الهاتف
    UserEmail: Mapped[Optional[str]] = mapped_column(String(100), unique=True, nullable=True) # البريد الإلكتروني
    Password: Mapped[str] = mapped_column(String(100), nullable=False) # كلمة المرور المشفرة
    UserStatus: Mapped[str] = mapped_column(String(50), default="Active") # حالة الحساب
    UserAddress: Mapped[Optional[str]] = mapped_column(String(255), nullable=True) # العنوان
    CreatedAt: Mapped[datetime] = mapped_column(DateTime, server_default=func.now()) # تاريخ الإنشاء

    employee: Mapped[Optional["Employee"]] = relationship(           # علاقة ملف الموظف
        "Employee",
        back_populates="user",
        uselist=False,
    )
    documents: Mapped[List["Document"]] = relationship(              # علاقة مستندات المستخدم
        "Document",
        foreign_keys="[Document.user_id]",
        back_populates="user",
        cascade="all, delete-orphan",
    )
    biometrics: Mapped[List["BiometricCredential"]] = relationship(  # علاقة البصمات البيومترية
        "BiometricCredential",
        back_populates="user",
        cascade="all, delete-orphan",
    )
    facility_memberships: Mapped[List["UserFacility"]] = relationship( # علاقة N:M مع جميع المنشآت والأدوار
        "UserFacility",
        back_populates="user",
        cascade="all, delete-orphan",
    )


class UserFacility(Base):                                            # جدول الربط الوسيط متعدد إلى متعدد
    """جدول عضويات المستخدمين في المنشآت الطبية مع تحديد الدور لكل منشأة"""
    __tablename__ = "tbUserFacilities"                               # اسم الجدول في قاعدة البيانات

    __table_args__ = (
        UniqueConstraint("user_id", "facility_id", name="uq_user_facility"), # منع تكرار العضوية لنفس المنشأة
    )

    user_facility_id: Mapped[int] = mapped_column(BigInteger, primary_key=True, autoincrement=True) # المعرف الأساسي
    user_id: Mapped[int] = mapped_column(BigInteger, ForeignKey("Users.UserId", ondelete="CASCADE"), nullable=False, index=True) # معرف المستخدم
    facility_id: Mapped[int] = mapped_column(BigInteger, ForeignKey("Facilities.FacilityId", ondelete="CASCADE"), nullable=False, index=True) # معرف المنشأة
    role_id: Mapped[int] = mapped_column(BigInteger, ForeignKey("tbRoles.RoleId"), nullable=False) # الدور داخل هذه المنشأة
    is_active: Mapped[bool] = mapped_column(Boolean, default=True, nullable=False) # حالة تفعيل العضوية
    is_default: Mapped[bool] = mapped_column(Boolean, default=False, nullable=False) # هل هي المنشأة الافتراضية
    joined_at: Mapped[datetime] = mapped_column(DateTime, server_default=func.now(), nullable=False) # تاريخ الانضمام

    user: Mapped["User"] = relationship("User", back_populates="facility_memberships") # علاقة المستخدم
    facility: Mapped["Facility"] = relationship("Facility", back_populates="user_memberships") # علاقة المنشأة
    role: Mapped["Role"] = relationship("Role")                      # علاقة الدور داخل المنشأة

    permissions: Mapped[List["UserFacilityPermission"]] = relationship(
    "UserFacilityPermission",
    back_populates="user_facility",
    cascade="all, delete-orphan",
    passive_deletes=True,)   
    # العضوية الواحدة يمكن أن تمتلك عدة إسنادات مناوبات
    employee_shifts: Mapped[List["EmployeeShift"]] = relationship(
        "EmployeeShift",
        back_populates="user_facility"
    )








class Document(Base):
    """
    جدول المستندات الموحد المربوط بالمستخدمين (Universal Documents)
    - يربط جميع أنواع الملفات (أشعة، تقارير، هويات، عقود، شهادات) بملف المستخدم مباشرة.
    """
    __tablename__ = "tbDocuments"

    document_id: Mapped[int] = mapped_column(BigInteger, primary_key=True, autoincrement=True)
    # المعرف الأساسي للمستند

    facility_id: Mapped[Optional[int]] = mapped_column(BigInteger, ForeignKey("Facilities.FacilityId"), nullable=True, index=True)
    # معرف المنشأة المالكة للمستند (مثل أشعة أو عقد عمل، ويقبل Null للمستندات الشخصية للمستخدم)

    user_id: Mapped[int] = mapped_column(BigInteger, ForeignKey("Users.UserId"), nullable=False, index=True)
    # معرف المستخدم صاحب المستند (سواء كان مريضاً، طبيباً، أو موظفاً)

    title: Mapped[str] = mapped_column(String(150), nullable=False)
    # اسم أو عنوان المستند (مثل: صورة الهوية، تقرير رنين مغناطيسي، شهادة مزاولة المهنة)

    document_type: Mapped[str] = mapped_column(String(50), nullable=False)
    # تصنيف نوع المستند (مثل: MedicalReport تقرير طبي، XRay أشعة، Contract عقد، Identity هوية)

    file_url: Mapped[str] = mapped_column(String(255), nullable=False)
    # مسار أو رابط حفظ الملف على السيرفر لتنزيله وعرضه

    file_mime_type: Mapped[Optional[str]] = mapped_column(String(50), nullable=True)
    # صيغة وامتداد الملف البرمجي (مثل: application/pdf، image/jpeg، image/png)

    file_size_kb: Mapped[Optional[int]] = mapped_column(Integer, nullable=True)
    # حجم الملف بالكيلوبايت

    visit_id: Mapped[Optional[int]] = mapped_column(BigInteger, ForeignKey("tbVisits.visit_id"), nullable=True, index=True)
    # معرف الزيارة الطبية إن كان المستند مرتبطاً بكشف طبي محدد (مثل أشعة أثناء زيارة)

    description: Mapped[Optional[str]] = mapped_column(Text, nullable=True)
    # شرح أو ملاحظات إضافية حول محتوى الملف

    uploaded_at: Mapped[datetime] = mapped_column(DateTime, server_default=func.now())
    # تاريخ ووقت رفع الملف في النظام

    # 1. علاقة المستند مع صاحبه (المريض/الطبيب)
    user: Mapped["User"] = relationship(
        "User", foreign_keys=[user_id], back_populates="documents"
    )