from datetime import datetime                                        # استخدام datetime لتواريخ الطلبات والنتائج
from typing import Optional, List                                    # استخدام Optional و List للحقول الاختيارية والقوائم
from pydantic import BaseModel, ConfigDict, Field                    # استيراد أدوات التحقق في Pydantic v2


# ==============================================================================
# 1. مخططات كتالوج الأقسام والتحاليل الفردية (LabTest & LabTestComponent)
# ==============================================================================

class LabTestComponentCreate(BaseModel):
    """مخطط إضافة تحليل فردي داخل قسم مخبري"""
    component_name: str = Field(..., min_length=1, max_length=100)   # اسم التحليل الفردي (مثل: FBS)
    component_code: Optional[str] = Field(None, max_length=50)       # اختصار التحليل (مثل: FBS)
    unit: Optional[str] = Field(None, max_length=50)                 # وحدة القياس المعيارية (مثل: mg/dL)
    default_reference_range: Optional[str] = Field(None, max_length=50) # المعدل الطبيعي القياسي (مثل: 70 - 99)


class LabTestComponentResponse(LabTestComponentCreate):
    """مخطط عرض التحليل الفردي"""
    lab_test_component_id: int                                       # المعرف الفريد للتحليل الفردي
    lab_test_id: int                                                 # معرف القسم الرئيسي التابع له

    model_config = ConfigDict(from_attributes=True)                  # السماح بالقراءة المباشرة من كائنات SQLAlchemy


class LabTestCreate(BaseModel):
    """مخطط إضافة قسم مخبري جديد مع تحاليله الفردية"""
    test_name: str = Field(..., min_length=2, max_length=100)        # اسم القسم الرسمي
    test_description: Optional[str] = Field(None, max_length=255)    # وصف القسم ونوع العينة المطلوبة
    test_code: Optional[str] = Field(None, max_length=50)            # الكود المختصر للقسم (مثل: BIO-01)
    components: List[LabTestComponentCreate] = Field(default_factory=list) # قائمة التحاليل التابعة للقسم


class LabTestResponse(BaseModel):
    """مخطط عرض القسم مع تحاليله في شاشة الطبيب والكتالوج"""
    lab_test_id: int                                                 # معرف القسم
    test_name: str                                                   # اسم القسم
    test_description: Optional[str] = None                           # وصف القسم
    test_code: Optional[str] = None                                  # كود القسم
    components: List[LabTestComponentResponse] = Field(default_factory=list) # التحاليل الفردية داخل القسم

    model_config = ConfigDict(from_attributes=True)                  # السماح بالقراءة المباشرة من كائنات SQLAlchemy


# ==============================================================================
# 2. مخططات النتائج المخبرية (LabResult)
# ==============================================================================

class LabResultItemCreate(BaseModel):
    """مخطط إدخال نتيجة تحليل واحد من قِبل فني المختبر"""
    lab_order_item_id: int                                           # معرف بند الطلب
    result_value: str = Field(..., min_length=1, max_length=50)      # القيمة المقاسة (رقم أو نص مثل Negative)
    unit: Optional[str] = Field(None, max_length=50)                 # وحدة القياس (اختياري، يُؤخذ من المكون إن تُرك فارغاً)
    reference_range: Optional[str] = Field(None, max_length=50)      # المعدل الطبيعي (اختياري، يُؤخذ من المكون إن تُرك فارغاً)
    result_status: Optional[str] = Field(None, max_length=50)        # التقييم (إذا تُرك فارغاً يحسبه النظام تلقائياً: Normal/High/Low)


class LabOrderResultsSubmit(BaseModel):
    """مخطط إرسال جميع نتائج الطلب دفعة واحدة من شاشة المخبري"""
    results: List[LabResultItemCreate] = Field(..., min_length=1)    # قائمة النتائج المدخلة


class LabResultResponse(BaseModel):
    """مخطط عرض نتيجة مخبرية محفوظة"""
    lab_result_id: int                                               # معرف النتيجة
    lab_order_item_id: int                                           # معرف بند الطلب
    lab_test_component_id: Optional[int] = None                      # معرف التحليل الفردي (للعرض)
    component_name: Optional[str] = None                             # اسم التحليل للعرض المباشر في الواجهة
    component_code: Optional[str] = None                             # اختصار التحليل
    result_value: str                                                # القيمة المقاسة
    unit: Optional[str] = None                                       # وحدة القياس
    reference_range: Optional[str] = None                            # المعدل الطبيعي
    result_status: str                                               # التقييم (Normal / High / Low / Critical)
    result_date: datetime                                            # تاريخ اعتماد النتيجة
    verified_by: Optional[int] = None                                # معرف المخبري الذي اعتمد النتيجة

    model_config = ConfigDict(from_attributes=True)                  # السماح بالقراءة المباشرة من SQLAlchemy


# ==============================================================================
# 3. مخططات طلبات المختبر وبنودها (LabOrder & LabOrderItem)
# ==============================================================================

class LabOrderCreate(BaseModel):
    """مخطط إرسال طلب مختبر جديد من شاشة الطبيب باختيار التحاليل الفردية"""
    visit_id: int                                                    # رقم الزيارة الطبية المرتبطة بالطلب
    description: Optional[str] = Field(None, max_length=255)         # ملاحظات الطبيب للمخبري (مثل: صائم، عاجل)
    component_ids: List[int] = Field(..., min_length=1)              # أرقام التحاليل الفردية المختارة من tbLabTestComponents


class LabOrderStatusUpdate(BaseModel):
    """مخطط تحديث حالة الطلب (مثل: SampleCollected أو In-Progress)"""
    order_status: str = Field(..., min_length=2, max_length=50)      # الحالة الجديدة للطلب


class LabOrderItemResponse(BaseModel):
    """مخطط عرض تحليل فردي مطلوب داخل الطلب مع نتيجته"""
    lab_order_item_id: int                                           # معرف البند
    lab_test_component_id: Optional[int] = None                      # معرف التحليل الفردي
    lab_test_id: Optional[int] = None                                # معرف القسم (يُجلب من المكون للعرض والتصنيف)
    test_name: Optional[str] = None                                  # اسم القسم (مثل: الكيمياء الحيوية)
    component_name: Optional[str] = None                             # اسم التحليل الفردي (مثل: FBS)
    component_code: Optional[str] = None                             # كود التحليل (مثل: FBS)
    unit: Optional[str] = None                                       # وحدة القياس
    default_reference_range: Optional[str] = None                    # المعدل الطبيعي القياسي
    order_status: str                                                # حالة هذا البند
    notes: Optional[str] = None                                      # ملاحظات البند
    results: List[LabResultResponse] = Field(default_factory=list)   # النتيجة المحفوظة لهذا التحليل إن وجدت

    model_config = ConfigDict(from_attributes=True)                  # السماح بالقراءة المباشرة من SQLAlchemy


class LabOrderResponse(BaseModel):
    """مخطط عرض طلب المختبر كاملاً (في شاشة المخبري وفي ملف المريض)"""
    lab_order_id: int                                                # رقم الطلب
    visit_id: int                                                    # رقم الزيارة المرتبطة
    order_date: datetime                                             # تاريخ ووقت الطلب
    description: Optional[str] = None                                # ملاحظات الطبيب
    order_status: str                                                # حالة الطلب (Pending / SampleCollected / In-Progress / Completed)
    patient_name: Optional[str] = None                               # اسم المريض للعرض
    record_num: Optional[str] = None                                 # رقم الملف الطبي (MRN)
    doctor_name: Optional[str] = None                                # اسم الطبيب الطالب للفحص
    items: List[LabOrderItemResponse] = Field(default_factory=list)  # قائمة التحاليل الفردية المطلوبة داخل الطلب

    model_config = ConfigDict(from_attributes=True)                  # السماح بالقراءة المباشرة من SQLAlchemy