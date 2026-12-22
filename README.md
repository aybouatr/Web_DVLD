# DVLD – Driving & Vehicle License Department

## 📖 Project Overview

DVLD is a driving license management system designed to help licensing
departments manage drivers, applications, driving tests, and licenses
in one centralized platform.

The main goal is to simplify administrative work, reduce human errors,
prevent duplicate records, and make it easier to track the complete
history of every driver.

> 🚧 Project Status: In Development

The [requirements reference](docs/DVLD_REQUIREMENTS.md) records the supplied PDF
and the user's confirmed decisions for future feature work.

## 🎯 Project Objectives

- Simplify driving license management.
- Centralize driver information.
- Reduce manual administrative work.
- Prevent duplicate applications and records.
- Ensure applicants meet licensing requirements.
- Maintain a complete history of driver activities.

## 🚗 Main Services

The system is designed to provide seven main services.

| Service | Description |
|---------|-------------|
| First License | Issue a driving license for the first time. |
| Retake Test | Schedule another attempt after failing a test. |
| License Renewal | Renew an expired driving license. |
| Lost License | Replace a lost driving license. |
| Damaged License | Replace a damaged driving license. |
| License Release | Release a detained license after paying the fine. |
| International License | Issue an international driving license. |

## 📋 How It Works

Imagine a person named Amine wants to get his first driving license.

### 1. Registration

An employee searches for Amine using his national ID.

If he is not registered, the employee creates a new personal record.

### 2. Application

Amine chooses the license class he wants and pays the required
application fee.

The system checks his eligibility and prevents duplicate applications.

### 3. Driving Tests

Amine must successfully complete three tests in order.

- **Vision Test** – Check his eyesight.
- **Theory Test** – Evaluate his knowledge of traffic rules.
- **Practical Test** – Evaluate his driving skills.

If he fails a test, he can schedule another attempt.

### 4. License Issuance

After passing all required tests and meeting all conditions,
Amine receives his driving license.

His driver record is created, and his license history is maintained
for future services.

## 🚙 License Classes

The system supports seven different driving license classes.

| Class | Vehicle Type | Minimum Age | Validity |
|-------|--------------|-------------|----------|
| 1 | Small Motorcycles | 18 | 5 Years |
| 2 | Heavy Motorcycles | 21 | 5 Years |
| 3 | Regular Cars | 18 | 10 Years |
| 4 | Commercial Cars | 21 | 10 Years |
| 5 | Agricultural Vehicles | 21 | 10 Years |
| 6 | Small and Medium Buses | 21 | 10 Years |
| 7 | Trucks and Heavy Vehicles | 21 | 10 Years |

## 🧩 Main Features

### People Management

- Register new people.
- Update personal information.
- Search by national ID.
- Prevent duplicate records.

### Application Management

- Create and manage applications.
- Track application status.
- Manage application fees.
- View application history.

### Driving Test Management

- Schedule test appointments.
- Record test results.
- Manage failed tests and retakes.
- Track previous attempts.

### License Management

- Issue new driving licenses.
- Renew expired licenses.
- Replace lost or damaged licenses.
- Manage international licenses.
- View complete license history.

### License Detention

- Detain driving licenses.
- Record fines and detention reasons.
- Release licenses after payment.
- Maintain detention history.

### Staff Management

- Manage employee accounts.
- Assign Admin or Employee roles.
- Activate or deactivate accounts.
- Track employee activities.

## 👥 User Roles

| Role | Responsibilities |
|------|------------------|
| Admin | Manage staff accounts and system settings. |
| Employee | Manage applicants, tests, applications, and licenses. |

User management is Admin-only. Administrators may assign the existing Admin or
Employee role; public registration always creates an Employee account. The
project uses these two roles rather than granular permissions.

## Application Types Backend

Application types use `ApplicationTypesController → IApplicationTypeService /
ApplicationTypeService → IApplicationTypeRepository / ApplicationTypeRepository
→ DvldDbContext`. Each endpoint handles its own exceptions with `try/catch`.
Application Types handles request validation locally and returns only the HTTP
status code for errors, with an empty response body. This controller has no logger
dependency. Other controllers keep their existing error-response format.

| Method | Route | Access | Success |
| --- | --- | --- | --- |
| GET | `/api/application-types` | Admin or Employee | `200`, list ordered by ID |
| GET | `/api/application-types/{id}` | Admin or Employee | `200`, type details |
| PUT | `/api/application-types/{id}` | Admin | `204`, title and fees updated |

PUT replaces both editable fields. The type ID comes from the route:

```json
{
  "title": "Renew driving license",
  "fees": 10
}
```

Titles are trimmed and must contain 1–150 characters. Fees are required, must be
nonnegative and at most `99999999.9999`, and may have at most four decimal places.
Invalid input returns `400`, a missing type returns `404`, unauthenticated calls
return `401`, and employees attempting an edit receive `403`. The seven service
types are seeded; the API exposes viewing and editing rather than adding or
deleting catalog entries.

| ID | Application type | Initial fee |
| --- | --- | --- |
| 1 | New local driving license | $5 |
| 2 | Renew driving license | $10 |
| 3 | Replace lost driving license | $20 |
| 4 | Replace damaged driving license | $20 |
| 5 | Release detained driving license | $5, plus the detention fine |
| 6 | Issue international driving license | $20 |
| 7 | Retake failed test | $5, plus the test fee |

These defaults use the detailed amounts confirmed by the user. The initial
catalog values are inserted by `database/init/seed.sql`. Changing a type's fee
affects new applications; `PaidFees` on earlier applications keeps the amount
originally paid.

Successful type-list views, detail views, and edits are recorded in `ActivityLogs`
with the authenticated user ID, action, optional type ID, and UTC timestamp. An
edit and its activity record commit together. Historical actor IDs are retained
after account deletion. Service actions, including authentication, people,
applications, tests, documents, licenses, and administration are also audited.
Administrators can query activity history by actor, action, record ID, and UTC
date range at `GET /api/activity-history`.

The database setup is consolidated into `database/init/init.sql` (schema) and
`database/init/seed.sql` (starter data such as countries and application types).
Docker runs them in that order when PostgreSQL initializes an empty data
directory. This is a fresh-database setup only: it does not migrate an existing
database, and changing the scripts does not affect a database volume that has
already been initialized. Back up existing data before creating a new database;
the API performs no schema changes at startup. `make down` stops Docker services
while preserving the database volume. `make fclean` also removes Docker volumes
and permanently deletes their data.

Use an existing Admin account and log in again after a database role change.
HTTP examples are in `backend/DVLD.API/DVLD.API.http`. Optional admin HTTP tests
use `DVLD_TEST_ADMIN_USER` and `DVLD_TEST_ADMIN_PASSWORD` for a disposable API.

## Remaining Controller Backend

The driver, test, license-class, detention, and international-license controllers use
the Controller → Service → Repository layers and return simple HTTP status
codes for errors. New databases receive the schema and starter data from
`database/init/init.sql` and `database/init/seed.sql` automatically.

| Controller | Main routes | Notes |
| --- | --- | --- |
| Licenses | `GET /api/licenses`, `GET /api/licenses/{id}`, `POST /api/licenses/issue/{applicationNumber}`, `POST /api/licenses/{licenseNumber}/renewal-applications`, `POST /api/licenses/renewals/{applicationNumber}/issue`, `POST /api/licenses/{licenseNumber}/replacement` | Renewal requires surrender, an expired license, and a passed vision test. Lost replacements are blocked during detention; damaged replacements require surrender. |
| License classes | `GET /api/license-classes`, `GET /api/license-classes/{id}`, `PUT /api/license-classes/{id}` | Seven fixed classes; Admin updates age, validity, and class fee. |
| Test types | `GET /api/test-types`, `GET /api/test-types/{id}`, `PUT /api/test-types/{id}/fees`, `PUT /api/test-types/3/license-classes/{classId}/fee` | Types are fixed. Vision/theory fees start at the documented $10/$20; practical fees are configured per class, with no invented defaults. |
| Test appointments | `GET /api/test-appointments`, `GET /api/test-appointments/{id}`, `POST /api/test-appointments` | Enforces vision → theory → practical prerequisites and prevents multiple pending appointments for a test. Failed tests can be retaken with a new application. |
| Test results | `GET /api/tests`, `GET /api/tests/{id}`, `POST /api/tests` | One result per appointment; theory score is recorded from 0 to 100. No passing-score threshold is assumed. |
| Detentions | `GET /api/detentions`, `GET /api/detentions/{id}`, `POST /api/detentions`, `POST /api/detentions/{id}/release` | Release records a completed application charging the configured release fee plus the fine. |
| Drivers | `GET /api/drivers`, `GET /api/drivers/{id}` | Admin/Employee read-only lookup; optionally filter by `nationalNo`. Includes the driver's license history. Driver records are created during first license issuance. |
| International licenses | `GET /api/international-licenses`, `POST /api/international-licenses`, `PATCH /api/international-licenses/{id}/cancel`, `GET/PUT /api/international-licenses/settings` | Requires an eligible, non-detained class 3 license. Validity has no default; Admin must configure it before issue. |
| Person documents | `GET/POST /api/people/{personId}/documents`, `GET /api/person-documents/{id}`, `PATCH /api/person-documents/{id}/review` | Stores document metadata/references only; identity and training documents must be verified before test booking. |
| Activity history | `GET /api/activity-history` | Admin-only. Optional filters: `userId`, `action`, `recordId`, `from`, and `to`. |

Practical-test fees are stored per license class, and international-license
validity is stored as an unset setting until configured by an Admin.
The renewal, replacement, and activity-history endpoints are included in the
layered license API. Examples for the routes are in
`backend/DVLD.API/DVLD.API.http`.

## 📌 Key Business Rules

- Each person must have a unique national ID.
- An applicant must meet the minimum required age.
- A person cannot have two unfinished applications of the same type.
- A person cannot obtain another first-time license in the same class.
- Driving tests must be passed in the required order.
- A failed test must be booked and paid for again.
- A driver cannot have two active international licenses.
- A detained license can only be released after paying the fine.

## 🛠️ Development Progress

- [x] People Management
- [x] User Management
- [x] Authentication
- [x] Basic Application Management
- [x] Application Type Management
- [x] Driving Test Management
- [x] Initial Driving License Management
- [x] License Renewal and Replacement
- [x] International License Management
- [x] License Detention and Release
- [ ] Activity History

## 🎯 Project Vision

Build a reliable and easy-to-use platform that manages the complete
lifecycle of a driving license, from the first application to renewal,
replacement, and release after detention.

The project simulates the real-world administrative operations of a
driving license department.
