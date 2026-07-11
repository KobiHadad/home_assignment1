# Web2Lead

מבדק בית — Dynamics 365 & Power Platform (2026).

- **Web2Lead** — WebApi ש-`POST` לתוכה יוצר Lead ב-Dataverse (משימה 1).
- **LeadContactMatchingPlugin** — Plugin שמקשר Lead ל-Contact לפי אימייל (משימה 2).
- **Contact.js** — סקריפט על טופס Contact, מציג את המגזר של ליד מקושר (משימה 3).

## App Registration

- Registered an app in Microsoft Entra ID (App Registration) and created a client secret for it.

- In the **Power Platform Admin Center**, went to the target environment and created a new **Application User**, linked to that App Registration.

- Assigned it the **System Administrator** security role (used here for simplicity/speed of this assignment — in a production scenario, this should be replaced with a custom security role instead).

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
הולידציה ממוקמת בצד השרת, מכיוון שהפנייה יכולה להגיע מכל מערכת חיצונית אחרת, ולכן אי אפשר לסמוך עליה — ולוודא אותה בממשק עצמו. ניתן היה להוסיף גם בדיקות בצד הלקוח כדי לתת משוב מיידי, אך הן לעולם לא יחליפו את הבדיקה בשרת..
