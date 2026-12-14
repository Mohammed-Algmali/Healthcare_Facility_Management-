# app/modules/subscriptions/schemas.py
from datetime import datetime
from decimal import Decimal
from typing import Optional, List
from pydantic import BaseModel, ConfigDict, Field


# ==============================================================================
# 1. مخططات أسعار الباقات (PlanPrices)
# ==============================================================================
class PlanPriceItemCreate(BaseModel):
    """نموذج بند السعر الواحد عند إرساله داخل طلب إنشاء الباقة."""
    BillingCycle: str = Field(..., description="Monthly, Quarterly, Annually")  # دورة الفوترة المعتمدة
    PriceAmount: Decimal = Field(..., ge=0, description="سعر الباقة (0 للمجانية)")          # قيمة الاشتراك (أكبر من صفر)
    CurrencyCode: str = Field("USD", max_length=10)                           # رمز العملة (USD, SAR, YER)
    PriceStatus: str = Field("Active")                                        # حالة السعر (Active / Inactive)


class PlanPriceCreate(PlanPriceItemCreate):
    """نموذج إضافة سعر منفرد لباقة موجودة مسبقاً."""
    PlanId: int = Field(..., description="معرّف الباقة")                      # رقم الباقة المرتبط بها السعر


class PlanPriceUpdate(BaseModel):
    """نموذج تعديل سعر باقة موجود."""
    BillingCycle: Optional[str] = None                                        # دورة الفوترة الجديدة
    PriceAmount: Optional[Decimal] = Field(None, gt=0)                        # المبلغ المالي الجديد
    CurrencyCode: Optional[str] = Field(None, max_length=10)                  # رمز العملة الجديد
    PriceStatus: Optional[str] = None                                         # حالة السعر الجديدة


class PlanPriceResponse(BaseModel):
    """نموذج استجابة بيانات السعر."""
    PlanPriceId: int                                                          # المعرّف الفريد للسعر
    PlanId: int                                                               # معرّف الباقة المرتبطة
    BillingCycle: str                                                         # دورة الفوترة
    PriceAmount: Decimal                                                      # قيمة الاشتراك
    CurrencyCode: str                                                         # رمز العملة
    PriceStatus: str                                                          # حالة السعر
    PlanName: Optional[str] = None                                            # اسم الباقة (للعرض)

    model_config = ConfigDict(from_attributes=True)                           # دعم القراءة من كائنات SQLAlchemy


# ==============================================================================
# 2. مخططات الباقات الأساسية (Plans)
# ==============================================================================
class PlanBase(BaseModel):
    PlanName: str = Field(..., min_length=2, max_length=100)                  # اسم الباقة (إجباري)
    PlanDescription: Optional[str] = Field(None, max_length=255)              # وصف الباقة ومميزاتها
    AllowedBranches: int = Field(1, ge=1)                                     # عدد الفروع المسموح بها
    PlanStatus: str = Field("Active")                                         # حالة الباقة (Active / Inactive)


class PlanCreate(PlanBase):
    """نموذج إنشاء باقة جديدة مع أسعارها في عملية واحدة."""
    prices: List[PlanPriceItemCreate] = Field(..., min_length=1)              # قائمة أسعار الباقة (سعر واحد على الأقل)


class PlanUpdate(BaseModel):
    """نموذج تعديل البيانات الأساسية لباقة موجودة."""
    PlanName: Optional[str] = Field(None, min_length=2, max_length=100)       # اسم الباقة الجديد
    PlanDescription: Optional[str] = Field(None, max_length=255)              # الوصف الجديد للباقة
    AllowedBranches: Optional[int] = Field(None, ge=1)                        # تعديل عدد الفروع المسموح بها
    PlanStatus: Optional[str] = None                                          # تغيير حالة الباقة


class PlanResponse(PlanBase):
    """نموذج استجابة الباقة متضمنةً قائمة أسعارها."""
    PlanId: int                                                               # المعرّف الفريد للباقة
    PlanCreatedAt: datetime                                                   # تاريخ ووقت إنشاء الباقة
    prices: List[PlanPriceResponse] = []                                      # قائمة الأسعار المرتبطة بالباقة

    model_config = ConfigDict(from_attributes=True)                           # دعم التحويل المباشر من ORM


# ==============================================================================
# 3. مخططات الاشتراكات وسجل التغييرات (Subscriptions & History)
# ==============================================================================
class SubscriptionCreate(BaseModel):
    """نموذج تفعيل اشتراك جديد لمنشأة طبية."""
    FacilityId: int                                                           # معرّف المنشأة الطبية
    PlanPriceId: int                                                          # معرّف السعر المختار للباقة
    SubscriptionStartDate: Optional[datetime] = None                          # تاريخ البداية (الافتراضي: الآن)
    SubscriptionEndDate: Optional[datetime] = None                            # تاريخ النهاية (يُحسب تلقائياً إذا تُرك فارغاً)
    Notes: Optional[str] = Field(None, max_length=255)                        # ملاحظة تُسجّل في سجل التاريخ


class SubscriptionStatusUpdate(BaseModel):
    """نموذج تغيير حالة الاشتراك مع توثيق السبب."""
    NewStatus: str = Field(...)                                               # الحالة الجديدة (Active, Suspended, Cancelled)
    ChangeReason: str = Field(..., min_length=3, max_length=255)              # سبب تغيير الحالة (إجباري للتدقيق)


class SubscriptionRenewRequest(BaseModel):
    """نموذج تجديد الاشتراك وإضافة فترة جديدة."""
    PlanPriceId: Optional[int] = None                                         # سعر جديد في حال الترقية أثناء التجديد
    ExtraDays: Optional[int] = Field(None, ge=1)                              # أيام إضافية يدوياً (اختياري)
    ChangeReason: str = Field("تجديد الاشتراك", max_length=255)               # سبب التجديد في السجل التاريخي


class SubscriptionResponse(BaseModel):
    """نموذج عرض بيانات الاشتراك الكاملة في الجدول."""
    SubscriptionId: int                                                       # المعرّف الفريد للاشتراك
    FacilityId: int                                                           # معرّف المنشأة
    FacilityName: Optional[str] = None                                        # اسم المنشأة (من الجدول المرتبط)
    PlanPriceId: int                                                          # معرّف السعر المختار
    PlanName: Optional[str] = None                                            # اسم الباقة
    BillingCycle: Optional[str] = None                                        # دورة الفوترة
    PriceAmount: Optional[Decimal] = None                                     # المبلغ المالي
    CurrencyCode: Optional[str] = None                                        # رمز العملة
    SubscriptionStartDate: datetime                                           # تاريخ بداية الاشتراك
    SubscriptionEndDate: datetime                                             # تاريخ انتهاء الاشتراك
    SubscriptionStatus: str                                                   # حالة الاشتراك الحالية
    SubscriptionCreatedAt: datetime                                           # تاريخ إنشاء الاشتراك
    SubscriptionCancelledAt: Optional[datetime] = None                        # تاريخ الإلغاء (إن وُجد)

    model_config = ConfigDict(from_attributes=True)                           # دعم التحويل المباشر من ORM


class SubscriptionHistoryResponse(BaseModel):
    """نموذج عرض سجل التغييرات التاريخي للاشتراك."""
    HistoryId: int                                                            # معرّف سجل الحركة
    SubscriptionId: int                                                       # معرّف الاشتراك المرتبط
    FacilityName: Optional[str] = None                                        # اسم المنشأة المرتبطة بالاشتراك (إضافة جديدة)
    SubHOldStatus: Optional[str] = None                                       # الحالة السابقة قبل التعديل
    SubHNewStatus: str                                                        # الحالة الجديدة بعد التعديل
    ChangedBy: Optional[int] = None                                           # معرّف المستخدم المسؤول عن التعديل
    ChangedByName: Optional[str] = None                                       # اسم المستخدم المسؤول عن التعديل
    SubHChangeReason: Optional[str] = None                                    # سبب التغيير
    SubHChangedAt: datetime                                                   # تاريخ ووقت التعديل

    model_config = ConfigDict(from_attributes=True)                           # دعم التحويل المباشر من ORM