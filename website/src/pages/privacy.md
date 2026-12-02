---
title: Privacy policy
description: What Google data ClassConsole uses, where it's kept, and how to remove it.
---

# Privacy policy

_Last updated: 2 December 2026_

ClassConsole is a free, open source desktop app for managing Google Classroom. It runs entirely on your computer and talks directly to Google's APIs.

## The Google data ClassConsole uses

ClassConsole signs in to your Google Workspace tenant with a service account that acts on behalf of an admin account you choose (see the [setup guide](/docs/setup)). It asks Google for these permissions, and uses them only to show and manage classrooms in the app:

| Permission | What ClassConsole uses it for |
| --- | --- |
| Manage your Google Classroom classes (`classroom.courses`) | Listing, searching, editing, archiving, restoring and deleting classrooms |
| Manage your Google Classroom class rosters (`classroom.rosters`) | Listing, adding and removing teachers and students, and transferring ownership |
| View the email addresses of people in your classes (`classroom.profile.emails`) | Showing who's in each classroom |
| View users on your domain (`admin.directory.user.readonly`) | Finding people to add to a classroom, and showing their names and profile photos |

## Where your data is kept

Everything stays on the computer it's installed on:

- **Classrooms, people and photos** are held in memory while the application is open, and are gone when you close it.
- **Settings**, including the admin's email address and the service account's email address, are saved in `%APPDATA%\ClassConsole\settings.json`.
- **The service account's private key** is saved in Windows Credential Manager as `ClassConsole:PrivateKey`, not in the settings file.
- **Logs**, which help with troubleshooting, are saved in `%LOCALAPPDATA%\ClassConsole\Logs` and deleted after 14 days. They can include classroom IDs, email addresses and the addresses of requests made to Google. They're never sent anywhere automatically; if you share one in an issue, check it first.

## What ClassConsole sends and where

- **Google**: requests to the Google Classroom and Admin SDK APIs, made directly from your computer. Google's handling of your Workspace data is covered by your organisation's agreement with Google.
- **GitHub**: when ClassConsole checks for and downloads updates, it contacts GitHub, where releases are published. This sends nothing about you or your organisation, but GitHub will see your IP address. You can turn automatic update checks off in **Settings > Updates**.

ClassConsole doesn't send any data to its developer, and doesn't sell, share or transfer Google user data to anyone. ClassConsole's use and transfer of information received from Google APIs will adhere to the [Google API Services User Data Policy](https://developers.google.com/terms/api-services-user-data-policy), including the Limited Use requirements.

## Removing your data

You can remove everything ClassConsole has stored on your computer by uninstalling the application.

To stop ClassConsole's access to your Google Workspace tenant, remove its client ID from [domain-wide delegation](/docs/setup-domain-wide-delegation) in the Google Admin console, and delete the service account's key, or the whole Google Cloud project, in the Google Cloud console.

## This website

This website is hosted on GitHub Pages. It doesn't use cookies or analytics; it only remembers whether you chose light or dark mode, in your browser. GitHub may log visits as described in the [GitHub Privacy Statement](https://docs.github.com/site-policy/privacy-policies/github-general-privacy-statement).

## Changes and questions

If this policy changes, the new version will be published here with a new date. Changes are also visible in the project's [history on GitHub](https://github.com/FraserGlynn/ClassConsole/commits/main/website/src/pages/privacy.md).

If you have a question about privacy, please [open an issue on GitHub](https://github.com/FraserGlynn/ClassConsole/issues).
