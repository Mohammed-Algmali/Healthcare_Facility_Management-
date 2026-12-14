# app/modules/subscriptions/repository.py
from typing import Optional
from sqlalchemy import select
from sqlalchemy.orm import Session, joinedload

from app.core.BaseRepository import BaseRepository
from app.modules.facilities.models import Facility
from app.modules.users.models import User
from app.modules.subscriptions.models import (
    Plan,
    PlanPrice,
    Subscription,
    SubscriptionHistory,
)


class PlanRepository(BaseRepository[Plan]):
    """مستودع جدول الباقات الأساسية (tbPlans) — يرث دوال CRUD من BaseRepository."""

    def __init__(self, db: Session):
        super().__init__(Plan, db)                                            # تمرير موديل Plan وجلسة قاعدة البيانات للكلاس الأب

    def get_by_name(self, plan_name: str) -> Optional[Plan]:
        """البحث عن باقة بالاسم لمنع تكرار أسماء الباقات."""
        stmt = select(Plan).where(Plan.PlanName == plan_name)                 # شرط المطابقة بالاسم
        return self.db.scalars(stmt).first()                                  # إرجاع أول نتيجة مطابقة أو None

    def get_all_with_prices(self):
        """جلب جميع الباقات مع قائمة أسعارها دفعة واحدة."""
        stmt = (
            select(Plan)
            .options(joinedload(Plan.prices))                                 # تحميل الأسعار المرتبطة في نفس الاستعلام (منع N+1)
            .order_by(Plan.PlanId.desc())                                     # ترتيب من الأحدث إلى الأقدم
        )
        return list(self.db.scalars(stmt).unique().all())                     # unique() مطلوبة مع joinedload على القوائم

    def get_by_id_with_prices(self, plan_id: int) -> Optional[Plan]:
        """جلب باقة محددة مع أسعارها."""
        stmt = (
            select(Plan)
            .options(joinedload(Plan.prices))                                 # جلب الأسعار المرتبطة بالباقة
            .where(Plan.PlanId == plan_id)                                    # فلترة برقم الباقة
        )
        return self.db.scalars(stmt).unique().first()


class PlanPriceRepository(BaseRepository[PlanPrice]):
    """مستودع جدول أسعار الباقات (tbPlanPrices) — يرث دوال CRUD من BaseRepository."""

    def __init__(self, db: Session):
        super().__init__(PlanPrice, db)                                       # تمرير موديل PlanPrice وجلسة db للكلاس الأب

    def get_prices_with_plan(self, plan_id: Optional[int] = None):
        """جلب الأسعار مع اسم الباقة المرتبطة بها."""
        stmt = (
            select(
                PlanPrice.PlanPriceId,
                PlanPrice.PlanId,
                PlanPrice.BillingCycle,
                PlanPrice.PriceAmount,
                PlanPrice.CurrencyCode,
                PlanPrice.PriceStatus,
                Plan.PlanName.label("PlanName"),                              # جلب اسم الباقة للعرض في الواجهة
            )
            .join(Plan, PlanPrice.PlanId == Plan.PlanId)                      # ربط السعر بالباقة
            .order_by(PlanPrice.PlanId.asc(), PlanPrice.PlanPriceId.asc())
        )
        if plan_id is not None:
            stmt = stmt.where(PlanPrice.PlanId == plan_id)                    # تصفية اختيارية لباقة محددة

        return self.db.execute(stmt).mappings().all()                         # إرجاع النتائج كقواميس جاهزة للـ Schema


class SubscriptionRepository(BaseRepository[Subscription]):
    """مستودع جدول اشتراكات المنشآت (tbSubscriptions) — يرث دوال CRUD من BaseRepository."""

    def __init__(self, db: Session):
        super().__init__(Subscription, db)                                    # تمرير موديل Subscription وجلسة db للكلاس الأب

    def _base_details_query(self):
        """استعلام أساسي مشترك يجلب الاشتراك مع اسم المنشأة والباقة والسعر."""
        return (
            select(
                Subscription.SubscriptionId,
                Subscription.FacilityId,
                Facility.FacilityName.label("FacilityName"),                  # اسم المنشأة المشتركة
                Subscription.PlanPriceId,
                Plan.PlanName.label("PlanName"),                              # اسم الباقة
                PlanPrice.BillingCycle.label("BillingCycle"),                 # دورة الفوترة (شهري/سنوي)
                PlanPrice.PriceAmount.label("PriceAmount"),                   # قيمة الاشتراك
                PlanPrice.CurrencyCode.label("CurrencyCode"),                 # رمز العملة
                Subscription.SubscriptionStartDate,
                Subscription.SubscriptionEndDate,
                Subscription.SubscriptionStatus,
                Subscription.SubscriptionCreatedAt,
                Subscription.SubscriptionCancelledAt,
            )
            .join(Facility, Subscription.FacilityId == Facility.FacilityId)   # ربط مع جدول المنشآت
            .join(PlanPrice, Subscription.PlanPriceId == PlanPrice.PlanPriceId)  # ربط مع جدول الأسعار
            .join(Plan, PlanPrice.PlanId == Plan.PlanId)                      # ربط مع جدول الباقات
        )

    def get_subscriptions_with_details(
        self,
        facility_id: Optional[int] = None,
        status: Optional[str] = None,
    ):
        """جلب جميع الاشتراكات مع تفاصيل المنشأة والباقة وفلاتر اختيارية."""
        stmt = self._base_details_query().order_by(Subscription.SubscriptionId.desc())

        if facility_id is not None:
            stmt = stmt.where(Subscription.FacilityId == facility_id)         # تصفية حسب المنشأة
        if status:
            stmt = stmt.where(Subscription.SubscriptionStatus == status)      # تصفية حسب حالة الاشتراك

        return self.db.execute(stmt).mappings().all()

    def get_subscription_with_details_by_id(self, subscription_id: int):
        """جلب تفاصيل اشتراك واحد محدد مع اسم المنشأة والباقة والسعر."""
        stmt = self._base_details_query().where(
            Subscription.SubscriptionId == subscription_id
        )
        return self.db.execute(stmt).mappings().first()


class SubscriptionHistoryRepository(BaseRepository[SubscriptionHistory]):
    """مستودع جدول سجل تغييرات الاشتراكات (tbSubscriptionHistory) — يرث من BaseRepository."""

    def __init__(self, db: Session):
        super().__init__(SubscriptionHistory, db)                             # تمرير موديل SubscriptionHistory وجلسة db

    def get_history_by_subscription(self, subscription_id: int):
        """جلب سجل التغييرات لاشتراك محدد مع اسم المستخدم المسؤول عن التعديل."""
        stmt = (
            select(
                SubscriptionHistory.HistoryId,
                SubscriptionHistory.SubscriptionId,
                SubscriptionHistory.SubHOldStatus,
                SubscriptionHistory.SubHNewStatus,
                SubscriptionHistory.ChangedBy,
                User.UserFullName.label("ChangedByName"),                     # اسم المستخدم الذي أجرى التغيير
                SubscriptionHistory.SubHChangeReason,
                SubscriptionHistory.SubHChangedAt,
            )
            .outerjoin(User, SubscriptionHistory.ChangedBy == User.UserId)    # outerjoin كي لا يختفي السجل إذا كان ChangedBy فارغاً
            .where(SubscriptionHistory.SubscriptionId == subscription_id)
            .order_by(SubscriptionHistory.HistoryId.desc())                   # الأحدث أولاً
        )
        return self.db.execute(stmt).mappings().all()
    




    def get_all_history(self):
        """
        جلب جميع سجلات تغيير حالات الاشتراكات في النظام مرتبة من الأحدث إلى الأقدم،
        مع ربط كل سجل باسم المنشأة الطبية واسم المستخدم الذي أجرى التعديل.
        """
        stmt = (
            select(
                SubscriptionHistory.HistoryId,                                # معرّف حركة السجل
                SubscriptionHistory.SubscriptionId,                           # معرّف الاشتراك المرتبط
                Facility.FacilityName.label("FacilityName"),                  # اسم المنشأة الطبية للعرض
                SubscriptionHistory.SubHOldStatus,                            # الحالة السابقة قبل التغيير
                SubscriptionHistory.SubHNewStatus,                            # الحالة الجديدة بعد التغيير
                SubscriptionHistory.ChangedBy,                                # معرّف المستخدم المسؤول عن التعديل
                User.UserFullName.label("ChangedByName"),                     # اسم المستخدم المسؤول (للعرض)
                SubscriptionHistory.SubHChangeReason,                         # سبب التغيير المسجل
                SubscriptionHistory.SubHChangedAt,                            # تاريخ ووقت تنفيذ التغيير
            )
            .join(Subscription, SubscriptionHistory.SubscriptionId == Subscription.SubscriptionId)  # ربط السجل بالاشتراك
            .join(Facility, Subscription.FacilityId == Facility.FacilityId)   # ربط الاشتراك بالمنشأة لجلب اسمها
            .outerjoin(User, SubscriptionHistory.ChangedBy == User.UserId)    # ربط اختياري بالمستخدم (كي لا يختفي السجل إذا كان ChangedBy فارغاً)
            .order_by(SubscriptionHistory.HistoryId.desc())                   # ترتيب النتائج من الأحدث إلى الأقدم
        )
        return self.db.execute(stmt).mappings().all()                         # إرجاع النتائج كقواميس جاهزة للـ Schema