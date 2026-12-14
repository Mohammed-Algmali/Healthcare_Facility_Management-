
# ==============================================================================
# موديلات نظام الصلاحيات الهرمي
#
# يتكون نظام الصلاحيات من ثلاثة جداول:
#
# 1. tbPermissions:
#    كتالوج مركزي يحتوي على جميع صلاحيات النظام.
#    أنواع الصلاحيات:
#       PAGE   : السماح بدخول واجهة معينة.
#       ACTION : السماح بتنفيذ عملية معينة.
#       FIELD  : السماح بتعديل حقل معين.
#
# 2. tbRolePermissions:
#    يربط الأدوار بالصلاحيات الافتراضية التي يرثها أعضاء الدور.
#    كما يحدد نطاق البيانات المسموح بالوصول إليها.
#
# 3. tbUserFacilityPermissions:
#    يحفظ الاستثناءات الفردية لعضوية المستخدم في المنشأة.
#    يسمح بمنح صلاحية إضافية أو منع صلاحية موروثة من الدور.
#
# آلية احتساب الصلاحيات:
#    - وجود استثناء للعضوية: يتم تطبيق الاستثناء.
#    - عدم وجود استثناء: يتم الرجوع إلى صلاحيات الدور.
#    - عدم وجود الصلاحية في المصدرين: تعتبر الصلاحية ممنوعة.
# ==============================================================================


# استيراد أنواع التاريخ والوقت
from datetime import datetime

# استيراد أنواع البيانات المستخدمة في تعريف الحقول
from typing import Optional, List

# استيراد أنواع الأعمدة والقيود ودوال قاعدة البيانات
from sqlalchemy import (
    BigInteger,
    Boolean,
    String,
    DateTime,
    ForeignKey,
    UniqueConstraint,
    func,
    text,
)

# استيراد أدوات تعريف الأعمدة والعلاقات في SQLAlchemy
from sqlalchemy.orm import Mapped, mapped_column, relationship

# استيراد Base الذي ترث منه جميع موديلات قاعدة البيانات
from app.core.database import Base


# توحيد نوع المفتاح الأساسي المستخدم في جداول الصلاحيات
PKBigInt = BigInteger


# ==============================================================================
# 1. كتالوج الصلاحيات
# ==============================================================================

class Permission(Base):
    """
    موديل جدول tbPermissions المسؤول عن تعريف صلاحيات النظام.

    يحتوي الجدول على جميع الصلاحيات المتاحة في النظام،
    ولا يحدد بنفسه المستخدم أو الدور الذي يمتلك تلك الصلاحيات.

    يدعم ثلاثة أنواع رئيسية:
        PAGE   : صلاحيات دخول الواجهات.
        ACTION : صلاحيات تنفيذ العمليات.
        FIELD  : صلاحيات تعديل حقول محددة.

    كما يدعم إنشاء صلاحيات فرعية مرتبطة بصلاحية رئيسية
    باستخدام ParentPermissionId.
    """

    # تحديد اسم الجدول في قاعدة البيانات
    __tablename__ = "tbPermissions"

    # --------------------------------------------------------------------------
    # الحقول الأساسية
    # --------------------------------------------------------------------------

    # المعرف الأساسي للصلاحية، ويتم إنشاؤه تلقائياً
    PermissionId: Mapped[int] = mapped_column(
        PKBigInt,
        primary_key=True,
        autoincrement=True,
    )

    # رمز الصلاحية الفريد الذي يستخدمه النظام في عمليات التحقق
    # مثال: facilities.update
    PermissionCode: Mapped[str] = mapped_column(
        String(150),
        unique=True,
        nullable=False,
        index=True,
    )

    # الاسم العربي للصلاحية الذي يظهر في واجهة إدارة الصلاحيات
    PermissionName: Mapped[str] = mapped_column(
        String(100),
        nullable=False,
    )

    # وصف اختياري يوضح وظيفة الصلاحية
    PermissionDescription: Mapped[Optional[str]] = mapped_column(
        String(255),
        nullable=True,
    )

    # رمز الوحدة التي تنتمي إليها الصلاحية
    # مثال: facilities أو employees أو patients
    # يستخدم لتجميع الصلاحيات حسب وحدات النظام
    ModuleCode: Mapped[str] = mapped_column(
        String(50),
        nullable=False,
        index=True,
    )

    # تحديد نوع الصلاحية:
    # PAGE   : صلاحية دخول واجهة.
    # ACTION : صلاحية تنفيذ عملية.
    # FIELD  : صلاحية تعديل حقل.
    PermissionType: Mapped[str] = mapped_column(
        String(30),
        nullable=False,
        default="ACTION",
    )

    # --------------------------------------------------------------------------
    # الحقول الخاصة بالتسلسل الهرمي للصلاحيات
    # --------------------------------------------------------------------------

    # معرف الصلاحية الرئيسية التي تتبع لها هذه الصلاحية
    #
    # مثال:
    # facilities.update هي الصلاحية الرئيسية.
    # facilities.update.phone صلاحية فرعية تابعة لها.
    #
    # تكون القيمة NULL للصلاحيات الرئيسية التي لا تتبع لصلاحية أخرى.
    ParentPermissionId: Mapped[Optional[int]] = mapped_column(
        PKBigInt,
        ForeignKey(
            "tbPermissions.PermissionId",
            ondelete="SET NULL",
        ),
        nullable=True,
        index=True,
    )

    # اسم الحقل المستهدف عندما يكون نوع الصلاحية FIELD
    #
    # مثال:
    # FacilityPhone
    # FacilityEmail
    # FacilityAddress
    #
    # تكون القيمة NULL عندما لا تكون الصلاحية خاصة بحقل معين.
    TargetField: Mapped[Optional[str]] = mapped_column(
        String(100),
        nullable=True,
    )

    # تحديد ما إذا كانت الصلاحية مفعلة في النظام
    # الصلاحيات غير النشطة لا ينبغي منحها أو تطبيقها.
    IsActive: Mapped[bool] = mapped_column(
        Boolean,
        nullable=False,
        default=True,
        server_default=text("TRUE"),
    )

    # تاريخ إنشاء الصلاحية في قاعدة البيانات
    CreatedAt: Mapped[datetime] = mapped_column(
        DateTime,
        server_default=func.now(),
        nullable=False,
    )

    # تاريخ آخر تعديل على بيانات الصلاحية
    # يتم تحديثه عند تعديل السجل.
    UpdatedAt: Mapped[Optional[datetime]] = mapped_column(
        DateTime,
        onupdate=func.now(),
        nullable=True,
    )

    # --------------------------------------------------------------------------
    # العلاقات
    # --------------------------------------------------------------------------

    # العلاقة مع الصلاحية الرئيسية
    # تسمح بمعرفة الصلاحية التي تتبع لها الصلاحية الحالية.
    parent: Mapped[Optional["Permission"]] = relationship(
        "Permission",
        remote_side=[PermissionId],
        back_populates="children",
    )

    # العلاقة مع الصلاحيات الفرعية
    # تسمح بجلب جميع الصلاحيات التابعة للصلاحية الرئيسية.
    children: Mapped[List["Permission"]] = relationship(
        "Permission",
        back_populates="parent",
    )

    # العلاقة مع جدول صلاحيات الأدوار
    # تسمح بمعرفة الأدوار التي تم ربطها بهذه الصلاحية.
    role_permissions: Mapped[List["RolePermission"]] = relationship(
        "RolePermission",
        back_populates="permission",
    )

    # العلاقة مع جدول استثناءات عضويات المستخدمين
    # تسمح بمعرفة العضويات التي لديها منح أو منع خاص لهذه الصلاحية.
    user_facility_permissions: Mapped[
        List["UserFacilityPermission"]
    ] = relationship(
        "UserFacilityPermission",
        back_populates="permission",
    )


# ==============================================================================
# 2. الصلاحيات الافتراضية للأدوار
# ==============================================================================

class RolePermission(Base):
    """
    موديل جدول tbRolePermissions المسؤول عن ربط الأدوار بالصلاحيات.

    يحدد الصلاحيات الافتراضية التي يمتلكها كل دور.

    عند تسجيل دخول المستخدم، يتم الرجوع إلى هذا الجدول
    لمعرفة الصلاحيات التي يرثها من دوره في المنشأة.

    كما يدعم تحديد نطاق البيانات من خلال DataScope.
    """

    # تحديد اسم الجدول في قاعدة البيانات
    __tablename__ = "tbRolePermissions"

    # --------------------------------------------------------------------------
    # القيود
    # --------------------------------------------------------------------------

    # منع ربط الصلاحية نفسها بالدور نفسه أكثر من مرة
    # يسمح للدور بامتلاك الصلاحية مرة واحدة فقط.
    __table_args__ = (
        UniqueConstraint(
            "RoleId",
            "PermissionId",
            name="uq_role_permission",
        ),
    )

    # --------------------------------------------------------------------------
    # الحقول الأساسية
    # --------------------------------------------------------------------------

    # المعرف الأساسي لسجل ربط الدور بالصلاحية
    RolePermissionId: Mapped[int] = mapped_column(
        PKBigInt,
        primary_key=True,
        autoincrement=True,
    )

    # معرف الدور الذي نريد منحه الصلاحية
    # يرتبط بجدول tbRoles.
    RoleId: Mapped[int] = mapped_column(
        BigInteger,
        ForeignKey(
            "tbRoles.RoleId",
            ondelete="CASCADE",
        ),
        nullable=False,
        index=True,
    )

    # معرف الصلاحية التي سيتم منحها للدور
    # يرتبط بجدول tbPermissions.
    PermissionId: Mapped[int] = mapped_column(
        PKBigInt,
        ForeignKey(
            "tbPermissions.PermissionId",
            ondelete="CASCADE",
        ),
        nullable=False,
        index=True,
    )

    # نطاق البيانات الذي يسمح به هذا الربط
    #
    # ALL      : السماح بالوصول إلى جميع المنشآت.
    # ASSIGNED : السماح بالوصول إلى المنشأة المرتبطة بالعضوية.
    # None     : الصلاحية لا تحتاج إلى نطاق بيانات.
    DataScope: Mapped[Optional[str]] = mapped_column(
        String(20),
        nullable=True,
    )

    # تاريخ منح الصلاحية للدور
    CreatedAt: Mapped[datetime] = mapped_column(
        DateTime,
        server_default=func.now(),
        nullable=False,
    )

    # معرف المستخدم الذي قام بمنح الصلاحية للدور
    # يسمح بتتبع من قام بإجراء التعديل.
    CreatedBy: Mapped[Optional[int]] = mapped_column(
        BigInteger,
        ForeignKey(
            "Users.UserId",
            ondelete="SET NULL",
        ),
        nullable=True,
    )

    # --------------------------------------------------------------------------
    # العلاقات
    # --------------------------------------------------------------------------

    # العلاقة مع جدول الصلاحيات
    # تسمح بالوصول إلى تفاصيل الصلاحية المرتبطة بالدور.
    permission: Mapped["Permission"] = relationship(
        "Permission",
        back_populates="role_permissions",
    )

    # العلاقة مع جدول الأدوار
    # تسمح بمعرفة الدور الذي يمتلك هذه الصلاحية.
    role: Mapped["Role"] = relationship(
        "Role",
        back_populates="role_permissions",
    )


# ==============================================================================
# 3. استثناءات وتفويضات العضويات الفردية
# ==============================================================================

class UserFacilityPermission(Base):
    """
    موديل جدول tbUserFacilityPermissions المسؤول عن
    منح أو منع صلاحيات إضافية لعضوية مستخدم محددة.

    يستخدم هذا الجدول لتخصيص صلاحيات مستخدم معين
    دون الحاجة إلى تغيير الصلاحيات الافتراضية للدور.

    حالات الاستثناء:

        IsGranted = True:
            منح الصلاحية للعضوية بصورة استثنائية.

        IsGranted = False:
            منع الصلاحية عن العضوية حتى لو كانت موروثة من الدور.

        عدم وجود سجل:
            الرجوع إلى الصلاحيات الممنوحة للدور.

    كما يسمح بتحديد نطاق خاص للصلاحية من خلال DataScope.
    """

    # تحديد اسم الجدول في قاعدة البيانات
    __tablename__ = "tbUserFacilityPermissions"

    # --------------------------------------------------------------------------
    # القيود
    # --------------------------------------------------------------------------

    # منع تكرار الصلاحية نفسها للعضوية نفسها
    # كل عضوية يمكن أن تمتلك سجلاً واحداً فقط لكل صلاحية.
    __table_args__ = (
        UniqueConstraint(
            "UserFacilityId",
            "PermissionId",
            name="uq_user_facility_permission",
        ),
    )

    # --------------------------------------------------------------------------
    # الحقول الأساسية
    # --------------------------------------------------------------------------

    # المعرف الأساسي لسجل الاستثناء الفردي
    UserFacilityPermissionId: Mapped[int] = mapped_column(
        PKBigInt,
        primary_key=True,
        autoincrement=True,
    )

    # معرف عضوية المستخدم في المنشأة
    # يحدد العضوية التي ينطبق عليها هذا الاستثناء.
    UserFacilityId: Mapped[int] = mapped_column(
        BigInteger,
        ForeignKey(
            "tbUserFacilities.user_facility_id",
            ondelete="CASCADE",
        ),
        nullable=False,
        index=True,
    )

    # معرف الصلاحية التي نريد منحها أو منعها
    # يرتبط بجدول tbPermissions.
    PermissionId: Mapped[int] = mapped_column(
        PKBigInt,
        ForeignKey(
            "tbPermissions.PermissionId",
            ondelete="CASCADE",
        ),
        nullable=False,
        index=True,
    )

    # تحديد نتيجة الاستثناء الفردي
    #
    # True  : منح الصلاحية للعضوية.
    # False : منع الصلاحية عن العضوية.
    IsGranted: Mapped[bool] = mapped_column(
        Boolean,
        nullable=False,
        default=True,
        server_default=text("TRUE"),
    )

    # نطاق البيانات الخاص بهذا الاستثناء
    #
    # ALL      : جميع المنشآت، بشرط امتلاك المفوِّض لهذا النطاق.
    # ASSIGNED : المنشأة المرتبطة بالعضوية.
    # None     : استخدام نطاق الصلاحية الموروثة من الدور.
    DataScope: Mapped[Optional[str]] = mapped_column(
        String(20),
        nullable=True,
    )

    # تاريخ إنشاء الاستثناء أو التفويض
    CreatedAt: Mapped[datetime] = mapped_column(
        DateTime,
        server_default=func.now(),
        nullable=False,
    )

    # معرف المستخدم الذي قام بإنشاء الاستثناء
    # يستخدم لمعرفة من منح الصلاحية أو منعها.
    CreatedBy: Mapped[Optional[int]] = mapped_column(
        BigInteger,
        ForeignKey(
            "Users.UserId",
            ondelete="SET NULL",
        ),
        nullable=True,
    )

    # --------------------------------------------------------------------------
    # العلاقات
    # --------------------------------------------------------------------------

    # العلاقة مع جدول الصلاحيات
    # تسمح بمعرفة الصلاحية التي يخصها الاستثناء.
    permission: Mapped["Permission"] = relationship(
        "Permission",
        back_populates="user_facility_permissions",
    )

    # العلاقة مع عضوية المستخدم في المنشأة
    # تسمح بمعرفة العضوية التي تم منحها أو منعها من الصلاحية.
    user_facility: Mapped["UserFacility"] = relationship(
        "UserFacility",
        back_populates="permissions",
    )
