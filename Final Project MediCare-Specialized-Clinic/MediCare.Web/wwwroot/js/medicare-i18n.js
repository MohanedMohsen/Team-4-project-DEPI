(function () {
    "use strict";

    const LANG_KEY = "mc_lang";
    const THEME_KEY = "mc_theme";

    const RTL_CSS = "https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.rtl.min.css";
    const LTR_CSS = "https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css";

    // Key-based translations (for explicit data-i18n elements)
    const DICT = {
        ar: {
            // Common & Nav
            "nav.workflow": "آلية العمل",
            "nav.doctors": "الأطباء",
            "nav.pricing": "الخدمات والأسعار",
            "nav.book": "حجز موعد",
            "nav.dashboard": "لوحة التحكم",
            "nav.staff_login": "دخول الفريق الطبي",
            "nav.book_now": "احجز الآن",
            "nav.back_clinic": "العودة للعيادة",
            "nav.toggle_menu": "تبديل القائمة",
            "nav.lang_label": "EN",
            "nav.lang_title": "التبديل إلى الإنجليزية",
            "nav.theme_title": "تبديل المظهر",

            // Footer
            "footer.eyebrow": "تواصل معنا",
            "footer.line1": "رعاية طبية",
            "footer.line2": "تبدأ بضغطة زر",
            "footer.line3": "بدون انتظار.",
            "footer.cta": "احجز موعدك الآن",
            "footer.brand_sub": "إدارة عيادة منظمة",
            "footer.privacy": "الخصوصية",

            // Landing Hero & Stage
            "hero.eyebrow_tag": "رعاية طبية متخصصة",
            "hero.title": "صحتك تستحق رعاية أفضل.",
            "hero.subtitle_hl": "وموعدًا أسهل.",
            "hero.desc": "رعاية طبية متخصصة، وأطباء تثق بهم، وتجربة حجز سهلة في خطوات بسيطة.",
            "hero.cta": "احجز موعدك الآن",
            "hero.browse": "تصفح الخدمات والأسعار",
            "hero.proof_doctors": "أطباء متخصصون",
            "hero.proof_services": "خدمات طبية",
            "hero.proof_instant": "حجز بدون حساب",
            "hero.direct_booking": "حجز مباشر",
            "hero.pick_slot": "الموعد المختار",
            "hero.specialty_default": "العيادات التخصصية",
            "hero.slots_today": "المواعيد المتاحة",
            "hero.service_default": "كشف طبي",
            "hero.wa_title": "تأكيد فوري عبر واتساب",
            "hero.wa_sub": "تثبيت رقم المريض والموعد",
            "hero.wa_code": "كود التحقق",
            "hero.wa_desc": "رسالة واحدة عبر واتساب لتأكيد الحجز وإضافة المريض لقائمة الطبيب.",
            "hero.wa_foot": "روشتة PDF موثقة برمز QR",
            "hero.rx_title": "الروشتة الإلكترونية",
            "hero.rx_sub": "PDF بمقاس A4",
            "hero.rx_qr": "QR موثق",
            "hero.rx_foot": "طباعة فورية وإرسال تلقائي",

            // Landing Workflow
            "wf.eyebrow": "آلية العمل",
            "wf.title1": "من الحجز إلى الروشتة.",
            "wf.title2": "تجربة طبية بلا تعقيد.",
            "wf.sub": "ثلاث خطوات واضحة تضمن دقة الموعد، تنظيم قائمة الانتظار، وتوثيق الوصفة الطبية.",
            "wf.s1_title": "حجز مباشر بدون حساب",
            "wf.s1_desc": "اختر الطبيب والخدمة والتاريخ لتظهر لك المواعيد المتاحة فعلياً وفق جدول الطبيب وإجازاته دون أي خطوات تسجيل معقدة.",
            "wf.s1_slots": "المواعيد المتاحة",
            "wf.s2_title": "تأكيد واستعلام عبر واتساب",
            "wf.s2_desc": "أكّد حجزك برسالة التحقق، أو احجز واستعلم عن ترتيبك الحالي في الطابور وألغِ الموعد مباشرة من محادثة واتساب.",
            "wf.s2_msg_label": "رسالة المريض:",
            "wf.s2_msg_body": "تأكيد حجز",
            "wf.s2_msg_ok": "تم التحقق من رقمك وتأكيد الموعد",
            "wf.s3_title": "روشتة إلكترونية موثقة",
            "wf.s3_desc": "ملف زيارة منظم مع العلامات الحيوية والأدوية الموصوفة، يُصدر كروشتة A4 قابلة للطباعة أو التحميل برمز تحقق QR.",
            "wf.s3_foot": "مطبوعة وموثقة بتوقيع الطبيب المعتمد",

            // Landing Doctors & Pricing
            "doc.eyebrow": "الفريق الطبي",
            "doc.title": "خبرة تثق بها.",
            "doc.title_muted": "ورعاية تستحقها.",
            "doc.sub": "نخبة من الكفاءات الطبية لتقديم رعاية متخصصة واهتمام حقيقي بصحتك.",
            "doc.slot_duration": "مدة الموعد",
            "doc.avg_consult": "متوسط الكشف",
            "doc.minutes": "دقيقة",
            "doc.book_with": "احجز موعد مع الطبيب",
            "price.eyebrow": "الخدمات الطبية",
            "price.title": "الخدمات والأسعار.",
            "price.title_muted": "وضوح تام قبل الحجز.",
            "price.sub": "جميع الكشوفات والاستشارات المتاحة حالياً بمدتها وتكلفتها المعتمدة.",
            "price.goto_book": "الانتقال لصفحة الحجز",
            "price.duration": "المدة:",
            "price.currency": "ج.م",
            "price.currency_full": "جنيه مصري",
            "price.book_service": "احجز الخدمة",

            // Privacy & Error
            "privacy.title": "سياسة الخصوصية",
            "privacy.body": "تلتزم عيادة MediCare بالحفاظ على سرية وخصوصية بيانات المرضى والسجلات الطبية واستخدامها حصراً لتنظيم المواعيد وتقديم الرعاية الصحية.",
            "error.title": "تعذر إتمام الطلب",
            "error.desc": "حدث خطأ غير متوقع أثناء معالجة طلبك.",
            "error.req_id": "معرف الطلب:",
            "error.home": "العودة للرئيسية",

            // Dashboard Sidebar & Topbar
            "role.admin": "مدير النظام",
            "role.doctor": "طبيب",
            "role.reception": "الاستقبال",
            "side.admin_sec": "الإدارة",
            "side.admin_home": "الرئيسية",
            "side.admin_settings": "إعدادات العيادة والعربون",
            "side.admin_services": "الخدمات والأسعار",
            "side.admin_users": "المستخدمون",
            "side.admin_hours": "مواعيد العمل",
            "side.admin_vacations": "الإجازات (TimeOff)",
            "side.admin_audit": "سجل التدقيق",
            "side.rec_sec": "الاستقبال",
            "side.rec_today": "لوحة اليوم",
            "side.rec_quick": "حجز سريع",
            "side.rec_patients": "المرضى",
            "side.doc_sec": "الطبيب",
            "side.doc_queue": "قائمة اليوم",
            "side.doc_schedule": "مواعيدي وإجازاتي",
            "side.doc_patients": "ملفات مرضاي",
            "side.acc_sec": "الحساب",
            "side.profile": "الملف الشخصي",
            "side.public_site": "الموقع العام",
            "top.logout": "خروج",
            "top.menu": "القائمة",

            // Alerts & JS
            "js.confirm_title": "هل أنت متأكد؟",
            "js.confirm_yes": "نعم، تأكيد",
            "js.confirm_cancel": "إلغاء",
            "js.am": "ص",
            "js.pm": "م",

            // Booking Page
            "book.title": "احجز موعدك أونلاين",
            "book.subtitle": "اختر الطبيب والخدمة والموعد المناسب، وأكّد الحجز برسالة واتساب واحدة بدون إنشاء حساب.",
            "book.badge": "حجز إلكتروني فوري • بدون حساب",
            "book.step1_short": "بيانات المريض",
            "book.step2_short": "الطبيب والخدمة",
            "book.step3_short": "اختيار الموعد",
            "book.step4_short": "سداد العربون",
            "book.step1_title": "بيانات المريض",
            "book.step1_sub": "أدخل اسمك ورقم الواتساب لاستلام رسالة تأكيد الحجز.",
            "book.patient_name": "الاسم بالكامل",
            "book.patient_name_ph": "مثال: أحمد محمد",
            "book.phone": "رقم الموبايل (واتساب)",
            "book.step2_title": "الطبيب والخدمة والتاريخ",
            "book.step2_sub": "حدد الطبيب المختص ونوع الكشف والتاريخ المناسب لك.",
            "book.doctor": "الطبيب",
            "book.service": "الخدمة الطبية",
            "book.date": "تاريخ الزيارة",
            "book.step3_title": "اختر الوقت المتاح",
            "book.step3_sub": "اضغط على الموعد المناسب من الفترات المتاحة أدناه.",
            "book.legend_avail": "متاح",
            "book.legend_selected": "مختار",
            "book.legend_unavail": "غير متاح",
            "book.slot_avail": "متاح",
            "book.slot_selected": "تم الاختيار",
            "book.slot_booked": "محجوز",
            "book.slots_loading": "جاري تحميل المواعيد المتاحة...",
            "book.slots_empty": "لا توجد مواعيد متاحة في هذا اليوم، اختر يوماً آخر.",
            "book.step4_title": "طريقة سداد العربون",
            "book.step4_sub": "اختر وسيلة الدفع المناسبة لتأكيد الحجز.",
            "book.summary_title": "ملخص الحجز",
            "book.summary_sub": "مراجعة تفاصيل موعدك قبل التسجيل",
            "book.sum_doctor": "الطبيب",
            "book.sum_service": "الخدمة",
            "book.sum_date": "التاريخ",
            "book.sum_time": "الموعد",
            "book.sum_pick_time": "اختر موعداً",
            "book.sum_total": "إجمالي التكلفة",
            "book.submit": "تسجيل وتأكيد الحجز",
            "book.trust_note": "سيتم توجيهك لصفحة التأكيد بكود واتساب فور التسجيل",
            "book.currency": "جنيه مصري"
        },
        en: {
            // Common & Nav
            "nav.workflow": "How It Works",
            "nav.doctors": "Doctors",
            "nav.pricing": "Services & Pricing",
            "nav.book": "Book Appointment",
            "nav.dashboard": "Dashboard",
            "nav.staff_login": "Staff Login",
            "nav.book_now": "Book Now",
            "nav.back_clinic": "Back to Clinic",
            "nav.toggle_menu": "Toggle navigation",
            "nav.lang_label": "عربي",
            "nav.lang_title": "Switch to Arabic",
            "nav.theme_title": "Toggle Theme",

            // Footer
            "footer.eyebrow": "LET'S CONNECT",
            "footer.line1": "Healthcare",
            "footer.line2": "Made Simple,",
            "footer.line3": "Zero Waiting.",
            "footer.cta": "Book Appointment",
            "footer.brand_sub": "Organized Clinic Management",
            "footer.privacy": "Privacy",

            // Landing Hero & Stage
            "hero.eyebrow_tag": "Specialized Medical Care",
            "hero.title": "Your health deserves better care.",
            "hero.subtitle_hl": "And an easier appointment.",
            "hero.desc": "Specialized medical care, doctors you trust, and an effortless booking experience in simple steps.",
            "hero.cta": "Book Your Appointment",
            "hero.browse": "Browse Services & Pricing",
            "hero.proof_doctors": "Specialized Doctors",
            "hero.proof_services": "Medical Services",
            "hero.proof_instant": "No-Account Booking",
            "hero.direct_booking": "Direct Booking",
            "hero.pick_slot": "Selected Slot",
            "hero.specialty_default": "Specialized Clinics",
            "hero.slots_today": "Available Slots",
            "hero.service_default": "Medical Consultation",
            "hero.wa_title": "Instant WhatsApp Confirmation",
            "hero.wa_sub": "Verify patient & lock slot",
            "hero.wa_code": "Verification Code",
            "hero.wa_desc": "One WhatsApp message confirms your booking and adds you to the doctor's queue.",
            "hero.wa_foot": "QR-Verified PDF Prescription",
            "hero.rx_title": "Digital Prescription",
            "hero.rx_sub": "A4 Format PDF",
            "hero.rx_qr": "QR Verified",
            "hero.rx_foot": "Instant print & automatic delivery",

            // Landing Workflow
            "wf.eyebrow": "HOW IT WORKS",
            "wf.title1": "From Booking to Prescription.",
            "wf.title2": "Seamless Medical Experience.",
            "wf.sub": "Three clear steps ensuring accurate scheduling, organized queues, and verified digital prescriptions.",
            "wf.s1_title": "Direct Booking, No Account",
            "wf.s1_desc": "Choose your doctor, service, and date to see real-time available slots based on the doctor's schedule and time off.",
            "wf.s1_slots": "Available Slots",
            "wf.s2_title": "WhatsApp Confirmation & Queue",
            "wf.s2_desc": "Confirm your booking via verification message, check your live queue position, or cancel directly from WhatsApp.",
            "wf.s2_msg_label": "Patient Message:",
            "wf.s2_msg_body": "Confirm Booking",
            "wf.s2_msg_ok": "Phone verified & appointment confirmed",
            "wf.s3_title": "Verified Digital Prescription",
            "wf.s3_desc": "Structured visit record with vitals and medications, exported as an A4 printable PDF with QR verification.",
            "wf.s3_foot": "Printed & verified with authorized doctor signature",

            // Landing Doctors & Pricing
            "doc.eyebrow": "MEDICAL TEAM",
            "doc.title": "Expertise you trust.",
            "doc.title_muted": "Care you deserve.",
            "doc.sub": "Distinguished medical specialists dedicated to attentive, specialized care for your health.",
            "doc.slot_duration": "Slot Duration",
            "doc.avg_consult": "Avg. Consultation",
            "doc.minutes": "min",
            "doc.book_with": "Book with Doctor",
            "price.eyebrow": "MEDICAL SERVICES",
            "price.title": "Services & Pricing.",
            "price.title_muted": "Complete clarity before booking.",
            "price.sub": "All currently available consultations and services with their approved duration and fees.",
            "price.goto_book": "Go to Booking Page",
            "price.duration": "Duration:",
            "price.currency": "EGP",
            "price.currency_full": "EGP",
            "price.book_service": "Book Service",

            // Privacy & Error
            "privacy.title": "Privacy Policy",
            "privacy.body": "MediCare Clinic is committed to safeguarding the confidentiality and privacy of patient data and medical records, using them strictly for appointment scheduling and healthcare delivery.",
            "error.title": "Request Failed",
            "error.desc": "An unexpected error occurred while processing your request.",
            "error.req_id": "Request ID:",
            "error.home": "Back to Home",

            // Dashboard Sidebar & Topbar
            "role.admin": "Administrator",
            "role.doctor": "Doctor",
            "role.reception": "Reception",
            "side.admin_sec": "Administration",
            "side.admin_home": "Overview",
            "side.admin_settings": "Clinic & Deposit Settings",
            "side.admin_services": "Services & Pricing",
            "side.admin_users": "Users",
            "side.admin_hours": "Working Hours",
            "side.admin_vacations": "Vacations (TimeOff)",
            "side.admin_audit": "Audit Logs",
            "side.rec_sec": "Reception",
            "side.rec_today": "Today's Board",
            "side.rec_quick": "Quick Book",
            "side.rec_patients": "Patients",
            "side.doc_sec": "Doctor",
            "side.doc_queue": "Today's Queue",
            "side.doc_schedule": "My Schedule & Time Off",
            "side.doc_patients": "My Patients",
            "side.acc_sec": "Account",
            "side.profile": "Profile",
            "side.public_site": "Public Website",
            "top.logout": "Sign Out",
            "top.menu": "Menu",

            // Alerts & JS
            "js.confirm_title": "Are you sure?",
            "js.confirm_yes": "Yes, confirm",
            "js.confirm_cancel": "Cancel",
            "js.am": "AM",
            "js.pm": "PM",

            // Booking Page
            "book.title": "Book Your Appointment Online",
            "book.subtitle": "Choose your doctor, medical service, and preferred time slot — confirm in one WhatsApp message with no account required.",
            "book.badge": "Instant Online Booking • No Account Needed",
            "book.step1_short": "Patient Info",
            "book.step2_short": "Doctor & Service",
            "book.step3_short": "Time Slot",
            "book.step4_short": "Deposit",
            "book.step1_title": "Patient Information",
            "book.step1_sub": "Enter your full name and WhatsApp number to receive your booking confirmation.",
            "book.patient_name": "Full Name",
            "book.patient_name_ph": "e.g. Ahmed Mohamed",
            "book.phone": "Mobile Number (WhatsApp)",
            "book.step2_title": "Doctor, Service & Date",
            "book.step2_sub": "Select your preferred specialist, consultation type, and visit date.",
            "book.doctor": "Doctor",
            "book.service": "Medical Service",
            "book.date": "Visit Date",
            "book.step3_title": "Select Available Time",
            "book.step3_sub": "Choose your preferred appointment slot from the available times below.",
            "book.legend_avail": "Available",
            "book.legend_selected": "Selected",
            "book.legend_unavail": "Unavailable",
            "book.slot_avail": "Available",
            "book.slot_selected": "Selected",
            "book.slot_booked": "Booked",
            "book.slots_loading": "Loading available time slots...",
            "book.slots_empty": "No available appointments on this date. Please choose another day.",
            "book.step4_title": "Deposit Payment Method",
            "book.step4_sub": "Select your preferred payment method to confirm the booking.",
            "book.summary_title": "Booking Summary",
            "book.summary_sub": "Review your appointment details before confirming",
            "book.sum_doctor": "Doctor",
            "book.sum_service": "Service",
            "book.sum_date": "Date",
            "book.sum_time": "Time",
            "book.sum_pick_time": "Select a time",
            "book.sum_total": "Total Fee",
            "book.submit": "Confirm & Book Appointment",
            "book.trust_note": "You will be redirected to the WhatsApp confirmation page",
            "book.currency": "EGP"
        }
    };

    // Comprehensive exact-phrase dictionary covering 100% of Razor views, Admin, Doctor, Reception, Auth, Booking, Modals & Validation
    const PHRASES_AR_TO_EN = {
        // Clinic Seeded Data & Common Clinic Strings
        "عيادة ميديكير التخصصية": "MediCare Specialized Clinic",
        "عيادة ميديكير": "MediCare Clinic",
        "القاهرة - مدينة نصر - شارع عباس العقاد": "Cairo - Nasr City - Abbas El Akkad St.",
        "د. أحمد منصور": "Dr. Ahmed Mansour",
        "أحمد منصور": "Ahmed Mansour",
        "استشاري الباطنة العامة": "Internal Medicine Consultant",
        "خبرة أكثر من 12 عاماً في تشخيص وعلاج أمراض الباطنة والسكري ومتابعة الأمراض المزمنة.": "Over 12 years of experience in diagnosing and treating internal medicine, diabetes, and chronic conditions.",
        "خبرة أكثر من 12 عاماً في تشخيص وعلاج أمراض الباطنة والمتابعة الدقيقة.": "Over 12 years of experience in diagnosing and treating internal medicine conditions with attentive follow-up.",
        "كشف جديد": "New Consultation",
        "إعادة كشف / استشارة": "Follow-up / Consultation",
        "فحص سريع": "Quick Checkup",
        "أ": "A",

        // Roles & General
        "مدير النظام": "Administrator",
        "مدير نظام (Admin)": "Administrator (Admin)",
        "طبيب": "Doctor",
        "طبيب (Doctor)": "Doctor",
        "الاستقبال": "Reception",
        "استقبال (Reception)": "Reception",
        "-- غير محدد --": "-- Not Specified --",
        "ذكر": "Male",
        "ذكر (Male)": "Male",
        "أنثى": "Female",
        "أنثى (Female)": "Female",
        "العربية": "Arabic",
        "جنيه مصري": "EGP",
        "ج.م": "EGP",
        "دقيقة": "min",
        "مثال: أحمد محمد": "e.g. Ahmed Mohamed",
        "مثال: استشاري الباطنة العامة": "e.g. Internal Medicine Consultant",
        "مثال: Panadol أو بنادول": "e.g. Panadol",
        "مثال: دفعة أولى": "e.g. First installment",
        "مثال: سداد باقي الكشف": "e.g. Remaining consultation balance",

        // Auth & Account
        "تسجيل الدخول": "Sign In",
        "تسجيل الدخول إلى MediCare": "Sign In to MediCare",
        "بوابة الإدارة والأطباء وفريق الاستقبال": "Admin, Doctors & Reception Portal",
        "دخول الفريق الطبي": "Staff Login",
        "البريد الإلكتروني": "Email Address",
        "كلمة المرور": "Password",
        "كلمة المرور الحالية": "Current Password",
        "كلمة المرور الجديدة": "New Password",
        "تأكيد كلمة المرور": "Confirm Password",
        "تذكرني على هذا الجهاز": "Remember me on this device",
        "نسيت كلمة المرور": "Forgot Password",
        "نسيت كلمة المرور؟": "Forgot password?",
        "استعادة كلمة المرور": "Reset Password",
        "أدخل بريدك الإلكتروني وسنرسل لك رابط إعادة التعيين": "Enter your email and we will send you a reset link",
        "إرسال رابط الاستعادة": "Send Reset Link",
        "تعيين كلمة مرور جديدة": "Set New Password",
        "إعادة تعيين كلمة المرور": "Reset Password",
        "اختر كلمة مرور من 8 أحرف على الأقل": "Choose a password of at least 8 characters",
        "حفظ كلمة المرور": "Save Password",
        "العودة لتسجيل الدخول": "Back to Sign In",
        "العودة للدخول": "Back to Login",
        "العودة للعيادة": "Back to Clinic",
        "العودة للرئيسية": "Back to Home",
        "العودة لصفحة العيادة": "Back to Clinic Page",
        "هل أنت مريض وتريد حجز موعد؟": "Are you a patient looking to book?",
        "احجز من هنا بدون حساب": "Book here without an account",
        "غير مصرح": "Unauthorized",
        "ليس لديك صلاحية للوصول": "Access Denied",
        "هذه الصفحة مخصصة لدور وظيفي آخر داخل النظام.": "This page is restricted to a different role in the system.",
        "تم قفل الحساب مؤقتاً": "Account Temporarily Locked",
        "تم تجاوز عدد محاولات الدخول الخاطئة. يرجى المحاولة بعد 15 دقيقة.": "Too many failed login attempts. Please try again in 15 minutes.",
        "الملف الشخصي": "Profile",
        "بيانات الحساب": "Account Details",
        "الاسم الظاهر في النظام ورقم التواصل واللغة المفضلة.": "Display name, contact phone, and preferred language.",
        "الاسم الكامل": "Full Name",
        "الاسم بالكامل": "Full Name",
        "الاسم": "Name",
        "اللغة المفضلة": "Preferred Language",
        "تحديث البيانات": "Update Profile",
        "الأمان وكلمة المرور": "Security & Password",
        "اترك الحقول فارغة إذا لم ترغب في تغيير كلمة المرور الحالية.": "Leave fields blank if you do not want to change your current password.",
        "عرض / إخفاء": "Show / Hide",

        // Booking & Confirmation
        "حجز موعد": "Book Appointment",
        "حجز موعد أونلاين": "Book Appointment Online",
        "احجز موعدك أونلاين": "Book Your Appointment Online",
        "احجز موعدك الآن": "Book Your Appointment",
        "احجز الآن": "Book Now",
        "احجز الخدمة": "Book Service",
        "احجز موعد مع الطبيب": "Book with Doctor",
        "كود التأكيد الخاص بك": "Your Confirmation Code",
        "تم تسجيل طلب الحجز": "Booking Request Recorded",
        "أرسل كود التحقق التالي من رقم واتساب الخاص بك لتأكيد رقمك وموعدك فوراً": "Send the following verification code from your WhatsApp number to confirm your appointment immediately",
        "إرسال كود التأكيد عبر واتساب الآن": "Send Verification Code via WhatsApp Now",
        "بيانات المريض": "Patient Information",
        "رقم الموبايل (واتساب)": "Mobile Number (WhatsApp)",
        "الطبيب والخدمة والتاريخ": "Doctor, Service & Date",
        "الطبيب والخدمة": "Doctor & Service",
        "الطبيب": "Doctor",
        "الخدمة": "Service",
        "الخدمة الطبية": "Medical Service",
        "التاريخ": "Date",
        "تاريخ الزيارة": "Visit Date",
        "الوقت": "Time",
        "الموعد": "Appointment",
        "ملخص الحجز": "Booking Summary",
        "العربون المطلوب:": "Required Deposit:",
        "طريقة سداد العربون": "Deposit Payment Method",
        "كاش بالعيادة": "Cash at Clinic",
        "تحويل بنكي": "Bank Transfer",
        "فودافون كاش": "Vodafone Cash",
        "إنستاباي (InstaPay)": "InstaPay",
        "كاش (Cash)": "Cash",
        "تحويل بنكي (BankTransfer)": "Bank Transfer",
        "فودافون كاش (VodafoneCash)": "Vodafone Cash",
        "إنستاباي:": "InstaPay:",
        "فودافون كاش:": "Vodafone Cash:",
        "تحويل بنكي:": "Bank Transfer:",
        "كاش:": "Cash:",

        // Statuses & Badges
        "قيد الانتظار": "Pending",
        "بانتظار التأكيد": "Awaiting Confirmation",
        "مؤكد": "Confirmed",
        "تم الوصول": "Checked In",
        "وصول": "Check In",
        "وصلوا العيادة (Checked-in)": "Checked-in Patients",
        "بانتظار الدخول (Checked-in)": "Waiting for Doctor (Checked-in)",
        "في الانتظار": "Waiting",
        "جاري الكشف": "In Consultation",
        "تم الكشف": "Completed",
        "مكتملة": "Completed",
        "ملغي": "Cancelled",
        "لم يحضر": "No Show",
        "نشط": "Active",
        "معطل": "Inactive",
        "الحساب نشط": "Account Active",
        "رقم مؤكد": "Verified Number",
        "مدفوع بالكامل": "Fully Paid",
        "إعفاء": "Exempted",
        "متاح": "Available",
        "مختار": "Selected",
        "غير متاح": "Unavailable",

        // Days of week
        "السبت": "Saturday",
        "الأحد": "Sunday",
        "الإثنين": "Monday",
        "الاثنين": "Monday",
        "الثلاثاء": "Tuesday",
        "الأربعاء": "Wednesday",
        "الخميس": "Thursday",
        "الجمعة": "Friday",

        // Admin Area
        "لوحة الإدارة الرئيسية": "Admin Overview",
        "إدارة العيادة": "Clinic Management",
        "إعدادات النظام العامة، الخدمات، حسابات الفريق الطبي، والجداول الزمنية": "System settings, medical services, staff accounts, and schedules",
        "الخدمات النشطة": "Active Services",
        "الأطباء المسجلون": "Registered Doctors",
        "الروشتات الصادرة": "Issued Prescriptions",
        "إعدادات العيادة والعربون": "Clinic & Deposit Settings",
        "اسم العيادة، العنوان، مهل الإلغاء، سياسة العربون، وتعليمات الدفع": "Clinic name, address, cancellation windows, deposit policy, and payment instructions",
        "الخدمات والأسعار": "Services & Pricing",
        "تحديد اسم الخدمة ومدتها الزمنية والتكلفة": "Define service names, durations, and pricing",
        "المستخدمون وتوقيعات الأطباء": "Users & Doctor Signatures",
        "إدارة الأطباء وموظفي الاستقبال والمديرين": "Manage doctors, receptionists, and administrators",
        "مواعيد العمل الأسبوعية": "Weekly Working Hours",
        "تحديد أيام وساعات عمل كل طبيب وفترات الاستراحة": "Configure working days, hours, and breaks for each doctor",
        "الإجازات (TimeOff)": "Vacations (TimeOff)",
        "تسجيل إجازات الأطباء والتحقق من تعارض المواعيد المحجوزة": "Schedule doctor time off and check appointment conflicts",
        "سجل التدقيق": "Audit Logs",
        "سجل التدقيق (Audit Log)": "Audit Log",
        "متابعة العمليات المسجلة داخل النظام": "Track recorded system operations",
        "البيانات الأساسية للعيادة": "Clinic Basic Information",
        "الاسم التجاري، رقم الهاتف وواتساب، وعنوان العيادة الظاهر للمرضى.": "Brand name, phone/WhatsApp, and clinic address shown to patients.",
        "اسم العيادة": "Clinic Name",
        "الاسم التجاري (إنجليزي)": "Brand Name (English)",
        "هاتف العيادة / واتساب": "Clinic Phone / WhatsApp",
        "العنوان": "Address",
        "قواعد الحجز والربط": "Booking & Integration Rules",
        "مهلة الإلغاء، صلاحية الحجز المعلق، الرابط العام، ومعرّف واتساب.": "Cancellation window, pending expiry, public slug, and WhatsApp ID.",
        "مهلة الإلغاء (ساعة)": "Cancellation Window (hrs)",
        "مهلة المعلق (دقيقة)": "Pending Timeout (min)",
        "الرابط العام (Slug)": "Public Slug",
        "سياسة العربون وطرق الدفع": "Deposit Policy & Payment Methods",
        "عند التعطيل يُؤكد الحجز مباشرة، وعند التفعيل يبقى معلقاً حتى السداد أو الإعفاء.": "When disabled, bookings confirm immediately; when enabled, they remain pending until paid or exempted.",
        "تفعيل طلب العربون للحجوزات": "Require Deposit for Bookings",
        "نسبة العربون (%)": "Deposit Percentage (%)",
        "تعليمات طرق الدفع المعتمدة": "Approved Payment Instructions",
        "تعليمات إنستاباي (InstaPay)": "InstaPay Instructions",
        "تعليمات فودافون كاش (VodafoneCash)": "Vodafone Cash Instructions",
        "تعليمات التحويل البنكي (BankTransfer)": "Bank Transfer Instructions",
        "تعليمات الدفع كاش (Cash)": "Cash Payment Instructions",
        "الهوية البصرية و SEO": "Visual Identity & SEO",
        "عنوان الصفحة لمحركات البحث وشعار العيادة.": "SEO page title and clinic logo.",
        "عنوان SEO": "SEO Title",
        "شعار العيادة": "Clinic Logo",
        "حفظ الإعدادات": "Save Settings",
        "إضافة الكشوفات والاستشارات وتحديد المدة والسعر والتفعيل": "Add consultations, set durations, pricing, and activation",
        "إضافة خدمة جديدة": "Add New Service",
        "اسم الخدمة": "Service Name",
        "المدة (دقيقة)": "Duration (min)",
        "السعر (ج.م)": "Price (EGP)",
        "إضافة الخدمة": "Add Service",
        "السعر": "Price",
        "المدة": "Duration",
        "إجراءات": "Actions",
        "الإجراء": "Action",
        "حفظ": "Save",
        "تعديل": "Edit",
        "حذف": "Delete",
        "إضافة": "Add",
        "إلغاء": "Cancel",
        "تصفية": "Filter",
        "تصفية حسب الكيان (مثل: ClinicSettings)": "Filter by entity (e.g. ClinicSettings)",
        "المستخدم": "User",
        "الكيان": "Entity",
        "المعرف": "ID",
        "التفاصيل": "Details",
        "حسابات النظام": "System Accounts",
        "إضافة مستخدم جديد": "Add New User",
        "أضف عضواً جديداً للفريق الطبي أو الاستقبال أو الإدارة": "Add a new member to the medical, reception, or admin team",
        "تعديل بيانات المستخدم": "Edit User Details",
        "تعديل مستخدم": "Edit User",
        "الدور الوظيفي": "Role",
        "التخصص": "Specialty",
        "التخصص (نص حر)": "Specialty (Free text)",
        "بيانات الطبيب الأساسية": "Doctor Basic Info",
        "مدة الموعد الافتراضية (دقيقة)": "Default Slot Duration (min)",
        "صورة الطبيب الرئيسية": "Doctor Profile Image",
        "ملف الطبيب وإعدادات الروشتة": "Doctor Profile & Prescription Settings",
        "إدارة الأطباء والاستقبال وقوالب الروشتة A4 والمنطقة الآمنة": "Manage doctors, receptionists, A4 templates, and safe zone",
        "توقيع الطبيب (يفضل PNG بخلفية شفافة)": "Doctor Signature (PNG with transparent background preferred)",
        "توقيع الطبيب (يفضل PNG شفاف)": "Doctor Signature (transparent PNG preferred)",
        "قالب / خلفية الروشتة (A4)": "Prescription Template / Background (A4)",
        "صورة خلفية بحجم A4 تحمل بيانات العيادة والطبيب؛ يُطبع المحتوى داخل المنطقة الآمنة فقط.": "A4 background image with clinic & doctor header; content prints inside the safe zone only.",
        "القالب يحتوي على توقيع الطبيب بالفعل (عدم طباعة التوقيع المنفصل)": "Template already includes doctor signature (hide separate signature)",
        "معاينة القالب مع المنطقة الآمنة (A4):": "Template Preview with Safe Zone (A4):",
        "المنطقة الآمنة": "Safe Zone",
        "أعلى (mm)": "Top (mm)",
        "أسفل (mm)": "Bottom (mm)",
        "الجانب (mm)": "Side (mm)",
        "الجانبين (mm)": "Sides (mm)",
        "إزالة التوقيع": "Remove Signature",
        "إزالة القالب": "Remove Template",
        "حفظ التعديلات": "Save Changes",
        "إنشاء حساب جديد": "Create New Account",
        "إضافة فترة عمل أسبوعية": "Add Weekly Working Hours",
        "إضافة فترة عمل": "Add Working Slot",
        "تحديد أيام وساعات العمل وفترة الاستراحة": "Set working days, hours, and break times",
        "الجدول المسجل": "Registered Schedule",
        "الجدول الأسبوعي": "Weekly Schedule",
        "من الساعة": "From",
        "إلى الساعة": "To",
        "بداية الاستراحة": "Break Start",
        "نهاية الاستراحة": "Break End",
        "الاستراحة": "Break",
        "إجازة": "Day Off",
        "إجازة اعتيادية / مؤتمر": "Annual Leave / Conference",
        "تسجيل إجازة": "Add Time Off",
        "تسجيل إجازة (TimeOff)": "Schedule Time Off",
        "تسجيل الإجازة": "Save Time Off",
        "تعطيل الحجز للطبيب خلال فترة محددة": "Disable doctor bookings during a specific period",
        "تأكيد تسجيل الإجازة رغم التعارض": "Confirm Time Off Despite Conflicts",
        "من تاريخ": "From Date",
        "إلى تاريخ": "To Date",
        "من": "From",
        "إلى": "To",
        "السبب": "Reason",

        // Reception Area
        "لوحة الاستقبال اليومية": "Daily Reception Board",
        "لوحة اليوم": "Today's Board",
        "حجز سريع": "Quick Book",
        "حجز سريع / Walk-in": "Quick Book / Walk-in",
        "حجوزات اليوم المختار": "Selected Date Bookings",
        "إجمالي مواعيد اليوم المختار": "Total Selected Day",
        "المحصل في اليوم المختار": "Collected Today",
        "اليوم": "Today",
        "اليوم السابق": "Previous Day",
        "اليوم التالي": "Next Day",
        "كل الأطباء": "All Doctors",
        "المرضى": "Patients",
        "ابحث بالاسم أو الموبايل...": "Search by name or phone...",
        "ابحث بالاسم أو رقم الموبايل...": "Search by name or phone...",
        "بحث": "Search",
        "بحث سريع عن مريض مسجل (بالاسم أو الموبايل)": "Quick search for registered patient (by name or phone)",
        "اكتب اسم المريض أو رقم الموبايل للاختيار...": "Type patient name or phone to select...",
        "مرضى مسجلون بنفس رقم الموبايل (اختر اسماً أو اكتب اسماً جديداً لإضافة مريض مستقل):": "Patients registered with this phone (select one or enter a new name):",
        "جدول المواعيد (مرتبة بوقت الوصول والموعد)": "Appointments Schedule (sorted by check-in & time)",
        "لا توجد مواعيد مسجلة لهذا اليوم": "No appointments scheduled for this date",
        "لا توجد حجوزات بانتظار التأكيد لهذا اليوم": "No bookings awaiting confirmation for this date",
        "المريض / الموعد": "Patient / Appointment",
        "الحالة / العربون": "Status / Deposit",
        "العربون / الفاتورة": "Deposit / Invoice",
        "الترتيب": "Queue #",
        "الطابور": "Queue",
        "وقت الوصول": "Arrival Time",
        "تأكيد الحجز": "Confirm Booking",
        "تأكيد العربون": "Confirm Deposit",
        "تأكيد الحجز والتحصيل": "Confirm Booking & Collect",
        "التحصيل وتأكيد الحجز": "Collection & Booking Confirmation",
        "تسجيل وصول المريض فوراً (Check-in)": "Check-in patient immediately",
        "تسجيل دفعة": "Record Payment",
        "تسجيل الدفعة": "Record Payment",
        "تسجيل دفعة مالية": "Record Financial Payment",
        "تحصيل المتبقي": "Collect Balance",
        "المبلغ (ج.م)": "Amount (EGP)",
        "المبلغ المدفوع (ج.م)": "Paid Amount (EGP)",
        "طريقة الدفع": "Payment Method",
        "ملاحظة (اختياري)": "Note (Optional)",
        "ملاحظة الدفع (اختياري)": "Payment Note (Optional)",
        "المدفوع": "Paid",
        "المتبقي": "Remaining",
        "الإجمالي": "Total",
        "أدخل مبلغاً صحيحاً.": "Please enter a valid amount.",
        "المبلغ يتجاوز سعر الخدمة.": "Amount exceeds service price.",
        "لا توجد فترات مجدولة — أدخل الوقت يدوياً.": "No scheduled slots — enter time manually.",
        "لا توجد ساعات عمل مجدولة للطبيب في هذا اليوم — يمكنك تحديد الوقت يدوياً.": "No working hours scheduled for this doctor on this day — you can set the time manually.",

        // Doctor Area & Visit / EMR
        "قائمة اليوم": "Today's Queue",
        "مواعيدي وإجازاتي": "My Schedule & Time Off",
        "مواعيد عملي وإجازاتي": "My Working Hours & Time Off",
        "ملفات مرضاي": "My Patients",
        "ملف المريض": "Patient Profile",
        "المتبقيين": "Remaining",
        "بدء الكشف": "Start Visit",
        "متابعة": "Continue",
        "إنهاء الزيارة": "Complete Visit",
        "إلغاء الزيارة": "Cancel Visit",
        "تفاصيل الزيارة": "Visit Details",
        "البيانات الأساسية": "Basic Information",
        "التاريخ المرضي": "Medical History",
        "الأمراض المزمنة": "Chronic Conditions",
        "لا يوجد أمراض مزمنة": "No chronic conditions",
        "الحساسية": "Allergies",
        "فصيلة الدم": "Blood Type",
        "النوع": "Gender",
        "السن": "Age",
        "السن (اختياري)": "Age (Optional)",
        "السن:": "Age:",
        "العلامات الحيوية للزيارة": "Visit Vitals",
        "العلامات الحيوية للزيارة (اختياري)": "Visit Vitals (Optional)",
        "ملخص المريض والعلامات الحيوية": "Patient Summary & Vitals",
        "ضغط الدم": "Blood Pressure",
        "الضغط الانقباضي": "Systolic BP",
        "الضغط الانبساطي": "Diastolic BP",
        "الحرارة": "Temperature",
        "الحرارة (°C)": "Temp (°C)",
        "السكر": "Blood Sugar",
        "السكر (mg/dL)": "Blood Sugar (mg/dL)",
        "التشخيص (اختياري)": "Diagnosis (Optional)",
        "التشخيص:": "Diagnosis:",
        "التشخيص / الأدوية": "Diagnosis / Medications",
        "اتركه فارغاً أو اكتب التشخيص بحرية...": "Leave blank or enter diagnosis freely...",
        "اتركه فارغاً إذا لم يوجد": "Leave blank if none",
        "اختياري — اتركه فارغاً إذا لم يوجد": "Optional — leave blank if none",
        "ملاحظات الطبيب": "Doctor Notes",
        "ملاحظات الطبيب:": "Doctor Notes:",
        "الملاحظات:": "Notes:",
        "ملاحظات الكشف والخطة العلاجية...": "Clinical notes & treatment plan...",
        "ملاحظات الروشتة للمريض...": "Prescription instructions for patient...",
        "حفظ بيانات الزيارة": "Save Visit Record",
        "حفظ الروشتة": "Save Prescription",
        "الروشتة الطبية": "Medical Prescription",
        "الروشتات الطبية": "Medical Prescriptions",
        "الأدوية الموصوفة:": "Prescribed Medications:",
        "℞ الأدوية الموصوفة:": "℞ Prescribed Medications:",
        "لم يتم إضافة أدوية بعد": "No medications added yet",
        "1. ابحث عن اسم الدواء": "1. Search Medication Name",
        "2. الشكل الدوائي": "2. Dosage Form",
        "اختر الشكل الدوائي": "Select Dosage Form",
        "3. التركيز": "3. Strength",
        "اختر التركيز": "Select Strength",
        "الدواء": "Medication",
        "الجرعة": "Dose",
        "التكرار": "Frequency",
        "المدة (أيام)": "Duration (days)",
        "التعليمات": "Instructions",
        "قرص واحد": "1 tablet",
        "مرتين يومياً": "Twice daily",
        "3 مرات يومياً": "3 times daily",
        "3 مرات": "3 times",
        "مرتين": "Twice",
        "مرة": "Once",
        "بعد الأكل": "After meals",
        "قبل الأكل": "Before meals",
        "قرص": "tablet",
        "إضافة للروشتة": "Add to Prescription",
        "إضافة دواء مخصص": "Add Custom Drug",
        "إضافة دواء مخصص سريع": "Quick Add Custom Drug",
        "الاسم التجاري (إنجليزي)": "Brand Name (English)",
        "الاسم بالعربية (اختياري)": "Arabic Name (Optional)",
        "الشكل الدوائي": "Dosage Form",
        "التركيز": "Strength",
        "إضافة وتحديد": "Add & Select",
        "يرجى اختيار الدواء أولاً": "Please select a medication first",
        "اختر الدواء أولاً": "Select a medication first",
        "تعذر إضافة الدواء المخصص": "Could not add custom medication",
        "مرفقات الزيارة": "Visit Attachments",
        "رفع المرفق": "Upload Attachment",
        "تحليل": "Lab Test",
        "أشعة": "Radiology",
        "تقرير": "Report",
        "تحميل": "Download",
        "تحميل PDF": "Download PDF",
        "طباعة": "Print",
        "طباعة الآن": "Print Now",
        "ملاحظة صوتية للطبيب (ملف صوتي - اختياري)": "Voice Note for Doctor (Audio - Optional)",
        "المواعيد السابقة": "Previous Appointments",
        "لا توجد زيارات سابقة.": "No previous visits.",
        "لا توجد روشتات مسجلة لهذا المريض.": "No prescriptions recorded for this patient.",
        "تاريخ الإصدار": "Issued Date",
        "تاريخ السداد": "Payment Date",
        "رقم الروشتة": "Rx #",
        "رقم الروشتة:": "Rx #:",
        "اسم المريض:": "Patient:",
        "الطبيب:": "Doctor:",
        "التاريخ:": "Date:",
        "رجوع": "Back",
        "رجوع للقائمة": "Back to List",
        "رجوع لقائمة المرضى": "Back to Patients",
        "رجوع للوحة اليوم": "Back to Today's Board",
        "العودة لقائمة اليوم": "Back to Today's Queue",
        "يوم به مواعيد": "Day with appointments",
        "لا توجد مواعيد": "No appointments",

        // Chat Widget
        "محادثة فريق العيادة": "Clinic Staff Chat",
        "محادثة الفريق الداخلية": "Internal Staff Chat",
        "جاري التحميل...": "Loading...",
        "جاري تحميل المحادثة...": "Loading messages...",
        "لا توجد رسائل بعد. ابدأ محادثة الفريق!": "No messages yet. Start the team conversation!",
        "اكتب رسالة للفريق...": "Type a message for the team...",
        "إرسال": "Send",

        // Common single-letter day abbreviations (Calendar)
        "ح": "Su",
        "ن": "Mo",
        "ث": "Tu",
        "ر": "We",
        "خ": "Th",
        "ج": "Fr",
        "س": "Sa"
    };

    const MONTH_NAMES_AR_TO_EN = {
        "يناير": "January", "فبراير": "February", "مارس": "March", "أبريل": "April",
        "مايو": "May", "يونيو": "June", "يوليو": "July", "أغسطس": "August",
        "سبتمبر": "September", "أكتوبر": "October", "نوفمبر": "November", "ديسمبر": "December"
    };

    function translateArToEn(text) {
        if (!text) return text;
        const trimmed = text.trim();
        if (!trimmed) return text;

        if (PHRASES_AR_TO_EN[trimmed]) {
            return text.replace(trimmed, PHRASES_AR_TO_EN[trimmed]);
        }

        let out = text;

        // Pattern interpolations (NO \b after Arabic characters — use lookahead!)
        out = out
            .replace(/(^|\s)د\.\s*/g, "$1Dr. ")
            .replace(/سعر الخدمة:\s*([\d.,]+)\s*ج\.م/g, "Service Fee: EGP $1")
            .replace(/العربون:\s*([\d.,]+)\s*ج\.م/g, "Deposit: EGP $1")
            .replace(/متبقي\s*([\d.,]+)\s*ج\.م/g, "Remaining EGP $1")
            .replace(/دفعة جزئية\s*—\s*المتبقي:\s*([\d.,]+)\s*ج\.م/g, "Partial Payment — Remaining: EGP $1")
            .replace(/سُدد في:/g, "Paid at:")
            .replace(/هاتف العيادة:/g, "Clinic Phone:")
            .replace(/كود التحقق:/g, "Verification Code:")
            .replace(/الوقت المحدد:/g, "Selected Time:")
            .replace(/تم اختيار الموعد:/g, "Selected Slot:")
            .replace(/مقترح تلقائياً:\s*([^\(]+)\s*\(يمكنك التعديل يدوياً\)/g, "Suggested: $1 (editable manually)")
            .replace(/تحذير:\s*يوجد\s*(\d+)\s*مواعيد محجوزة متعارضة مع هذه الإجازة!/g, "Warning: $1 booked appointment(s) conflict with this time off!")
            .replace(/روشتة\s*#(\d+)/g, "Prescription #$1")
            .replace(/(\d+)\s*مواعيد(?=\s|$|[.,،!?)])/g, "$1 appointments")
            .replace(/(\d+)\s*يوم(?=\s|$|[.,،!?)])/g, "$1 day(s)")
            .replace(/\((\d+)\s*د\s*—\s*([\d.,]+)\s*ج\.م\)/g, "($1 min — EGP $2)")
            .replace(/(\d{1,2}:\d{2})\s*ص(?=\s|$|[.,،!?)])/g, "$1 AM")
            .replace(/(\d{1,2}:\d{2})\s*م(?=\s|$|[.,،!?)])/g, "$1 PM")
            .replace(/(\d+)\s*دقيقة(?=\s|$|[.,،!?)])/g, "$1 min")
            .replace(/([\d.,]+)\s*ج\.م(?=\s|$|[.,،!?)])/g, "EGP $1");

        // Replace month names
        Object.keys(MONTH_NAMES_AR_TO_EN).forEach((mAr) => {
            if (out.includes(mAr)) {
                out = out.replaceAll(mAr, MONTH_NAMES_AR_TO_EN[mAr]);
            }
        });

        // Replace parenthesized or prefixed known clinic/doctor/service names safely
        out = out.replace(/^(.+?)\s*\((.+?)\)$/, (full, main, paren) => {
            const mT = translateArToEn(main.trim());
            const pT = translateArToEn(paren.trim());
            return `${mT} (${pT})`;
        });

        // Replace only safe exact phrases inside compound headers/titles (separated by " - " or " — ")
        if (out.includes(" - ")) {
            out = out.split(" - ").map((part) => {
                const p = part.trim();
                return PHRASES_AR_TO_EN[p] || translateArToEn(part);
            }).join(" - ");
        } else if (out.includes(" — ")) {
            out = out.split(" — ").map((part) => {
                const p = part.trim();
                return PHRASES_AR_TO_EN[p] || translateArToEn(part);
            }).join(" — ");
        }

        return out;
    }

    function getLang() {
        return localStorage.getItem(LANG_KEY) === "en" ? "en" : "ar";
    }

    function getTheme() {
        return localStorage.getItem(THEME_KEY) === "dark" ? "dark" : "light";
    }

    function t(key) {
        const lang = getLang();
        return (DICT[lang] && DICT[lang][key]) || (DICT.ar && DICT.ar[key]) || key;
    }

    function applyTheme(theme) {
        const resolved = theme === "dark" ? "dark" : "light";
        localStorage.setItem(THEME_KEY, resolved);
        document.documentElement.setAttribute("data-theme", resolved);

        document.querySelectorAll("[data-mc-theme-toggle]").forEach((btn) => {
            const icon = btn.querySelector("i");
            if (icon) {
                icon.className = resolved === "dark" ? "bi bi-sun-fill" : "bi bi-moon-stars";
            }
            btn.setAttribute("aria-pressed", resolved === "dark" ? "true" : "false");
        });
    }

    function translateTextNodes(root, lang) {
        if (!root) return;
        const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT, {
            acceptNode: (node) => {
                const parent = node.parentElement;
                if (!parent) return NodeFilter.FILTER_REJECT;
                const tag = parent.tagName;
                if (tag === "SCRIPT" || tag === "STYLE" || tag === "CODE" || tag === "PRE" || tag === "TEXTAREA") {
                    return NodeFilter.FILTER_REJECT;
                }
                if (parent.closest("[data-i18n], [data-no-i18n]")) {
                    return NodeFilter.FILTER_REJECT;
                }
                const trimmed = node.nodeValue.trim();
                if (!trimmed) return NodeFilter.FILTER_REJECT;
                return NodeFilter.FILTER_ACCEPT;
            }
        });

        const nodes = [];
        while (walker.nextNode()) nodes.push(walker.currentNode);

        nodes.forEach((node) => {
            if (lang === "en") {
                if (node.__mcOrigText === undefined && /[\u0600-\u06FF]/.test(node.nodeValue)) {
                    node.__mcOrigText = node.nodeValue;
                }
                if (node.__mcOrigText !== undefined) {
                    const translated = translateArToEn(node.__mcOrigText);
                    if (node.nodeValue !== translated) node.nodeValue = translated;
                }
            } else if (node.__mcOrigText !== undefined) {
                if (node.nodeValue !== node.__mcOrigText) node.nodeValue = node.__mcOrigText;
            }
        });

        // Translate placeholders & title attributes cleanly with lossless round-trip
        root.querySelectorAll("input[placeholder], textarea[placeholder]").forEach((el) => {
            if (el.hasAttribute("data-i18n-placeholder")) return;
            if (lang === "en") {
                if (el.dataset.mcOrigPh === undefined && /[\u0600-\u06FF]/.test(el.getAttribute("placeholder") || "")) {
                    el.dataset.mcOrigPh = el.getAttribute("placeholder");
                }
                if (el.dataset.mcOrigPh !== undefined) {
                    el.setAttribute("placeholder", translateArToEn(el.dataset.mcOrigPh));
                }
            } else if (el.dataset.mcOrigPh !== undefined) {
                el.setAttribute("placeholder", el.dataset.mcOrigPh);
            }
        });

        root.querySelectorAll("[title]").forEach((el) => {
            if (el.hasAttribute("data-i18n-title")) return;
            if (lang === "en") {
                if (el.dataset.mcOrigTitle === undefined && /[\u0600-\u06FF]/.test(el.getAttribute("title") || "")) {
                    el.dataset.mcOrigTitle = el.getAttribute("title");
                }
                if (el.dataset.mcOrigTitle !== undefined) {
                    el.setAttribute("title", translateArToEn(el.dataset.mcOrigTitle));
                }
            } else if (el.dataset.mcOrigTitle !== undefined) {
                el.setAttribute("title", el.dataset.mcOrigTitle);
            }
        });

        // Document title
        if (lang === "en") {
            if (window.__mcOrigDocTitle === undefined && /[\u0600-\u06FF]/.test(document.title)) {
                window.__mcOrigDocTitle = document.title;
            }
            if (window.__mcOrigDocTitle !== undefined) {
                document.title = translateArToEn(window.__mcOrigDocTitle);
            }
        } else if (window.__mcOrigDocTitle !== undefined) {
            document.title = window.__mcOrigDocTitle;
        }
    }

    function applyLanguage(lang) {
        const resolved = lang === "en" ? "en" : "ar";
        localStorage.setItem(LANG_KEY, resolved);

        const html = document.documentElement;
        html.lang = resolved;
        html.dir = resolved === "en" ? "ltr" : "rtl";

        // Swap Bootstrap RTL/LTR CSS cleanly
        const bsLink = document.getElementById("mcBootstrapCss");
        if (bsLink) {
            const targetHref = resolved === "en" ? LTR_CSS : RTL_CSS;
            if (bsLink.getAttribute("href") !== targetHref) {
                bsLink.setAttribute("href", targetHref);
            }
        }

        // Update segmented language switchers
        document.querySelectorAll(".mc-lang-segmented .mc-lang-opt").forEach((opt) => {
            opt.classList.toggle("active", opt.getAttribute("data-lang-opt") === resolved);
        });

        // Key-based translations
        document.querySelectorAll("[data-i18n]").forEach((el) => {
            const key = el.getAttribute("data-i18n");
            const val = (DICT[resolved] && DICT[resolved][key]) || (DICT.ar && DICT.ar[key]);
            if (val !== undefined) el.textContent = val;
        });

        document.querySelectorAll("[data-i18n-placeholder]").forEach((el) => {
            const key = el.getAttribute("data-i18n-placeholder");
            const val = (DICT[resolved] && DICT[resolved][key]) || (DICT.ar && DICT.ar[key]);
            if (val !== undefined) el.setAttribute("placeholder", val);
        });

        document.querySelectorAll("[data-i18n-title]").forEach((el) => {
            const key = el.getAttribute("data-i18n-title");
            const val = (DICT[resolved] && DICT[resolved][key]) || (DICT.ar && DICT.ar[key]);
            if (val !== undefined) el.setAttribute("title", val);
        });

        document.querySelectorAll("[data-i18n-aria]").forEach((el) => {
            const key = el.getAttribute("data-i18n-aria");
            const val = (DICT[resolved] && DICT[resolved][key]) || (DICT.ar && DICT.ar[key]);
            if (val !== undefined) el.setAttribute("aria-label", val);
        });

        // Flip directional chevron icons in RTL <-> LTR
        document.querySelectorAll(".ap-chevron-link i.bi-chevron-left, .ap-chevron-link i.bi-chevron-right").forEach((icon) => {
            if (resolved === "en") {
                icon.classList.remove("bi-chevron-left");
                icon.classList.add("bi-chevron-right");
            } else {
                icon.classList.remove("bi-chevron-right");
                icon.classList.add("bi-chevron-left");
            }
        });

        document.querySelectorAll(".ap-footer-pill-btn i.bi-arrow-up-left, .ap-footer-pill-btn i.bi-arrow-up-right").forEach((icon) => {
            if (resolved === "en") {
                icon.classList.remove("bi-arrow-up-left");
                icon.classList.add("bi-arrow-up-right");
            } else {
                icon.classList.remove("bi-arrow-up-right");
                icon.classList.add("bi-arrow-up-left");
            }
        });

        // Translate remaining Razor-rendered phrases, select options, titles, & validation messages
        if (document.body) {
            translateTextNodes(document.body, resolved);
        }

        // Update Toastr RTL setting
        if (window.toastr && window.toastr.options) {
            window.toastr.options.rtl = resolved === "ar";
            window.toastr.options.positionClass = resolved === "ar" ? "toast-bottom-left" : "toast-bottom-right";
        }

        window.dispatchEvent(new CustomEvent("mc:languagechange", { detail: { lang: resolved } }));
    }

    // Formatting helpers (presentation-only)
    const ARABIC_DIGITS = ["٠", "١", "٢", "٣", "٤", "٥", "٦", "٧", "٨", "٩"];

    function toArabicDigits(str) {
        return String(str).replace(/\d/g, (d) => ARABIC_DIGITS[Number(d)]);
    }

    function formatNumber(val) {
        const num = Number(val);
        if (Number.isNaN(num)) return String(val ?? "");
        const lang = getLang();
        const formatted = num.toLocaleString("en-US");
        return lang === "ar" ? toArabicDigits(formatted) : formatted;
    }

    function formatDate(isoDate) {
        if (!isoDate) return "-";
        const parts = String(isoDate).split("-");
        if (parts.length !== 3) return isoDate;
        const [y, m, d] = parts.map(Number);
        const dt = new Date(y, m - 1, d);
        if (Number.isNaN(dt.getTime())) return isoDate;
        const lang = getLang();
        if (lang === "ar") {
            const weekday = dt.toLocaleDateString("ar-EG", { weekday: "long" });
            const dd = String(d).padStart(2, "0");
            const mm = String(m).padStart(2, "0");
            return `${weekday}، ${toArabicDigits(`${dd}/${mm}/${y}`)}`;
        }
        return dt.toLocaleDateString("en-US", {
            weekday: "short",
            month: "short",
            day: "numeric",
            year: "numeric"
        });
    }

    function formatPrice(val) {
        const num = Number(val);
        if (Number.isNaN(num)) return "-";
        const lang = getLang();
        if (lang === "ar") {
            return `${toArabicDigits(num.toLocaleString("en-US"))} جنيه مصري`;
        }
        return `EGP ${num.toLocaleString("en-US")}`;
    }

    // Expose public API
    window.mcGetLanguage = getLang;
    window.mcSetLanguage = applyLanguage;
    window.mcGetTheme = getTheme;
    window.mcSetTheme = applyTheme;
    window.mcT = t;
    window.mcTranslateText = (str) => (getLang() === "en" ? translateArToEn(str) : str);
    window.mcToArabicDigits = toArabicDigits;
    window.mcFormatNumber = formatNumber;
    window.mcFormatDate = formatDate;
    window.mcFormatPrice = formatPrice;

    document.addEventListener("DOMContentLoaded", () => {
        applyTheme(getTheme());
        applyLanguage(getLang());

        // Wire up theme toggle buttons
        document.querySelectorAll("[data-mc-theme-toggle]").forEach((btn) => {
            btn.addEventListener("click", () => {
                applyTheme(getTheme() === "dark" ? "light" : "dark");
            });
        });

        // Wire up language toggle buttons
        document.querySelectorAll("[data-mc-lang-toggle]").forEach((btn) => {
            btn.addEventListener("click", () => {
                applyLanguage(getLang() === "ar" ? "en" : "ar");
            });
        });

        // Watch for dynamically added DOM nodes (SignalR rows, AJAX time slots, modals, validation errors) when in English mode
        if ("MutationObserver" in window && document.body) {
            let pending = false;
            const observer = new MutationObserver(() => {
                if (getLang() !== "en" || pending) return;
                pending = true;
                requestAnimationFrame(() => {
                    pending = false;
                    translateTextNodes(document.body, "en");
                });
            });
            observer.observe(document.body, { childList: true, subtree: true, characterData: true });
        }
    });
})();
