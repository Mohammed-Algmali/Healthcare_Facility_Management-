from datetime import datetime
from typing import Optional

from pydantic import BaseModel, Field
from decimal import Decimal

from app.modules.appointments.enums import AppointmentStatus, VisitType


# البيانات التي ترسلها الواجهة عند حجز موعد للمريض
class AppointmentCreate(BaseModel):
    # رقم الملف الطبي للمريض المحدد
    medical_file_id: int = Field(gt=0)

    # رقم الطبيب الذي اختاره موظف الاستقبال
    Employee_id: int = Field(gt=0)

    # تاريخ الموعد المحجوز ووقته
    appointment_datetime: datetime

    # مبلغ حجز الموعد
    appointment_fee: Decimal = Field(ge=0, max_digits=10, decimal_places=2)

    # نوع الزيارة التي سينشئها النظام مع الموعد
    visit_type: VisitType

    # سبب الحجز أو ملاحظات موظف الاستقبال
    notes: Optional[str] = Field(default=None, max_length=255)


# البيانات التي ترجعها الواجهة الخلفية بعد نجاح الحجز
class AppointmentCreateResponse(BaseModel):
    # رقم الموعد الذي أنشأته قاعدة البيانات
    appointment_id: int

    # حالة الموعد المحفوظة
    appointment_status: AppointmentStatus



# from_attributes=True إعداد في Pydantic يسمح له يقرأ القيم مباشرة من كائن Appointment اللي يرجعه SQLAlchemy.

# مثلًا، بعد حفظ الموعد، لو الراوتر يرجّع return appointment ويستخدم AppointmentCreateResponse كنموذج للرد، يقدر Pydantic يقرأ appointment.appointment_id و`appointment.appointment_status` ويجهّز الرد تلقائيًا. كذا ما تحتاج تنسخ القيم يدويًا إلى قاموس.

# خلِّ السطر داخل AppointmentCreateResponse. هو إعداد لطريقة القراءة فقط، وما يضيف أي عمود لقاعدة البيانات.
    # قراءة رقم الموعد وحالته مباشرة من كائن Appointment
    model_config = {"from_attributes": True}