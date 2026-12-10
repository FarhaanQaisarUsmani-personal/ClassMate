# Local development

In Visual Studio 2022, open ClassMate.sln and select **ClassMate — API + MVC** in the start dropdown. Select **Microsoft Edge** in the web browser picker if a different browser is selected. Press F5 to start both HTTPS projects and Shift+F5 to stop the session.

- MVC listens on https://localhost:7267 and opens the browser.
- The API listens on https://localhost:7126.

The development API resolves the default SQLite file to `ClassMate-API/classmate.db` when launched from the project. An explicit `ConnectionStrings__DefaultConnection` environment variable or user secret can select a different database. Use an absolute file path for an override, especially if launching published binaries from another folder.

Set the demo password once per development machine using the API project's **Manage User Secrets** command in Visual Studio, or run the following command from the repo root with a strong password of your choice:

```powershell
dotnet user-secrets set "DevelopmentDemo:AdminPassword" "<your-local-password>" --project ClassMate-API
```

Start the API in Development and sign in through MVC as `admin@classmate.test` with that password. Startup creates the account if it is missing and preserves any existing account and password.

A new development database gets all 18 demo course offerings. For an existing database, stop the running API and run this once, then stop it and return to your normal launch profile:

```powershell
dotnet run --project ClassMate-API --launch-profile https -- --DevelopmentDemo:ImportCourseCatalog=true
```

The import adds missing offerings by semester and course code and preserves existing courses, enrollments, and accounts.
