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
