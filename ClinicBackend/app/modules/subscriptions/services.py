# app/modules/subscriptions/services.py
from datetime import datetime, timedelta
from typing import Optional
from sqlalchemy.orm import Session

from app.core.exceptions import DuplicateException, NotFoundException
from app.modules.facilities.models import Facility
from app.modules.subscriptions.repository import (
    PlanRepository,
    PlanPriceRepository,
    SubscriptionRepository,
    SubscriptionHistoryRepository,
)
from app.modules.subscriptions.schemas import (
    PlanCreate,
    PlanUpdate,
    PlanPriceCreate,
    PlanPriceUpdate,
    SubscriptionCreate,
    SubscriptionStatusUpdate,
    SubscriptionRenewRequest,
)


class PlanService:
    """خدمة إدارة الباقات الأساسية وأسعارها (tbPlans & tbPlanPrices)."""

    def __init__(self, db: Session):
        self.db = db
        self.plan_repo = PlanRepository(db)                                   # مستودع الباقات
        self.price_repo = PlanPriceRepository(db)                             # مستودع أسعار الباقات

    def create_plan_with_prices(self, data: PlanCreate):
        """إنشاء باقة جديدة مع قائمة أسعارها في معاملة واحدة (Transaction)."""
        if self.plan_repo.get_by_name(data.PlanName):                         # منع تكرار اسم الباقة
            raise DuplicateException("اسم الباقة", data.PlanName)

        try:
            plan_dict = data.model_dump(exclude={"prices"})                   # استخراج بيانات الباقة فقط
            new_plan = self.plan_repo.create_without_commit(plan_dict)        # إنشاء الباقة وتوليد PlanId دون Commit نهائي

            for price_item in data.prices:                                    # المرور على كل سعر مرسل وإضافته للباقة
                price_dict = price_item.model_dump()
                price_dict["PlanId"] = new_plan.PlanId                        # ربط السعر برقم الباقة المنشأة
                self.price_repo.create_without_commit(price_dict)

            self.db.commit()                                                  # اعتماد حفظ الباقة وجميع أسعارها معاً
            return self.plan_repo.get_by_id_with_prices(new_plan.PlanId)      # إرجاع الباقة مع أسعارها للواجهة
        except Exception:
            self.db.rollback()                                                # التراجع الكامل إذا حدث خطأ في أي خطوة
            raise

    def get_all_plans(self):
        """جلب جميع الباقات مع أسعارها."""
        return self.plan_repo.get_all_with_prices()

    def update_plan(self, plan_id: int, data: PlanUpdate):
        """تعديل بيانات باقة موجودة."""
        plan = self.plan_repo.get_by_id(plan_id)                              # التحقق من وجود الباقة
        if not plan:
            raise NotFoundException("الباقة", plan_id)

        if data.PlanName and data.PlanName != plan.PlanName:                  # التحقق من عدم تكرار الاسم الجديد
            if self.plan_repo.get_by_name(data.PlanName):
                raise DuplicateException("اسم الباقة", data.PlanName)

        self.plan_repo.apply_updates(plan, data)                              # تطبيق التعديلات عبر BaseRepository
        self.db.commit()
        return self.plan_repo.get_by_id_with_prices(plan_id)

    def add_price_to_plan(self, data: PlanPriceCreate):
        """إضافة سعر جديد لباقة موجودة مسبقاً."""
        if not self.plan_repo.get_by_id(data.PlanId):                         # التأكد من وجود الباقة أولاً
            raise NotFoundException("الباقة", data.PlanId)

        created_price = self.price_repo.create(data.model_dump())             # حفظ السعر الجديد
        return created_price

    def update_plan_price(self, price_id: int, data: PlanPriceUpdate):
        """تعديل سعر باقة موجود."""
        price = self.price_repo.get_by_id(price_id)
        if not price:
            raise NotFoundException("سعر الباقة", price_id)

        self.price_repo.apply_updates(price, data)
        self.db.commit()
        self.db.refresh(price)
        return price

    def get_prices(self, plan_id: Optional[int] = None):
        """جلب الأسعار مع اسم الباقة (اختيارياً لباقة محددة)."""
        return self.price_repo.get_prices_with_plan(plan_id)


class SubscriptionService:
    """خدمة إدارة اشتراكات المنشآت وسجل التغييرات التاريخي."""

    def __init__(self, db: Session):
        self.db = db
        self.sub_repo = SubscriptionRepository(db)                            # مستودع الاشتراكات
        self.price_repo = PlanPriceRepository(db)                             # مستودع أسعار الباقات
        self.history_repo = SubscriptionHistoryRepository(db)                 # مستودع سجل التغييرات

    @staticmethod
    def _calculate_end_date(
        start_date: datetime,
        billing_cycle: str,
        extra_days: Optional[int] = None,
    ) -> datetime:
        """حساب تاريخ انتهاء الاشتراك تلقائياً بناءً على دورة الفوترة أو الأيام المحددة."""
        if extra_days:
            return start_date + timedelta(days=extra_days)

        cycle_days = {
            "Monthly": 30,
            "Quarterly": 90,
            "SemiAnnually": 180,
            "Annually": 365,
        }
        days = cycle_days.get(billing_cycle, 30)                              # الافتراضي 30 يوماً إذا لم يطابق الدورة
        return start_date + timedelta(days=days)

    def create_subscription(self, data: SubscriptionCreate, current_user):
        """تفعيل اشتراك جديد لمنشأة طبية وتسجيل أول حركة في سجل التغييرات."""
        facility = self.db.get(Facility, data.FacilityId)                     # التأكد من وجود المنشأة
        if not facility:
            raise NotFoundException("المنشأة الطبية", data.FacilityId)

        plan_price = self.price_repo.get_by_id(data.PlanPriceId)              # التأكد من وجود السعر المختار
        if not plan_price:
            raise NotFoundException("سعر الباقة", data.PlanPriceId)

        start_date = data.SubscriptionStartDate or datetime.utcnow()          # تاريخ البداية (الافتراضي: الآن)
        end_date = data.SubscriptionEndDate or self._calculate_end_date(      # حساب تاريخ الانتهاء تلقائياً
            start_date, plan_price.BillingCycle
        )

        try:
            sub_dict = {
                "FacilityId": data.FacilityId,
                "PlanPriceId": data.PlanPriceId,
                "SubscriptionStartDate": start_date,
                "SubscriptionEndDate": end_date,
                "SubscriptionStatus": "Active",
            }
            new_sub = self.sub_repo.create_without_commit(sub_dict)           # إنشاء الاشتراك دون Commit نهائي

            # تسجيل حركة الإنشاء تلقائياً في جدول السجل التاريخي tbSubscriptionHistory
            self.history_repo.create_without_commit({
                "SubscriptionId": new_sub.SubscriptionId,
                "SubHOldStatus": None,                                        # لا توجد حالة سابقة عند الإنشاء
                "SubHNewStatus": "Active",
                "ChangedBy": current_user.UserId,                             # رقم المستخدم الذي فعّل الاشتراك
                "SubHChangeReason": data.Notes or "تفعيل اشتراك جديد",
            })

            self.db.commit()                                                  # اعتماد الاشتراك وسجل التاريخ معاً
            return self.sub_repo.get_subscription_with_details_by_id(new_sub.SubscriptionId)
        except Exception:
            self.db.rollback()
            raise

    def change_subscription_status(
        self,
        subscription_id: int,
        data: SubscriptionStatusUpdate,
        current_user,
    ):
        """تغيير حالة الاشتراك (إيقاف مؤقت، إلغاء، تفعيل) مع التوثيق في سجل التغييرات."""
        sub = self.sub_repo.get_by_id(subscription_id)
        if not sub:
            raise NotFoundException("الاشتراك", subscription_id)

        old_status = sub.SubscriptionStatus                                   # حفظ الحالة القديمة قبل التعديل
        sub.SubscriptionStatus = data.NewStatus                               # تحديث الحالة الجديدة
        if data.NewStatus == "Cancelled":
            sub.SubscriptionCancelledAt = datetime.utcnow()                   # توثيق وقت الإلغاء

        try:
            self.history_repo.create_without_commit({                         # إضافة سجل في tbSubscriptionHistory
                "SubscriptionId": subscription_id,
                "SubHOldStatus": old_status,
                "SubHNewStatus": data.NewStatus,
                "ChangedBy": current_user.UserId,
                "SubHChangeReason": data.ChangeReason,
            })

            self.db.commit()
            return self.sub_repo.get_subscription_with_details_by_id(subscription_id)
        except Exception:
            self.db.rollback()
            raise

    def renew_subscription(
        self,
        subscription_id: int,
        data: SubscriptionRenewRequest,
        current_user,
    ):
        """تجديد اشتراك منشأة (وتمديد تاريخ الانتهاء تلقائياً) مع التوثيق في السجل التاريخي."""
        sub = self.sub_repo.get_by_id(subscription_id)
        if not sub:
            raise NotFoundException("الاشتراك", subscription_id)

        target_price_id = data.PlanPriceId or sub.PlanPriceId                 # استخدام السعر الجديد إن وُجد أو الحالي
        plan_price = self.price_repo.get_by_id(target_price_id)
        if not plan_price:
            raise NotFoundException("سعر الباقة", target_price_id)

        old_status = sub.SubscriptionStatus
        base_date = max(sub.SubscriptionEndDate, datetime.utcnow())           # التمديد من تاريخ الانتهاء أو اليوم أيهما أحدث
        sub.PlanPriceId = target_price_id
        sub.SubscriptionEndDate = self._calculate_end_date(
            base_date, plan_price.BillingCycle, data.ExtraDays
        )
        sub.SubscriptionStatus = "Active"
        sub.SubscriptionCancelledAt = None

        try:
            self.history_repo.create_without_commit({
                "SubscriptionId": subscription_id,
                "SubHOldStatus": old_status,
                "SubHNewStatus": "Active",
                "ChangedBy": current_user.UserId,
                "SubHChangeReason": data.ChangeReason,
            })

            self.db.commit()
            return self.sub_repo.get_subscription_with_details_by_id(subscription_id)
        except Exception:
            self.db.rollback()
            raise

    def get_all_subscriptions(
        self,
        facility_id: Optional[int] = None,
        status: Optional[str] = None,
    ):
        """جلب جميع الاشتراكات مع تفاصيل المنشأة والباقة."""
        return self.sub_repo.get_subscriptions_with_details(facility_id, status)

    def get_subscription_history(self, subscription_id: int):
        """جلب سجل التغييرات التاريخي لاشتراك محدد."""
        if not self.sub_repo.get_by_id(subscription_id):
            raise NotFoundException("الاشتراك", subscription_id)
        return self.history_repo.get_history_by_subscription(subscription_id)


    
    def get_all_history(self):
        """
        استدعاء مستودع السجل التاريخي لجلب جميع حركات تغييرات الاشتراكات في المنصة.
        تُعرض النتائج مرتبة من الأحدث إلى الأقدم مع اسم المنشأة والمسؤول.
        """
        return self.history_repo.get_all_history()                            # تفويض الاستعلام لمستودع السجل التاريخي