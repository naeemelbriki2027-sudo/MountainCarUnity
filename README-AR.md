# مغامرات الجبال الوعرة — Unity 6 (بناء سحابي من الهاتف)

## الخطوات مرة واحدة
1. أنشئ مستودعاً جديداً في GitHub باسم MountainCarUnity (عام أو خاص).
2. ارفع محتويات هذا المشروع كلها إلى المستودع (Add file ثم Upload files،
   أو فك الضغط وارفع المجلدات: Assets وPackages وProjectSettings و.github).
   ملاحظة: مجلد .github قد لا يظهر في الرفع من الهاتف؛ إن لم يظهر،
   أنشئ الملفين يدوياً من Create new file بنفس المسار والمحتوى.
3. افتح تبويب Actions وشغّل: Request Unity Activation File ثم Run workflow.
4. نزّل الناتج (artifact) وافتحه، ستجد ملف طلب التفعيل .alf.
5. ادخل license.unity3d.com/manual وسجّل بحساب Unity، ارفع ملف .alf،
   اختر Unity Personal Edition ثم I don't use Unity in a professional capacity،
   ونزّل ملف الترخيص .ulf.
6. في المستودع: Settings ثم Secrets and variables ثم Actions ثم New repository secret
   وأضف ثلاثة أسرار:
   - UNITY_LICENSE: محتوى ملف .ulf كاملاً (افتحه كنص وانسخه)
   - UNITY_EMAIL: بريد حساب Unity
   - UNITY_PASSWORD: كلمة مرور حساب Unity
   لا ترسل كلمة المرور لأي شخص ولا في أي محادثة.
7. شغّل من Actions: Build Android APK ثم Run workflow، وانتظر حتى ينجح،
   ثم نزّل MountainCar-APK وفك ضغطه وثبّت APK على هاتفك.

## اللعبة
خمس مهام، بيك أب بيج بفيزياء WheelCollider، ألف شجرة، وادٍ ونهر،
تحكم لمسي، زر CAM للمقصورة وزر ROAD للعودة للطريق.
كل شيء يُبنى برمجياً من Assets/Scripts/GameBootstrap.cs.
