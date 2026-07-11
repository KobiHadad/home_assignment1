# Web2Lead

WebApi that receives lead submissions from an external form (JSON, `POST`) and creates a Lead record in Dataverse.

This repo also contains:
- [LeadContactMatchingPlugin](LeadContactMatchingPlugin/README.md) — the Dataverse plugin for Task 2 (Post-Create Lead → Contact linking). See that folder's README for what it does and how to register it.
- [Contact.js](Contact.js) — the Contact form `onLoad` JavaScript for Task 3 (see [below](#task-3--contact-form-onload-contactjs)).

## Field mapping

All fields map onto the vanilla Lead entity — no custom fields were created.

| Form field | Lead attribute | Notes |
|---|---|---|
| First name | `firstname` | optional |
| Last name | `lastname` | optional |
| Email | `emailaddress1` | **required**, format-validated |
| Company name | `companyname` | optional |
| Sector (מגזר) | `industrycode` | standard Lead OptionSet field, customized with values: 1 = ביטחוני, 2 = רשות מקומית, 3 = אחר |
| Inquiry details (פרטי הפנייה) | `description` | standard Lead multi-line text field |

The project references early-bound proxy classes (`Web2Lead/Entities/Entities.cs`, `OptionSets.cs`, namespace `CrmEarlyBound`) generated with XrmToolBox's DLaB Early Bound Generator against the customized Dataverse environment. Regenerate these two files (same output paths) whenever the Dataverse schema changes.

> The generated files' header comments embed the Dataverse org URL and the App Registration's Client ID that were used to generate them (the Client Secret is masked by the generator). Not a credential leak by itself, but avoid pushing these to a public repo without scrubbing that line if you're not comfortable sharing the org URL / Client ID.

## Authentication (OAuth2 / Service Principal)

The API authenticates to Dataverse as an application (S2S), never with a user's interactive credentials, and never with a hard-coded secret in source.

1. **App Registration** — In Microsoft Entra ID, register an app (no redirect URI needed). Under **Certificates & secrets**, create a client secret and note the value immediately (shown once). Note the **Application (client) ID**.
2. **Dataverse Application User** — In the Power Platform Admin Center, open the target environment → **Settings → Users + permissions → Application users → New app user**, and select the App Registration created above.
3. **Custom security role** — Create a custom security role (the built-in roles can't be assigned to an application user) granting at least Create + Append + Read on the Lead entity, and assign it to the application user.

No delegated API permissions are required on the App Registration for this flow — access is entirely controlled by the security role assigned to the application user in Dataverse.

## Configuration

`appsettings.json` holds only non-secret values — the Dataverse org URL, and (for the Azure-hosted case) the Key Vault URI:

```json
"Dataverse": {
  "Url": "https://<your-org>.crm.dynamics.com"
},
"KeyVault": {
  "Uri": ""
}
```

`Dataverse:ClientId` and `Dataverse:ClientSecret` are **never** written to any `appsettings*.json` file. They're supplied differently per environment, but bind onto the same `DataverseOptions` either way since both routes end up as standard `IConfiguration` entries:

**Locally (Development)** — from a JSON file outside the repo, at:

```
C:\Users\<you>\Secrets\web2lead.secrets.json
```

`Program.cs` adds this file as a configuration source only when `IsDevelopment()` is true, using `Environment.SpecialFolder.UserProfile` (not `MyDocuments`) as the base. Create it with this shape (values never committed, folder lives entirely outside `Web2Lead/`):

```json
{
  "Dataverse": {
    "Url": "https://<your-org>.crm.dynamics.com",
    "ClientId": "<app-registration-client-id>",
    "ClientSecret": "<your-client-secret>"
  }
}
```

Deliberately **not** `Documents`: on machines with OneDrive Known Folder Move enabled, `Documents` resolves to a OneDrive-synced path, which would silently upload this secrets file to the cloud the moment it's created. `UserProfile` (`C:\Users\<you>`) is a plain local folder that OneDrive never redirects. If you're unsure whether your `Documents` is redirected, check in PowerShell: `[Environment]::GetFolderPath("MyDocuments")`.

**In Azure** — `Program.cs` adds Azure Key Vault as a configuration source whenever the environment isn't Development, authenticating with `DefaultAzureCredential` (i.e. the App Service/Container App's **system-assigned Managed Identity** — no client secret involved in reaching the vault itself):

1. Create a Key Vault and add two secrets: **`Dataverse--ClientId`** and **`Dataverse--ClientSecret`** (Key Vault secret names can't contain `:`, so the Key Vault configuration provider uses `--` for the hierarchy — this maps back onto `Dataverse:ClientId` / `Dataverse:ClientSecret` automatically).
2. Enable a system-assigned Managed Identity on the App Service/Container App hosting the API.
3. Grant that identity the **Key Vault Secrets User** role (or an access policy with Get + List) on the vault — least privilege, read-only.
4. Set the app's `KeyVault:Uri` configuration value (e.g. an App Service application setting `KeyVault__Uri`) to the vault's URI. Once that's set, no other app setting is needed — `ClientId`/`ClientSecret` are pulled from the vault at startup.

## Running locally

```powershell
cd Web2Lead
dotnet run
```

Open `https://localhost:<port>/swagger` and use the Swagger UI to call `POST /api/Leads`.

Example request body:

```json
{
  "firstName": "Israel",
  "lastName": "Israeli",
  "email": "israel@example.com",
  "companyName": "Acme Ltd",
  "sector": "Security",
  "inquiryDetails": "Interested in a demo, saw the pricing page."
}
```

`sector` accepts `Security`, `LocalAuthority`, or `Other` (maps 1:1 onto the Dataverse picklist values). Missing or malformed `email` returns `400` with per-field validation messages; a Dataverse/connectivity failure returns `502` with `{ "success": false, "message": "..." }`.

## Design note — where validation lives

Validation is server-side only. The caller here is an anonymous external system posting JSON directly to the API, not a browser client under our control, so server-side validation is the only validation that can be trusted or considered authoritative. There's no first-party client UI in this task to add complementary checks to; if one existed, client-side validation would only serve UX responsiveness and would never replace the server check.

## Task 3 — Contact form onLoad (Contact.js)

[Contact.js](Contact.js) is a JavaScript Web Resource registered on the **Contact** form's `onLoad` event:

1. Retrieves the "Sector" field (`industrycode`, the same customized Lead OptionSet used in Task 1 — values `1 = ביטחוני`, `2 = רשות מקומית`, `3 = אחר`) from the Leads related to this Contact via `Lead.parentcontactid`.
2. If one or more are found, picks one **at random** and shows a plain browser `alert()` with its sector.
3. If none are found, does nothing — no error, no alert.

The sector's display label is read from Dataverse's own `@OData.Community.Display.V1.FormattedValue` annotation (which `Xrm.WebApi` returns automatically) instead of hardcoding the three option labels in JS, so it always matches whatever's configured on the Choice column.

### Edge cases

| Case | Behavior |
|---|---|
| New, unsaved Contact (no record id yet) | Skipped — `formContext.data.entity.getId()` is empty, so there's nothing to query. |
| No related Leads | No alert, no error — a normal, expected state. |
| Chosen Lead has no Sector set (it's optional) | Falls back to a placeholder ("לא צוין") instead of showing "undefined". |
| `Xrm.WebApi` call fails (network/permissions) | Logged to the console; doesn't throw or block the form from loading. |

### Register

1. Upload `Contact.js` as a **JavaScript** Web Resource on the Contact entity (maker portal or classic solution explorer).
2. Open the **Contact** main form → **Form Properties** → **Event Handlers** → add an `OnLoad` handler:
   - Library: this web resource
   - Function: `onLoad`
   - **Pass execution context as first parameter**: checked (required — the function relies on `executionContext.getFormContext()`)
3. Save and publish the form.

### Manual test

1. Open a Contact with no related Leads → form loads normally, no alert.
2. Open a Contact that has one or more Leads linked to it (e.g. via [LeadContactMatchingPlugin](LeadContactMatchingPlugin/README.md) from Task 2) → an alert shows the sector of one of them.
3. Create a brand-new Contact (unsaved) → no error in the console, no alert.
