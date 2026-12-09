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
