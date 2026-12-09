# ClassMate API contract

## CM-102 registration institution lookup

`GET /api/institutions/registration-options` is available before sign-in.
It returns HTTP 200 with a JSON array containing only institution IDs and names.
When no institutions are available, it returns an empty array.

```json
[
  { "id": 1, "name": "Example institution" }
]
```

The existing institution administration actions under `/api/institutions` require the Admin role.

## CM-102 registration

`GET /api/auth/registration-antiforgery` is anonymous and non-cacheable.
It issues the `__Host-ClassMate.Api.Antiforgery` cookie and returns
`{ "requestToken": "...", "headerName": "X-CSRF-TOKEN" }`.
The caller forwards the cookie's name and value and the matching header on the
registration POST over HTTPS. The authenticated `GET /api/antiforgery`
endpoint continues to require sign-in.

`POST /api/auth/register` accepts `displayName`, `email`, `password`, and an
integer `institutionId`. The new account receives the Student role and the
response is HTTP 201 with an empty body. Invalid input or an unapproved domain
returns HTTP 400. Duplicate email returns HTTP 409. Field validation errors use
ASP.NET Core validation problem details. Missing or mismatched API antiforgery
credentials return HTTP 400 before account creation.

## CM-103 accounts

| Route | Request and response |
| --- | --- |
| `POST /api/auth/login` | Anonymous with a matching cookie and token from `GET /api/auth/registration-antiforgery`. Accepts `{ "email": "...", "password": "..." }`. Returns 204 and issues the existing `__Host-ClassMate.Api` Identity cookie. Invalid credentials return 401. Invalid input or antiforgery credentials return 400. |
| `POST /api/auth/logout` | Requires the current Identity cookie and a matching authenticated antiforgery pair. Returns 204 and revokes this API ticket. |
| `GET /api/profile/me` | Requires the Identity cookie. Returns 200 with `{ "id": "...", "displayName": "...", "email": "...", "institutionId": 1, "institutionName": "..." }`. An existing account without a display name returns `null` for that field. |
| `PUT /api/profile/me` | Requires the Identity cookie and a matching authenticated antiforgery pair. Accepts `{ "displayName": "..." }` and returns 204. Invalid input or antiforgery credentials return 400, and an update conflict returns 409. |

Protected routes return 401 for an unauthenticated caller. The API identifies
the profile owner from the authenticated principal. Authenticated writes
obtain their request token and antiforgery cookie from `GET /api/antiforgery`.

### MVC and SignalR session boundary

The browser receives the MVC session cookie. MVC stores the API Identity
cookie inside that server-side session and forwards it only on an individual
HTTPS API request. MVC validates its own Razor antiforgery cookie and form
token before login, profile update, and logout. API antiforgery pairs are held
for the individual write. Logout revokes the API ticket and clears MVC's
session data and browser session cookie.

The MVC session cache and API ticket cache are in-process in the current
single-instance setup. Restarting the relevant process requires a new sign-in.
SignalR does not participate in this handoff. Artem will need a separate,
agreed way to authenticate hub connections since browsers do not receive
the API Identity cookie from MVC.

## CM-104 admin users

Both routes require the Admin role and return 401 for an anonymous caller or
403 for an authenticated caller without that role. MVC checks the API's Admin
authorization before serving its admin actions and validates its Razor token
before sending a disable request.

| Route | Request and response |
| --- | --- |
| `GET /api/admin/users` | Returns 200 and an array of `{ id, displayName, email, institutionName, roles, isDisabled }`. `roles` is an array of role names. |
| `POST /api/admin/users/{id}/disable` | No body. Requires the Identity cookie and matching authenticated antiforgery credentials. Returns 204 for an eligible account, including one already disabled, 404 for an unknown account, and 403 when the target is the caller, has the Admin role, or lacks the Student role. Invalid antiforgery credentials return 400. An update conflict returns 409. |

Disable preserves the account, roles, and related records. It sets Identity's
existing `LockoutEnd` to `DateTimeOffset.MaxValue` and rotates the security stamp.
Only this permanent value is reported as `isDisabled`. Temporary password
lockouts keep their existing behavior. The API refuses future sign-ins and
rejects existing tickets for that account on their next authenticated request.

## CM-203 enrollments

These routes require the Student policy and use the caller's authenticated user ID.
POST and DELETE accept no body and require an authenticated antiforgery pair.

| Route | Response |
| --- | --- |
| `GET /api/enrollments?semesterId={id}` | 200 and the caller's enrolled course DTOs for that semester. 404 if the semester is outside the caller's institution or missing. Available courses use the existing `GET /api/catalog/courses?semesterId={id}` endpoint. |
| `POST /api/enrollments/{courseId}` | 204 on enrollment, 404 for a missing course or a course outside the caller's institution, and 409 with problem details for an existing enrollment or the semester limit. The course determines the institution and semester. |
| `DELETE /api/enrollments/{courseId}` | 204 on withdrawal and 404 if the caller has no such enrollment. |

### Course chat integration

`GET /api/conversations` and `GET /api/conversations/{id}` use the same
enrollment table. Course chat history is available while the student is enrolled.
`POST /api/conversations/{id}/messages` requires a Student session and an
authenticated antiforgery pair. It accepts `{ "body": "..." }` and returns
201 for a saved message, 403 without a matching enrollment, or 409 when the
chat is archived or its semester has ended. Withdrawal leaves the
conversation and messages intact.

To verify enrollment and chat locally, sign in with two Sheridan Student
accounts in separate browser profiles. Open **Courses**, choose the same
semester, and enroll both in the same course. Open its chat from **Chats**,
send a message, and refresh in the other profile. Withdraw one student
and verify that their chat disappears while the other student can still read
the message. For the enrollment-limit check, use a local semester catalog with
eight courses and Sheridan's configured limit of seven. A withdrawal frees
one slot for another course.
