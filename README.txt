نظام فحص وتسجيل خروج المركبات (ASP.NET Core)

التشغيل على ويندوز:
1) نزّل وثبّت .NET 10 SDK من https://dotnet.microsoft.com/download
   (أو من PowerShell: winget install Microsoft.DotNet.SDK.10)
2) افتح CMD داخل فولدر المشروع (اللي فيه VehicleInspection.csproj)
3) اكتب:  dotnet run
4) افتح المتصفح على الرابط اللي هيظهر (غالبًا http://localhost:5000)

أول تشغيل بيعمل قاعدة بيانات (inspection.db) فيها 114 سيارة و120 مقطورة بأرقام مؤقتة.
استبدلها بالأرقام الحقيقية من صفحة "استيراد أرقام اللوحات".

لعمل نسخة احتياطية: انسخ ملف inspection.db.
ملحوظة: المشروع مفيهوش تسجيل دخول، فاستخدمه على جهازك فقط.
