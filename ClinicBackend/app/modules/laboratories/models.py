# laboratories/models.py
from datetime import datetime                                        # استخدام datetime لتواريخ الطلبات والنتائج
from typing import Optional, List                                    # استخدام Optional و List للحقول الاختيارية والعلاقات
from sqlalchemy import (
    BigInteger,
    String,
    DateTime,
    ForeignKey,
    func,
)
from sqlalchemy.orm import Mapped, mapped_column, relationship
from app.core.database import Base


# ==============================================================================
# 1. جدول دليل الأقسام المخبرية (tbLabTests)
# ==============================================================================
class LabTest(Base):
    """دليل الأقسام المخبرية الرئيسية (مثل: الكيمياء الحيوية، أمراض الدم)"""
    __tablename__ = "tbLabTests"

    lab_test_id: Mapped[int] = mapped_column(BigInteger, primary_key=True, autoincrement=True) # المعرف الأساسي للقسم
    test_name: Mapped[str] = mapped_column(String(100), nullable=False, index=True)            # اسم القسم الرسمي
    test_description: Mapped[Optional[str]] = mapped_column(String(255), nullable=True)        # وصف القسم ونوع العينة
    test_code: Mapped[Optional[str]] = mapped_column(String(50), unique=True, nullable=True)   # الكود المختصر للقسم

    components: Mapped[List["LabTestComponent"]] = relationship(
        "LabTestComponent", back_populates="lab_test", cascade="all, delete-orphan"            # التحاليل الفردية داخل هذا القسم
    )


# ==============================================================================
# 2. جدول التحاليل الفردية (tbLabTestComponents)
# ==============================================================================
class LabTestComponent(Base):
    """جدول التحاليل والمؤشرات الفردية داخل كل قسم (مثل: FBS، Hb، Creatinine)"""
    __tablename__ = "tbLabTestComponents"

    lab_test_component_id: Mapped[int] = mapped_column(BigInteger, primary_key=True, autoincrement=True) # المعرف الأساسي للتحليل الفردي
    lab_test_id: Mapped[int] = mapped_column(BigInteger, ForeignKey("tbLabTests.lab_test_id"), nullable=False, index=True) # معرف القسم التابع له
    component_name: Mapped[str] = mapped_column(String(100), nullable=False)                   # اسم التحليل الفردي
    component_code: Mapped[Optional[str]] = mapped_column(String(50), nullable=True)           # كود التحليل (مثل: FBS, HB)
    unit: Mapped[Optional[str]] = mapped_column(String(50), nullable=True)                     # وحدة القياس (g/dL, mg/dL...)
    default_reference_range: Mapped[Optional[str]] = mapped_column(String(50), nullable=True)  # المعدل الطبيعي القياسي

    lab_test: Mapped["LabTest"] = relationship("LabTest", back_populates="components")         # الربط مع القسم الرئيسي
    order_items: Mapped[List["LabOrderItem"]] = relationship(
        "LabOrderItem", back_populates="component"                                             # بنود الطلبات المرتبطة بهذا التحليل
    )

# ==============================================================================
# 3. جدول طلبات الفحص المخبري (tbLabOrders)
# ==============================================================================
class LabOrder(Base):
    """جدول أوامر الفحوصات المخبرية الصادرة من الطبيب"""
    __tablename__ = "tbLabOrders"

    lab_order_id: Mapped[int] = mapped_column(BigInteger, primary_key=True, autoincrement=True) # المعرف الأساسي لطلب المختبر
    facility_id: Mapped[int] = mapped_column(BigInteger, ForeignKey("Facilities.FacilityId"), nullable=False, index=True) # معرف المنشأة الطبية (لعزل طلبات المختبر)
    visit_id: Mapped[int] = mapped_column(BigInteger, ForeignKey("tbVisits.visit_id"), nullable=False, index=True) # معرف الزيارة الطبية
    order_date: Mapped[datetime] = mapped_column(DateTime, server_default=func.now())          # تاريخ ووقت الطلب
    description: Mapped[Optional[str]] = mapped_column(String(255), nullable=True)             # ملاحظات الطبيب للمخبري
    order_status: Mapped[str] = mapped_column(String(50), default="Pending")                   # حالة الطلب (Pending / SampleCollected / Completed)

    items: Mapped[List["LabOrderItem"]] = relationship(
        "LabOrderItem", back_populates="lab_order", cascade="all, delete-orphan"               # بنود التحاليل المطلوبة
    )

# ==============================================================================
# 4. جدول بنود وفحوصات الطلب (tbLabOrderItems)
# ==============================================================================
class LabOrderItem(Base):
    """جدول التحاليل الفردية المطلوبة داخل أمر الفحص الواحد"""
    __tablename__ = "tbLabOrderItems"

    lab_order_item_id: Mapped[int] = mapped_column(BigInteger, primary_key=True, autoincrement=True) # المعرف الأساسي لبند الطلب
    lab_order_id: Mapped[int] = mapped_column(BigInteger, ForeignKey("tbLabOrders.lab_order_id"), nullable=False, index=True) # معرف الطلب الرئيسي
    lab_test_component_id: Mapped[Optional[int]] = mapped_column(
        BigInteger, ForeignKey("tbLabTestComponents.lab_test_component_id"), nullable=True, index=True # معرف التحليل الفردي المطلوب
    )
    order_status: Mapped[str] = mapped_column(String(50), default="Pending")                   # حالة البند الفردي
    notes: Mapped[Optional[str]] = mapped_column(String(255), nullable=True)                   # ملاحظات إضافية على هذا البند

    lab_order: Mapped["LabOrder"] = relationship("LabOrder", back_populates="items")           # الربط برأس الطلب
    component: Mapped[Optional["LabTestComponent"]] = relationship(
        "LabTestComponent", back_populates="order_items"                                       # الربط بالتحليل الفردي (ومنه نصل للقسم)
    )
    results: Mapped[List["LabResult"]] = relationship(
        "LabResult", back_populates="order_item", cascade="all, delete-orphan"                 # النتائج المسجلة لهذا البند
    )


# ==============================================================================
# 5. جدول النتائج المخبرية (tbLabResults)
# ==============================================================================
class LabResult(Base):
    """جدول النتائج المخبرية المسجلة لكل بند طلب"""
    __tablename__ = "tbLabResults"

    lab_result_id: Mapped[int] = mapped_column(BigInteger, primary_key=True, autoincrement=True) # المعرف الأساسي للنتيجة
    lab_order_item_id: Mapped[int] = mapped_column(
        BigInteger, ForeignKey("tbLabOrderItems.lab_order_item_id"), nullable=False, index=True # معرف بند الطلب
    )
    result_value: Mapped[str] = mapped_column(String(50), nullable=False)                      # القيمة المقاسة في المختبر
    unit: Mapped[Optional[str]] = mapped_column(String(50), nullable=True)                     # وحدة القياس
    reference_range: Mapped[Optional[str]] = mapped_column(String(50), nullable=True)          # المعدل الطبيعي
    result_status: Mapped[str] = mapped_column(String(50), default="Normal")                   # التقييم التلقائي: Normal / High / Low / Critical
    result_date: Mapped[datetime] = mapped_column(DateTime, server_default=func.now())         # تاريخ اعتماد النتيجة
    verified_by: Mapped[Optional[int]] = mapped_column(BigInteger, ForeignKey("Users.UserId"), nullable=True) # معرف المخبري الذي اعتمد النتيجة

    order_item: Mapped["LabOrderItem"] = relationship("LabOrderItem", back_populates="results") # الربط ببند الطلب