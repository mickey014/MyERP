# MyERP — Azure Deployment and Integration Checklist

Practical guide for deploying `MyERP.Web` to Azure App Service with:

- **Microsoft Entra ID** sign-in (optional, additive to local passwords)
- **Azure Key Vault** for secrets, read through App Service Key Vault references
- **Managed Identity** for Key Vault and Azure SQL access

Deliberately **not** integrated in this release:

- **Microsoft Entra External ID** — a separate CIAM tenant for consumer/customer
  identities. MyERP has no external-facing roles or portal; every authorization
  policy is based on internal employee roles. Use **Entra ID B2B guest users**
  in the same workforce tenant for partners or contractors. A customer portal
  would be a separate feature with its own role model.
- **Azure Service Bus** — MyERP has no asynchronous producer/consumer, outbox,
  or background worker. Adding a queue would invent a new workflow. Revisit only
  when a real asynchronous workflow exists, then use Managed Identity with
  `Azure Service Bus Data Sender` / `Data Receiver` scoped to the entity.

---

## How the integration works

- **Entra ID** is registered as an OpenID Connect provider only when
  `EntraId:Enabled` is `true`. It signs the user into Identity's external cookie;
  `AccountController.EntraCallback` then exchanges that for the normal MyERP
  Identity cookie.
- A directory user is accepted only if a matching **local** `ApplicationUser`
  already exists (first sign-in by unique email/UPN, then by the stored
  `AspNetUserLogins` link). Users are never auto-provisioned, and roles come
  only from local Identity, never from Entra token claims.
- Existing local password login, idle timeout, lockout/deactivation, audit
  logging, and authorization policies remain unchanged.
- **Key Vault** needs no application SDK package on App Service: App Service
  resolves `@Microsoft.KeyVault(...)` settings through the app's Managed
  Identity. Local development uses `dotnet user-secrets`.

---

## 1. Azure resource provisioning

- [ ] Create/reuse a resource group and choose a region.
- [ ] Provision an **App Service Plan** and **App Service** with the .NET 10
      runtime stack (Linux or Windows).
- [ ] Provision **Azure SQL Server** and database.
- [ ] Provision **Azure Key Vault**.
- [ ] Create an **Entra ID app registration** (section 3).
- [ ] Do **not** provision Entra External ID/CIAM or Service Bus resources for
      this release.
- [ ] Use separate resources or at least separate app registrations and vaults
      per environment (Development / Staging / Production).

## 2. Managed Identity and permissions

- [ ] Enable **system-assigned Managed Identity** on the App Service and note
      its principal ID.
- [ ] Key Vault: use the **Azure RBAC permissions model** (not legacy access
      policies). Grant the App Service identity **Key Vault Secrets User** at
      the vault scope.
- [ ] Azure SQL:
  - [ ] Create an Entra ID administrator for the SQL server.
  - [ ] Create a contained database user for the App Service identity and grant
        runtime permissions only (`db_datareader`, `db_datawriter`).
  - [ ] Use a separate deployment/migration identity with DDL rights
        (`db_ddladmin`) for EF migrations; do not give the runtime identity DDL.
- [ ] Entra app registration: grant only delegated `openid`, `profile`, and
      `email` scopes. No Microsoft Graph application permissions.
- [ ] The App Service Managed Identity is not used for interactive user
      sign-in; the app registration authenticates the OIDC client.

## 3. Microsoft Entra ID configuration

- [ ] Create a **single-tenant** app registration: “Accounts in this
      organizational directory only”.
- [ ] Add **Web** platform redirect URIs, HTTPS only, no wildcards:
  - `https://<production-host>/signin-oidc`
  - `https://<staging-host-or-slot>/signin-oidc`
  - `https://localhost:7025/signin-oidc` for local testing only
- [ ] Leave implicit/hybrid token flows off; the app uses authorization code
      flow with PKCE.
- [ ] Ensure `email` or `preferred_username` is present in ID tokens for the
      first-sign-in account match (the app falls back between them).
- [ ] Create a client secret or certificate:
  - [ ] Store the value in Key Vault immediately.
  - [ ] Define a rotation schedule before expiry; prefer a certificate if
        policy allows.
- [ ] Restrict access with “Assignment required” and/or pilot group assignment
      where licensing permits.
- [ ] Configure **Conditional Access** for the ERP app: MFA, compliant/trusted
      device as required, block legacy authentication.
- [ ] Do **not** configure Entra External ID for this app. Invite external
      partners as **B2B guests** in the same workforce tenant if needed.
- [ ] Keep local password login available as designed. Enforcing SSO-only is a
      separate policy change.

## 4. Key Vault and secret management

- [ ] Enable **soft-delete** and **purge protection**.
- [ ] Use Azure RBAC (disable access policies).
- [ ] Restrict network access: private endpoint/VNet integration where
      possible; otherwise allow trusted Azure services and restrict public
      access.
- [ ] Enable diagnostic logging to Log Analytics.
- [ ] Store secrets with Key Vault-safe names, for example:
  - `EntraId--ClientSecret`
  - `ConnectionStrings--DefaultConnection` (only when SQL authentication is
    used)
- [ ] Add App Service application settings as Key Vault references, for example:
  - `@Microsoft.KeyVault(SecretUri=https://<vault>.vault.azure.net/secrets/EntraId--ClientSecret/)`
- [ ] Confirm App Service shows each reference as **resolved**.
- [ ] Rotation: add a new secret version, then restart/recycle the app if the
      change is needed immediately (versionless references refresh within 24
      hours).
- [ ] Local development uses `dotnet user-secrets`; never put production
      secrets in `appsettings*.json`.

### Local Entra ID testing

```powershell
dotnet user-secrets set "EntraId:Enabled" "true" --project MyERP.Web
dotnet user-secrets set "EntraId:TenantId" "<tenant-guid>" --project MyERP.Web
dotnet user-secrets set "EntraId:ClientId" "<client-guid>" --project MyERP.Web
dotnet user-secrets set "EntraId:ClientSecret" "<secret>" --project MyERP.Web
```

## 5. Azure Service Bus

- [ ] No namespace, queue, topic, or RBAC role is created for this release.
- [ ] No Service Bus packages or connection strings are added.
- [ ] If an asynchronous workflow is approved later, use Managed Identity with
      `Azure Service Bus Data Sender` / `Data Receiver` scoped to the entity and
      avoid connection strings.

## 6. Application settings and environment variables

| Setting | Value / notes |
| --- | --- |
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true` — required behind App Service TLS termination so redirects and OIDC redirect URIs use the public HTTPS host |
| `ConnectionStrings__DefaultConnection` | Managed Identity connection string, or Key Vault reference if using SQL auth |
| `EntraId__Enabled` | `true` to show the Microsoft button and register OIDC |
| `EntraId__TenantId` | Entra tenant GUID |
| `EntraId__ClientId` | App registration client GUID |
| `EntraId__ClientSecret` | Key Vault reference to the client secret |
| `EntraId__Instance` | Optional; default `https://login.microsoftonline.com/` |
| `EntraId__CallbackPath` | Optional; default `/signin-oidc` |
| `Auth__IdleTimeoutMinutes`, `Auth__RememberMeDays` | Existing optional session settings |
| `DataProtection__KeyPath` | Leave unset in Azure; use the App Service-managed key ring |
| `WEBSITE_RUN_FROM_PACKAGE` | `1` for immutable zip deployment |

- [ ] Disable App Service Authentication / “Easy Auth” so it does not intercept
      `/signin-oidc` or inject its own identity headers.
- [ ] Enforce **HTTPS only** and minimum TLS 1.2.
- [ ] Narrow `AllowedHosts` to the production host if practical.
- [ ] Never store client secrets or SQL passwords in plain app settings.

## 7. Database connectivity and migrations

- [ ] Recommended: Azure SQL with Managed Identity:
  - `Server=tcp:<server>.database.windows.net,1433;Database=<db>;Authentication=Active Directory Managed Identity;Encrypt=True;TrustServerCertificate=False;`
  - For a user-assigned identity, add `User Id=<client-id>`.
- [ ] If SQL authentication is unavoidable, keep the password in Key Vault and
      keep `Encrypt=True;TrustServerCertificate=False`.
- [ ] Restrict the SQL firewall; prefer private endpoint/VNet integration.
- [ ] Run EF Core migrations **before** starting the new application version,
      using the migration identity. Do not apply migrations on app startup.
- [ ] Test the migration against a restored production-like database and take a
      backup first.
- [ ] Verify no pending model changes.
- [ ] Do **not** run `--seed` in Production; the application refuses it. The
      first production Administrator must be provisioned through an approved
      operational process (resolve this separately before go-live).
- [ ] Note: this integration adds no database schema changes; it uses the
      existing Identity `AspNetUserLogins` table.

## 8. Security and access control

- [ ] Entra sign-in does not grant roles from token claims; local MyERP roles
      remain authoritative.
- [ ] Review users who still rely on local passwords. Local login remains
      enabled by design; disabling it requires a separate decision and a
      break-glass administrator plan.
- [ ] Enforce MFA/Conditional Access in Entra for Entra sign-ins.
- [ ] Keep the global antiforgery filter and existing cookie settings intact.
- [ ] Verify cookies are HTTPS-only and no tokens or secrets are logged.
- [ ] Grant the App Service identity minimum Key Vault and SQL permissions.
- [ ] Disable FTP/basic publishing where possible; disable SCM basic auth; use
      federated credentials/OIDC for deployment.
- [ ] Enable Key Vault and App Service diagnostic logs; monitor Entra sign-in
      logs and failed sign-ins.
- [ ] Keep `appsettings.json` free of secrets.

## 9. Build, publish, and deployment

- [ ] Build with the .NET 10 SDK.
- [ ] Run the test suites before release:
  - [ ] `dotnet test MyERP.slnx`
  - [ ] `.\Scripts\Run-Selenium.ps1` against the test/staging environment
- [ ] Publish:

```powershell
dotnet publish MyERP.Web/MyERP.Web.csproj -c Release -o ./publish
```

- [ ] Deploy with zip deploy or a pipeline using OIDC federated credentials;
      do not commit publish-profile secrets.
- [ ] Use a staging slot if available; add its redirect URI to the app
      registration and configure the same settings on the slot.
- [ ] Swap after warm-up; note that slot swaps can invalidate cookies unless
      the Data Protection key ring is shared — verify or deploy in place for
      this release.
- [ ] Ensure the published package contains no user-secrets or local
      development overrides.

## 10. Post-deployment verification and troubleshooting

### Verify

- [ ] `GET https://<host>/Account/Login` returns 200 over HTTPS; HTTP redirects
      to HTTPS.
- [ ] Local Administrator sign-in, idle timeout, logout, remember-me, and roles
      behave as before.
- [ ] A mapped test user signs in with Microsoft Entra ID and receives local
      roles, landing on `/Modules`.
- [ ] An Entra user with no matching local account is refused with the generic
      message.
- [ ] A deactivated local user is refused even through Entra sign-in.
- [ ] Audit log records “Signed in (Microsoft Entra ID)” and failure entries.
- [ ] No secrets or tokens appear in logs; Key Vault references show resolved.
- [ ] Database connectivity and migrations are healthy.
- [ ] Static assets load; the Microsoft button appears only when Entra ID is
      enabled.
- [ ] Existing smoke/Selenium checks pass against staging.

### Troubleshooting

| Symptom | Likely cause | Fix |
| --- | --- | --- |
| `AADSTS50011` redirect URI mismatch | URI differs from the registered Web redirect URI | Use exact HTTPS scheme, host, path, and environment-specific URI |
| `AADSTS7000215` invalid client secret | Secret expired, wrong Key Vault version, or stale cached value | Update Key Vault secret, check reference, restart App Service |
| Correlation/nonce cookie failure | HTTPS/forwarded headers/cookie/clock issue | Set `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`, verify HTTPS and clock |
| Entra sign-in loops or returns to login | No matching local user, tenant mismatch, or account locked | Check audit log and Entra sign-in logs; verify local user email and tenant ID |
| Key Vault reference not resolved | Missing identity/RBAC, firewall, or wrong secret URI | Verify Managed Identity, Key Vault Secrets User role, network access, and URI |
| SQL login failed | Missing database user, wrong auth mode, firewall | Create contained MI user, use `Active Directory Managed Identity`, check firewall |
| Production startup fails about `EntraId:*` | Entra enabled but a required setting is empty | Set `TenantId`, `ClientId`, and `ClientSecret`; remember the app fails fast by design |
| Cookies invalid after restart/slot swap | Data Protection key ring not shared | Leave `DataProtection:KeyPath` unset; plan a shared key ring if slots/regions need continuity |
| OIDC callback intercepted or redirected | App Service Authentication / Easy Auth enabled | Disable App Service Authentication |
