# نظام المقاصة الأكاديمية (المرحلة الأولى) — Maqasa

أداة مساعدة للجنة المعادلات لمقارنة مقررات الطالب المحول أمام لائحة الكلية للمستوى الأول (الفصل الأول 17 ساعة + الفصل الثاني 18 ساعة = 35 ساعة معتمدة، 13 مقرراً).

> القرار النهائي في الحالات الجزئية يظل بشرياً بيد لجنة المعادلات.

## هيكل المشروع (.NET 10 + React TypeScript)

```
Maqasa/
  backend/
    src/
      Maqasa.Domain/          # الكيانات وعقود المستودعات (CatalogCourse, CatalogConflict, EquivalencyCase)
      Maqasa.Application/     # الإعدادات (EquivalencyConfig)، DTOs، وواجهات الاستخراج والمطابقة
      Maqasa.Infrastructure/  # EF Core SQLite، استخراج PDF/DOCX/XLSX/CSV، التطبيع، خوارزمية المطابقة (Hungarian)
      Maqasa.Api/             # واجهات API (CatalogController, EquivalencyController) وملف الإعدادات appsettings.json
    tests/
      Maqasa.Tests/           # 28 اختبار وحدة وتكامل (xUnit)
  frontend/                   # واجهة عربية بالكامل (RTL) بـ React + Vite + Tailwind CSS
  sample_data/                # لائحة الكلية الرسمية Excel + ملفات PDF تجريبية للطالب (تُنشأ تلقائياً عند التشغيل)
```

## منطق التقييم والأوزان (`backend/src/Maqasa.Api/appsettings.json`)

- **تطابق الكود (10%)**: مقارنة الكود بعد تحويله للأحرف الكبيرة وإزالة المسافات.
- **تشابه الاسم (30%)**: تشابه تقريبي (Levenshtein + Token-Sort) بعد التطبيع العربي/الإنجليزي (إزالة التشكيل والتطويل، توحيد أ/إ/آ ← ا، ى ← ي، ة ← ه).
- **تشابه الوصف (50%)**: تشابه جيب التمام (Cosine Similarity) باستخدام TF-IDF لمقاطع الحروف (4-grams) والكلمات.
- **الساعات المعتمدة (10%)**: درجة كاملة عند التطابق، وتنخفض مع الفارق؛ وجود فارق ≥ ساعتين يعلّم المقرر تلقائياً للمراجعة.
- **التصنيف (Hungarian 1-to-1)**:
  - `≥ 80%`: مطابق
  - `50% - 80%`: تشابه جزئي (يحتاج قرار اللجنة: موافقة / رفض)
  - `< 50%`: غير مطابق (مع ملاحظة: قد يكون له مقابل في مستويات لم تُضف بعد)
- عند غياب الوصف في مستندات الطالب، تُعاد معايرة الأوزان تلقائياً على الكود والاسم والساعات مع إظهار تنبيه: **المقارنة مبدئية لعدم توفر الوصف**.

## التشغيل محلياً

1. **تشغيل الخادم الخلفي (.NET 10 API):**
```powershell
cd backend
dotnet run --project src/Maqasa.Api
```
سيتم إنشاء قاعدة البيانات `maqasa.db` وتوليد ملفات `sample_data/` تلقائياً عند أول تشغيل.

2. **تشغيل الواجهة الأمامية (React + Vite):**
```powershell
cd frontend
npm install
npm run dev
```
افتح المتصفح على `http://localhost:5173`.

3. **تشغيل الاختبارات:**
```powershell
dotnet test backend/tests/Maqasa.Tests/Maqasa.Tests.csproj
```
