# DVLD — Person, User, Applications, and Authentication

Person, User, and Application are implemented across the three backend layers:

| Layer | Person | User | Application |
| --- | --- | --- | --- |
| API | `PeopleController` | `UsersController` | `ApplicationsController` |
| Business | `IPersonService`, `PersonService`, request/response DTOs | `IUserService`, `UserService`, request/response DTOs | `IApplicationService`, `ApplicationService`, request/response DTOs |
| Data | `IPersonRepository`, `PersonRepository`, entity/configuration | `IUserRepository`, `UserRepository`, entity/configuration | `IApplicationRepository`, `ApplicationRepository`, entity/configuration |

Requests follow `Controller → Service → Repository → DvldDbContext → PostgreSQL`.
DTO attributes handle required fields, lengths, email format, and numeric ranges.
`[ApiController]` automatically returns HTTP 400 for invalid fields before calling
the service. Services expect field-valid DTOs and check business rules with simple
`if` statements: birth dates, duplicates, existing countries/people, and password
hashing constraints. These rules throw clear exceptions before changing tracked
entities. Repositories handle queries and persistence. Dependency injection is configured in
`backend/DVLD.API/Extensions/ServiceCollectionExtensions.cs`.

## Routes

Each resource supports the same operations:

| Method | Person route | User route | Success |
| --- | --- | --- | --- |
| GET | `/api/people` | `/api/users` | `200`, list ordered by ID |
| GET | `/api/people/{id}` | `/api/users/{id}` | `200`, one record |
| POST | `/api/people` | `/api/users` | `201`, response and `Location` header |
| PUT | `/api/people/{id}` | `/api/users/{id}` | `204` |
| DELETE | `/api/people/{id}` | `/api/users/{id}` | `204` |

POST and PUT use the same request DTO for each resource. PUT replaces all
editable fields, including the user's password. IDs come from the URL/database.
Examples are in `backend/DVLD.API/DVLD.API.http`.

## Create a person

```json
{
  "nationalNo": "MA-100001",
  "firstName": "Amine",
  "lastName": "Bennani",
  "dateOfBirth": "1995-06-15",
  "address": "10 Example Street",
  "gender": true,
  "email": "amine@example.test",
  "phone": "0612345678",
  "nationalityCountryId": 1,
  "imagePath": null
}
```

`dateOfBirth` uses `YYYY-MM-DD`; it must be supplied and cannot be in the future
or `0001-01-01`. `gender` must be supplied: `true` means male, `false` means female.
Email and image path are optional. Required text is trimmed; a national number
must be unique after trimming (comparison is case-sensitive).

The country must already exist. The development SQL seeds countries 1 (Egypt),
2 (United States), and 3 (Germany). It does not seed people or users.

The entity preserves the existing database columns: `Id` maps to `PersonID`,
`NationalNO` to `NationalNo`, `FK_NationalityCountry` to `NationalityCountryID`,
and gender to `Gendor`, where male is 1 and female is 2.

## Create a user

Create the person first, then use the returned ID:

```json
{
  "personId": 2,
  "userName": "amine",
  "password": "Example-password-123",
  "isActive": true
}
```

A user links to an existing person through `personId`; do not send a nested
`person` request. Each person can have at most one user account. Usernames are
trimmed, must contain 3–40 characters, and must be unique (case-sensitive).

Passwords are required on both POST and PUT, must contain 8–72 characters and
at most 72 UTF-8 bytes, and cannot contain null characters. Passwords are hashed
with BCrypt before saving. Passwords and hashes are excluded from responses.
`isActive` defaults to `true`; explicitly send `false` to deactivate an account.

User responses include the linked person:

```json
{
  "id": 2,
  "personId": 2,
  "userName": "amine",
  "isActive": true,
  "person": {
    "id": 2,
    "nationalNo": "MA-100001",
    "firstName": "Amine",
    "lastName": "Bennani",
    "dateOfBirth": "1995-06-15",
    "address": "10 Example Street",
    "gender": true,
    "email": "amine@example.test",
    "phone": "0612345678",
    "nationalityCountryId": 1,
    "imagePath": null
  }
}
```

Deleting a user keeps the person. Deleting a person linked to a user is blocked;
delete the user first. Other existing database references can also block deletion.

## Applications

Applications use the same CRUD routes as People and Users:
`GET/POST /api/applications` and `GET/PUT/DELETE /api/applications/{id}`.
Create the applicant person and creator user first, then submit:

```json
{
  "applicantPersonId": 2,
  "applicationTypeId": 1,
  "createdByUserId": 2,
  "status": 1
}
```

The applicant, application type, and creator user must exist. Status values are
`1 = New`, `2 = Canceled`, and `3 = Completed`. New applications must start with
status `1`; use PUT to change their status or other editable fields.

The server sets `applicationDate` and `lastStatusDate`, and copies the selected
type's fee into `paidFees`. Responses include the type title. Dates are returned
in UTC with second precision to match the existing database columns. Updates
preserve the creation date; the status date changes only when the status changes.
The original paid fee is preserved when the type stays the same, even if the
type's configured fee changes later. Selecting another type copies its fee.

Use `GET /api/application-types` or `GET /api/application-types/{id}` to see
available types and fees. Script `05-application-types.sql` adds one development
sample: type `1`, "New local driving license", with a sample fee of `20.0000`.
It preserves an existing type with that ID. Type management is currently read-only.

Deleting an application keeps its applicant, creator user, and type. Related
license/test records can block deletion with HTTP `409`. An application also
prevents deletion of its referenced applicant, creator user, and type.
Application management routes follow the existing public CRUD setup.

## Errors and corrections

Errors use `application/problem+json` with an HTTP status and a clear message:

| Status | Meaning |
| --- | --- |
| 400 | Invalid fields, password, birth date, country, or selected person |
| 401 | Incorrect credentials, inactive account, or invalid/expired/revoked token |
| 404 | The requested record does not exist |
| 409 | Duplicate national number/username, a person already has a user, or a record is referenced |
| 500 | Unexpected failure; internal details are logged rather than returned |

The implementation fixes these original issues:

- User validation was empty, and no password was accepted or hashed.
- The request required both a person ID and a nested person without using the nested data.
- User responses declared person details but did not load or populate them.
- Username validation allowed 50 characters while PostgreSQL allows 40.
- EF's username index name differed from the existing SQL index.
- EF declared one user per person, but the SQL database lacked the unique index.
- User controller errors used plain strings, and middleware described every error as a person error.
- Repositories exposed list methods without corresponding services/API routes.
- The Dockerfile restored the solution before copying its test projects; it now restores the API project and its dependencies.

## Authentication

`AuthController → IAuthService/AuthService → IUserRepository/IRefreshTokenRepository`
implements authentication for existing users. Create a person and a user first.

| Method | Route | Body / header | Success |
| --- | --- | --- | --- |
| POST | `/api/auth/login` | `{"userName":"amine","password":"Example-password-123"}` | `200`, token pair |
| POST | `/api/auth/refresh` | `{"refreshToken":"<latest refresh token>"}` | `200`, new token pair |
| POST | `/api/auth/logout` | `{"refreshToken":"<latest refresh token>"}` | `204` |
| GET | `/api/auth/me` | `Authorization: Bearer <access token>` | `200`, current user and person |

Token responses include `accessToken`, `accessTokenExpiresAt`, `refreshToken`,
`refreshTokenExpiresAt`, `tokenType`, `userId`, and `userName`. Times are UTC.
Access tokens last 15 minutes; refresh tokens last 7 days, configurable under `Jwt`.
Login trims the username and preserves the password exactly. Unknown usernames,
incorrect passwords, and inactive users produce the same credentials error.

Refresh tokens are random 48-byte values returned as 64-character Base64 strings.
Only their SHA-256 hashes are stored. Each refresh atomically revokes the old
token and inserts a replacement. Always replace both tokens in the client after
refreshing. Expired/revoked tokens and simultaneous reuse return `401`; only one
simultaneous refresh can succeed. Logout is idempotent and revokes the supplied
refresh token. Other sessions remain active. Already issued access tokens remain
valid until expiration; deactivated/deleted users cannot authenticate or refresh.
Password changes do not currently revoke existing sessions.

`/api/auth/me` requires authentication. The existing People/User CRUD routes remain
public; apply `[Authorize]` with appropriate permissions before exposing those
management routes to untrusted clients. In Swagger, use **Authorize** and paste
only the access token, then try `/api/auth/me`.

Development uses the explicitly development-only key in `appsettings.Development.json`.
For other environments, supply a random secret of at least 32 UTF-8 bytes through
`Jwt__SigningKey`. The API validates JWT configuration at startup and refuses a
missing/short key. Use HTTPS when transferring credentials and tokens.

## Run

### Make commands

Run these commands from `Web_DVLD` (or use `make -C Web_DVLD <target>` from
the workspace directory). GNU Make and the .NET 10 SDK are required for local
development; Docker Compose is required for Docker commands and integration tests.

```sh
make help                          # List all commands
make build                         # Restore dependencies and build
make run                           # Run the local API
make watch                         # Run with automatic reload
make test-unit                     # Business tests without Docker
make test                          # All .NET tests, including PostgreSQL containers
make test-api API_URL=http://localhost:5185  # HTTP tests against a disposable API
make build CONFIGURATION=Release   # Override the default Debug configuration
```

For Docker, first run `make jwt-key` and save the output in the existing `.env`
file as `JWT_SIGNING_KEY=<generated key>`, or export `JWT_SIGNING_KEY` in your
shell. Compose requires this setting for all its commands.

```sh
make docker-up      # Build and start the API and database
make docker-logs    # Follow service logs
make docker-ps      # Show service status
make docker-down    # Stop services; database data is retained
make db-up          # Start only PostgreSQL for local API development
make db-shell       # Open PostgreSQL's interactive console
make db-update      # Apply scripts 02-05 to an existing running database
```

`make db-update` uses the database container's configured user and database name.
It stops at the first SQL error. `make test-api` requires an explicit API URL;
the optional `DVLD_TEST_JWT_SIGNING_KEY` setting described below still applies.

### Direct commands

From `Web_DVLD`:

```sh
export JWT_SIGNING_KEY="$(openssl rand -base64 48)"
docker compose up -d database
```

A new database automatically runs all scripts under `database/init`.
For an **existing database volume**, apply these scripts once:

```sh
docker compose exec -T database psql -U dvld -d dvld -v ON_ERROR_STOP=1 < database/init/02-person-national-number-index.sql
docker compose exec -T database psql -U dvld -d dvld -v ON_ERROR_STOP=1 < database/init/03-user-person-index.sql
docker compose exec -T database psql -U dvld -d dvld -v ON_ERROR_STOP=1 < database/init/04-refresh-tokens.sql
docker compose exec -T database psql -U dvld -d dvld -v ON_ERROR_STOP=1 < database/init/05-application-types.sql
```

Adjust the database/user if configured differently. Existing duplicate national
numbers or user person IDs must be resolved before creating their unique indexes.
The API does not automatically change an existing schema on startup.

```sh
docker compose up -d --build backend
```

Swagger: `http://localhost:8080/swagger` in Development mode.
Rebuild the backend image after source changes.

To run locally against Docker's database:

```sh
dotnet run --project backend/DVLD.API --launch-profile http
```

Local Swagger: `http://localhost:5185/swagger`. Expand **People** to create a
person, copy its ID, then expand **Users** to create the account.

## Verification

```sh
dotnet build backend/DVLD.sln
dotnet test backend/DVLD.sln
```

Business tests cover business rules, duplicate detection, password hashing, DTO
mapping, updates, deletion, and failed updates leaving existing values intact.
Data integration tests require Docker and use a disposable PostgreSQL container
initialized from the real SQL scripts. They verify persistence, eager loading,
unique indexes, foreign keys, deletion behavior, atomic refresh rotation,
concurrent refresh attempts, and rollback when a replacement cannot be saved.
Authentication business tests verify JWT signatures/claims, hashing, expiration,
inactive users, token reuse, and logout.
Application tests verify reference validation, initial status, historical fees,
status dates, database mappings, and failed updates leaving existing data intact.

HTTP tests use Python's standard library. Run against a **disposable** running
API/database in Development mode:

```sh
DVLD_TEST_API_URL=http://localhost:5185 python3 -m unittest discover -s backend/tests -p 'test_*_api.py' -v
```

They cover CRUD for all three resources, list endpoints, validation, problem responses,
Swagger, related-record deletion, and simultaneous requests with duplicate
usernames or person IDs, plus login, refresh, logout, and authenticated requests.
Set `DVLD_TEST_JWT_SIGNING_KEY` to the disposable API's signing key to also test
correctly signed JWTs with an invalid issuer, audience, expiration, or subject.
Test records are cleaned up after each test.
