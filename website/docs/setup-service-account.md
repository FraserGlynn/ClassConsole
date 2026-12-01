---
sidebar_position: 3
title: 2. Create a service account
---

# 2. Create a service account and key

1. In **IAM & Admin > Service Accounts**, create a new service account. It doesn't need any roles on the project.

   ![The Create service account form, with the name set to ClassConsole](/setup/create-service-account.png)

2. Open the service account and go to **Keys > Add key > Create new key**, then choose **JSON** and save the file somewhere safe.

   ![The Keys tab, with the Add key menu open](/setup/add-key.png)

   ![The Create private key dialog, with JSON selected](/setup/create-key.png)

3. On the service account's **Details** tab, copy its **Unique ID** (the client ID). You'll need this for the next step.

   ![The service account's Details tab, showing its email and Unique ID](/setup/service-account-details.png)

:::warning[Keep the key file safe]

Anyone with this file can act as your admin in Google Classroom. After you've completed this setup, we'd recommend deleting this file.

:::
