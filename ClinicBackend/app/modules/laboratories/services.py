import re                                                            # استيراد التعبيرات النمطية لتحليل المعدل الطبيعي وحساب التقييم
from typing import Optional, List                                    # استيراد Optional و List لتحديد الأنواع الاختيارية والقوائم
from fastapi import HTTPException, status                            # استيراد استثناءات وأكواد حالة HTTP في FastAPI
from sqlalchemy import select                                        # استيراد select لبناء استعلام التحقق من الزيارة
from sqlalchemy.exc import IntegrityError                            # استيراد IntegrityError لالتقاط أخطاء قيود قاعدة البيانات
from sqlalchemy.orm import Session                                   # استيراد Session لإدارة جلسة قاعدة البيانات

from app.core.exceptions import DuplicateException, InternalServerException # استيراد استثناءات المشروع الموحدة
from app.modules.medical_records.models import Visit                 # استيراد موديل الزيارة الطبية للتحقق من وجودها
from app.modules.laboratories.models import (                        # استيراد موديلات جداول المختبرات الخمسة
    LabTest,                                                         # جدول الأقسام المخبرية
    LabTestComponent,                                                # جدول التحاليل الفردية
    LabOrder,                                                        # جدول رؤوس طلبات المختبر
    LabOrderItem,                                                    # جدول بنود الطلبات
    LabResult,                                                       # جدول النتائج المخبرية
)
from app.modules.laboratories.repository import (                    # استيراد مستودعات المختبرات
    LabTestRepository,                                               # مستودع الأقسام
    LabTestComponentRepository,                                      # مستودع التحاليل الفردية
    LabOrderRepository,                                              # مستودع طلبات المختبر
    LabOrderItemRepository,                                          # مستودع بنود الطلب
    LabResultRepository,                                             # مستودع النتائج
)
from app.modules.laboratories.schemas import (                       # استيراد مخططات Pydantic للتحقق والاستجابة
    LabTestCreate,                                                   # مخطط إنشاء قسم مخبري
    LabTestResponse,                                                 # مخطط عرض القسم مع تحاليله
    LabOrderCreate,                                                  # مخطط إنشاء طلب مختبر جديد
    LabOrderStatusUpdate,                                            # مخطط تحديث حالة الطلب
    LabOrderResultsSubmit,                                           # مخطط إرسال نتائج المختبر
    LabOrderResponse,                                                # مخطط عرض طلب المختبر كاملاً
    LabOrderItemResponse,                                            # مخطط عرض بند الطلب الفردي
    LabResultResponse,                                               # مخطط عرض النتيجة المخبرية
)


class LabTestService:
    """خدمة إدارة كتالوج الأقسام المخبرية وتحاليلها الفردية"""

    def __init__(self, db: Session):
        self.db = db                                                 # حفظ جلسة قاعدة البيانات المشتركة
        self.test_repo = LabTestRepository(db)                       # تهيئة مستودع الأقسام المخبرية
        self.component_repo = LabTestComponentRepository(db)         # تهيئة مستودع التحاليل الفردية

    def get_all_tests(self) -> List[LabTestResponse]:
        """جلب جميع الأقسام المخبرية مع تحاليلها لعرضها للطبيب أو في شاشة الكتالوج"""
        tests = self.test_repo.get_all_with_components()             # جلب الأقسام مع تحاليلها من المستودع
        return [LabTestResponse.model_validate(t) for t in tests]    # تحويل كل قسم إلى نموذج استجابة Pydantic

    def create_test(self, data: LabTestCreate) -> LabTestResponse:
        """إضافة قسم مخبري جديد مع تحاليله الفردية في معاملة ذرية واحدة"""
        if data.test_code and self.test_repo.get_by_code(data.test_code): # التحقق من عدم تكرار كود القسم
            raise DuplicateException("كود القسم", data.test_code)    # رفع خطأ تكرار إذا كان الكود محجوزاً

        try:
            new_test = self.test_repo.create_without_commit({        # إضافة القسم في الذاكرة دون حفظ نهائي بعد
                "test_name": data.test_name,                         # اسم القسم الرسمي
                "test_description": data.test_description,           # وصف القسم ونوع العينة
                "test_code": data.test_code,                         # الكود المختصر للقسم
            })
            self.db.flush()                                          # توليد lab_test_id فوراً لربط التحاليل الفردية به

            for comp in data.components:                             # المرور على كل تحليل فردي مرسل مع القسم
                self.component_repo.create_without_commit({          # إضافة التحليل الفردي مؤقتاً
                    "lab_test_id": new_test.lab_test_id,             # ربطه برقم القسم المتولد
                    "component_name": comp.component_name,           # اسم التحليل الفردي
                    "component_code": comp.component_code,           # كود التحليل
                    "unit": comp.unit,                               # وحدة القياس
                    "default_reference_range": comp.default_reference_range, # المعدل الطبيعي القياسي
                })

            self.db.commit()                                         # تثبيت القسم وجميع تحاليله معاً في قاعدة البيانات
            self.db.refresh(new_test)                                # تحديث الكائن من القاعدة لقراءة المكونات المحفوظة
            return LabTestResponse.model_validate(new_test)          # إرجاع القسم مع تحاليله للواجهة

        except HTTPException:
            self.db.rollback()                                       # التراجع عن المعاملة عند وجود خطأ منطقي متعمد
            raise                                                    # إعادة تمرير الخطأ كما هو
        except Exception as error:
            self.db.rollback()                                       # التراجع عن المعاملة عند أي خطأ غير متوقع
            raise InternalServerException("إضافة قسم مخبري", error)  # إرجاع خطأ خادم داخلي موحد


class LabOrderService:
    """خدمة إدارة طلبات المختبر (إرسال الطبيب، قائمة المخبري، والتقييم التلقائي للنتائج)"""

    def __init__(self, db: Session):
        self.db = db                                                 # حفظ جلسة قاعدة البيانات المشتركة
        self.order_repo = LabOrderRepository(db)                     # تهيئة مستودع طلبات المختبر
        self.item_repo = LabOrderItemRepository(db)                  # تهيئة مستودع بنود الطلب
        self.result_repo = LabResultRepository(db)                   # تهيئة مستودع النتائج
        self.component_repo = LabTestComponentRepository(db)         # تهيئة مستودع التحاليل الفردية

    def create_lab_order(self, data: LabOrderCreate) -> LabOrderResponse:
        """
        إنشاء طلب مختبر جديد من شاشة الطبيب باختيار التحاليل الفردية:
        1. التحقق من وجود الزيارة (tbVisits).
        2. التحقق من وجود كل تحليل فردي في tbLabTestComponents.
        3. حفظ رأس الطلب (tbLabOrders) والبنود (tbLabOrderItems) في معاملة واحدة.
        """
        visit = self.db.scalar(select(Visit).where(Visit.visit_id == data.visit_id)) # البحث عن الزيارة الطبية
        if not visit:                                                # إذا لم توجد الزيارة في قاعدة البيانات
            raise HTTPException(
                status_code=status.HTTP_404_NOT_FOUND,               # إرجاع رمز 404
                detail="الزيارة الطبية غير موجودة في النظام.",       # رسالة الخطأ للواجهة
            )

        try:
            new_order = self.order_repo.create_without_commit({      # إنشاء رأس الطلب في الذاكرة
                "visit_id": data.visit_id,                           # ربط الطلب برقم الزيارة
                "description": data.description,                     # ملاحظات الطبيب للمخبري
                "order_status": "Pending",                           # تعيين الحالة الابتدائية: قيد الانتظار
            })
            self.db.flush()                                          # توليد lab_order_id فوراً لربط البنود به

            for comp_id in dict.fromkeys(data.component_ids):        # إزالة التكرار مع الحفاظ على ترتيب اختيار الطبيب
                comp = self.component_repo.get_by_id(comp_id)        # التحقق من وجود التحليل الفردي في الدليل
                if not comp:                                         # إذا كان رقم التحليل غير صحيح
                    raise HTTPException(
                        status_code=status.HTTP_404_NOT_FOUND,       # إرجاع رمز 404
                        detail=f"التحليل رقم ({comp_id}) غير موجود في دليل المختبر.", # رسالة توضيحية
                    )

                self.item_repo.create_without_commit({               # إنشاء بند تحليل فردي في tbLabOrderItems
                    "lab_order_id": new_order.lab_order_id,          # ربط البند برأس الطلب
                    "lab_test_component_id": comp_id,                # ربط البند بالتحليل الفردي المختار
                    "order_status": "Pending",                       # حالة البند الابتدائية: قيد الانتظار
                })

            self.db.commit()                                         # تثبيت الطلب وجميع بنوده معاً في قاعدة البيانات
            row = self.order_repo.get_order_with_details_by_id(new_order.lab_order_id) # جلب الطلب كاملاً بتفاصيله
            return self._map_order_response(row)                     # تحويل الصف إلى استجابة كاملة للواجهة

        except HTTPException:
            self.db.rollback()                                       # التراجع عند الخطأ المنطقي
            raise                                                    # إعادة رفع الخطأ
        except Exception as error:
            self.db.rollback()                                       # التراجع عند أي خطأ غير متوقع
            raise InternalServerException("إنشاء طلب مختبر", error)  # إرجاع خطأ خادم داخلي

    def get_orders(
        self,
        current_user,
        order_status: Optional[str] = None,
        medical_file_id: Optional[int] = None,
    ) -> List[LabOrderResponse]:
        """جلب طلبات المختبر مع عزل المنشآت (لشاشة المخبري أو لملف المريض)"""
        facility_filter = None if current_user.RoleId == 1 else current_user.FacilityId # مدير المنصة يرى الكل، وغيره يرى عيادته فقط
        rows = self.order_repo.get_orders_with_details(              # استدعاء المستودع لجلب الطلبات وتفاصيلها
            facility_id=facility_filter,                             # تمرير فلتر المنشأة
            order_status=order_status,                               # تمرير فلتر الحالة إن وُجد
            medical_file_id=medical_file_id,                         # تمرير فلتر الملف الطبي إن وُجد
        )
        return [self._map_order_response(row) for row in rows]       # تحويل جميع الصفوف إلى قائمة LabOrderResponse

    def update_order_status(self, lab_order_id: int, data: LabOrderStatusUpdate) -> LabOrderResponse:
        """تحديث حالة الطلب (مثل: تأكيد سحب العينة SampleCollected أو قيد التحليل In-Progress)"""
        order = self.order_repo.get_by_id(lab_order_id)              # جلب الطلب للتحقق من وجوده
        if not order:                                                # إذا لم يوجد الطلب
            raise HTTPException(
                status_code=status.HTTP_404_NOT_FOUND,               # إرجاع 404
                detail="طلب المختبر غير موجود.",                     # رسالة الخطأ
            )

        order.order_status = data.order_status                       # تحديث حالة الطلب الرئيسية
        for item in order.items:                                     # المرور على بنود الطلب
            if item.order_status != "Completed":                     # تحديث البنود التي لم تكتمل بعد فقط
                item.order_status = data.order_status                # مساواة حالة البند بحالة الطلب

        self.db.commit()                                             # حفظ التعديل في قاعدة البيانات
        row = self.order_repo.get_order_with_details_by_id(lab_order_id) # إعادة جلب الطلب بتفاصيله المحدثة
        return self._map_order_response(row)                         # إرجاع الطلب المحدث للواجهة

    def submit_order_results(
        self,
        lab_order_id: int,
        data: LabOrderResultsSubmit,
        current_user=None,
    ) -> LabOrderResponse:
        """
        حفظ نتائج التحاليل المدخلة من فني المختبر مع التقييم التلقائي:
        1. التحقق من وجود الطلب.
        2. جلب الوحدة والمعدل الطبيعي من التحليل تلقائياً إن لم تُرسل.
        3. حساب result_status تلقائياً (Normal / High / Low) إذا لم يُرسل.
        4. حفظ النتيجة في tbLabResults مع verified_by وإكمال الطلب.
        """
        order = self.order_repo.get_by_id(lab_order_id)              # جلب الطلب للتحقق من وجوده
        if not order:                                                # إذا لم يوجد الطلب
            raise HTTPException(
                status_code=status.HTTP_404_NOT_FOUND,               # إرجاع 404
                detail="طلب المختبر غير موجود.",                     # رسالة الخطأ
            )

        items_map = {item.lab_order_item_id: item for item in order.items} # قاموس للوصول السريع لبنود هذا الطلب

        try:
            completed_item_ids = set()                               # مجموعة لتتبع أرقام البنود التي حُفظت نتائجها
            for res in data.results:                                 # المرور على كل نتيجة مدخلة من المخبري
                order_item = items_map.get(res.lab_order_item_id)    # جلب البند المطابق من الطلب
                if not order_item:                                   # التحقق أن البند يتبع فعلاً هذا الطلب
                    raise HTTPException(
                        status_code=status.HTTP_404_NOT_FOUND,       # إرجاع 404
                        detail=f"بند الطلب رقم ({res.lab_order_item_id}) لا يتبع هذا الطلب.", # رسالة الخطأ
                    )

                comp = order_item.component                          # جلب كائن التحليل الفردي المرتبط بالبند
                unit = res.unit or (comp.unit if comp else None)     # أخذ وحدة القياس من المرسل أو من الدليل تلقائياً
                ref_range = res.reference_range or (comp.default_reference_range if comp else None) # أخذ المعدل الطبيعي

                # حساب التقييم تلقائياً (Normal / High / Low) إذا لم يرسله المخبري يدوياً
                computed_status = res.result_status or self._evaluate_result_status(res.result_value, ref_range)

                self.result_repo.create_without_commit({             # إضافة النتيجة في tbLabResults مؤقتاً
                    "lab_order_item_id": res.lab_order_item_id,      # ربط النتيجة ببند الطلب
                    "result_value": res.result_value,                # القيمة المقاسة
                    "unit": unit,                                    # وحدة القياس
                    "reference_range": ref_range,                    # المعدل الطبيعي المرجعي
                    "result_status": computed_status,                # التقييم المحسوب تلقائياً
                    "verified_by": current_user.UserId if current_user else None, # تسجيل رقم المخبري المُعتمد
                })
                completed_item_ids.add(res.lab_order_item_id)        # تسجيل البند في قائمة المكتملة

            for item in order.items:                                 # تحديث حالة كل بند تم إدخال نتيجته
                if item.lab_order_item_id in completed_item_ids:     # التحقق أن البند ضمن المدخلة نتائجه
                    item.order_status = "Completed"                  # تغيير حالة البند إلى مكتمل

            order.order_status = "Completed"                         # تغيير حالة الطلب الرئيسية إلى مكتمل
            self.db.commit()                                         # حفظ جميع النتائج والحالات معاً

            row = self.order_repo.get_order_with_details_by_id(lab_order_id) # جلب الطلب مع نتائجه الجديدة
            return self._map_order_response(row)                     # إرجاع الاستجابة الكاملة للواجهة

        except IntegrityError:
            self.db.rollback()                                       # التراجع عند مخالفة قيود قاعدة البيانات
            raise HTTPException(
                status_code=status.HTTP_400_BAD_REQUEST,             # إرجاع 400
                detail="تأكد من صحة أرقام بنود الطلب.",              # رسالة الخطأ
            )
        except HTTPException:
            self.db.rollback()                                       # التراجع عند الخطأ المنطقي
            raise                                                    # إعادة تمرير الخطأ
        except Exception as error:
            self.db.rollback()                                       # التراجع عند أي خطأ غير متوقع
            raise InternalServerException("حفظ نتائج المختبر", error) # إرجاع خطأ خادم داخلي

    def _evaluate_result_status(self, result_value: str, reference_range: Optional[str]) -> str:
        """حساب تقييم النتيجة تلقائياً (Normal / High / Low) بمقارنة الرقم مع المعدل الطبيعي"""
        if not reference_range:                                      # إذا لم يكن للتحليل معدل طبيعي محدد
            return "Normal"                                          # اعتبرها طبيعية افتراضياً

        try:
            val = float(result_value.strip())                        # محاولة تحويل القيمة المدخلة إلى رقم عشري
        except ValueError:
            return "Normal"                                          # إذا كانت النتيجة نصية (مثل Negative/Positive)

        range_match = re.match(r"^\s*([0-9.]+)\s*-\s*([0-9.]+)\s*$", reference_range) # مطابقة مدى مثل "70 - 99"
        if range_match:
            low, high = float(range_match.group(1)), float(range_match.group(2)) # استخراج الحد الأدنى والأعلى
            if val < low:                                            # إذا كانت القيمة أقل من الحد الأدنى
                return "Low"                                         # النتيجة منخفضة
            if val > high:                                           # إذا كانت القيمة أعلى من الحد الأعلى
                return "High"                                        # النتيجة مرتفعة
            return "Normal"                                          # داخل المدى الطبيعي

        lt_match = re.match(r"^\s*<=?\s*([0-9.]+)\s*$", reference_range) # مطابقة صيغة مثل "< 200"
        if lt_match and val > float(lt_match.group(1)):              # إذا تجاوزت الحد الأقصى المسموح
            return "High"                                            # النتيجة مرتفعة

        gt_match = re.match(r"^\s*>=?\s*([0-9.]+)\s*$", reference_range) # مطابقة صيغة مثل "> 40"
        if gt_match and val < float(gt_match.group(1)):              # إذا قلت عن الحد الأدنى المطلوب
            return "Low"                                             # النتيجة منخفضة

        return "Normal"                                              # القيمة طبيعية

    def _map_order_response(self, row) -> LabOrderResponse:
        """دالة مساعدة لتحويل صف الاستعلام إلى نموذج LabOrderResponse متكامل للواجهة"""
        order, patient_name, record_num, doctor_name = row           # تفكيك صف الاستعلام القادم من المستودع

        mapped_items: List[LabOrderItemResponse] = []                # تهيئة قائمة البنود المحولة
        for item in order.items:                                     # المرور على كل بند داخل الطلب
            comp = item.component                                    # جلب كائن التحليل الفردي المطلوب
            test = comp.lab_test if comp else None                   # جلب كائن القسم التابع له

            mapped_results = [                                       # تحويل النتائج المحفوظة لهذا البند
                LabResultResponse(
                    lab_result_id=r.lab_result_id,                   # رقم النتيجة
                    lab_order_item_id=r.lab_order_item_id,           # رقم بند الطلب
                    lab_test_component_id=comp.lab_test_component_id if comp else None, # رقم التحليل الفردي
                    component_name=comp.component_name if comp else None, # اسم التحليل الفردي
                    component_code=comp.component_code if comp else None, # كود التحليل الفردي
                    result_value=r.result_value,                     # القيمة المقاسة
                    unit=r.unit,                                     # وحدة القياس
                    reference_range=r.reference_range,               # المعدل الطبيعي
                    result_status=r.result_status,                   # التقييم (Normal/High/Low)
                    result_date=r.result_date,                       # تاريخ اعتماد النتيجة
                    verified_by=r.verified_by,                       # رقم المخبري المُعتمد
                )
                for r in item.results                                # التكرار على نتائج البند
            ]

            mapped_items.append(                                     # إضافة البند المحول إلى القائمة
                LabOrderItemResponse(
                    lab_order_item_id=item.lab_order_item_id,        # رقم البند
                    lab_test_component_id=item.lab_test_component_id, # رقم التحليل الفردي
                    lab_test_id=test.lab_test_id if test else None,  # رقم القسم الرئيسي
                    test_name=test.test_name if test else None,      # اسم القسم الرئيسي
                    component_name=comp.component_name if comp else None, # اسم التحليل الفردي
                    component_code=comp.component_code if comp else None, # كود التحليل الفردي
                    unit=comp.unit if comp else None,                # وحدة القياس
                    default_reference_range=comp.default_reference_range if comp else None, # المعدل الطبيعي
                    order_status=item.order_status,                  # حالة البند
                    notes=item.notes,                                # ملاحظات البند
                    results=mapped_results,                          # النتائج المسجلة
                )
            )

        return LabOrderResponse(                                     # إرجاع كائن الطلب الكامل للواجهة
            lab_order_id=order.lab_order_id,                         # رقم الطلب
            visit_id=order.visit_id,                                 # رقم الزيارة
            order_date=order.order_date,                             # تاريخ الطلب
            description=order.description,                           # ملاحظات الطبيب
            order_status=order.order_status,                         # حالة الطلب
            patient_name=patient_name,                               # اسم المريض
            record_num=record_num,                                   # رقم الملف الطبي
            doctor_name=doctor_name,                                 # اسم الطبيب
            items=mapped_items,                                      # قائمة التحاليل الفردية المطلوبة
        )