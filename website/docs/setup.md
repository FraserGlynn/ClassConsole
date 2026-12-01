---
sidebar_position: 1
title: Setup guide
---

# Setup guide

ClassConsole uses a **service account** with **domain-wide delegation** to talk to Google. The service account acts on behalf of a Google Workspace admin, so it can see every classroom in the organisation.

You'll need to be a **super admin** to set this up, and it takes around 10 minutes.

## What you'll do

1. [Create a Google Cloud project and turn on the APIs](setup-create-project.md) for ClassConsole to use.
2. [Create a service account and key](setup-service-account.md), which ClassConsole will sign in with.
3. [Allow domain-wide delegation](setup-domain-wide-delegation.md), so the service account can act as an admin.
4. [Connect ClassConsole](setup-connect.md) using the key and an admin account's email address.

If a connection test and get an error, you can [troubleshoot issues here](troubleshooting.md).
