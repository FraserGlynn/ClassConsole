---
sidebar_position: 2
title: 1. Create a project
---

# 1. Create a Google Cloud project and turn on the APIs

1. Go to the [Google Cloud console](https://console.cloud.google.com/) and create a project called "ClassConsole" (or use an existing one if you wish).

   ![The New Project form, with the project name set to ClassConsole](/setup/create-project.png)

2. In **APIs & Services > Library**, enable the following APIs:
   - **Google Classroom API**
   - **Admin SDK API**

   ![The Admin SDK API page in the library, with its Enable button](/setup/enable-api.png)

ClassConsole uses the Classroom API for the classrooms themselves, and the Admin SDK API to look up people in your organisation.
