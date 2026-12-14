# facilities/models.py
from datetime import datetime
from typing import Optional, List
from sqlalchemy import BigInteger, Integer, String, Text, DateTime, ForeignKey, func
from sqlalchemy.orm import Mapped, mapped_column, relationship
from app.core.database import Base


class Facility(Base):
    """
    جدول المنشآت الطبية (المستشفيات، المراكز الطبية، المجمعات العيادية).
    - يمثل الكيان الرئيسي الذي يسجله مالك المنشأة (User).
    - ترتبط به الاشتراكات (Subscriptions) والفروع التابعة له (Branches).
    """
    __tablename__ = "Facilities"

    FacilityId: Mapped[int] = mapped_column(BigInteger, primary_key=True, autoincrement=True)
    FacilityName: Mapped[str] = mapped_column(String(100), nullable=False)
    FacilityType: Mapped[str] = mapped_column(String(50), nullable=False)
    FacilityLicenseNumber: Mapped[Optional[str]] = mapped_column(String(50), nullable=True)
    LicenseIssueDate: Mapped[Optional[datetime]] = mapped_column(DateTime, nullable=True)
    LicenseExpiryDate: Mapped[Optional[datetime]] = mapped_column(DateTime, nullable=True)
    FacilityStatus: Mapped[str] = mapped_column(String(50), default="Active")
    FacilityCode: Mapped[Optional[str]] = mapped_column(String(50), nullable=True)
    FacilityCreatedAt: Mapped[datetime] = mapped_column(DateTime, server_default=func.now())
    FacilityCountry: Mapped[Optional[str]] = mapped_column(String(50), nullable=True)
    FacilityCity: Mapped[Optional[str]] = mapped_column(String(50), nullable=True)
    FacilityAddress: Mapped[Optional[str]] = mapped_column(String(255), nullable=True)
    FacilityPhone: Mapped[Optional[str]] = mapped_column(String(20), nullable=True)
    FacilityEmail: Mapped[Optional[str]] = mapped_column(String(100), nullable=True)
    FacilityWebSite: Mapped[Optional[str]] = mapped_column(String(100), nullable=True)

    # -------------------------------------------------------------
    # العلاقة الأساسية (1 إلى N): المنشأة تمتلك عدة مستخدمين
    # -------------------------------------------------------------
    user_memberships: Mapped[List["UserFacility"]] = relationship("UserFacility", back_populates="facility", cascade="all, delete-orphan") # أعضاء المنشأة

    # 2. [العلاقة المصححة]: علاقة المنشأة بالورديات (1 إلى N)
    # -------------------------------------------------------------
    shifts: Mapped[List["Shift"]] = relationship(
        "Shift", 
        back_populates="facility",
        cascade="all, delete-orphan"
    )

    # العلاقة مع الأدوار الوظيفية (1 إلى N)
    roles: Mapped[List["Role"]] = relationship(
        "Role",
        back_populates="facility"
    )
