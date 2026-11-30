<div align="center">
  <!-- The logo is inside the heading so there's less of a gap between them -->
  <h1><img src="docs/images/classconsole.gif" alt="" width="128"><br>ClassConsole</h1>
  <p>An admin tool/utility for Google Classroom. Lists every classroom in your Google Workspace tenant, allowing you to search, edit, archive or delete - one at a time or in bulk.</p>
  <p><a href="https://github.com/FraserGlynn/ClassConsole/actions/workflows/build-and-test.yml"><img src="https://github.com/FraserGlynn/ClassConsole/actions/workflows/build-and-test.yml/badge.svg?branch=main" alt="Build and Test"></a></p>
  <img src="docs/images/screenshots/classroom-list.png" alt="ClassConsole listing classrooms" width="800">
</div>

## Screenshots

<!-- Not a table: GitHub draws borders round table cells and shades every other row -->
<p>
  <img src="docs/images/screenshots/search-suggestions.png" alt="Search by name or section" title="Search by name or section" width="49%">
  <img src="docs/images/screenshots/filtered.png" alt="Filter the list" title="Filter the list" width="49%">
</p>
<p>
  <img src="docs/images/screenshots/bulk-selection.png" alt="Select classrooms to act on in bulk" title="Select classrooms to act on in bulk" width="49%">
  <img src="docs/images/screenshots/bulk-edit.png" alt="Edit many classrooms at once" title="Edit many classrooms at once" width="49%">
</p>
<p>
  <img src="docs/images/screenshots/classroom-details.png" alt="View and edit a classroom's details" title="View and edit a classroom's details" width="49%">
  <img src="docs/images/screenshots/classroom-people.png" alt="Manage teachers and students" title="Manage teachers and students" width="49%">
</p>

## Installing

### Windows

Download and run `ClassConsole-win-Setup.exe` from the [latest release](https://github.com/FraserGlynn/ClassConsole/releases/latest).

A portable version is also available under `ClassConsole-win-Portable.zip`, but this doesn't support auto-updates.


### Other Operating Systems

Currently, ClassConsole is only built for Windows. However, the project is built with [Avalonia](https://avaloniaui.net/) on .NET 10, so you may be able to compile it for Linux or macOS yourself with some tweaks.

## Setup

ClassConsole uses a **service account** with **domain-wide delegation** to talk to Google. The service account acts on behalf of a Google Workspace admin, so it can see every classroom in the organisation. 

You'll need to be a super admin to set this up.

### 1. Create a Google Cloud project and turn on the APIs

1. Go to the [Google Cloud console](https://console.cloud.google.com/) and create a project called "ClassConsole" (or use an existing one if you wish).
2. In **APIs & Services → Library**, turn on:
   - **Google Classroom API**
   - **Admin SDK API**

### 2. Create a service account and key

1. In **IAM & Admin → Service Accounts**, create a service account. It doesn't need any roles on the project.
2. Open the service account, go to **Keys → Add key → Create new key**, choose **JSON**, and save the file somewhere safe. ClassConsole only needs this file once; I'd recommend deleting it after Step 4.
3. On the service account's **Details** tab, copy its **Unique ID** (the client ID). You'll need this for the next step.

### 3. Allow domain-wide delegation

1. In the [Google Admin console](https://admin.google.com/), go to **Security → Access and data control → API controls → Manage domain-wide delegation**.
2. Click **Add new**, paste the client ID, and add these scopes (comma-separated):

   ```
   https://www.googleapis.com/auth/classroom.courses,https://www.googleapis.com/auth/classroom.rosters,https://www.googleapis.com/auth/classroom.profile.emails,https://www.googleapis.com/auth/admin.directory.user.readonly
   ```

   | Scope | Used for |
   |---|---|
   | `classroom.courses` | Listing, editing, archiving and deleting classrooms |
   | `classroom.rosters` | Counting, adding and removing teachers and students |
   | `classroom.profile.emails` | Teachers' and students' email addresses |
   | `admin.directory.user.readonly` | Looking up classroom owners' email addresses, searching for people, and showing their photos |

### 4. Connect ClassConsole

1. Open ClassConsole and choose **Connect to Google** (or the settings button in the top right).
2. Choose the JSON key file you downloaded.
3. Enter the email address of a Google Workspace admin. ClassConsole will act as this user.
4. Click **Test connection**. If there's missing permissions, or any other connection issues, you'll see an error message.
5. Once the connection test is successful, click **Save**.

## Updates

ClassConsole checks for a new version at startup, if a new version is available, you'll be asked if you want to:

- **Update now** downloads the update and restarts ClassConsole.
- **Later** downloads the update in the background and installs it when you close ClassConsole.

**Settings → Updates** shows the version you have, lets you check for updates yourself, and has the option to stop checking when ClassConsole starts.

## License

ClassConsole is released under the [MIT License](LICENSE).

ClassConsole isn't affiliated with or endorsed by Google. Google Classroom and Google Workspace are trademarks of Google LLC.
