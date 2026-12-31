# Clutch Luxury 3D — Unity URP C# Project Architecture (Android APK)

این پکیج شامل هسته کامل، ماژولار و آماده کامپایل پروژه **Unity URP (C# + HLSL + UI Toolkit)** مطابق با تمام جزئیات مستند `Car_Game_3D_Master_Prompt_APK.pdf` است.

## ساختار پوشه‌ها (Project Architecture)
- `Assets/ClutchLuxury3D/Scripts/Core/GameManager.cs` — مدیریت حالت‌های بازی (منو، گاراژ ۳۶۰°، شهر آزاد، درگ، دریفت، آنلاین).
- `Assets/ClutchLuxury3D/Scripts/UI/MainMenuController.cs` — کنترلر منوی اصلی AAA با نمایش زنده خودرو، آمار سرعت/شتاب/قدرت، انتخاب آب‌وهوا و کیفیت گرافیک.
- `Assets/ClutchLuxury3D/Scripts/UI/ShowroomCameraRig.cs` — دوربین استودیویی چرخشی ۳۶۰ درجه با زوم لمسی و زاویه‌های سینمایی (جلو، رینگ و کالیپر، داخل کابین، اگزوز و پلاک).
- `Assets/ClutchLuxury3D/UI/MainMenu.uxml` و `MainMenu.uss` — طراحی گرافیکی و استایل شیشه‌ای تیره (Dark Luxury) منوی اصلی در **Unity UI Toolkit**.
- `Assets/ClutchLuxury3D/Scripts/Physics/ClutchCarController.cs` — فیزیک واقعی سبک کلاچ: گیربکس ۶ دنده دستی با پدال کلاچ + نیمه‌اتوماتیک + اتوماتیک، توربوشارژر، بک‌فایر اگزوز، دریفت ترمز دستی و همگام‌سازی فرمان و آمپرهای سه‌بعدی داخل کابین.
- `Assets/ClutchLuxury3D/Scripts/Physics/PneumaticSuspensionController.cs` — پنوماتیک هوشمند ۴ چرخ مستقل، کف‌خواب، رقص ماشین (`Air Bounce`)، کمبر (`Camber`) و بیرون‌زدگی چرخ (`Wheel Offset`).
- `Assets/ClutchLuxury3D/Scripts/Customization/` — سیستم کامل تیونینگ، ذخیره/بارگذاری `JSON` و تولید پلاک ایرانی (ملی، اروند، کیش، گذر موقت).
- `Assets/ClutchLuxury3D/Scripts/Environment/DynamicWeatherController.cs` — چرخه غروب طلایی، شب نئونی، روز آفتابی و باران با کنترل خیس شدن آسفالت (`_RoadWetness`).
- `Assets/ClutchLuxury3D/Scripts/Optimization/PerformanceAndThermalManager.cs` — تضمین ۶۰ تا ۱۲۰ فریم پایدار روی اندروید با ۴ پروفایل گرافیکی، کنترل هوشمند دما/فریم و `ZeroGcObjectPool<T>`.
- `Assets/ClutchLuxury3D/Shaders/DualLayerCarPaintURP.shader` — شیدر اختصاصی `HLSL` رنگ خودرو با لایه کیلر براق دولایه (`Dual-Layer Clear Coat`)، اکلیل متالیک، صدفی و هفت‌رنگ (`Chameleon`).
- `Assets/ClutchLuxury3D/Shaders/PlanarWetAsphaltURP.shader` — شیدر آسفالت خیس با بازتاب نور و موج قطره‌های باران.
- `Assets/ClutchLuxury3D/Editor/AndroidBuildOptimizer.cs` — ابزار خودکار تنظیم `IL2CPP + ARM64-v8a + Vulkan/OpenGL ES 3.2 + ASTC` و خروجی گرفتن فایل نصبی `APK`.

## مراحل اجرا و خروجی گرفتن APK در Unity
1. در **Unity Hub** یک پروژه جدید با قالب **3D (URP — Universal Render Pipeline)** (نسخه `Unity 2022.3 LTS` یا `Unity 6`) بسازید و ماژول **Android Build Support (SDK, NDK, OpenJDK)** را نصب داشته باشید.
2. پوشه `Assets/ClutchLuxury3D` را مستقیم داخل پوشه `Assets` پروژه یونیتی کپی کنید.
3. در صحنه `MainMenu` یک `UIDocument` بسازید و فایل `MainMenu.uxml` را به آن وصل کنید، سپس اسکریپت `MainMenuController.cs` را روی آن قرار دهید و رفرنس دوربین (`ShowroomCameraRig`) را وصل کنید.
4. مدل‌های سه‌بعدی خودروهای خود (با مش نرم Subdivision و بدون نوک تیز) را ایمپورت کنید و متریال آن‌ها را روی شیدر `ClutchLuxury3D/URP/DualLayerCarPaint` بگذارید.
5. در منوی بالای یونیتی روی **`ClutchLuxury3D -> Build Optimized Android APK`** کلیک کنید تا فایل `APK` بهینه‌شده با معماری `ARM64` و `Vulkan` در مسیر `Builds/Android/` ساخته شود.
