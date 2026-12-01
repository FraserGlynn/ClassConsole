---
sidebar_position: 4
title: 3. Allow domain-wide delegation
---

# 3. Allow domain-wide delegation

1. In the [Google Admin console](https://admin.google.com/), go to **Security → Access and data control > API controls > Manage domain-wide delegation**.
2. Click **Add new** and paste the client ID you copied in the last step.
3. Add these scopes (comma-separated):

   ```text
   https://www.googleapis.com/auth/classroom.courses,https://www.googleapis.com/auth/classroom.rosters,https://www.googleapis.com/auth/classroom.profile.emails,https://www.googleapis.com/auth/admin.directory.user.readonly
   ```

   ![The Add a new client ID dialog, with the client ID and scopes filled in](/setup/add-client-id.png)

4. Click **Authorize**. The service account is then listed under **API clients**.

   ![The domain-wide delegation list, showing the ClassConsole service account and its scopes](/setup/delegation-added.png)

## What each scope is for

| Scope | Used for |
|---|---|
| `classroom.courses` | Listing, editing, archiving and deleting classrooms |
| `classroom.rosters` | Counting, adding and removing teachers and students |
| `classroom.profile.emails` | Teachers' and students' email addresses |
| `admin.directory.user.readonly` | Looking up classroom owners' email addresses, searching for people, and showing their photos |
