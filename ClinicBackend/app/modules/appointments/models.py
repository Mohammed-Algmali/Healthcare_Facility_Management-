# appointments/models.py
from datetime import datetime
from typing import Optional
from sqlalchemy import (
    BigInteger,
    String,
    DateTime,
    ForeignKey,
    func,
)
from sqlalchemy.orm import Mapped, mapped_column, relationship
from app.core.database import Base


from pydantic import BaseModel
from app.modules.appointments.enums import AppointmentStatus

from decimal import Decimal
from sqlalchemy import Numeric

class Appointment(Base):
    """
    جدول مواعيد وحجوزات المرضى مع الأطباء
    """
    __tablename__ = "tbAppointments"

    appointment_id: Mapped[int] = mapped_column(BigInteger, primary_key=True, autoincrement=True)
    # المعرف الأساسي للموعد المحجوز

    medical_file_id: Mapped[int] = mapped_column(BigInteger, ForeignKey("tbMedicalFiles.medical_file_id"), nullable=False, index=True)
    # معرف الملف الطبي للمريض صاحب الحجز

    appointment_fee: Mapped[Decimal] = mapped_column(Numeric(10, 2), nullable=False)

    Employee_id: Mapped[int] = mapped_column(BigInteger, ForeignKey("tbEmployees.EmployeeId"), nullable=False, index=True)
    # معرف الطبيب المحجوز عنده الموعد

    appointment_datetime: Mapped[datetime] = mapped_column(DateTime, nullable=False, index=True)
    # تاريخ ووقت الموعد المحجوز بالساعة والدقيقة

        # يبدأ الموعد بحالة معلّق حتى يتم تأكيد الحجز
    appointment_status: Mapped[str] = mapped_column(
        String(50),
        default=AppointmentStatus.PENDING.value
    )
    # حالة الموعد: مجدول (Scheduled)، مكتمل وحضر (Completed)، ملغي (Cancelled)، أو لم يحضر (No-Show)

    notes: Mapped[Optional[str]] = mapped_column(String(255), nullable=True)
    # سبب الحجز أو ملاحظات موظف الاستقبال والمريض

    create_at: Mapped[datetime] = mapped_column(DateTime, server_default=func.now())
    # تاريخ ووقت إجراء الحجز في النظام


class AppointmentCreateResponse(BaseModel):
    # رقم الموعد الذي أنشأته قاعدة البيانات
    appointment_id: int

    # حالة الموعد المحفوظة، مثل pending
    appointment_status: AppointmentStatus

    # قراءة الحقول مباشرة من كائن Appointment
    model_config = {"from_attributes": True}