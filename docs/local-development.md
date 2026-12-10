# Local development

In Visual Studio 2022, open ClassMate.sln and select **ClassMate — API + MVC** in the start dropdown. Select **Microsoft Edge** in the web browser picker if a different browser is selected. Press F5 to start both HTTPS projects and Shift+F5 to stop the session.

- MVC listens on https://localhost:7267 and opens the browser.
- The API listens on https://localhost:7126.

The development API resolves the default SQLite file to `ClassMate-API/classmate.db` when launched from the project. An explicit `ConnectionStrings__DefaultConnection` environment variable or user secret can select a different database. Use an absolute file path for an override, especially if launching published binaries from another folder.

Set the demo password once per development machine using the API project's **Manage User Secrets** command in Visual Studio. Add a `DevelopmentDemo:AdminPassword` setting with a strong local password. On startup, the development API applies the existing migrations, which include the demo course catalog, and creates `admin@classmate.test` if the setting is present and the account is missing. Existing accounts and passwords are preserved.
