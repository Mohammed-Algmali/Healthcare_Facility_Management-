# human_resources/models.py
from datetime import date, datetime, time
from decimal import Decimal
from typing import Optional, List
from sqlalchemy import (
    BigInteger,
    Integer,
    String,
    Text,
    DateTime,
    Date,
    Time,
    Boolean,
    Numeric,
    ForeignKey,
    func,
)
from sqlalchemy.orm import Mapped, mapped_column, relationship
from app.core.database import Base




# ==============================================================================
# 2. جدول الورديات (tbShifts)
# ==============================================================================
class Shift(Base):
    """
    جدول قوالب فترات الدوام والورديات اليومية
    """
    __tablename__ = "tbShifts"

    ShiftId: Mapped[int] = mapped_column(BigInteger, primary_key=True, autoincrement=True)
    # المعرف الأساسي للوردية

    FacilityId: Mapped[int] = mapped_column(BigInteger, ForeignKey("Facilities.FacilityId"), nullable=False, index=True)
    # معرف المستشفى أو المركز الطبي الذي يطبق نظام هذه الوردية

    ShiftName: Mapped[str] = mapped_column(String(100), nullable=False)
    # اسم الوردية مثل: الصباحية، المسائية، أو الليلية طوارئ
    StartTime: Mapped[time] = mapped_column(Time, nullable=False)
    # وقت بدء العمل الرسمي للوردية
    EndTime: Mapped[time] = mapped_column(Time, nullable=False)
    # وقت انتهاء العمل الرسمي للوردية
    GracePeriodMinutes: Mapped[int] = mapped_column(Integer, default=15)
    # الدقائق المسموحة للتأخير الصباحي قبل بدء الخصم

    IsOvernight: Mapped[bool] = mapped_column(Boolean, default=False)
    # هل تمتد الوردية لليوم التالي (مناوبة مبيت تمتد بعد منتصف الليل)

    ShiftStatus: Mapped[str] = mapped_column(String(50), default="Active")
    # حالة الوردية: نشطة ومستخدمة في الجداول أم معطلة

    TotalHours: Mapped[Decimal] = mapped_column(Numeric(4, 2), default=Decimal("8.00"))
    # العلاقات
    ShiftType: Mapped[str] = mapped_column(String(50))

    employee_shifts: Mapped[List["EmployeeShift"]] = relationship("EmployeeShift", back_populates="shift")

    # 1. [العلاقة المصححة]: علاقة الوردية بالمنشأة (N إلى 1)
    # -------------------------------------------------------------
    facility: Mapped["Facility"] = relationship(
        "Facility", 
        back_populates="shifts"
    )


# ==============================================================================
# 3. جدول الموظفين (tbEmployees)
# ==============================================================================
class Employee(Base):
    """
    جدول بيانات الموظفين والأطباء والتعاقد
    """
    __tablename__ = "tbEmployees"

    EmployeeId: Mapped[int] = mapped_column(BigInteger, primary_key=True, autoincrement=True)
    # الرقم الوظيفي والمعرف الأساسي للموظف
    UserId: Mapped[int] = mapped_column(BigInteger, ForeignKey("Users.UserId"), nullable=False, unique=True, index=True)
    # ربط الموظف بحسابه الشخصي في جدول Users للدخول إلى النظام
    MedicalLicenseNumber: Mapped[Optional[str]] = mapped_column(String(50), nullable=True)
    # رقم ترخيص مزاولة المهنة الطبي للأطباء والتمريض

    Specialization: Mapped[Optional[str]] = mapped_column(String(100), nullable=True)
    # التخصص الطبي الدقيق مثل: باطنية، جراحة عامة، مسالك بولية

    Qualification: Mapped[Optional[str]] = mapped_column(String(100), nullable=True)
    # المؤهل الدراسي الأكاديمي وسنة التخرج

    EmergencyContactPhone: Mapped[Optional[str]] = mapped_column(String(20), nullable=True)
    # رقم هاتف الشخص المعتمد في حالات الطوارئ

    Notes: Mapped[Optional[str]] = mapped_column(Text, nullable=True)
    # ملاحظات إضافية حول الموظف أو شروط العقد

    EmployeeStatus: Mapped[str] = mapped_column(String(50), default="Active")
    # الحالة الوظيفية: نشط، في إجازة، أو منهي الخدمة
    EmployeeCreatedAt: Mapped[datetime] = mapped_column(DateTime, server_default=func.now())
    # تاريخ ووقت إضافة سجل الموظف في النظام
    # علاقة تمكنك من كتابة: employee.user.UserFullName
    user: Mapped["User"] = relationship("User", back_populates="employee")


    

    # العلاقات
    
    schedules: Mapped[List["EmployeeShift"]] = relationship("EmployeeShift", back_populates="employee", cascade="all, delete-orphan")
    attendances: Mapped[List["Attendance"]] = relationship(
        "Attendance",
        back_populates="employee",
        cascade="all, delete-orphan" # إذا حُذف الموظف تُحذف سجلات حضوره تلقائياً لحماية قاعدة البيانات
    )

  
   
class EmployeeShift(Base):
    """
    جدول إسناد المناوبات الأسبوعية للموظفين (tbEmployeeShifts)
    """
    __tablename__ = "tbEmployeeShifts"

    EmployeeShiftId: Mapped[int] = mapped_column(BigInteger, primary_key=True, autoincrement=True)
    # المعرف الأساسي لسجل الإسناد

    EmployeeId: Mapped[int] = mapped_column(BigInteger, ForeignKey("tbEmployees.EmployeeId", ondelete="CASCADE"), nullable=False, index=True)
    # معرف الموظف أو الطبيب المكلف بالمناوبة

    ShiftId: Mapped[int] = mapped_column(BigInteger, ForeignKey("tbShifts.ShiftId", ondelete="RESTRICT"), nullable=False, index=True)
    # معرف المناوبة المرجعية (صباحي، مسائي، ليلي)

    WorkDays: Mapped[str] = mapped_column(String(100), nullable=False)
    # أيام العمل في الأسبوع مفصولة بفواصل (مثل: "Sat,Sun,Mon,Wed")

    EffectiveFrom: Mapped[date] = mapped_column(Date, nullable=False, index=True)
    # تاريخ بداية سريان هذا الجدول

    EffectiveTo: Mapped[Optional[date]] = mapped_column(Date, nullable=True)
    # تاريخ انتهاء الجدول (NULL إذا كان الجدول مستمراً بلا تاريخ نهاية)

    Status: Mapped[str] = mapped_column(String(50), default="Active", nullable=False)
    # حالة الإسناد (Active نشط / Cancelled ملغي)

    Notes: Mapped[Optional[str]] = mapped_column(Text, nullable=True)
    # ملاحظات إدارية حول المناوبة

    CreatedAt: Mapped[datetime] = mapped_column(DateTime(timezone=True), server_default=func.now(), nullable=False)
    # تاريخ ووقت إنشاء سجل الإسناد تلقائياً

    # علاقة للقراءة السريعة لجلب اسم المناوبة ووقتها تلقائياً
    employee: Mapped["Employee"] = relationship("Employee", back_populates="schedules")

    # استخدام lazy="joined" يجبر SQLAlchemy على جلب بيانات المناوبة (الاسم، وقت البداية، وقت النهاية)
    # في نفس استعلام SQL واحد تلقائياً بدلاً من إرسال استعلام منفصل لكل صف (منع مشكلة N+1)
    shift: Mapped["Shift"] = relationship("Shift", back_populates="employee_shifts",lazy="joined")

class Attendance(Base):
    """
    نموذج جدول سجلات الحضور والانصراف الفعلي في العيادة (tbAttendance)
    مصمم بنفس معمارية وأسلوب جدول المناوبات (SQLAlchemy 2.0)
    """
    __tablename__ = "tbAttendance"

    AttendanceId: Mapped[int] = mapped_column(BigInteger, primary_key=True, autoincrement=True)
    # المعرف الأساسي لسجل الحضور والانصراف اليومي

    FacilityId: Mapped[int] = mapped_column(BigInteger, ForeignKey("Facilities.FacilityId"), nullable=False, index=True)
    # معرف المنشأة الطبية التي سجل فيها الموظف حضوره (لعزل سجلات الحضور بين المنشآت)

    EmployeeId: Mapped[int] = mapped_column(BigInteger, ForeignKey("tbEmployees.EmployeeId"), nullable=False, index=True)
    # الموظف أو الطبيب صاحب سجل الحضور

    EmployeeShiftId: Mapped[Optional[int]] = mapped_column(BigInteger, ForeignKey("tbEmployeeShifts.EmployeeShiftId"), nullable=True, index=True)
    # المناوبة المجدولة المرتبطة بهذا الحضور (لحساب التأخير وساعات العمل تلقائياً)

    AttendanceDate: Mapped[date] = mapped_column(Date, default=date.today, nullable=False, index=True)
    # تاريخ يوم العمل الفعلي

    CheckInTime: Mapped[time] = mapped_column(Time, nullable=False)
    # وقت تسجيل الحضور الفعلي في العيادة

    CheckOutTime: Mapped[Optional[time]] = mapped_column(Time, nullable=True)
    # وقت تسجيل الانصراف الفعلي (يقبل None طالما الموظف قيد العمل)

    AttendanceStatus: Mapped[str] = mapped_column(String(50), default="Present")
    # حالة الحضور: Present (حاضر)، Late (متأخر)، Excused (إجازة/عذر)

    LateMinutes: Mapped[int] = mapped_column(Integer, default=0)
    # عدد دقائق التأخير المحسوبة بناءً على وقت بداية المناوبة

    VerificationMethod: Mapped[str] = mapped_column(String(50), default="face")
    # يوضح كيف حضر اليوم: "face" (وجه)، أو "fingerprint" (إصبع)، أو "manual" (يدوياً)

    WorkHours: Mapped[Decimal] = mapped_column(Numeric(4, 2), default=Decimal("0.00"))
    # إجمالي ساعات العمل الفعلية المنجزة في الوردية

    Notes: Mapped[Optional[str]] = mapped_column(String(255), nullable=True)
    # ملاحظات على الحضور مثل: إذن خروج مبكر أو مبرر تأخير

    CreatedAt: Mapped[datetime] = mapped_column(DateTime, server_default=func.now())
    # تاريخ ووقت إنشاء السجل في النظام لأغراض الرقابة والتدقيق

    # =========================================================================
    # العلاقات (Relationships)
    # =========================================================================
    employee: Mapped["Employee"] = relationship("Employee", back_populates="attendances")