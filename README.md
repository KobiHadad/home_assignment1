# Web2Lead

מבדק בית — Dynamics 365 & Power Platform (2026).

- **Web2Lead** — WebApi ש-`POST` לתוכה יוצר Lead ב-Dataverse (משימה 1).
- **LeadContactMatchingPlugin** — Plugin שמקשר Lead ל-Contact לפי אימייל (משימה 2).
- **Contact.js** — סקריפט על טופס Contact, מציג את המגזר של ליד מקושר (משימה 3).

## App Registration

- נרשם App ב-Microsoft Entra ID, עם client secret.
- נוצר Application User ב-Dataverse המקושר ל-App Registration הזה.
- נוצר תפקיד אבטחה מותאם אישית (Custom Security Role) והוקצה ל-Application User, עם ההרשאות: Create + Append + Read על Lead, Update על Lead, ו-Create + Read על Contact (עבור ה-Plugin).
- לא נדרשו הרשאות API מיוחדות ב-App Registration עצמו — האימות הוא OAuth2 Client Credentials מול Application User, לא מול משתמש אינטראקטיבי.

## Running locally

The solution reads `Dataverse:Url` / `ClientId` / `ClientSecret` from a local secrets file outside the repo (sent separately). To set it up:

1. Open File Explorer and go to your Windows user folder: `C:\Users\<your-username>`.
2. Create a new folder there named exactly `Secrets`.
3. Inside it, create a file named exactly `web2lead.secrets.json`.
4. Open the file and paste in the contents you received, in this shape:
   ```json
   {
     "Dataverse": {
       "Url": "https://<your-org>.crm.dynamics.com",
       "ClientId": "<client id>",
       "ClientSecret": "<client secret>"
     }
   }
   ```
5. Save the file.
6. Run the project:
   ```powershell
   cd Web2Lead
   dotnet run
   ```
7. Open `/swagger` and try `POST /api/Leads`.

The expected path is defined in [Program.cs](Web2Lead/Program.cs):

```csharp
var localSecretsPath = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Secrets", "web2lead.secrets.json");
```

## שיקול תכן לנימוק: היכן בחרת למקם את לוגיקת הולידציה (לקוח / שרת / שניהם) ומדוע?

הולידציה ממוקמת **בצד השרת בלבד**. הקורא ל-API הוא מערכת חיצונית/אנונימית ולא דפדפן שבשליטתנו — ולכן ולידציה בצד שרת היא היחידה שניתן לסמוך עליה. אין בטופס/במשימה הזו ממשק לקוח משלנו שניתן להוסיף לו בדיקות משלימות; אם היה קיים, ולידציה בצד לקוח הייתה משרתת רק חוויית משתמש (משוב מיידי), ולעולם לא הייתה מחליפה את הבדיקה בצד השרת.
