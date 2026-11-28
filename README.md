# ClassConsole

An admin console for Google Classroom. It lists every classroom in your Google Workspace organisation, so you can search them and edit, archive or delete them, one at a time or in bulk.

ClassConsole is built with [Avalonia](https://avaloniaui.net/) and .NET 10, so it can run on Windows, macOS and Linux. At the moment it's only tested on Windows, which is also the only platform where it can save the service account key securely.

## Setting up Google

ClassConsole connects using a **service account** with **domain-wide delegation**. The service account acts on behalf of a Google Workspace admin, so it can see every classroom in the organisation. You need to be a super admin to set this up.

### 1. Create a Google Cloud project and turn on the APIs

1. Go to the [Google Cloud console](https://console.cloud.google.com/) and create a project (or use an existing one).
2. In **APIs & Services → Library**, turn on:
   - **Google Classroom API**
   - **Admin SDK API**

### 2. Create a service account and key

1. In **IAM & Admin → Service Accounts**, create a service account. It doesn't need any roles in the project.
2. Open the service account, go to **Keys → Add key → Create new key**, choose **JSON**, and save the file somewhere safe. ClassConsole only needs this file once; it stores the key in Windows Credential Manager.
3. On the service account's **Details** tab, copy its **Unique ID** (the client ID). You need it for the next step.

### 3. Allow domain-wide delegation

1. In the [Google Admin console](https://admin.google.com/), go to **Security → Access and data control → API controls → Manage domain-wide delegation**.
2. Click **Add new**, paste the client ID, and add these scopes (comma-separated):

   ```
   https://www.googleapis.com/auth/classroom.courses,https://www.googleapis.com/auth/classroom.rosters,https://www.googleapis.com/auth/classroom.profile.emails,https://www.googleapis.com/auth/admin.directory.user.readonly
   ```

   | Scope | Used for |
   |---|---|
   | `classroom.courses` | Listing, editing, archiving and deleting classrooms |
   | `classroom.rosters` | Counting and (in a later version) managing teachers and students |
   | `classroom.profile.emails` | Teachers' and students' email addresses |
   | `admin.directory.user.readonly` | Looking up each classroom owner's email address |

ClassConsole signs in to Classroom and the Directory separately, so if the Directory scope is missing, classrooms still load but their owners show as Unknown. **Test connection** in settings says which part isn't working.

Changes to delegation can take a few minutes to start working.

### 4. Connect ClassConsole

1. Open ClassConsole and choose **Connect to Google** (or the settings button in the top right).
2. Choose the JSON key file you downloaded.
3. Enter the email address of a Google Workspace admin. ClassConsole acts as this person.
4. Choose **Test connection**. If something isn't set up yet, the message says what to check.
5. Choose **Save**.

## Logs and settings

- Logs: `%LOCALAPPDATA%\ClassConsole\Logs` (kept for 14 days)
- Settings: `%APPDATA%\ClassConsole\settings.json`
- Private key: Windows Credential Manager, under **Windows Credentials** as `ClassConsole:PrivateKey`

## Developing

Debug builds have two extras:

- A **style gallery** (the palette button in the top bar) showing every colour and component in light and dark.
- **Demo data**: start with `--demo` to use 1,234 made-up classrooms instead of Google, e.g. `dotnet run --project ClassConsole -- --demo`.
